using System;
using System.Collections.Generic;
using Core.Achievements;
using Core.Actors;
using Core.Actors.Components;
using Core.Actors.Events;
using Core.Actors.GridEmit;
using Core.Actors.Modules;
using Core.Audio;
using Core.Actors.Types;
using Core.Actors.Modules.Interaction;
using Core.Actors.Actions.Positions;
using Core.Bags;
using Core.Produce;
using Core.Calendar;
using Core.Commands;
using Core.Events;
using Core.ImportExport;
using Core.GameData;
using Core.NPC;
using Core.Progression;
using Core.Grids;
using Core.Stats;
using Core.Common;
using Core.GameLogic;
using Core.GameLogic.Logic.Conditions;
using Core.GameLogic.Logic.Elements;
using Core.GameLogic.Logic.Elements.PushPop;
using Core.GameLogic.Variables;
using Core.GameLogic.Variables.Types;
using Core.Managers;
using Core.Managers.Common;
using Core.Serialization;
using Core.Sim.Systems;
using Core.Utils;
using UnityEngine;
using R7E_ExecState = Core.GameLogic.Logic.Elements.LogicElementBase.ExecutionState;
using R7E_AEState = Core.GameLogic.Logic.Elements.LogicElement_ActorEvent.LogicStateData;
using R7E_EventC = Core.Actors.Modules.ActorEventModule.Component;

namespace GGT.Recovery.States {
    // Pass 7 (logicA): logic elements LogicElement_[A-C]* and the push / pop elements.
    //
    // approx (whole file): the element methods are generic over the logic owner (LogicComponent or StageGroupLogicOwner);
    // calls on the owner and on other generic methods go through rgctx slots in the shared native body. They are read
    // as the ILogicOwner member / element method with the matching shape (owner field offsets of the LogicComponent
    // instantiation: Owner = SourceActor +44, Agent = AgentActor +48) and marked where it matters.
    // approx (whole file): where native reads a component collection through a module-level static getter
    // (ActorEventModule / ToolModule / VehicleModule / GridEmitModuleProvider `Components`) the component's own static
    // `Components` field is used: the getters return that same object.
    public static class R7LogicAElems {
        const string AE = "Core.GameLogic.Logic.Elements.LogicElement_ActorEvent";
        const string AESD = "Core.GameLogic.Logic.Elements.LogicElement_ActorEvent/LogicStateData";
        const string BAG = "Core.GameLogic.Logic.Elements.LogicElement_AddToBag";
        const string AAS = "Core.GameLogic.Logic.Elements.LogicElement_ApplyAchievementStat";
        const string PPAM = "Core.GameLogic.Logic.Elements.PushPop.LogicElement_PushPop_ActionMap";
        const string PPEM = "Core.GameLogic.Logic.Elements.PushPop.LogicElement_PushPop_Emit";

        static bool IsPlayer(int a_actorId) => a_actorId >= 1 && a_actorId <= 4;

        // ================================================================ LogicElement_ActorEvent

        [Restores(AE, ".ctor")]
        public static void ActorEvent_Ctor(LogicElement_ActorEvent self) {
            LogicElement_ActorEvent.__f_m_actionProxy(self) = new VariableActorEventProxy.Ref();
            LogicElement_ActorEvent.__f_m_actorRef(self) = new VariableActor.Ref();
        }

        [Restores(AE, "get_ElementEditorDescription")]
        public static string ActorEvent_get_ElementEditorDescription(LogicElement_ActorEvent self) =>
            string.Format("{0} {1}", LogicElement_ActorEvent.__f_m_state(self), LogicElement_ActorEvent.__f_m_actionProxy(self));

        [Restores(AE, "CanExecute")]
        public static bool ActorEvent_CanExecute<T>(LogicElement_ActorEvent self, T a_owner) where T : ILogicOwner => true;

        [Restores(AE, "CanTerminateInternal")]
        public static bool ActorEvent_CanTerminateInternal<T>(LogicElement_ActorEvent self, T a_owner, R7E_ExecState a_state) where T : ILogicOwner => true;

        // Once the element ran (state not None) the event it started on the target is ended.
        // approx: GetTargetActor is called through an rgctx slot (int(T)).
        [Restores(AE, "ExecuteOnTerminate")]
        public static void ActorEvent_ExecuteOnTerminate<T>(LogicElement_ActorEvent self, T a_owner, R7E_ExecState a_state) where T : ILogicOwner {
            if (a_state == R7E_ExecState.None) return;
            int target = self.GetTargetActor(a_owner);
            ref R7E_AEState stateData = ref a_owner.Blackboard.GetStateDataRef<R7E_AEState>(LogicElementBase.__f_m_id(self));
            if (a_state != R7E_ExecState.Executing && a_state != R7E_ExecState.AlreadyExecuted) return;
            ActorEventProxy proxy = stateData.ProxyEvent;
            if (!proxy || target <= 0) return;
            if (R7E_EventC.Components.TryGet(target, out R7E_EventC eventC)) eventC.EndAction(target, proxy);
        }

        // First tick: triggers the event on the target (state data remembers the proxy). With m_waitForComplete the
        // element then waits until the target no longer has that event.
        // approx: GetTargetActor is called through an rgctx slot (int(T)).
        [Restores(AE, "Execute")]
        public static bool ActorEvent_Execute<T>(LogicElement_ActorEvent self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            ref R7E_AEState stateData = ref a_owner.Blackboard.GetStateDataRef<R7E_AEState>(LogicElementBase.__f_m_id(self));
            int target = self.GetTargetActor(a_owner);
            if (!stateData.Started) {
                if (!self.Trigger(a_owner, target, out ActorEventProxy proxy)) {
                    a_success = true;
                    return true;
                }
                stateData.ProxyEvent = proxy;
                stateData.Started = true;
            }
            a_success = true;
            if (!LogicElement_ActorEvent.__f_m_waitForComplete(self)) return true;
            if (!R7E_EventC.Components.TryGet(target, out R7E_EventC eventC)) return true;
            ActorEventProxy started = stateData.ProxyEvent;
            if (!started) return true;
            return !eventC.HasEvent(started);
        }

        // approx: m_actorRef.GetValue is an rgctx call (int(T)).
        [Restores(AE, "GetTargetActor")]
        public static int ActorEvent_GetTargetActor<T>(LogicElement_ActorEvent self, T a_owner) where T : ILogicOwner {
            int target = LogicElement_ActorEvent.__f_m_actorRef(self).GetValue(a_owner);
            if (target > 0) return target;
            return a_owner.Agent;
        }

        // The proxy event the ProxyProviderSource agent provides for ProxyProviderTag, else the element's own variable.
        // approx: m_actionProxy.GetValue is a generic virtual call (ActorEventProxy(T)).
        [Restores(AE, "GetProxyEvent")]
        public static ActorEventProxy ActorEvent_GetProxyEvent<T>(LogicElement_ActorEvent self, T a_owner) where T : ILogicOwner {
            if (((ILogicOwner)a_owner).TryGetLogicAgent(self.ProxyProviderSource, out int providerId)
                && ActorEventProxyProviderModule.Component.TryGetProxyEvent(providerId, self.ProxyProviderTag, out ActorEventProxy provided)) {
                return provided;
            }
            return LogicElement_ActorEvent.__f_m_actionProxy(self).GetValue(a_owner);
        }

        // Applies m_state with the proxy event on the target's ActorEventModule (custom fade when m_overrideFade is set).
        [Restores(AE, "Trigger")]
        public static bool ActorEvent_Trigger<T>(LogicElement_ActorEvent self, T a_owner, int a_targetActor, out ActorEventProxy a_proxyEvent)
            where T : ILogicOwner {
            if (!R7E_EventC.Components.TryGet(a_targetActor, out R7E_EventC eventC)) {
                a_proxyEvent = null;
                return false;
            }
            a_proxyEvent = self.GetProxyEvent(a_owner);
            if (!a_proxyEvent) {
                a_proxyEvent = null;
                return false;
            }
            ref OverrideValue<bool> fade = ref LogicElement_ActorEvent.__f_m_overrideFade(self);
            switch (LogicElement_ActorEvent.__f_m_state(self)) {
                case LogicElement_ActorEvent.EState.Begin:
                    if (LogicElement_ActorEvent.__f_m_ignoreIfAlreadyRunning(self) && eventC.IsPlaying(a_proxyEvent)) return false;
                    if (!fade.Override) eventC.BindNewAction(a_targetActor, a_proxyEvent, false);
                    else eventC.BindNewAction(a_proxyEvent, OverrideValue<bool>.__f_m_value(ref fade), false);
                    break;
                case LogicElement_ActorEvent.EState.End:
                    if (!fade.Override) eventC.EndAction(a_targetActor, a_proxyEvent);
                    else eventC.EndAction(a_proxyEvent, OverrideValue<bool>.__f_m_value(ref fade));
                    break;
                case LogicElement_ActorEvent.EState.Begin_Push:
                    if (!fade.Override) eventC.BindNewAction(a_targetActor, a_proxyEvent, true);
                    else eventC.BindNewAction(a_proxyEvent, OverrideValue<bool>.__f_m_value(ref fade), true);
                    break;
                case LogicElement_ActorEvent.EState.Begin_Enqueue:
                    eventC.EnqueueNewAction(a_targetActor, a_proxyEvent);
                    break;
                default:
                    throw new ArgumentOutOfRangeException();
            }
            R7E_EventC.Components.Commit(eventC, true);
            return true;
        }

