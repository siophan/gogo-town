using System;
using System.Collections.Generic;
using System.Reflection;
using Core.Actors;
using Core.Actors.Actions;
using Core.Actors.Components;
using Core.Actors.Modules;
using Core.Actors.Types;
using Core.Calendar;
using Core.Common.UIDValidation;
using Core.Data;
using Core.Debugging;
using Core.Events;
using Core.GameLogic;
using Core.GameLogic.Debugging;
using Core.GameLogic.Logic.Elements;
using Core.GameLogic.Variables;
using Core.Managers;
using Core.Networking;
using Core.Sim;
using Core.Sim.Systems;
using Core.Utils;
using UnityEngine;
using UnityEngine.Pool;
using DelayedPoolItem = Core.GameLogic.Blackboard.Instance.DelayedPoolItem;

namespace GGT.Recovery.States {
    // Logic core, translated from native code: everything that creates, runs to completion and tears down a logic.
    //  * LogicSystem: TrySetupLogic / CanExecute / Execute (build a LogicComponent + Blackboard.Instance for a
    //    VariableGroup, create the logic actor under the agent), OnLogicComplete, Terminate*, the queries
    //    (IsIdle, IsExecuting, CanInterrupt, IsAnythingInteractingWith), DestroyDeferredActors; LogicSystem_Client.
    //  * LogicComponent: constructor, AllocBlackBoardInstance, GetVariableGroup / GetDef, the ILogicOwner agent lookups.
    //  * Blackboard / Blackboard.Instance: pooling (ObjectPool + the 100-frame delayed return queue), InitLogicData
    //    (one state-data entry per element of the group), variable instances (GetOrCreateVariable, SetValue*).
    //  * LogicGroup (AllElements, GetElement, FindParent, HasExecuted), LogicGroup.VariableGroup, VariableGroupSO.
    // The tick shell (LogicSystem .ctor/.cctor/TickInternal/ExecuteLogic), the component plumbing and the element
    // state accessors are in RestoredNpcWander.cs; the read side of variables is in RestoredRoutingComponent.cs.
    // Not restored (not reached by the idle-action chain): serialisation (LogicComponent.SerializeChild + closure,
    // Blackboard.Instance.Serialize/SerializeChild/PostDeserialize + lambdas), LogicComponent.GetDebugInfo/GetValue,
    // LogicGroup.IsExposed and the IUIDSource validators.
    // Leaves outside the logic area that the chain cannot run without are at the end of the file: SimManager.GetSystem<T>,
    // ActorManager.CreateActor (the logic actor), and the actor destruction chain that ends a logic (ActorManager
    // DestroyActor / DestroyActorDeferred / CanDestroy / DestroyActorImmediate / TriggerOnParentChanged,
    // Actor.DeregisterEventListeners, ComponentManager.DestroyActor, ComponentCache.Get, ActorComponent.Remove).
    // Still placeholders that matter here: Actor.AddChild / DetachChild (no actor has children, so the logic actor is
    // not attached to its agent: IsIdle / IsExecuting / CanInterrupt / TerminateAll see no child logic) and
    // GlobalVars_Logic.GetLogicGroup (logics started with source guid 0 or -1 cannot be resolved by id).
    public static class RestoredLogicCore {
        const string LS = "Core.Sim.Systems.LogicSystem";
        const string LSC = "Core.Sim.Systems.LogicSystem_Client";
        const string LC = "Core.Actors.Components.LogicComponent";
        const string BB = "Core.GameLogic.Blackboard";
        const string BBI = "Core.GameLogic.Blackboard/Instance";
        const string DPI = "Core.GameLogic.Blackboard/Instance/DelayedPoolItem";
        const string LG = "Core.GameLogic.LogicGroup";
        const string VG = "Core.GameLogic.LogicGroup/VariableGroup";
        const string VGSO = "Core.GameLogic.VariableGroupSO";
        const string AM = "Core.Actors.ActorManager";

        // (int)Math.Floor(total seconds / CalendarData.SecondsPerMinute): the "current time in minutes" native
        // passes to ScheduleModule.Component.OnTaskComplete (inlined in OnLogicComplete and Terminate).
        static int TimeInMinutes(double a_totalTimeInSeconds) {
            int secondsPerMinute = SingletonManager<CalendarManager>.Instance.m_data.SecondsPerMinute;
            return (int)Math.Floor(a_totalTimeInSeconds / (double)secondsPerMinute);
        }

        // ================================================================ LogicSystem

        // Destroys the actors queued by ActorManager.DestroyActorDeferred once nothing references them any more.
        [Restores(LS, "DestroyDeferredActors")]
        public static void LogicSystem_DestroyDeferredActors() {
            for (int i = SingletonManager<ActorManager>.Instance.m_actorsToDestroy.Count - 1; i >= 0; i--) {
                int actorId = SingletonManager<ActorManager>.Instance.m_actorsToDestroy[i];
                if (SingletonManager<ActorManager>.Instance.CanDestroy(actorId)) {
                    SingletonManager<ActorManager>.Instance.DestroyActorImmediate(actorId);
                }
            }
        }

        [Restores(LS, "ExecuteTerminationLogic")]
        public static void LogicSystem_ExecuteTerminationLogic(ref LogicComponent a_logicComp) {
            a_logicComp.VariableGroup.Group.BaseGroup.ExecuteOnTerminate(a_logicComp, LogicElementBase.ExecutionState.None);
        }

        // The logic actor a_actorId has finished: tell the agent's schedule, destroy the logic actor (and the owner
        // when the logic asked for it), with the global "completing" / "complete" events around it.
        [Restores(LS, "OnLogicComplete")]
        public static void LogicSystem_OnLogicComplete(LogicSystem self, int a_actorId, bool a_success, CalendarTime a_time) {
            if (!LogicComponent.Components.TryGet(a_actorId, out LogicComponent logicC)) return;
            LogicGroup group = logicC.VariableGroup != null ? logicC.VariableGroup.Group : null;
            int ownerId = logicC.OwnerId;
            int agentId = logicC.AgentActor;
            if (group != null) GlobalEvents.OnLogicCompleting.Invoke(a_actorId, agentId, ownerId, group, a_time);
            if (ScheduleModule.Component.Components.TryGet(logicC.AgentActor, out ScheduleModule.Component scheduleC)) {
                scheduleC.OnTaskComplete(logicC, a_success ? LogicComponent.ECompleteState.Success : LogicComponent.ECompleteState.Fail,
                    TimeInMinutes(a_time.TotalTimeInSeconds));
                ScheduleModule.Component.Components.Commit(scheduleC, true);
            }
            if (SingletonManager<ActorManager>.Instance.HasActor(a_actorId, true)) {
                SingletonManager<ActorManager>.Instance.DestroyActor(a_actorId, false);
            }
            if (logicC.DestroyOwnerOnComplete) SingletonManager<ActorManager>.Instance.DestroyActor(logicC.OwnerId, false);
            if (group != null) GlobalEvents.OnLogicComplete.Invoke(a_actorId, agentId, ownerId, group);
        }