        [Restores(AE, "Revert")]
        public static void ActorEvent_Revert<T>(LogicElement_ActorEvent self, T a_owner, int a_targetActor, ActorEventProxy a_proxyEvent) where T : ILogicOwner {
            if (!a_proxyEvent || a_targetActor <= 0) return;
            if (R7E_EventC.Components.TryGet(a_targetActor, out R7E_EventC eventC)) eventC.EndAction(a_targetActor, a_proxyEvent);
        }

        [Restores(AESD, "Serialize")]
        public static void ActorEventState_Serialize(ref R7E_AEState self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);

        [Restores(AESD, "SerializeChild")]
        public static void ActorEventState_SerializeChild(ref R7E_AEState self, Serializer a_serializer) {
            a_serializer.AddBool(14, ref self.Started, false);
            a_serializer.AddSO(14, ref self.ProxyEvent, null);
        }

        [Restores(AESD, "SetDefaultValues")]
        public static void ActorEventState_SetDefaultValues(ref R7E_AEState self) { }

        // ================================================================ LogicElement_AddToBag

        [Restores(BAG, ".ctor")]
        public static void AddToBag_Ctor(LogicElement_AddToBag self) {
            LogicElement_AddToBag.__f_m_target(self) = new VariableActor.Ref();
        }

        [Restores(BAG, "CanExecute")]
        public static bool AddToBag_CanExecute<T>(LogicElement_AddToBag self, T a_owner) where T : ILogicOwner =>
            BagModule.Component.CanStore(a_owner.Agent, -1);

        // Stores m_target (default: the owner) in the agent's bag.
        // approx: the leading check is an rgctx call bool(T) on the element: read as CanExecute; m_target.GetValue is
        // an rgctx call (int(T)).
        [Restores(BAG, "Execute")]
        public static bool AddToBag_Execute<T>(LogicElement_AddToBag self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            if (!self.CanExecute(a_owner)) {
                a_success = false;
                return true;
            }
            int target = LogicElement_AddToBag.__f_m_target(self).GetValue(a_owner);
            if (target <= 0) target = a_owner.Owner;
            BagModule.Component.AddToBag(a_owner.Agent, target);
            a_success = true;
            return true;
        }

        // ================================================================ LogicElement_ApplyAchievementStat

        [Restores(AAS, ".ctor")]
        public static void ApplyAchievementStat_Ctor(LogicElement_ApplyAchievementStat self) {
            LogicElement_ApplyAchievementStat.__f_m_stat(self) = new VariableAchievementStatType.Ref();
            LogicElement_ApplyAchievementStat.__f_m_statUnlock(self) = new VariableAchievementStatUnlockType.Ref();
            self.TargetType = LogicElement_ApplyAchievementStat.EAgentType.Owner;
            self.SourceIsPlayerOnly = true;
        }

        [Restores(AAS, "GetTarget")]
        public static int ApplyAchievementStat_GetTarget<T>(LogicElement_ApplyAchievementStat self, T a_owner) where T : ILogicOwner =>
            self.TargetType != LogicElement_ApplyAchievementStat.EAgentType.Agent ? a_owner.Owner : a_owner.Agent;

        [Restores(AAS, "GetSource")]
        public static int ApplyAchievementStat_GetSource<T>(LogicElement_ApplyAchievementStat self, T a_owner) where T : ILogicOwner =>
            self.SourceType != LogicElement_ApplyAchievementStat.EAgentType.Agent ? a_owner.Owner : a_owner.Agent;

        [Restores(AAS, "CanTerminateInternal")]
        public static bool ApplyAchievementStat_CanTerminateInternal<T>(LogicElement_ApplyAchievementStat self, T a_owner, R7E_ExecState a_state)
            where T : ILogicOwner => true;

        [Restores(AAS, "CanExecute")]
        public static bool ApplyAchievementStat_CanExecute<T>(LogicElement_ApplyAchievementStat self, T a_owner) where T : ILogicOwner => true;

        // Counts the achievement stat / stat unlock for the source player against the target. With SourceIsPlayerOnly
        // a non-player source counts through the player driving it (vehicle) or holding it (tool).
        [Restores(AAS, "Execute")]
        public static bool ApplyAchievementStat_Execute<T>(LogicElement_ApplyAchievementStat self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            int target = self.GetTarget(a_owner); // inlined
            int source = self.GetSource(a_owner); // inlined
            if (self.SourceIsPlayerOnly && !IsPlayer(source)) {
                if (VehicleModule.Component.Components.TryGet(source, out VehicleModule.Component vehicleC)
                    && vehicleC.DriverActorId > 0 && IsPlayer(vehicleC.DriverActorId)) {
                    source = vehicleC.DriverActorId;
                } else {
                    if (!ToolModule.Component.Components.TryGet(source, out ToolModule.Component toolC)) {
                        a_success = true;
                        return true;
                    }
                    source = toolC.InteractorId;
                    if ((uint)(source - 1) > 3u) {
                        a_success = true;
                        return true;
                    }
                }
            }
            if (source > 0 && target > 0) {
                VariableAchievementStatType.Ref statRef = LogicElement_ApplyAchievementStat.__f_m_stat(self);
                if (statRef != null) {
                    AchievementSO stat = VariableRef<AchievementSO>.__f_m_value(statRef); // inlined Value
                    if (stat) Singleton<AchievementStats>.Instance.AddValue(source, stat, target, 1);
                }
                VariableAchievementStatUnlockType.Ref unlockRef = LogicElement_ApplyAchievementStat.__f_m_statUnlock(self);
                if (unlockRef != null) {
                    AchievementStatSO unlock = VariableRef<AchievementStatSO>.__f_m_value(unlockRef); // inlined Value
                    if (unlock) Singleton<AchievementStats>.Instance.AddValue(source, unlock, target, 1);
                }
            }
            a_success = true;
            return true;
        }

        // ================================================================ LogicElement_PushPop_ActionMap

        [Restores(PPAM, ".ctor")]
        public static void PushPopActionMap_Ctor(LogicElement_PushPop_ActionMap self) {
            LogicElement_PushPop_ActionMap.__f_m_targetActorType(self) = ILogicOwner.LogicAgentType.Agent;
            LogicElement_PushPop_ActionMap.__f_m_targetActorRef(self) = new VariableActor.Ref();
        }

        // m_targetActorRef if set, else the m_targetActorType agent of the owner.
        // approx: m_targetActorRef.GetValue is an rgctx call (int(T)).
        [Restores(PPAM, "GetTargetActor")]
        public static int PushPopActionMap_GetTargetActor<T>(LogicElement_PushPop_ActionMap self, T a_owner) where T : ILogicOwner {
            int target = LogicElement_PushPop_ActionMap.__f_m_targetActorRef(self).GetValue(a_owner);
            if (target > 0) return target;
            return ((ILogicOwner)a_owner).GetLogicAgent(LogicElement_PushPop_ActionMap.__f_m_targetActorType(self));
        }

        // approx: GetTargetActor is called through an rgctx slot (int(T)).
        [Restores(PPAM, "CanExecute")]
        public static bool PushPopActionMap_CanExecute<T>(LogicElement_PushPop_ActionMap self, T a_owner) where T : ILogicOwner =>
            ActionMapModule.Component.Components.TryGet(self.GetTargetActor(a_owner), out ActionMapModule.Component _);

        // Pushes m_actionMap onto the target's action map stack (source = the owner).
        // approx: GetTargetActor is called through an rgctx slot (int(T)).
        [Restores(PPAM, "Execute")]
        public static bool PushPopActionMap_Execute<T>(LogicElement_PushPop_ActionMap self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            int target = self.GetTargetActor(a_owner);
            ActionMapModule.Component mapC = ActionMapModule.Component.Components.Get(target);
            mapC.PushMap(LogicElement_PushPop_ActionMap.__f_m_actionMap(self), a_owner.Owner, true);
            ActionMapModule.Component.Components.Commit(mapC, true);
            a_success = true;
            return true;
        }

        // approx: GetTargetActor is called through an rgctx slot (int(T)).
        [Restores(PPAM, "ExecutePopInternal")]
        public static bool PushPopActionMap_ExecutePopInternal<T>(LogicElement_PushPop_ActionMap self, T a_owner, out bool a_success) where T : ILogicOwner {
            int target = self.GetTargetActor(a_owner);
            ActionMapModule.Component mapC = ActionMapModule.Component.Components.Get(target);
            mapC.PopMap(LogicElement_PushPop_ActionMap.__f_m_actionMap(self));
            ActionMapModule.Component.Components.Commit(mapC, true);
            a_success = true;
            return true;
        }

        // ================================================================ LogicElement_PushPop_Emit

        [Restores(PPEM, ".ctor")]
        public static void PushPopEmit_Ctor(LogicElement_PushPop_Emit self) { }

        [Restores(PPEM, "GetSource")]
        public static int PushPopEmit_GetSource<T>(LogicElement_PushPop_Emit self, T a_owner) where T : ILogicOwner =>
            LogicElement_PushPop_Emit.__f_m_pushFromAgent(self) ? a_owner.Agent : a_owner.Owner;

        // approx: GetSource is called through an rgctx slot (int(T)).
        [Restores(PPEM, "CanExecute")]
        public static bool PushPopEmit_CanExecute<T>(LogicElement_PushPop_Emit self, T a_owner) where T : ILogicOwner =>
            GridEmitModuleProvider.Component.Components.TryGet(self.GetSource(a_owner), out GridEmitModuleProvider.Component _);

        // approx: GetSource is called through an rgctx slot (int(T)).
        [Restores(PPEM, "Execute")]
        public static bool PushPopEmit_Execute<T>(LogicElement_PushPop_Emit self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            GridEmitModuleProvider.Component emitC = GridEmitModuleProvider.Component.Components.Get(self.GetSource(a_owner));
            emitC.AddEmission(LogicElement_PushPop_Emit.__f_m_emission(self), false);
            GridEmitModuleProvider.Component.Components.Commit(emitC, true);
            a_success = true;
            return true;
        }

        // With m_clearOnPop the pushed emission is completed again.
        // approx: GetSource is called through an rgctx slot (int(T)).
        [Restores(PPEM, "ExecutePopInternal")]
        public static bool PushPopEmit_ExecutePopInternal<T>(LogicElement_PushPop_Emit self, T a_owner, out bool a_success) where T : ILogicOwner {
            a_success = true;
            if (!LogicElement_PushPop_Emit.__f_m_clearOnPop(self)) return true;
            ComponentCollection<GridEmitModuleProvider.Component> components = GridEmitModuleProvider.Component.Components;
            GridEmitModuleProvider.Component emitC = components.Get(self.GetSource(a_owner));
            emitC.CompleteEmission(LogicElement_PushPop_Emit.__f_m_emission(self));
            GridEmitModuleProvider.Component.Components.Commit(emitC, true);
            return true;
        }

        // ================================================================ LogicElement_ApplyStat

        const string AST = "Core.GameLogic.Logic.Elements.LogicElement_ApplyStat";
        const string ASV = "Core.GameLogic.Logic.Elements.LogicElement_ApplyStatValue";
        const string WET = "Core.GameLogic.Logic.Elements.LogicElement_ApplyWet";
        const string AUD = "Core.GameLogic.Logic.Elements.LogicElement_Audio";

        [Restores(AST, ".ctor")]
        public static void ApplyStat_Ctor(LogicElement_ApplyStat self) {
            LogicElement_ApplyStat.__f_m_statType(self) = new VariableStatType.Ref();
            LogicElement_ApplyStat.__f_m_actorFrom(self) = new VariableActor.Ref();
            LogicElement_ApplyStat.__f_m_actorTo(self) = new VariableActor.Ref();
            LogicElement_ApplyStat.__f_m_valueMultiplier(self) = 1f;
        }

        // The override agent when the owner has one, else the variable's actor (0 if neither).
        // approx: a_variable.GetValue is an rgctx call (int(T)).
        [Restores(AST, "GetActor")]
        public static int ApplyStat_GetActor<T>(T a_owner, VariableActor.Ref a_variable, ILogicOwner.LogicAgentType a_override)
            where T : ILogicOwner {
            int value = a_variable.GetValue(a_owner);
            bool hasOverride = ((ILogicOwner)a_owner).TryGetLogicAgent(a_override, out int agentId);
            if (value > 0) return hasOverride ? agentId : value;
            return hasOverride ? agentId : 0;
        }

        // approx: m_statType.GetValue and both GetActor calls are rgctx calls.
        [Restores(AST, "CanExecute")]
        public static bool ApplyStat_CanExecute<T>(LogicElement_ApplyStat self, T a_owner) where T : ILogicOwner {
            StatType stat = LogicElement_ApplyStat.__f_m_statType(self).GetValue(a_owner);
            if (!stat) return false;
            int from = LogicElement_ApplyStat.GetActor(a_owner, LogicElement_ApplyStat.__f_m_actorFrom(self), LogicElement_ApplyStat.__f_m_actorFromOverride(self));
            int to = LogicElement_ApplyStat.GetActor(a_owner, LogicElement_ApplyStat.__f_m_actorTo(self), LogicElement_ApplyStat.__f_m_actorToOverride(self));
            if (from <= 0 || to <= 0) return false;
            if (!StatModule.Component.Components.TryGet(to, out StatModule.Component _)) return false;
            if (LogicElement_ApplyStat.__f_m_applyDefaultValues(self)) return true;
            if (!StatModule.Component.Components.TryGet(from, out StatModule.Component fromC)) return false;
            return fromC.CanApply(to, stat);
        }

        [Restores(AST, "CanTerminateInternal")]
        public static bool ApplyStat_CanTerminateInternal<T>(LogicElement_ApplyStat self, T a_owner, R7E_ExecState a_state) where T : ILogicOwner => true;

        // Applies what m_actorFrom provides of the stat (the stat asset's default with m_applyDefaultValues) to
        // m_actorTo, over game time and scaled by m_valueMultiplier; or sets it to its minimum (ClearStat) / maximum.
        // Values are clamped unless the agent is a player. With m_loopUntilDone the element runs until the stat is full
        // (LoopState.FULL) or drained to its start value (LoopState.EMPTY, value applied negated).
        // approx: the CanExecute check, m_statType.GetValue and both GetActor calls are rgctx calls.
        [Restores(AST, "Execute")]
        public static bool ApplyStat_Execute<T>(LogicElement_ApplyStat self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            if (!self.CanExecute(a_owner)) {
                a_success = false;
                return true;
            }
            StatType stat = LogicElement_ApplyStat.__f_m_statType(self).GetValue(a_owner);
            int from = LogicElement_ApplyStat.GetActor(a_owner, LogicElement_ApplyStat.__f_m_actorFrom(self), LogicElement_ApplyStat.__f_m_actorFromOverride(self));
            int to = LogicElement_ApplyStat.GetActor(a_owner, LogicElement_ApplyStat.__f_m_actorTo(self), LogicElement_ApplyStat.__f_m_actorToOverride(self));
            bool applyDefaults = LogicElement_ApplyStat.__f_m_applyDefaultValues(self);
            int provides = stat.Provides;
            if (!applyDefaults) {
                StatModule.Component fromC = StatModule.Component.Components.Get(from);
                provides = fromC.GetProvides(stat, true);
            }
            StatModule.Component toC = StatModule.Component.Components.Get(to);
            bool clamp = !IsPlayer(a_owner.Agent);
            int cap = toC.GetCap(stat, true); // inlined
            bool draining = LogicElement_ApplyStat.__f_m_loopUntilDone(self)
                && LogicElement_ApplyStat.__f_m_loopState(self) == LogicElement_ApplyStat.LoopState.EMPTY;
            if (LogicElement_ApplyStat.__f_m_applyMin(self)) {
                // native also computes GetStart(stat, true) (inlined, side-effect free) and discards it here
                toC.ClearStat(stat);
            } else if (LogicElement_ApplyStat.__f_m_applyMax(self)) {
                toC.AddRawValue(stat, cap - toC.GetRawStatValue(stat, false), clamp);
            } else {
                int value = draining ? -provides : provides;
                int amount = (int)((float)value * LogicElement_ApplyStat.__f_m_valueMultiplier(self));
                int source = (!applyDefaults && amount >= 0) ? from : -1;
                StatCalculator.AddRawValueOverTime(ref toC, source, TimeManager.LocalTimeTicker.__f_m_calendarTime(a_time), stat, amount, out int _, clamp);
            }
            StatModule.Component.Components.Commit(toC, true);
            a_success = true;
            if (draining) return toC.GetRawStatValue(stat, false) <= toC.GetStart(stat, true); // inlined GetStart
            if (!LogicElement_ApplyStat.__f_m_loopUntilDone(self)) return true;
            return toC.GetRawStatValue(stat, false) >= cap;
        }