        [Restores(LS, "TrySetupLogic")]
        public static bool LogicSystem_TrySetupLogic(PotentialAction a_action, bool a_useNPCLogic, out LogicComponent a_logicComponent) {
            int sourceGUID = a_action.SourceGUID;
            int ownerId = a_action.OwnerId;
            int agentId = a_action.AgentId;
            return LogicSystem.TrySetupLogic(sourceGUID, ownerId, agentId, a_action.GetVariableGroup(a_useNPCLogic), out a_logicComponent);
        }

        // Builds the LogicComponent (which allocates and initialises its blackboard) and runs the group's TrySetup.
        // The try/catch is native: LogicComponent..ctor -> GetVariableGroup throws when the group cannot be resolved.
        [Restores(LS, "TrySetupLogic")]
        public static bool LogicSystem_TrySetupLogicOut(int a_sourceGUID, int a_ownerId, int a_agentId, LogicGroup.VariableGroup a_group,
            out LogicComponent a_logicComponent) {
            if (a_group.Group != null) {
                try {
                    a_logicComponent = new LogicComponent(a_sourceGUID, a_ownerId, a_agentId, a_group);
                    if (DebugHistory.Enabled) DebugHistory.LogNew(a_logicComponent, Time.frameCount);
                    if (a_logicComponent.VariableGroup.Group.BaseGroup.TrySetup(a_logicComponent)) {
                        if (DebugHistory.Enabled) DebugHistory.LogSetupSuccess(a_logicComponent);
                        return true;
                    }
                    if (DebugHistory.Enabled) DebugHistory.LogSetupFailure(a_logicComponent, 0);
                    return false;
                } catch (Exception exception) {
                    // approx: native formats a_group itself (VariableGroup.ToString -> "GUID:{0}, Group:{1}" with the
                    // LogicGroup's UnityEngine.Object.ToString). This runs on the SimThread (ScheduleSystem), where the
                    // Editor refuses Object.ToString, so the group's thread-safe name is used for the same text.
                    Log.Error(string.Format("Exception when setting up {0}.",
                        string.Format("GUID:{0}, Group:{1}", a_group.GUID, a_group.Group.m_threadSafeName)), null);
                    Debug.LogException(exception);
                }
            }
            a_logicComponent = default;
            return false;
        }

        // Setup test only: the blackboard goes straight back to the pool.
        [Restores(LS, "TrySetupLogic")]
        public static bool LogicSystem_TrySetupLogicTest(int a_sourceGUID, int a_ownerId, int a_agentId, LogicGroup.VariableGroup a_group) {
            if (a_group.Group == null) return false;
            LogicComponent logicC = new LogicComponent(a_sourceGUID, a_ownerId, a_agentId, a_group);
            if (DebugHistory.Enabled) DebugHistory.LogNew(logicC, Time.frameCount);
            if (logicC.VariableGroup.Group.BaseGroup.TrySetup(logicC)) {
                if (DebugHistory.Enabled) DebugHistory.LogSetupSuccess(logicC);
                logicC.Release();
                return true;
            }
            if (DebugHistory.Enabled) DebugHistory.LogSetupFailure(logicC, 0);
            logicC.Release();
            return false;
        }

        [Restores(LS, "CanExecute")]
        public static bool LogicSystem_CanExecute(LogicComponent a_logicComponent) {
            if (a_logicComponent.VariableGroup.Group.BaseGroup.CanExecute(a_logicComponent)) {
                if (DebugHistory.Enabled) {
                    // DebugHistory.LogSuccess, inlined in native
                    DebugLogicHistory history = DebugHistory.TryCreateHistory(a_logicComponent);
                    for (int i = 0; i < history.Elements.Count; i++) history.Elements[i] = DebugLogicHistory.EState.PassCanExecute;
                }
                return true;
            }
            if (DebugHistory.Enabled) {
                // DebugHistory.LogFailure(a_logicComponent, 0), inlined in native
                DebugHistory.TryCreateHistory(a_logicComponent).Elements[0] = DebugLogicHistory.EState.FailCanExecute;
            }
            return false;
        }

        [Restores(LS, "CanCancelLogic")]
        public static bool LogicSystem_CanCancelLogic(int a_logicId) {
            if (!LogicComponent.Components.TryGet(a_logicId, out LogicComponent logicC)) return false;
            LogicElementGroup baseGroup = logicC.VariableGroup.Group.BaseGroup;
            if (baseGroup == null) return false;
            return baseGroup.CanTerminate(logicC, LogicElementBase.ExecutionState.Executing);
        }

        // A player (agent ids 1..4) starting a non-additive logic on an owner that already runs a scheduled logic
        // may only do so when that logic can be cancelled.
        static bool OwnerLogicBlocks(ref LogicComponent a_logicC, int a_ownerId, int a_agentId, out int a_activeLogicId) {
            a_activeLogicId = 0;
            if (a_logicC.VariableGroup.IsAdditive) return false;
            if (a_agentId < 1 || a_agentId > 4) return false;
            if (!ScheduleModule.Component.Components.TryGet(a_ownerId, out ScheduleModule.Component scheduleC)) return false;
            if (scheduleC.ActiveLogicId <= 0) return false;
            a_activeLogicId = scheduleC.ActiveLogicId;
            return true;
        }

        [Restores(LS, "CanExecute")]
        public static bool LogicSystem_CanExecuteTest(int a_sourceGUID, int a_ownerId, int a_agentId, LogicGroup.VariableGroup a_variables) {
            if (LogicSystem.TrySetupLogic(a_sourceGUID, a_ownerId, a_agentId, a_variables, out LogicComponent logicC) && LogicSystem.CanExecute(logicC)) {
                // native does not release the blackboard on this branch
                if (OwnerLogicBlocks(ref logicC, a_ownerId, a_agentId, out int activeLogicId)) return LogicSystem.CanCancelLogic(activeLogicId);
                logicC.Release();
                return true;
            }
            logicC.Release();
            return false;
        }

        [Restores(LS, "CanExecute")]
        public static bool LogicSystem_CanExecuteOut(int a_sourceGUID, int a_ownerId, int a_agentId, LogicGroup.VariableGroup a_variables,
            out LogicComponent a_logic) {
            if (!LogicSystem.TrySetupLogic(a_sourceGUID, a_ownerId, a_agentId, a_variables, out a_logic)) return false;
            if (!LogicSystem.CanExecute(a_logic)) return false;
            if (OwnerLogicBlocks(ref a_logic, a_ownerId, a_agentId, out int activeLogicId)) return LogicSystem.CanCancelLogic(activeLogicId);
            return true;
        }