        // ================================================================ LogicElement_ApplyStatValue

        [Restores(ASV, ".ctor")]
        public static void ApplyStatValue_Ctor(LogicElement_ApplyStatValue self) { }

        [Restores(ASV, "CanExecute")]
        public static bool ApplyStatValue_CanExecute<T>(LogicElement_ApplyStatValue self, T a_owner) where T : ILogicOwner => true;

        [Restores(ASV, "Execute")]
        public static bool ApplyStatValue_Execute<T>(LogicElement_ApplyStatValue self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            int target = ((ILogicOwner)a_owner).GetLogicAgent(self.Target);
            if (StatModule.Component.Components.TryGet(target, out StatModule.Component statC)) {
                StatValueCollection.Apply(ref statC, self.ApplyValue, self.ApplyStatTally);
                statC.Commit(true);
            }
            a_success = true;
            return true;
        }

        // ================================================================ LogicElement_ApplyWet

        [Restores(WET, ".ctor")]
        public static void ApplyWet_Ctor(LogicElement_ApplyWet self) { }

        [Restores(WET, "CanExecute")]
        public static bool ApplyWet_CanExecute<T>(LogicElement_ApplyWet self, T a_owner) where T : ILogicOwner =>
            WetModule.Component.Components.Has(a_owner.Owner);

        [Restores(WET, "Execute")]
        public static bool ApplyWet_Execute<T>(LogicElement_ApplyWet self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            if (WetModule.Component.Components.TryGet(a_owner.Owner, out WetModule.Component wetC) && !wetC.IsWet) {
                wetC.IsWet = true;
                wetC.Commit(true);
            }
            a_success = true;
            return true;
        }

        // ================================================================ LogicElement_Audio

        [Restores(AUD, ".ctor")]
        public static void Audio_Ctor(LogicElement_Audio self) { }

        [Restores(AUD, "CanExecute")]
        public static bool Audio_CanExecute<T>(LogicElement_Audio self, T a_owner) where T : ILogicOwner => true;

        // Plays the sound at the owner's position when the owner is on an active level.
        [Restores(AUD, "Execute")]
        public static bool Audio_Execute<T>(LogicElement_Audio self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            PositionModule.Component posC = PositionModule.Component.Components.Get(a_owner.Owner);
            GridManager grids = SingletonManager<GridManager>.Instance;
            if (grids.IsActiveLevel(PositionModule.Component.LevelPosition.__f_m_level(ref PositionModule.Component.__f_m_levelPosition(ref posC)))) {
                SoundData sound = self.GetSoundData(a_owner);
                SingletonManager<AudioManager>.Instance.TriggerSoundPositional(posC.UnityWorldPosition, sound, true, false);
            }
            a_success = true;
            return true;
        }

        // The sound the provider agent's AudioEventModule maps to m_proxyProviderTag, else the default sound.
        [Restores(AUD, "GetSoundData")]
        public static SoundData Audio_GetSoundData<T>(LogicElement_Audio self, T a_owner) where T : ILogicOwner {
            Tag tag = LogicElement_Audio.__f_m_proxyProviderTag(self);
            if (tag && ((ILogicOwner)a_owner).TryGetLogicAgent(LogicElement_Audio.__f_m_proxyProviderSource(self), out int providerId)
                && AudioEventModule.Component.Components.TryGet(providerId, out AudioEventModule.Component audioC)) {
                return audioC.Source.GetOrElse(LogicElement_Audio.__f_m_proxyProviderTag(self), LogicElement_Audio.__f_m_defaultSoundData(self));
            }
            return LogicElement_Audio.__f_m_defaultSoundData(self);
        }

        // ================================================================ LogicElement_ChangeClothes / _ChangeCustomisation

        const string CCL = "Core.GameLogic.Logic.Elements.LogicElement_ChangeClothes";
        const string CCU = "Core.GameLogic.Logic.Elements.LogicElement_ChangeCustomisation";
        const string CLB = "Core.GameLogic.Logic.Elements.LogicElement_ClaimLeaderboardRewards";
        const string CST = "Core.GameLogic.Logic.Elements.LogicElement_CleanStink";
        const string CAP = "Core.GameLogic.Logic.Elements.LogicElement_ClearActionPosition";
        const string CAE = "Core.GameLogic.Logic.Elements.LogicElement_ClearAllActorEvents";
        const string CEM = "Core.GameLogic.Logic.Elements.LogicElement_ClearEmit";
        const string CGR = "Core.GameLogic.Logic.Elements.LogicElement_ClearGrowth";
        const string CHI = "Core.GameLogic.Logic.Elements.LogicElement_ClearHeldItem";

        [Restores(CCL, ".ctor")]
        public static void ChangeClothes_Ctor(LogicElement_ChangeClothes self) { }

        // Only when the agent has outfit definitions waiting to be added or removed.
        [Restores(CCL, "CanExecute")]
        public static bool ChangeClothes_CanExecute<T>(LogicElement_ChangeClothes self, T a_owner) where T : ILogicOwner {
            if (!NPCDefinitionModule.Component.Components.TryGet(a_owner.Agent, out NPCDefinitionModule.Component npcC)) return false;
            List<NPCVisualDefinition_Outfit_BaseSO> pending = NPCDefinitionModule.Component.__f_m_visualDefinitionStackPending(ref npcC);
            if (pending != null && pending.Count > 0) return true;
            List<NPCVisualDefinition_Outfit_BaseSO> pendingRemove = NPCDefinitionModule.Component.__f_m_visualDefinitionStackPendingRemove(ref npcC);
            return pendingRemove != null && pendingRemove.Count > 0;
        }

        [Restores(CCL, "CanTerminateInternal")]
        public static bool ChangeClothes_CanTerminateInternal<T>(LogicElement_ChangeClothes self, T a_owner, R7E_ExecState a_state) where T : ILogicOwner => true;

        // approx: the leading check is an rgctx call bool(T) on the element: read as CanExecute.
        [Restores(CCL, "Execute")]
        public static bool ChangeClothes_Execute<T>(LogicElement_ChangeClothes self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            if (!self.CanExecute(a_owner)) {
                a_success = false;
                return true;
            }
            if (NPCDefinitionModule.Component.Components.TryGet(a_owner.Agent, out NPCDefinitionModule.Component npcC)) {
                npcC.ProcessPendingDefinitions();
                NPCDefinitionModule.Component.Components.Commit(npcC, true);
            }
            a_success = true;
            return true;
        }

        [Restores(CCU, ".ctor")]
        public static void ChangeCustomisation_Ctor(LogicElement_ChangeCustomisation self) { }

        [Restores(CCU, "CanExecute")]
        public static bool ChangeCustomisation_CanExecute<T>(LogicElement_ChangeCustomisation self, T a_owner) where T : ILogicOwner =>
            IsPlayer(a_owner.Agent);

        // approx: the leading check is an rgctx call bool(T) on the element: read as CanExecute.
        [Restores(CCU, "Execute")]
        public static bool ChangeCustomisation_Execute<T>(LogicElement_ChangeCustomisation self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            if (!self.CanExecute(a_owner)) {
                a_success = false;
                return true;
            }
            if (NPCDefinitionModule.Component.Components.TryGet(a_owner.Agent, out NPCDefinitionModule.Component npcC)) npcC.ResetNPCDef(true);
            a_success = true;
            return true;
        }

        // ================================================================ LogicElement_ClaimLeaderboardRewards

        [Restores(CLB, ".ctor")]
        public static void ClaimLeaderboardRewards_Ctor(LogicElement_ClaimLeaderboardRewards self) { }

        [Restores(CLB, "CanExecute")]
        public static bool ClaimLeaderboardRewards_CanExecute<T>(LogicElement_ClaimLeaderboardRewards self, T a_owner) where T : ILogicOwner => true;

        [Restores(CLB, "Execute")]
        public static bool ClaimLeaderboardRewards_Execute<T>(LogicElement_ClaimLeaderboardRewards self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            a_success = true;
            if (SingletonManager<GameDataManager>.Instance.m_leaderboard is LeaderboardSO.HostInstance host) host.ClaimLeaderboardRewards(a_owner.Agent, a_owner.Owner);
            return true;
        }

        // ================================================================ LogicElement_CleanStink

        [Restores(CST, ".ctor")]
        public static void CleanStink_Ctor(LogicElement_CleanStink self) { }

        [Restores(CST, "CanExecute")]
        public static bool CleanStink_CanExecute<T>(LogicElement_CleanStink self, T a_owner) where T : ILogicOwner => true;

        // Marks the receiver as cleaned by the provider at the current minute (at most once per minute while a clean is
        // pending or done).
        [Restores(CST, "Execute")]
        public static bool CleanStink_Execute<T>(LogicElement_CleanStink self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            a_success = true;
            int receiver = ((ILogicOwner)a_owner).GetLogicAgent(self.Receiver);
            if (StinkReceiverModule.Component.Components.TryGet(receiver, out StinkReceiverModule.Component stinkC)) {
                int minute = TimeManager.LocalTimeTicker.__f_m_calendarTime(a_time).MinuteCount;
                int provider = ((ILogicOwner)a_owner).GetLogicAgent(self.Provider);
                // inlined StinkReceiverModule.Component.TryClean(minute, provider)
                StinkReceiverModule.Component.ECleanState state = stinkC.CleanState;
                bool alreadyCleaned = (state == StinkReceiverModule.Component.ECleanState.PendingClean
                    || state == StinkReceiverModule.Component.ECleanState.Clean) && stinkC.LastCleanTime == minute;
                if (!alreadyCleaned) {
                    stinkC.LastCleanTime = minute;
                    stinkC.LastCleanSource = provider;
                    if (state != StinkReceiverModule.Component.ECleanState.Clean) stinkC.CleanState = StinkReceiverModule.Component.ECleanState.PendingClean;
                    stinkC.Commit(true);
                }
                a_success = true;
            }
            return true;
        }

        // ================================================================ LogicElement_ClearActionPosition

        [Restores(CAP, ".ctor")]
        public static void ClearActionPosition_Ctor(LogicElement_ClearActionPosition self) { }

        [Restores(CAP, "CanExecute")]
        public static bool ClearActionPosition_CanExecute<T>(LogicElement_ClearActionPosition self, T a_owner) where T : ILogicOwner => true;

        [Restores(CAP, "CanTerminateInternal")]
        public static bool ClearActionPosition_CanTerminateInternal<T>(LogicElement_ClearActionPosition self, T a_owner, R7E_ExecState a_state)
            where T : ILogicOwner => true;

        // The agent stops being an active actor of the owner and (for logic started from an action) gives up all its
        // action positions there.
        // approx: native keeps the component value read before RemoveActiveActor and commits that copy when the
        // positions step is skipped; one local is used (both calls only change the referenced collections).
        [Restores(CAP, "Execute")]
        public static bool ClearActionPosition_Execute<T>(LogicElement_ClearActionPosition self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            ActionsModule.Component actionsC = ActionsModule.Component.Components.Get(a_owner.Owner);
            HashSet<int> active = actionsC.CurrentActiveActors;
            if (active != null && active.Contains(a_owner.Agent)) actionsC.RemoveActiveActor(a_owner.Agent);
            if (a_owner.SourceGUID != 0) actionsC.ClearAllPositions(a_owner.Agent);
            ActionsModule.Component.Components.Commit(actionsC, true);
            a_success = true;
            return true;
        }

        // ================================================================ LogicElement_ClearAllActorEvents

        [Restores(CAE, ".ctor")]
        public static void ClearAllActorEvents_Ctor(LogicElement_ClearAllActorEvents self) { }

        [Restores(CAE, "CanExecute")]
        public static bool ClearAllActorEvents_CanExecute<T>(LogicElement_ClearAllActorEvents self, T a_owner) where T : ILogicOwner => true;

        [Restores(CAE, "Execute")]
        public static bool ClearAllActorEvents_Execute<T>(LogicElement_ClearAllActorEvents self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            if (R7E_EventC.Components.TryGet(a_owner.Agent, out R7E_EventC eventC)) {
                ref OverrideValue<bool> fade = ref LogicElement_ClearAllActorEvents.__f_m_overrideFadeOut(self);
                eventC.ClearAll(a_owner.Agent, fade.Override, OverrideValue<bool>.__f_m_value(ref fade));
                eventC.Commit(true);
            }
            a_success = true;
            return true;
        }

        // ================================================================ LogicElement_ClearEmit

        [Restores(CEM, ".ctor")]
        public static void ClearEmit_Ctor(LogicElement_ClearEmit self) { }

        [Restores(CEM, "CanExecute")]
        public static bool ClearEmit_CanExecute<T>(LogicElement_ClearEmit self, T a_owner) where T : ILogicOwner =>
            GridEmitModuleProvider.Component.Components.TryGet(a_owner.Owner, out GridEmitModuleProvider.Component _);

        [Restores(CEM, "Execute")]
        public static bool ClearEmit_Execute<T>(LogicElement_ClearEmit self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            GridEmitModuleProvider.Component emitC = GridEmitModuleProvider.Component.Components.Get(a_owner.Owner);
            emitC.CompleteEmission(LogicElement_ClearEmit.__f_m_emission(self));
            GridEmitModuleProvider.Component.Components.Commit(emitC, true);
            a_success = true;
            return true;
        }

        // ================================================================ LogicElement_ClearGrowth (rest already restored)

        [Restores(CGR, ".ctor")]
        public static void ClearGrowth_Ctor(LogicElement_ClearGrowth self) { }

        [Restores(CGR, "CanTerminateInternal")]
        public static bool ClearGrowth_CanTerminateInternal<T>(LogicElement_ClearGrowth self, T a_owner, R7E_ExecState a_state) where T : ILogicOwner => true;

        // ================================================================ LogicElement_ClearHeldItem

        [Restores(CHI, ".ctor")]
        public static void ClearHeldItem_Ctor(LogicElement_ClearHeldItem self) { }

        [Restores(CHI, "CanExecute")]
        public static bool ClearHeldItem_CanExecute<T>(LogicElement_ClearHeldItem self, T a_owner) where T : ILogicOwner => true;

        [Restores(CHI, "CanTerminateInternal")]
        public static bool ClearHeldItem_CanTerminateInternal<T>(LogicElement_ClearHeldItem self, T a_owner, R7E_ExecState a_state) where T : ILogicOwner => true;

        // Interrupted: the agent drops what it holds; if the element already ran, it picks its previous item back up.
        [Restores(CHI, "ExecuteOnTerminate")]
        public static void ClearHeldItem_ExecuteOnTerminate<T>(LogicElement_ClearHeldItem self, T a_owner, R7E_ExecState a_state) where T : ILogicOwner {
            if (a_state == R7E_ExecState.None) return;
            HoldModule.Component.TerminateHold(a_owner.Agent, true);
            if (a_state == R7E_ExecState.AlreadyExecuted) HoldModule.Component.ReHeldPreviousItem(a_owner.Agent);
        }

        [Restores(CHI, "Execute")]
        public static bool ClearHeldItem_Execute<T>(LogicElement_ClearHeldItem self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            int held = HoldModule.Component.ClearHeldActor(a_owner.Agent, LogicElement_ClearHeldItem.__f_m_convertToGarbage(self), false);
            if (LogicElement_ClearHeldItem.__f_m_destroyActor(self)) SingletonManager<ActorManager>.Instance.DestroyActor(held, false);
            a_success = true;
            return true;
        }

        // ================================================================ LogicElement_ConditionalTriggerLogic

        const string CTL = "Core.GameLogic.Logic.Elements.LogicElement_ConditionalTriggerLogic";
        const string CTLSD = "Core.GameLogic.Logic.Elements.LogicElement_ConditionalTriggerLogic/LogicStateData";

        [Restores(CTL, ".ctor")]
        public static void CondTrigger_Ctor(LogicElement_ConditionalTriggerLogic self) {
            self.m_condition = new LogicCondition();
            LogicElement_ConditionalTriggerLogic.__f_m_timeOut(self) = new VariableFloat.Ref();
            self.TargetActorOwnerType = ILogicOwner.LogicAgentType.Agent;
            self.TargetActorAgentType = ILogicOwner.LogicAgentType.Agent;
            LogicElement_ConditionalTriggerLogic.__f_m_customTarget(self) = new VariableActor.Ref();
        }

        // approx: m_customTarget.GetValue is an rgctx call (int(T)).
        [Restores(CTL, "GetAgent")]
        public static int CondTrigger_GetAgent<T>(LogicElement_ConditionalTriggerLogic self, T a_owner) where T : ILogicOwner {
            int agent = ((ILogicOwner)a_owner).GetLogicAgent(self.TargetActorAgentType);
            int custom = LogicElement_ConditionalTriggerLogic.__f_m_customTarget(self).GetValue(a_owner);
            return custom > 0 ? custom : agent;
        }

        [Restores(CTL, "GetOwner")]
        public static int CondTrigger_GetOwner<T>(LogicElement_ConditionalTriggerLogic self, T a_owner) where T : ILogicOwner =>
            ((ILogicOwner)a_owner).GetLogicAgent(self.TargetActorOwnerType);

        [Restores(CTL, "GetLogicData")]
        public static ILogicStateData CondTrigger_GetLogicData(LogicElement_ConditionalTriggerLogic self) =>
            default(LogicElement_ConditionalTriggerLogic.LogicStateData);