        // Starts a prepared logic: a LogicActorType actor is created as a child of the agent and carries the
        // LogicComponent; LogicSystem.TickInternal runs it from the next tick on. Returns the logic actor id.
        [Restores(LS, "Execute")]
        public static int LogicSystem_Execute(int a_ownerId, int a_agentId, LogicComponent a_logicComponent) {
            if (NetworkState.IsOnlineCoopClient) return 0;
            if (LogicSystem.__f_Instance() == null) {
                LogicSystem.__f_Instance() = SingletonManager<Core.Assets.AssetManager>.Instance.GetFirstAssetOfType<LogicActorType>();
            }
            if (!a_logicComponent.VariableGroup.IsAdditive && a_agentId >= 1 && a_agentId <= 4
                && ScheduleModule.Component.Components.TryGet(a_ownerId, out ScheduleModule.Component scheduleC) && scheduleC.ActiveLogicId > 0) {
                if (SingletonManager<ActorManager>.Instance.HasActor(scheduleC.ActiveLogicId, true)) {
                    LogicSystem.Terminate(scheduleC.ActiveLogicId, true);
                }
                scheduleC.ActiveLogicId = -1;
                ScheduleModule.Component.Components.Commit(scheduleC, true);
            }
            Actor logicActor = SingletonManager<ActorManager>.Instance.CreateActor(LogicSystem.__f_Instance(), a_agentId, true, -1);
            LogicComponent.Components.Add(logicActor.Id, a_logicComponent, false, false);
            if (DebugHistory.Enabled) DebugLogicHistory.__bf_IsRunning(DebugHistory.TryCreateHistory(a_logicComponent)) = true;
            return logicActor.Id;
        }

        [Restores(LS, "Execute")]
        public static int LogicSystem_ExecuteGroup(int a_sourceGUID, int a_owner, int a_agentId, LogicGroup.VariableGroup a_variableGroup) {
            if (NetworkState.IsOnlineCoopClient) return 0;
            if (!LogicSystem.CanExecute(a_sourceGUID, a_owner, a_agentId, a_variableGroup, out LogicComponent logicC)) {
                logicC.Release();
                return 0;
            }
            return LogicSystem.Execute(a_owner, a_agentId, logicC);
        }

        // True when one of the actor's child logic actors runs this variable group.
        [Restores(LS, "IsExecuting")]
        public static bool LogicSystem_IsExecuting(VariableGroupSO a_groupSO, int a_actorId) {
            SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_actorId, out Actor actor);
            for (int i = 0; i < Actor.__f_m_children(actor).Count; i++) {
                int childId = Actor.__f_m_children(actor)[i];
                if (LogicComponent.Components.TryGet(childId, out LogicComponent logicC) && logicC.VariableGroup == a_groupSO.VariableGroup) return true;
            }
            return false;
        }