        [Restores(CTL, "CanExecute")]
        public static bool CondTrigger_CanExecute<T>(LogicElement_ConditionalTriggerLogic self, T a_owner) where T : ILogicOwner => true;

        // Starts a_logic for (owner, agent); with m_waitForComplete the element keeps running until that logic ends.
        [Restores(CTL, "ExecuteLogic")]
        public static bool CondTrigger_ExecuteLogic<T>(LogicElement_ConditionalTriggerLogic self, ref LogicElement_ConditionalTriggerLogic.LogicStateData stateData,
            VariableGroupSO a_logic, T a_owner, int a_ownerId, int a_agentId, out bool a_success) where T : ILogicOwner {
            int logicId = LogicSystem.Execute(a_owner.SourceGUID, a_ownerId, a_agentId, a_logic.VariableGroup);
            stateData.LogicId = logicId;
            if (logicId > 0) {
                a_success = true;
                return !LogicElement_ConditionalTriggerLogic.__f_m_waitForComplete(self);
            }
            a_success = false;
            return true;
        }

        // Waits for m_condition (agent, owner): once it holds, m_onConditionLogic is started; if m_timeOut (game
        // minutes since the element started) runs out first, m_timeOutLogic is started instead. Without a time-out the
        // element does not wait (finishes unless m_waitForComplete). A started logic is then waited for when
        // m_waitForComplete is set.
        // approx: GetStateDataRef / GetAgent / GetOwner / LogicConditionElement.Evaluate / LocalTimeTicker.GameTimeD are
        // inlined in native (called here); m_timeOut.GetValue and ExecuteLogic are rgctx calls.
        [Restores(CTL, "Execute")]
        public static bool CondTrigger_Execute<T>(LogicElement_ConditionalTriggerLogic self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            ref LogicElement_ConditionalTriggerLogic.LogicStateData stateData =
                ref a_owner.Blackboard.GetStateDataRef<LogicElement_ConditionalTriggerLogic.LogicStateData>(LogicElementBase.__f_m_id(self));
            int agent = self.GetAgent(a_owner);
            int owner = self.GetOwner(a_owner);
            if (stateData.Started) {
                if (stateData.LogicId > 0) {
                    a_success = true;
                    if (!LogicElement_ConditionalTriggerLogic.__f_m_waitForComplete(self)) return true;
                    return !SingletonManager<ActorManager>.Instance.HasActor(stateData.LogicId, true);
                }
            } else {
                stateData.Started = true;
                stateData.StartTime = a_time.GameTimeD;
            }
            if (self.m_condition.Group.Evaluate(agent, owner)) {
                return self.ExecuteLogic(ref stateData, LogicElement_ConditionalTriggerLogic.__f_m_onConditionLogic(self), a_owner, owner, agent, out a_success);
            }
            float timeOut = LogicElement_ConditionalTriggerLogic.__f_m_timeOut(self).GetValue(a_owner);
            if (!(timeOut > 0f)) {
                a_success = true;
                return !LogicElement_ConditionalTriggerLogic.__f_m_waitForComplete(self);
            }
            if ((double)timeOut + stateData.StartTime > a_time.GameTimeD) {
                a_success = true;
                return false;
            }
            return self.ExecuteLogic(ref stateData, LogicElement_ConditionalTriggerLogic.__f_m_timeOutLogic(self), a_owner, owner, agent, out a_success);
        }

        [Restores(CTLSD, "Serialize")]
        public static void CondTriggerState_Serialize(ref LogicElement_ConditionalTriggerLogic.LogicStateData self, Serializer a_serializer) =>
            a_serializer.SerializeStruct(ref self);

        [Restores(CTLSD, "SerializeChild")]
        public static void CondTriggerState_SerializeChild(ref LogicElement_ConditionalTriggerLogic.LogicStateData self, Serializer a_serializer) {
            a_serializer.AddBool(14, ref self.Started, false);
            a_serializer.AddDouble(14, ref self.StartTime, 0.0);
            a_serializer.AddInt(14, ref self.LogicId, 0);
        }

        [Restores(CTLSD, "SetDefaultValues")]
        public static void CondTriggerState_SetDefaultValues(ref LogicElement_ConditionalTriggerLogic.LogicStateData self) { }

        // ================================================================ LogicElement_Construction_Bench / _Progress

        const string CBN = "Core.GameLogic.Logic.Elements.LogicElement_Construction_Bench";
        const string CPR = "Core.GameLogic.Logic.Elements.LogicElement_Construction_Progress";
        const string CME = "Core.GameLogic.Logic.Elements.LogicElement_ConsumeMiniExport";

        [Restores(CBN, ".ctor")]
        public static void ConstructionBench_Ctor(LogicElement_Construction_Bench self) { }

        // The parent construction site must be at the bench stage and this bench (the owner) not done yet.
        [Restores(CBN, "CanExecute")]
        public static bool ConstructionBench_CanExecute<T>(LogicElement_Construction_Bench self, T a_owner) where T : ILogicOwner {
            ConstructionActorType.Component siteC = ConstructionActorType.Component.Components.Get(a_owner.Parent);
            if (siteC.State != ConstructionActorType.Component.EState.InteractWithBenches) return false;
            List<int> done = siteC.InteractionsComplete;
            if (done == null) return true;
            return !done.Contains(a_owner.Owner);
        }

        [Restores(CBN, "CanTerminateInternal")]
        public static bool ConstructionBench_CanTerminateInternal<T>(LogicElement_Construction_Bench self, T a_owner, R7E_ExecState a_state) where T : ILogicOwner => true;

        [Restores(CBN, "Execute")]
        public static bool ConstructionBench_Execute<T>(LogicElement_Construction_Bench self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            if (ConstructionActorType.Component.OnInteractionComplete(a_owner.Parent, a_owner.Owner)) {
                ConstructionActorType.Component.OnInteractionsComplete(a_owner.Parent);
            }
            LogicComponent.MarkToDestroy(a_owner.LogicComponentId);
            a_success = true;
            return true;
        }

        [Restores(CPR, ".ctor")]
        public static void ConstructionProgress_Ctor(LogicElement_Construction_Progress self) { }

        [Restores(CPR, "CanExecute")]
        public static bool ConstructionProgress_CanExecute<T>(LogicElement_Construction_Progress self, T a_owner) where T : ILogicOwner =>
            ConstructionActorType.Component.Components.TryGetInParents(a_owner.Owner, out ConstructionActorType.Component siteC, out int _)
            && siteC.State == ConstructionActorType.Component.EState.ReadyToComplete;

        [Restores(CPR, "CanTerminateInternal")]
        public static bool ConstructionProgress_CanTerminateInternal<T>(LogicElement_Construction_Progress self, T a_owner, R7E_ExecState a_state)
            where T : ILogicOwner => true;

        // Finishes a construction site: creates the target prop at the site's position and footprint rotation, copies
        // the site's visual variation and colours, fires the creation / achievement / construction-complete events and
        // marks the site completed.
        // approx: the leading check is an rgctx call bool(T) on the element: read as CanExecute.
        [Restores(CPR, "Execute")]
        public static bool ConstructionProgress_Execute<T>(LogicElement_Construction_Progress self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            if (!self.CanExecute(a_owner)) {
                a_success = false;
                return true;
            }
            ConstructionActorType.Component.Components.TryGetInParents(a_owner.Owner, out ConstructionActorType.Component siteC, out int siteId);
            SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(siteId, out Actor site);
            PositionModule.Component.Components.TryGet(Actor.__f_m_id(site), out PositionModule.Component posC);
            FootprintModule.Component.Components.TryGet(siteId, out FootprintModule.Component footC);
            ActorManager actors = SingletonManager<ActorManager>.Instance;
            ActorType type = siteC.Target;
            int rotation = footC.LocalRotation;
            // inlined actor creation (new actor at the site's position)
            string name = "";
            if (string.IsNullOrEmpty(name)) name = type.m_threadSafeName;
            int id = actors.GetNextFreeId();
            PositionModule.Component.LevelPosition position = PositionModule.Component.__f_m_levelPosition(ref posC);
            type.BeforeCreateInternal(position, false, rotation);
            Actor actor = new Actor(name, id);
            actors.AddActor(actor);
            actors.RegisterActorType(type, actor);
            actor.Init(type, -1, null);
            PositionModule.Component.SetPosition(Actor.__f_m_id(actor), PositionModule.Component.__f_m_levelPosition(ref posC), false, true, false);
            actor.OnCreated(true, true);
            Actor.__f_m_actorType(actor).InitChildren(actor, false, false, rotation);
            if (rotation != 0) ActorUtils.SetRotation(Actor.__f_m_id(actor), rotation, false);
            ActorComponent actorC = ActorComponent.Components.Get(Actor.__f_m_id(actor));
            if (siteC.Source && siteC.Source.m_buildWithActionsDisabled) actorC.IsActive = false;
            actorC.Commit(true);
            VisualModule.VisualModeSelectable.TryCopyVisualVariation(siteId, Actor.__f_m_id(actor));
            CustomisationComponent.MatchColour(siteId, Actor.__f_m_id(actor));
            Callback<Actor> onCreated = SingletonManager<ActorManager>.Instance.OnActorCreated;
            if (onCreated != null) onCreated.Invoke(actor);
            CMD_Build_Place.DoAchievements(actor);
            siteC.SetCompleted();
            ConstructionActorType.Component.Components.Commit(siteC, true);
            if (GlobalEvents.OnConstructionComplete != null) GlobalEvents.OnConstructionComplete.Invoke(siteId, Actor.__f_m_id(actor));
            a_success = true;
            return true;
        }

        // ================================================================ LogicElement_ConsumeMiniExport

        [Restores(CME, ".ctor")]
        public static void ConsumeMiniExport_Ctor(LogicElement_ConsumeMiniExport self) { }

        // Players only, on a mini export that is not in auto mode and has something to consume.
        [Restores(CME, "CanExecute")]
        public static bool ConsumeMiniExport_CanExecute<T>(LogicElement_ConsumeMiniExport self, T a_owner) where T : ILogicOwner {
            if (!IsPlayer(a_owner.Agent)) return false;
            if (!MiniExportModule.Component.Components.TryGet(a_owner.Owner, out MiniExportModule.Component exportC)) return false;
            if (exportC.IsAutoMode) return false;
            return exportC.CanConsume();
        }

        // approx: the leading check is an rgctx call bool(T) on the element: read as CanExecute.
        [Restores(CME, "Execute")]
        public static bool ConsumeMiniExport_Execute<T>(LogicElement_ConsumeMiniExport self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            if (!self.CanExecute(a_owner)) {
                a_success = false;
                return true;
            }
            MiniExportModule.Component.ConsumeAndReward(a_owner.Agent, a_owner.Owner);
            a_success = true;
            return true;
        }

        // ================================================================ LogicElement_Converse

        const string CNV = "Core.GameLogic.Logic.Elements.LogicElement_Converse";
        const string CNVSD = "Core.GameLogic.Logic.Elements.LogicElement_Converse/StateData";

        [Restores(CNV, ".ctor")]
        public static void Converse_Ctor(LogicElement_Converse self) { }

        [Restores(CNV, "CanExecute")]
        public static bool Converse_CanExecute<T>(LogicElement_Converse self, T a_owner) where T : ILogicOwner => true;

        [Restores(CNV, "CanTerminateInternal")]
        public static bool Converse_CanTerminateInternal<T>(LogicElement_Converse self, T a_owner, R7E_ExecState a_state) where T : ILogicOwner => true;

        // Agent and owner take turns: a random one speaks first (conversation event) while the other listens; each time
        // the speaker's event ended they swap. After m_conversationDuration both events are ended.
        [Restores(CNV, "Execute")]
        public static bool Converse_Execute<T>(LogicElement_Converse self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            a_success = true;
            ref LogicElement_Converse.StateData stateData = ref a_owner.Blackboard.GetStateDataRef<LogicElement_Converse.StateData>(LogicElementBase.__f_m_id(self));
            if (!stateData.Started) {
                stateData.Started = true;
                stateData.CurrentSpeaker = Rando.transitory.NextFloat() > 0.5f ? a_owner.Agent : a_owner.Owner; // inlined NextFloat
                stateData.CurrentListener = stateData.CurrentSpeaker == a_owner.Agent ? a_owner.Owner : a_owner.Agent;
                TimeCounter counter = default(TimeCounter);
                counter.SetTimeRemaining(LogicElement_Converse.__f_m_conversationDuration(self));
                stateData.Time = counter;
                self.LookAt(a_owner.Agent, a_owner.Owner);
            }
            ActorEventProxy talk = LogicElement_Converse.__f_m_conversationEvent(self);
            ActorEventProxy listen = LogicElement_Converse.__f_m_listenEvent(self);
            R7E_EventC speakerC = R7E_EventC.Components.Get(stateData.CurrentSpeaker);
            R7E_EventC listenerC = R7E_EventC.Components.Get(stateData.CurrentListener);
            if (!stateData.Time.TryTick(TimeManager.LocalTimeTicker.__f_m_calendarTime(a_time))) {
                if (speakerC.IsPlaying(talk)) return false;
                int speaker = stateData.CurrentSpeaker;
                stateData.CurrentSpeaker = stateData.CurrentListener;
                stateData.CurrentListener = speaker;
                R7E_EventC nextSpeakerC = R7E_EventC.Components.Get(stateData.CurrentSpeaker);
                nextSpeakerC.BindNewAction(stateData.CurrentSpeaker, LogicElement_Converse.__f_m_conversationEvent(self), false);
                R7E_EventC.Components.Commit(nextSpeakerC, true);
                R7E_EventC nextListenerC = R7E_EventC.Components.Get(stateData.CurrentListener);
                nextListenerC.BindNewAction(stateData.CurrentListener, LogicElement_Converse.__f_m_listenEvent(self), false);
                R7E_EventC.Components.Commit(nextListenerC, true);
                return false;
            }
            if (speakerC.IsPlaying(talk)) {
                speakerC.EndAction(stateData.CurrentSpeaker, LogicElement_Converse.__f_m_conversationEvent(self));
                R7E_EventC.Components.Commit(speakerC, true);
            }
            if (listenerC.IsPlaying(LogicElement_Converse.__f_m_listenEvent(self))) {
                listenerC.EndAction(stateData.CurrentListener, LogicElement_Converse.__f_m_listenEvent(self));
                R7E_EventC.Components.Commit(listenerC, true);
            }
            return true;
        }

        static Vector3 R7WorldPosition(ref PositionModule.Component a_posC) { // inlined LevelPosition.WorldPosition
            ref PositionModule.Component.LevelPosition pos = ref PositionModule.Component.__f_m_levelPosition(ref a_posC);
            return PositionModule.Component.LevelPosition.__f_m_localOffsetRotation(ref pos) == 0 ? pos.RawWorldPosition : pos.RotatedWorldPosition;
        }

        // Agent and owner turn to face each other.
        [Restores(CNV, "LookAt")]
        public static void Converse_LookAt(LogicElement_Converse self, int a_agentId, int a_ownerId) {
            PositionModule.Component agentPosC = PositionModule.Component.Components.Get(a_agentId);
            MoveableModule.Component agentMoveC = MoveableModule.Component.Components.Get(a_agentId);
            PositionModule.Component ownerPosC = PositionModule.Component.Components.Get(a_ownerId);
            MoveableModule.Component ownerMoveC = MoveableModule.Component.Components.Get(a_ownerId);
            MoveableModule.Component.__f_m_lookAtInput(ref agentMoveC) = R7WorldPosition(ref ownerPosC);
            agentMoveC.m_moveType = MoveableModule.Component.MoveType.LOOKAT;
            agentMoveC.LookState = MoveableModule.Component.ELookState.InProgress;
            agentMoveC.Commit(true);
            MoveableModule.Component.__f_m_lookAtInput(ref ownerMoveC) = R7WorldPosition(ref agentPosC);
            ownerMoveC.m_moveType = MoveableModule.Component.MoveType.LOOKAT;
            ownerMoveC.LookState = MoveableModule.Component.ELookState.InProgress;
            ownerMoveC.Commit(true);
        }

        // Interrupted while talking: both events are ended.
        [Restores(CNV, "ExecuteOnTerminate")]
        public static void Converse_ExecuteOnTerminate<T>(LogicElement_Converse self, T a_owner, R7E_ExecState a_state) where T : ILogicOwner {
            if (a_state != R7E_ExecState.Executing) return;
            ref LogicElement_Converse.StateData stateData = ref a_owner.Blackboard.GetStateDataRef<LogicElement_Converse.StateData>(LogicElementBase.__f_m_id(self));
            if (!stateData.Started) return;
            R7E_EventC speakerC = R7E_EventC.Components.Get(stateData.CurrentSpeaker);
            if (speakerC.IsPlaying(LogicElement_Converse.__f_m_conversationEvent(self))) {
                speakerC.EndAction(stateData.CurrentSpeaker, LogicElement_Converse.__f_m_conversationEvent(self));
                R7E_EventC.Components.Commit(speakerC, true);
            }
            R7E_EventC listenerC = R7E_EventC.Components.Get(stateData.CurrentListener);
            if (listenerC.IsPlaying(LogicElement_Converse.__f_m_listenEvent(self))) {
                listenerC.EndAction(stateData.CurrentListener, LogicElement_Converse.__f_m_listenEvent(self));
                R7E_EventC.Components.Commit(listenerC, true);
            }
        }