        [Restores(LS, "CanInterrupt")]
        public static bool LogicSystem_CanInterrupt(int a_actorId) {
            if (ScheduleModule.Component.Components.TryGet(a_actorId, out ScheduleModule.Component scheduleC) && scheduleC.Disabled) return false;
            SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_actorId, out Actor actor);
            for (int i = 0; i < Actor.__f_m_children(actor).Count; i++) {
                int childId = Actor.__f_m_children(actor)[i];
                if (!LogicComponent.Components.TryGet(childId, out LogicComponent logicC)) continue;
                LogicGroup group = logicC.VariableGroup.Group;
                if (group.m_canTerminate != LogicGroup.ETerminateState.Yes) return false;
                if (!group.BaseGroup.CanTerminate(logicC, LogicElementBase.ExecutionState.Executing)) return false;
            }
            return true;
        }

        // Cancels a running logic: the elements' terminate handlers run, the agent's schedule gets a Cancelled
        // task result, the logic actor is destroyed.
        [Restores(LS, "Terminate")]
        public static void LogicSystem_Terminate(int a_logicId, bool a_triggerScheduleTerminateEvent) {
            CalendarTime time = Core.Managers.Common.TimeManager.LocalTimeTicker.__f_m_calendarTime(
                SingletonManager<SimManager>.Instance.GetSystem<LogicSystem>().Data.LocalTime);
            if (!LogicComponent.Components.TryGet(a_logicId, out LogicComponent logicC)) {
                Log.Error(LogFilters.Actors, string.Format("Attempting to terminate actor {0}, but it is missing a logic component!", a_logicId), null);
                return;
            }
            LogicSystem.ExecuteTerminationLogic(ref logicC); // inlined in native
            if (ScheduleModule.Component.Components.TryGet(logicC.AgentActor, out ScheduleModule.Component scheduleC)) {
                if (a_triggerScheduleTerminateEvent && scheduleC.ActiveLogicId == a_logicId && LogicSystem.OnScheduledLogicTerminated != null) {
                    LogicSystem.OnScheduledLogicTerminated.Invoke(logicC.AgentActor, a_logicId);
                }
                scheduleC.OnTaskComplete(logicC, LogicComponent.ECompleteState.Cancelled, TimeInMinutes(time.TotalTimeInSeconds));
                ScheduleModule.Component.Components.Commit(scheduleC, true);
            }
            SingletonManager<ActorManager>.Instance.DestroyActor(a_logicId, false);
        }

        // Relies on Terminate -> DestroyActor detaching the logic actor from its parent right away.
        [Restores(LS, "TerminateAll")]
        public static void LogicSystem_TerminateAll(int a_owner, bool a_clearPathingAndMovement, bool a_triggerScheduleTerminateEvent) {
            while (Actor.HasChild<LogicActorType>(a_owner, out Actor logicActor)) {
                LogicSystem.Terminate(logicActor.Id, a_triggerScheduleTerminateEvent);
            }
            if (ScheduleModule.Component.Components.TryGet(a_owner, out ScheduleModule.Component scheduleC)) {
                scheduleC.ActiveLogicId = 0;
                ScheduleModule.Component.Components.Commit(scheduleC, true);
            }
            if (a_clearPathingAndMovement) MoveSystem.ClearPathingAndMovement(a_owner);
        }

        [Restores(LS, "TerminateAbsolutelyEverything")]
        public static void LogicSystem_TerminateAbsolutelyEverything(int a_owner) {
            using (ThreadSafeListPool<int>.Get(out List<int> actors)) {
                actors.Add(a_owner);
                Actor.GetChildrenNested(a_owner, ref actors);
                if (actors.Count != 1) LogicSystem.TerminateLogicWithOwners(actors);
                else LogicSystem.TerminateLogicWithOwner(actors[0]);
            }
        }

        [Restores(LS, "TerminateLogicWithOwner")]
        public static void LogicSystem_TerminateLogicWithOwner(int a_owner) {
            using (ThreadSafeListPool<int>.Get(out List<int> logicIds)) {
                foreach (LogicComponent logicC in LogicComponent.Components.Actors.Values) {
                    if (logicC.OwnerId == a_owner) logicIds.Add(logicC.ActorId);
                }
                foreach (int logicId in logicIds) LogicSystem.Terminate(logicId, true);
            }
        }

        [Restores(LS, "TerminateLogicWithOwners")]
        public static void LogicSystem_TerminateLogicWithOwners(List<int> a_list) {
            using (ThreadSafeListPool<int>.Get(out List<int> logicIds)) {
                foreach (LogicComponent logicC in LogicComponent.Components.Actors.Values) {
                    if (a_list.Contains(logicC.OwnerId)) logicIds.Add(logicC.ActorId);
                }
                foreach (int logicId in logicIds) LogicSystem.Terminate(logicId, true);
            }
        }

        [Restores(LS, "IsIdle")]
        public static bool LogicSystem_IsIdle(int a_owner) => !Actor.HasChild<LogicActorType>(a_owner, out Actor _);

        [Restores(LS, "IsAnythingInteractingWith")]
        public static bool LogicSystem_IsAnythingInteractingWith(int a_owner) {
            foreach (LogicComponent logicC in LogicComponent.Components.Actors.Values) {
                if (logicC.OwnerId == a_owner) return true;
            }
            return false;
        }

        // Terminates every logic whose owner is a_owner; stops (false) at the first one whose agent cannot be
        // interrupted, unless a_bypassCanInterrupt.
        [Restores(LS, "TryTerminateWithOwner")]
        public static bool LogicSystem_TryTerminateWithOwner(int a_owner, bool a_bypassCanInterrupt) {
            using (ThreadSafeListPool<int>.Get(out List<int> logicIds)) {
                LogicComponent.Components.GetActors(logicIds);
                foreach (int logicId in logicIds) {
                    if (!LogicComponent.Components.TryGet(logicId, out LogicComponent logicC)) continue;
                    if (logicC.OwnerId != a_owner) continue;
                    if (!a_bypassCanInterrupt && !LogicSystem.CanInterrupt(logicC.AgentActor)) return false;
                    LogicSystem.Terminate(logicC.ActorId, true);
                }
                return true;
            }
        }

        // ================================================================ LogicSystem_Client

        // The placeholder ctor chains to SimSystem..ctor(null): redo the base work with the native id.
        [Restores(LSC, ".ctor")]
        public static void LogicSystemClient_Ctor(LogicSystem_Client self) {
            SimSystem.__bf_Id(self) = "Client Logic";
            self.ProfileMarker = new Unity.Profiling.ProfilerMarker("Client Logic System");
        }

        [Restores(LSC, "TickInternal")]
        public static void LogicSystemClient_TickInternal(LogicSystem_Client self) => Blackboard.Instance.TryReturnToPool();

        // ================================================================ LogicComponent

        [Restores(LC, "AllocBlackBoardInstance")]
        public static Blackboard.Instance LogicComponent_AllocBlackBoardInstance(LogicGroup.VariableGroup a_variableGroup) {
            Blackboard.Instance instance = Blackboard.Instance.Create();
            Blackboard.Instance.__f_m_source(instance) = a_variableGroup.Group.m_blackboard;
            instance.InitLogicData(a_variableGroup.Group);
            return instance;
        }

        // Source/Agent/Parent actors are fixed here; ActorId is set when the component is added to the logic actor.
        // The GetVariableGroup round trip only validates that the group can be found again from its ids (save games).
        [Restores(LC, ".ctor")]
        public static void LogicComponent_Ctor(ref LogicComponent self, int a_sourceGUID, int a_ownerId, int a_agentId, LogicGroup.VariableGroup a_variableGroup) {
            self.VariableGroup = a_variableGroup;
            self.VariableGroupGUID = a_variableGroup.GUID;
            self.DestroyOwnerOnComplete = false;
            self.SourceGUID = a_sourceGUID;
            self.ActorId = 0;
            self.OwnerId = a_ownerId;
            self.Blackboard = LogicComponent.AllocBlackBoardInstance(a_variableGroup); // inlined in native
            self.SourceActor = a_ownerId;
            self.AgentActor = a_agentId;
            SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_ownerId, out Actor owner);
            self.ParentActor = Actor.__f_m_parentId(owner);
            LogicGroup.VariableGroup resolved = LogicComponent.GetVariableGroup(self.SourceGUID, a_agentId, a_ownerId, self.VariableGroupGUID);
            // approx: both messages use UnityEngine.Object.name in native. The first branch is taken today for every
            // logic started with source guid 0, because GlobalVars_Logic.GetLogicGroup is still a placeholder (returns
            // null), also on the SimThread where the Editor refuses .name: the thread-safe name copy is used instead.
            if (resolved == null) {
                Log.Error(string.Format("Anthony, This bit of logic can't be serialized -- could not resolve {0} @ Agent:{1}, Owner:{2} : {3} ({4})",
                    self.SourceGUID, a_agentId, a_ownerId, self.VariableGroupGUID, a_variableGroup.Group.m_threadSafeName), null);
            } else if (resolved != a_variableGroup) {
                Log.Error("Group / ID Mismatch. Got " + resolved.Group.m_threadSafeName + ", expected " + a_variableGroup.Group.m_threadSafeName, null);
            }
        }

        // Finds a variable group again from (action guid on the owner, agent, group guid): the owner's action
        // definition first, then the global logic groups. Throws when nothing matches.
        [Restores(LC, "GetVariableGroup")]
        public static LogicGroup.VariableGroup LogicComponent_GetVariableGroup(int a_sourceGUID, int a_agentId, int a_ownerId, UID a_variableGroupGUID) {
            GlobalVars_Logic globals;
            if (a_sourceGUID == 0) {
                GlobalVariableManager.TryGet(out globals);
                return globals.GetLogicGroup(a_variableGroupGUID);
            }
            if (ActionsModule.Component.Components.TryGet(a_ownerId, out ActionsModule.Component actionsC)
                && LogicComponent.GetDef(actionsC, a_ownerId, a_sourceGUID, out ActionsModule.ActionDefinition def)) { // GetDef inlined in native
                switch (def.Mode) {
                    case ActionsModule.ActionDefinition.EMode.Action: {
                        ActionDef.ActionLogic[] logic = def.Action.Logic;
                        for (int i = 0; i < logic.Length; i++) {
                            VariableGroupSO groupSO = logic[i].GetLogic(a_agentId, true);
                            if (groupSO.VariableGroup.GUID == a_variableGroupGUID) return groupSO.VariableGroup;
                        }
                        break;
                    }
                    case ActionsModule.ActionDefinition.EMode.VariableGroup:
                        if (def.VariableGroup.GUID == a_variableGroupGUID) return def.VariableGroup;
                        Log.Error(string.Format("{0} - {1} VariableGroup ID doesn't match. Got {2}, expected {3}.",
                            a_sourceGUID, a_ownerId, def.VariableGroup.GUID, a_variableGroupGUID), null);
                        break;
                    default:
                        throw new ArgumentOutOfRangeException();
                }
            }
            GlobalVariableManager.TryGet(out globals);
            LogicGroup.VariableGroup group = globals.GetLogicGroup(a_variableGroupGUID);
            if (group != null) return group;
            if (a_sourceGUID == 0x224EC8CB && a_variableGroupGUID.ToString() == "8d8508fe9c3d1b4e97727eb346a03729") return globals.LeaveTown;
            throw new Exception(string.Format("Unable to find variable group (Source:{0}, Agent:{1}, Owner:{2}, VGroup: {3})",
                a_sourceGUID, a_agentId, a_ownerId, a_variableGroupGUID));
        }

        [Restores(LC, "GetDef")]
        public static bool LogicComponent_GetDef(ActionsModule.Component a_ownerActionsC, int a_ownerId, int a_sourceGUID, out ActionsModule.ActionDefinition a_def) =>
            a_ownerActionsC.Source.TryGetActionWithGUID(a_sourceGUID, out a_def);

        [Restores(LC, "SetDefaultValues")]
        public static void LogicComponent_SetDefaultValues(ref LogicComponent self) { }

        // IActorComponent / ILogicOwner default interface methods (the export gave each implementer its own copy).
        [Restores(LC, "Core.Actors.IActorComponent.IsValidComponent")]
        public static bool LogicComponent_IsValidComponent(ref LogicComponent self) => true;

        [Restores(LC, "Core.GameLogic.ILogicOwner.TryGetLogicAgent")]
        public static bool LogicComponent_TryGetLogicAgent(ref LogicComponent self, ILogicOwner.LogicAgentType a_logicAgentType, out int a_id) {
            a_id = LogicComponent_GetLogicAgent(ref self, a_logicAgentType);
            return a_id > 0;
        }

        [Restores(LC, "Core.GameLogic.ILogicOwner.GetLogicAgent")]
        public static int LogicComponent_GetLogicAgent(ref LogicComponent self, ILogicOwner.LogicAgentType logicAgentType) {
            switch (logicAgentType) {
                case ILogicOwner.LogicAgentType.Agent: return self.AgentActor;
                case ILogicOwner.LogicAgentType.Owner: return self.SourceActor;
                case ILogicOwner.LogicAgentType.Parent: return self.ParentActor;
                default: return 0;
            }
        }

        // ================================================================ Blackboard

        [Restores(BB, "get_PublicVariables")]
        public static Variable[] Blackboard_get_PublicVariables(Blackboard self) => Blackboard.__f_m_variables(self);

        [Restores(BB, "GetNameForGUID")]
        public static string Blackboard_GetNameForGUID(Blackboard self, int a_variableGuid) {
            if (!self.TryGetVariable(a_variableGuid, out Variable variable)) return "INVALID GUID";
            return Variable.__f_m_name(variable);
        }

        // ================================================================ Blackboard.Instance: pooling

        // Queue<> members of DWC.Core do not compile from this assembly (same as Stack<>): go through FieldInfo.
        static readonly FieldInfo s_delayedPoolItemsField =
            typeof(Blackboard.Instance).GetField("s_delayedPoolItems", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
        static Queue<DelayedPoolItem> s_delayedPoolItems;

        static Queue<DelayedPoolItem> DelayedPoolItems() {
            Queue<DelayedPoolItem> queue = s_delayedPoolItems;
            if (queue == null) {
                queue = (Queue<DelayedPoolItem>)s_delayedPoolItemsField.GetValue(null);
                s_delayedPoolItems = queue;
            }
            return queue;
        }

        [Restores(BBI, ".cctor")]
        public static void BlackboardInstance_Cctor() {
            Blackboard.Instance.__f_s_pool() = new ObjectPool<Blackboard.Instance>(Blackboard.Instance.Pool_OnCreate, Blackboard.Instance.Pool_OnGet,
                Blackboard.Instance.Pool_OnRelease, Blackboard.Instance.Pool_OnDestroy, true, 1000, 20000);
            Queue<DelayedPoolItem> queue = new Queue<DelayedPoolItem>();
            s_delayedPoolItemsField.SetValue(null, queue);
            s_delayedPoolItems = queue;
        }

        [Restores(BBI, ".ctor")]
        public static void BlackboardInstance_Ctor(Blackboard.Instance self, Blackboard a_source) => Blackboard.Instance.__f_m_source(self) = a_source;

        [Restores(BBI, "get_Source")]
        public static Blackboard BlackboardInstance_get_Source(Blackboard.Instance self) => Blackboard.Instance.__f_m_source(self);

        [Restores(BBI, "set_Source")]
        public static void BlackboardInstance_set_Source(Blackboard.Instance self, Blackboard value) => Blackboard.Instance.__f_m_source(self) = value;

        [Restores(BBI, "SetDefaultValues")]
        public static void BlackboardInstance_SetDefaultValues(Blackboard.Instance self) { }

        [Restores(BBI, "Create")]
        public static Blackboard.Instance BlackboardInstance_CreateFrom(Blackboard a_source) {
            Blackboard.Instance instance = Blackboard.Instance.Create();
            Blackboard.Instance.__f_m_source(instance) = a_source;
            return instance;
        }

        // An empty pool first takes back whatever the delayed queue can release.
        [Restores(BBI, "Create")]
        public static Blackboard.Instance BlackboardInstance_Create() {
            if (Blackboard.Instance.__f_s_pool().CountInactive == 0) Blackboard.Instance.TryReturnToPool();
            return Blackboard.Instance.__f_s_pool().Get() ?? new Blackboard.Instance();
        }

        [Restores(BBI, "ReturnToPool")]
        public static void BlackboardInstance_ReturnToPool(Blackboard.Instance self) {
            if (self.AllocatedFromPool) Blackboard.Instance.AddToDelayedPool(self); // inlined in native
        }

        [Restores(BBI, "Pool_OnCreate")]
        public static Blackboard.Instance BlackboardInstance_Pool_OnCreate() {
            Blackboard.Instance instance = new Blackboard.Instance();
            instance.AllocatedFromPool = true;
            return instance;
        }

        [Restores(BBI, "Pool_OnGet")]
        public static void BlackboardInstance_Pool_OnGet(Blackboard.Instance a_instance) { }

        // m_source is left as it is: every user sets it right after Create.
        [Restores(BBI, "Pool_OnRelease")]
        public static void BlackboardInstance_Pool_OnRelease(Blackboard.Instance a_instance) {
            Blackboard.Instance.__f_m_group(a_instance) = null;
            if (Blackboard.Instance.__f_m_variables(a_instance) != null) Blackboard.Instance.__f_m_variables(a_instance).Clear();
            if (Blackboard.Instance.__f_m_logicStateData(a_instance) != null) Blackboard.Instance.__f_m_logicStateData(a_instance).Clear();
            Blackboard.Instance.__f_m_groupElementId(a_instance) = UID.Invalid;
        }

        [Restores(BBI, "Pool_OnDestroy")]
        public static void BlackboardInstance_Pool_OnDestroy(Blackboard.Instance a_instance) { }

        [Restores(DPI, ".ctor")]
        public static void DelayedPoolItem_Ctor(ref DelayedPoolItem self, Blackboard.Instance a_blackboard) {
            self.Blackboard = a_blackboard;
            self.ReturnFrame = SimThreadSafeVars.FrameCount + 100; // TIME_IN_DELAY_POOL
        }

        [Restores(BBI, "AddToDelayedPool")]
        public static void BlackboardInstance_AddToDelayedPool(Blackboard.Instance a_instance) {
            DelayedPoolItem item = default;
            DelayedPoolItem_Ctor(ref item, a_instance);
            DelayedPoolItems().Enqueue(item);
        }

        // Releases the queued instances whose 100 frames have passed (the queue is in return order).
        [Restores(BBI, "TryReturnToPool")]
        public static void BlackboardInstance_TryReturnToPool() {
            Queue<DelayedPoolItem> queue = DelayedPoolItems();
            if (queue.Count == 0) return;
            int frame = SimThreadSafeVars.FrameCount;
            if (queue.Peek().ReturnFrame > frame) return;
            while (queue.Count > 0) {
                DelayedPoolItem item = queue.Peek();
                if (item.ReturnFrame > frame) return;
                Blackboard.Instance.__f_s_pool().Release(item.Blackboard);
                queue.Dequeue();
            }
        }

        [Restores(BBI, "FlushDelayedPool")]
        public static void BlackboardInstance_FlushDelayedPool() {
            Queue<DelayedPoolItem> queue = DelayedPoolItems();
            while (queue.Count > 0) {
                ObjectPool<Blackboard.Instance> pool = Blackboard.Instance.__f_s_pool();
                pool.Release(queue.Dequeue().Blackboard);
            }
        }

        // ================================================================ Blackboard.Instance: logic data, variables

        [Restores(BBI, "CreateLogicData")]
        public static ILogicStateData BlackboardInstance_CreateLogicData(Blackboard.Instance self, UID a_key) {
            if (Blackboard.Instance.__f_m_group(self) == null) throw new SystemException("Logic Group is Null");
            ILogicElement element = Blackboard.Instance.__f_m_group(self).GetElement(a_key);
            if (element == null) {
                throw new SystemException(string.Format("Unable to find logic group for {0} on {1}", a_key, Blackboard.Instance.__f_m_group(self)));
            }
            return element.GetLogicData();
        }

        // A fresh state-data entry for a_elementSource and every element below it (used for sub-groups run on their
        // own blackboard).
        [Restores(BBI, "InitLogicData")]
        public static void BlackboardInstance_InitLogicDataElement(Blackboard.Instance self, LogicGroup a_group, LogicElementBase a_elementSource) {
            Blackboard.Instance.__f_m_group(self) = a_group;
            Blackboard.Instance.__f_m_groupElementId(self) = LogicElementBase.__f_m_id(a_elementSource);
            if (Blackboard.Instance.__f_m_logicStateData(self) == null) {
                Blackboard.Instance.__f_m_logicStateData(self) = new Dictionary<UID, ILogicStateData>();
            }
            Blackboard.Instance.__f_m_logicStateData(self).Clear();
            foreach (ILogicElement element in a_elementSource.AllElements) {
                Blackboard.Instance.__f_m_logicStateData(self)[((IUIDSource)element).ID] = element.GetLogicData();
            }
        }

        // A fresh (zeroed) state-data entry per element of the whole group, keyed by element id.
        [Restores(BBI, "InitLogicData")]
        public static void BlackboardInstance_InitLogicData(Blackboard.Instance self, LogicGroup a_group) {
            Blackboard.Instance.__f_m_group(self) = a_group;
            if (Blackboard.Instance.__f_m_logicStateData(self) == null) {
                Blackboard.Instance.__f_m_logicStateData(self) = new Dictionary<UID, ILogicStateData>();
            }
            Blackboard.Instance.__f_m_logicStateData(self).Clear();
            using (ThreadSafeListPool<ILogicElement>.Get(out List<ILogicElement> elements)) {
                a_group.GetAllElements(elements); // inlined in native
                foreach (ILogicElement element in elements) {
                    Blackboard.Instance.__f_m_logicStateData(self)[((IUIDSource)element).ID] = element.GetLogicData();
                }
            }
        }

        // approx: the only native body is the int instantiation, where it reads as "the reference's stored value is
        // an int and the current blackboard value equals it"; written with the same test for every T.
        [Restores(BBI, "SetValueIfUnset")]
        public static void BlackboardInstance_SetValueIfUnset<T>(Blackboard.Instance self, VariableRef<T> a_variableRef, T a_value) {
            object current = a_variableRef.GetValue(self);
            object stored = VariableRef<T>.__f_m_value(a_variableRef);
            if (stored is int storedInt && current is int currentInt && currentInt == storedInt) {
                self.SetValue(VariableRef.__f_m_guid(a_variableRef), a_value);
            }
        }

        [Restores(BBI, "SetValue")]
        public static void BlackboardInstance_SetValueRef<T>(Blackboard.Instance self, VariableRef<T> a_variable, T a_value) =>
            self.SetValue(VariableRef.__f_m_guid(a_variable), a_value);

        // Writes the instance's own copy of the variable (created from the source blackboard's definition on first use).
        [Restores(BBI, "SetValue")]
        public static void BlackboardInstance_SetValue<T>(Blackboard.Instance self, int a_guid, T a_value) {
            if (Blackboard.Instance.__f_m_source(self).TryGetVariable(a_guid, out Variable variable)) {
                IVariableInstance instance = self.GetOrCreateVariable(variable);
                if (instance is VariableInstance<T> typed) {
                    VariableInstance<T>.__f_m_value(typed) = a_value;
                    return;
                }
                // approx: the third argument is an rgctx type handle that cannot be read from the shared code
                // (VariableInstance<T> or T); typeof(T) is used.
                throw new Exception(string.Format("Variable {0} is not of expected type. Got: {1} , expected {2}", a_guid, instance.GetType(), typeof(T)));
            }
            if (a_guid == 0) throw new Exception("Guid is 0, Have you selected a blackboard variable ?");
            throw new Exception(string.Format("Unable to find variable with guid {0}", a_guid));
        }

        [Restores(BBI, "GetOrCreateVariable")]
        public static IVariableInstance BlackboardInstance_GetOrCreateVariable(Blackboard.Instance self, Variable a_variable) {
            if (Blackboard.Instance.__f_m_variables(self) == null) Blackboard.Instance.__f_m_variables(self) = new List<IVariableInstance>();
            foreach (IVariableInstance existing in Blackboard.Instance.__f_m_variables(self)) {
                if (existing.GUID == Variable.__f_m_guid(a_variable)) return existing;
            }
            IVariableInstance instance = a_variable.GetInstance();
            Blackboard.Instance.__f_m_variables(self).Add(instance);
            return instance;
        }

        // ================================================================ LogicGroup

        [Restores(LG, ".ctor")]
        public static void LogicGroup_Ctor(LogicGroup self) => self.m_collection = new LogicCollection();

        // approx: native is the compiler-generated iterator class <get_AllElements>d__14; this is the same
        // iterator written in C# (that class is then never instantiated).
        [Restores(LG, "get_AllElements")]
        public static IEnumerable<ILogicElement> LogicGroup_get_AllElements(LogicGroup self) {
            foreach (ILogicElement element in self.m_collection.Group.AllElements) yield return element;
        }

        [Restores(LG, "GetAllElements")]
        public static void LogicGroup_GetAllElements(LogicGroup self, List<ILogicElement> a_elements) =>
            self.m_collection.Group.GetAllElements(a_elements);

        [Restores(LG, "GetElement")]
        public static ILogicElement LogicGroup_GetElement(LogicGroup self, UID a_guid) {
            foreach (ILogicElement element in self.AllElements) {
                if (((IUIDSource)element).ID == a_guid) return element;
            }
            return null;
        }

        // The group element that directly contains a_logicElementBase.
        [Restores(LG, "FindParent")]
        public static LogicElementGroup LogicGroup_FindParent(LogicGroup self, LogicElementBase a_logicElementBase) {
            foreach (ILogicElement element in self.AllElements) {
                if (!(element is LogicElementGroup group)) continue;
                foreach (LogicElementBase child in LogicElementGroup.__f_m_elements(group)) {
                    if (child == a_logicElementBase) return group;
                }
            }
            return null;
        }

        // True when the parent group has moved past a_element (or is no longer in its Execute phase).
        [Restores(LG, "HasExecuted")]
        public static bool LogicGroup_HasExecuted<T>(LogicGroup self, T a_owner, LogicElementBase a_element) where T : ILogicOwner {
            LogicElementGroup parent = self.FindParent(a_element);
            if (parent == null) return false;
            LogicElementGroup.StateData stateData = (LogicElementGroup.StateData)a_owner.Blackboard.GetStateData(LogicElementBase.__f_m_id(parent));
            if (stateData.Phase != LogicElementGroup.StateData.EPhase.Execute) return true;
            int index = LogicElementGroup.__f_m_elements(parent).IndexOf(a_element);
            if (index == -1) return false;
            int activeIndex = parent.GetElementIndexWithGUID(stateData.ActiveElementGUID);
            if (activeIndex == -1) return false;
            return index < activeIndex;
        }

        // ================================================================ LogicGroup.VariableGroup / VariableGroupSO

        [Restores(VG, "get_ID")]
        public static UID VariableGroup_get_ID(LogicGroup.VariableGroup self) => self.GUID;

        [Restores(VG, "set_ID")]
        public static void VariableGroup_set_ID(LogicGroup.VariableGroup self, UID value) => self.GUID = value;

        [Restores(VG, "get_IDProperty")]
        public static string VariableGroup_get_IDProperty(LogicGroup.VariableGroup self) => "GUID";

        [Restores(VG, "ToString")]
        public static string VariableGroup_ToString(LogicGroup.VariableGroup self) => string.Format("GUID:{0}, Group:{1}", self.GUID, self.Group);

        [Restores(VGSO, "get_UIDValidatorCount")]
        public static int VariableGroupSO_get_UIDValidatorCount(VariableGroupSO self) => 1;

        [Restores(VGSO, "UIDSourceCount")]
        public static int VariableGroupSO_UIDSourceCount(VariableGroupSO self, int a_validatorIndex) => 1;

        [Restores(VGSO, "GetUIDSourceAt")]
        public static IUIDSource VariableGroupSO_GetUIDSourceAt(VariableGroupSO self, int a_validatorIndex, int a_index) => self.VariableGroup;

        [Restores(VGSO, "SetUIDSourceAt")]
        public static void VariableGroupSO_SetUIDSourceAt(VariableGroupSO self, int a_validatorIndex, int a_index, UID a_uid) =>
            self.VariableGroup.GUID = a_uid;

        // ================================================================ leaves outside the logic area

        // foreach system: first one of type T.
        [Restores("Core.Sim.SimManager", "GetSystem")]
        public static T SimManager_GetSystem<T>(SimManager self) where T : SimSystem {
            foreach (SimSystem system in self.Systems) {
                if (system is T typed) return typed;
            }
            return null;
        }

        // Runtime actor creation (the level loader's CreateNewActor is the same sequence plus placement).
        [Restores(AM, "CreateActor")]
        public static Actor ActorManager_CreateActor(ActorManager self, ActorType a_type, int a_parent, bool bAutoAddToGrid, int a_specificId) {
            int id = a_specificId == -1 ? self.GetNextFreeId() : a_specificId;
            Actor actor = new Actor(a_type.m_threadSafeName, id);
            self.AddActor(actor);
            self.RegisterActorType(a_type, actor);
            actor.Init(a_type, a_parent, null);
            actor.OnCreated(true, bAutoAddToGrid);
            actor.ActorType.InitChildren(actor, false, false, 0);
            if (self.OnActorCreated != null) self.OnActorCreated.Invoke(actor);
            return actor;
        }

        [Restores(AM, "DestroyActor")]
        public static void ActorManager_DestroyActor(ActorManager self, int a_actorId, bool a_immediately) {
            if (!self.m_actors.TryGetValue(a_actorId, out Actor _)) return;
            if (a_immediately || self.CanDestroy(a_actorId)) self.DestroyActorImmediate(a_actorId);
            else self.DestroyActorDeferred(a_actorId);
        }

        // Marks the actor destroyed and queues it; LogicSystem.DestroyDeferredActors finishes the job.
        [Restores(AM, "DestroyActorDeferred")]
        public static void ActorManager_DestroyActorDeferred(ActorManager self, int a_actorId) {
            if (self.m_actorsToDestroy.Contains(a_actorId)) return;
            ActorComponent actorC = ActorComponent.Components.Get(a_actorId);
            actorC.IsDestroyed = true;
            ActorComponent.Components.Commit(actorC, true);
            self.m_actorsToDestroy.Add(a_actorId);
        }

        // An actor (or anything below it) that is still the agent or owner of a running logic cannot be destroyed
        // yet; logic actors themselves always can; actors with a FluxModule component never through this path.
        [Restores(AM, "CanDestroy")]
        public static bool ActorManager_CanDestroy(ActorManager self, int a_actorId) {
            if (!self.m_actors.TryGetValue(a_actorId, out Actor actor)) return false;
            if (actor.ComponentTypes.Contains(typeof(FluxModule.Component))) return false;
            if (self.GetActorType(a_actorId) is LogicActorType) return true;
            List<int> actors = new List<int>();
            actors.Add(a_actorId);
            Actor.GetChildrenNested(a_actorId, ref actors);
            foreach (KeyValuePair<int, LogicComponent> pair in LogicComponent.Components.Actors) {
                if (actors.Contains(pair.Value.AgentActor)) return false;
                if (actors.Contains(pair.Value.OwnerId)) return false;
            }
            return true;
        }

        // Tears an actor down right away: logics that use it, its children, the link to its parent (and the
        // parent's storage), grid / maintenance registration, every lookup table, then its components.
        [Restores(AM, "DestroyActorImmediate")]
        public static void ActorManager_DestroyActorImmediate(ActorManager self, int a_actorId) {
            LogicSystem.TerminateAbsolutelyEverything(a_actorId);
            self.m_actorsToDestroy.Remove(a_actorId);
            if (!self.m_actors.TryGetValue(a_actorId, out Actor actor)) return;
            actor.DeregisterEventListeners();
            ActorModule[] modules = Actor.__f_m_actorType(actor).m_modules;
            for (int i = 0; i < modules.Length; i++) modules[i].OnDestroyedInternal(actor);
            List<int> children = new List<int>(Actor.__f_m_children(actor));
            foreach (int childId in children) self.DestroyActor(childId, true);
            if (Actor.__f_m_parentId(actor) > 0) {
                SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(Actor.__f_m_parentId(actor), out Actor parent);
                if (Core.Actors.Modules.Interaction.StorageModule.Component.Components.TryGet(Actor.__f_m_parentId(actor),
                        out Core.Actors.Modules.Interaction.StorageModule.Component storageC)) {
                    storageC.Take(a_actorId);
                }
                Actor.__f_m_children(parent).Remove(a_actorId);
            }
            if (PositionModule.Component.Components.TryGet(Actor.__f_m_id(actor), out PositionModule.Component positionC)) {
                Core.Grids.GridManager gridManager = SingletonManager<Core.Grids.GridManager>.Instance;
                ref PositionModule.Component.LevelPosition levelPosition = ref PositionModule.Component.__f_m_levelPosition(ref positionC);
                Core.Grids.GridManager.Grid grid = gridManager.m_indexToGrid[(int)PositionModule.Component.LevelPosition.__f_m_level(ref levelPosition)];
                ActorType type = Actor.__f_m_actorType(actor);
                // props (and construction sites) pass true, unless the prop carries actor tag 7
                bool isProp = type is ConstructionActorType || type is PropActorType;
                if (type is PropActorType prop) {
                    EActorTag[] excluded = new EActorTag[] { (EActorTag)7 };
                    for (int i = 0; i < excluded.Length; i++) {
                        bool hasTag = false;
                        for (int j = 0; j < prop.m_tags.Length; j++) {
                            if (prop.m_tags[j] == excluded[i]) { hasTag = true; break; }
                        }
                        if (hasTag) { isProp = false; break; }
                    }
                }
                gridManager.RemoveActor(grid, a_actorId, isProp);
                gridManager.m_actorCells.Remove(a_actorId);
                MaintenanceSystem maintenance = MaintenanceSystem.Instance;
                if (maintenance != null && SimSystem<MaintenanceSystem.InstData>.__f_m_instanceData(maintenance) != null) {
                    MaintenanceSystem.InstData.__f_m_actorToCells(SimSystem<MaintenanceSystem.InstData>.__f_m_instanceData(maintenance)).Remove(a_actorId);
                    MaintenanceSystem.InstData.__f_m_actorSendCache(SimSystem<MaintenanceSystem.InstData>.__f_m_instanceData(maintenance)).Remove(a_actorId);
                }
            }
            bool hasStaticUID = IsValidUID(Actor.__f_m_staticUID(actor)); // UID validity test inlined in native
            if (hasStaticUID) self.m_deletedSourceActors.Add(Actor.__f_m_staticUID(actor));
            ActorType constructionTarget = null;
            if (Actor.__f_m_actorType(actor) is ConstructionActorType
                && ConstructionActorType.Component.Components.TryGet(a_actorId, out ConstructionActorType.Component constructionC)) {
                constructionTarget = constructionC.Target;
            }
            if (self.OnActorDestroying != null) self.OnActorDestroying.Invoke(a_actorId);
            ActorType actorType = Actor.__f_m_actorType(actor);
            self.m_actors.Remove(Actor.__f_m_id(actor));
            if (hasStaticUID && self.m_uidToActors.TryGetValue(Actor.__f_m_staticUID(actor), out Actor byUID) && byUID == actor) {
                self.m_uidToActors.Remove(Actor.__f_m_staticUID(actor));
            }
            if (self.m_actorsByType.TryGetValue(actorType, out HashSet<int> ofType)) ofType.Remove(Actor.__f_m_id(actor));
            self.m_agents.Remove(Actor.__f_m_id(actor));
            self.m_emergencies.Remove(Actor.__f_m_id(actor));
            self.m_treasures.Remove(Actor.__f_m_id(actor));
            self.m_components.DestroyActor(actor);
            if (self.m_components.Events.HasEvents(a_actorId)) {
                self.m_delayDestroyEventCheck.Add(SimThreadSafeVars.FrameCount, a_actorId);
            } else {
                self.m_components.Events.OnActorDestroyed(a_actorId);
            }
            if (self.OnActorDestroyed != null) self.OnActorDestroyed.Invoke(a_actorId, actorType);
            if (constructionTarget != null && self.OnConstructionDestroyed != null) self.OnConstructionDestroyed.Invoke(a_actorId, constructionTarget);
        }

        static bool IsValidUID(UID a_uid) {
            long[] data = UID.__f_m_data(ref a_uid);
            return data != null && data.Length == 2 && data[0] != 0 && data[1] != 0;
        }

        [Restores(AM, "TriggerOnParentChanged")]
        public static void ActorManager_TriggerOnParentChanged(ActorManager self, Actor a_actor, int a_oldParent, int a_newParent) {
            if (self.OnParentChanged != null) self.OnParentChanged.Invoke(a_actor, a_oldParent, a_newParent);
        }

        [Restores("Core.Actors.Actor", "DeregisterEventListeners")]
        public static void Actor_DeregisterEventListeners(Actor self) {
            if (!Actor.__f_m_isSubscribed(self)) return;
            Actor.__f_m_isSubscribed(self) = false;
            ComponentManagerEvents events = SingletonManager<ActorManager>.Instance.m_components.Events;
            if (Actor.__f_m_hasBoundsListener(self)) {
                Actor.__f_m_hasBoundsListener(self) = false;
                events.RemoveEventListener<FootprintModule.Component>(Actor.__f_m_id(self), self.EVENT_OnBoundsChange);
            }
            if (Actor.__f_m_hasZoneListener(self)) {
                Actor.__f_m_hasZoneListener(self) = false;
                events.RemoveEventListener<PositionModule.Component>(Actor.__f_m_id(self), self.EVENT_OnZonesChange);
                events.RemoveEventListener<RotationModule.Component>(Actor.__f_m_id(self), self.EVENT_OnZonesChange);
            }
        }

        // Removes every component the actor has, through the boxed prototype of each component type.
        [Restores("Core.Actors.ComponentManager", "DestroyActor")]
        public static void ComponentManager_DestroyActor(ComponentManager self, Actor a_actor) {
            foreach (Type componentType in a_actor.ComponentTypes) {
                Core.Types.ComponentCache.Get(componentType).Remove(Actor.__f_m_id(a_actor));
            }
        }

        // Component plumbing leaf: without it a destroyed actor keeps its ActorComponent (ActorManager.HasActor).
        [Restores("Core.Actors.Components.ActorComponent", "Remove")]
        public static void ActorComponent_Remove(ref ActorComponent self, int a_actorId) => ActorComponent.Components.Remove(a_actorId, false);

        [Restores("Core.Types.ComponentCache", ".cctor")]
        public static void ComponentCache_Cctor() => Core.Types.ComponentCache.__f_s_dictionary() = new Dictionary<Type, IActorComponent>();

        [Restores("Core.Types.ComponentCache", "Get")]
        public static T ComponentCache_GetT<T>() where T : IActorComponent => (T)Core.Types.ComponentCache.Get(typeof(T));

        // One default instance per component type, created on first use.
        [Restores("Core.Types.ComponentCache", "Get")]
        public static IActorComponent ComponentCache_Get(Type a_type) {
            if (!Core.Types.ComponentCache.__f_s_dictionary().TryGetValue(a_type, out IActorComponent component)) {
                component = Activator.CreateInstance(a_type, false) as IActorComponent;
                Core.Types.ComponentCache.__f_s_dictionary()[a_type] = component;
            }
            return component;
        }
    }
}