        [Restores(CNVSD, "Serialize")]
        public static void ConverseState_Serialize(ref LogicElement_Converse.StateData self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);

        [Restores(CNVSD, "SerializeChild")]
        public static void ConverseState_SerializeChild(ref LogicElement_Converse.StateData self, Serializer a_serializer) {
            a_serializer.AddBool(14, ref self.Started, false);
            a_serializer.AddChildSerialize(14, ref self.Time);
            a_serializer.AddInt(14, ref self.CurrentSpeaker, 0);
            a_serializer.AddInt(14, ref self.CurrentListener, 0);
        }

        [Restores(CNVSD, "SetDefaultValues")]
        public static void ConverseState_SetDefaultValues(ref LogicElement_Converse.StateData self) { }

        // ================================================================ LogicElement_CreateFromProducer

        const string CFP = "Core.GameLogic.Logic.Elements.LogicElement_CreateFromProducer";

        [Restores(CFP, ".ctor")]
        public static void CreateFromProducer_Ctor(LogicElement_CreateFromProducer self) {
            LogicElement_CreateFromProducer.__f_m_doFluxTransition(self) = new VariableBool.Ref();
        }

        // The agent's ProducerModule must be able to produce into the owner's storage (the owner or a child of it).
        [Restores(CFP, "CanExecute")]
        public static bool CreateFromProducer_CanExecute<T>(LogicElement_CreateFromProducer self, T a_owner) where T : ILogicOwner {
            ProducerModule producer = SingletonManager<ActorManager>.Instance.GetActorType(a_owner.Agent).GetModule<ProducerModule>();
            if (producer == null) return false;
            if (!StorageModule.Component.Components.TryGetInChildren(a_owner.Owner, out StorageModule.Component storageC, out int _)) return false;
            return ProducerModule.__f_m_produce(producer).CanProduceAny(storageC.ActorId, false);
        }

        // Spawns one produce from the agent's producer into the owner's storage (launched with m_doFluxTransition).
        // approx: the leading check is an rgctx call bool(T) on the element: read as CanExecute; m_doFluxTransition.GetValue
        // is an rgctx call (bool(T)).
        [Restores(CFP, "Execute")]
        public static bool CreateFromProducer_Execute<T>(LogicElement_CreateFromProducer self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            if (!self.CanExecute(a_owner)) {
                a_success = false;
                return true;
            }
            ProducerModule producer = SingletonManager<ActorManager>.Instance.GetActorType(a_owner.Agent).GetModule<ProducerModule>();
            bool flux = LogicElement_CreateFromProducer.__f_m_doFluxTransition(self).GetValue(a_owner);
            StorageModule.Component.Components.TryGetInChildren(a_owner.Owner, out StorageModule.Component _, out int storageId);
            a_success = IProduce.SpawnProduce(ProducerModule.__f_m_produce(producer), a_owner.Owner, storageId, a_owner.Agent, 1,
                flux ? IProduce.EProduceFlux.ItemAppear : IProduce.EProduceFlux.None, false);
            return true;
        }

        // ================================================================ LogicElement_CreateActorType

        const string CAT = "Core.GameLogic.Logic.Elements.LogicElement_CreateActorType";

        [Restores(CAT, ".ctor")]
        public static void CreateActorType_Ctor(LogicElement_CreateActorType self) {
            LogicElement_CreateActorType.__f_m_resourceToSpawn(self) = new VariableActorType.Ref();
            LogicElement_CreateActorType.__f_m_spawnedActor(self) = new VariableActor.Ref();
            LogicElement_CreateActorType.__f_m_spawnPosition(self) = new VariableLevelPosition.Ref();
            LogicElement_CreateActorType.__f_m_offset(self) = new VariableVector3.Ref();
            LogicElement_CreateActorType.__f_m_doFluxTransition(self) = new VariableBool.Ref();
            LogicElement_CreateActorType.__f_m_useInteractPosition(self) = true;
        }

        // Compiler-generated iterator <get_ExposedVariables>d__7 in native.
        // approx: C# iterator
        [Restores(CAT, "get_ExposedVariables")]
        public static IEnumerable<VariableRef> CreateActorType_get_ExposedVariables(LogicElement_CreateActorType self) {
            yield return LogicElement_CreateActorType.__f_m_resourceToSpawn(self);
            yield return LogicElement_CreateActorType.__f_m_spawnedActor(self);
            yield return LogicElement_CreateActorType.__f_m_spawnPosition(self);
            yield return LogicElement_CreateActorType.__f_m_doFluxTransition(self);
            yield return LogicElement_CreateActorType.__f_m_offset(self);
        }

        // approx: m_resourceToSpawn.GetValue is an rgctx call (ActorType(T)).
        [Restores(CAT, "CanExecute")]
        public static bool CreateActorType_CanExecute<T>(LogicElement_CreateActorType self, T a_owner) where T : ILogicOwner {
            ActorType type = LogicElement_CreateActorType.__f_m_resourceToSpawn(self).GetValue(a_owner);
            return type;
        }

        [Restores(CAT, "CanTerminateInternal")]
        public static bool CreateActorType_CanTerminateInternal<T>(LogicElement_CreateActorType self, T a_owner, R7E_ExecState a_state) where T : ILogicOwner => true;

        // Creates the actor type at m_spawnPosition (default: the agent's position) + m_offset, or at the agent's best
        // interact position of the owner's action / queue position, facing that position's heading; stores the new
        // actor in m_spawnedActor and optionally lets it appear with an ItemAppear flux.
        // approx: the leading check is an rgctx call bool(T) on the element (read as CanExecute); the variable GetValue
        // calls are rgctx / generic virtual calls; LevelPosition.WorldPosition / Set(Vector3) are inlined in native.
        [Restores(CAT, "Execute")]
        public static bool CreateActorType_Execute<T>(LogicElement_CreateActorType self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            if (!self.CanExecute(a_owner)) {
                a_success = false;
                return true;
            }
            PositionModule.Component.LevelPosition position = LogicElement_CreateActorType.__f_m_spawnPosition(self).GetValue(a_owner);
            Quaternion rotation = Quaternion.identity;
            if (PositionModule.Component.LevelPosition.__f_m_level(ref position).LevelIndex <= 0) {
                PositionModule.Component agentPosC = PositionModule.Component.Components.Get(a_owner.Agent);
                position = PositionModule.Component.__f_m_levelPosition(ref agentPosC);
            }
            Vector3 world = position.WorldPosition;
            Vector3 offset = LogicElement_CreateActorType.__f_m_offset(self).GetValue(a_owner);
            position.Set(world + offset);
            if (LogicElement_CreateActorType.__f_m_useInteractPosition(self) && a_owner.SourceGUID != 0
                && ActionsModule.Component.Components.TryGet(a_owner.Owner, out ActionsModule.Component actionsC)) {
                int source = a_owner.SourceGUID;
                int agent = a_owner.Agent;
                if (actionsC.GetOrCreateMapPosition(source, agent, out IActionPosition actionPosition)
                    || actionsC.GetOrCreateQueuePosition(source, agent, out actionPosition)) {
                    ActionsModule.Component.Components.Commit(actionsC, true);
                    actionPosition.GetBestInteractPosition(position.WorldPosition, a_owner.Agent, a_owner.Owner,
                        out Vector3 interactPosition, out Vector3 heading, out float _);
                    position.Set(interactPosition);
                    rotation = Quaternion.LookRotation(heading);
                }
            }
            ActorManager actors = SingletonManager<ActorManager>.Instance;
            ActorType type = LogicElement_CreateActorType.__f_m_resourceToSpawn(self).GetValue(a_owner);
            Actor actor = actors.CreateActorWithPosition(type, position, -1, null, "", -1, true, false, false, 0);
            VariableActor.Ref spawned = LogicElement_CreateActorType.__f_m_spawnedActor(self);
            if (spawned != null && VariableRef.__f_m_guid(spawned) > 0) {
                a_owner.Blackboard.SetValue<int>(VariableRef.__f_m_guid(spawned), Actor.__f_m_id(actor));
            }
            RotationModule.Component.SetRotation(Actor.__f_m_id(actor), rotation);
            if (LogicElement_CreateActorType.__f_m_doFluxTransition(self).GetValue(a_owner)) {
                FluxModule.Component fluxC = default(FluxModule.Component);
                fluxC.FluxId = FluxModule.NEXT_FLUX_ID++;
                fluxC.ActivateFluxOperator(new FluxOp_ItemAppear(0f), Actor.__f_m_id(actor));
                FluxModule.Component.Components.Add(Actor.__f_m_id(actor), fluxC, true, false);
            }
            a_success = true;
            return true;
        }
    }
}
