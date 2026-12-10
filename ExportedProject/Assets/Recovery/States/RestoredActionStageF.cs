using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.ActionStage;
using Core.Actors.ActionStage.Logic;
using Core.Actors.ActionStage.Logic.Group;
using Core.Actors.Components;
using Core.Debugging;
using Core.GameLogic;
using Core.GameLogic.Logic.Elements;
using Core.Managers;
using Core.Managers.Common;
using Core.Nesting;
using Core.Serialization;
using Core.Utils;
using UnityEngine;
using StageC = Core.Actors.ActionStage.ActionStageActorType.Component;
using GroupState = Core.GameLogic.Logic.Elements.LogicElementGroup.StateData;
using StageState = Core.Actors.ActionStage.Logic.LogicElementGroup_Stage.StateData;

namespace GGT.Recovery.States {
    // Core.Actors.ActionStage.Logic: LogicElementGroup_Stage (runs its child elements once per stage performer, each
    // performer with its own StageGroupLogicOwner kept in the group's state data) and StageGroupLogicOwner, translated
    // from native code.
    //
    // approx (whole file): the group's generic methods are read from their LogicComponent instantiations (owner
    // fields read directly: SourceActor = Owner, SourceGUID, VariableGroup = Source, Blackboard), written here through
    // the ILogicOwner interface; calls on child elements are rgctx-resolved and are read as the element method of the
    // same shape (CanExecute / TrySetup / Execute), as in RestoredLogicElements.
    public static class RestoredActionStageF {
        const string GRP = "Core.Actors.ActionStage.Logic.LogicElementGroup_Stage";
        const string GSD = "Core.Actors.ActionStage.Logic.LogicElementGroup_Stage/StateData";
        const string OWN = "Core.Actors.ActionStage.Logic.Group.StageGroupLogicOwner";
        const string ILO = "Core.GameLogic.ILogicOwner.";
        const string NOT_STAGE = "LogicElementGroup_Stage can only be run on ActionStageActorTypes";

        // ================================================================ LogicElementGroup_Stage.StateData

        [Restores(GSD, "Serialize")]
        public static void State_Serialize(ref StageState self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);

        // Native caches the delegate in <>c.<>9__1_0 (<SerializeChild>b__1_0).
        static readonly Serializer.ActionRefT<int, StageGroupLogicOwner> s_serializeRunState =
            (ref int a_key, ref StageGroupLogicOwner a_value, Serializer a_dictSer) => {
                a_dictSer.AddInt(14, ref a_key, 0);
                a_dictSer.AddChildSerialize(14, ref a_value);
            };

        [Restores(GSD, "SerializeChild")]
        public static void State_SerializeChild(ref StageState self, Serializer a_serializer) {
            a_serializer.AddBool(14, ref self.Setup, false);
            a_serializer.AddDictionary(14, ref self.RunState, new Dictionary<int, StageGroupLogicOwner>(), s_serializeRunState);
        }

        [Restores(GSD, "SetDefaultValues")]
        public static void State_SetDefaultValues(ref StageState self) { }

        // The per-performer logic owner, created on first use.
        [Restores(GSD, "Get")]
        public static StageGroupLogicOwner State_Get(ref StageState self, LogicElementGroup_Stage a_stageSource, int a_rootSourceId,
            LogicGroup.VariableGroup a_source, int a_ownerId, int a_agentId) {
            if (self.RunState == null) self.RunState = new Dictionary<int, StageGroupLogicOwner>();
            if (self.RunState.TryGetValue(a_agentId, out StageGroupLogicOwner owner)) return owner;
            self.RunState[a_agentId] = new StageGroupLogicOwner(a_stageSource, a_source, a_rootSourceId, a_ownerId, a_agentId);
            return self.RunState[a_agentId];
        }

        // ================================================================ StageGroupLogicOwner

        [Restores(OWN, ".ctor")]
        public static void Owner_Ctor(ref StageGroupLogicOwner self, LogicElementGroup_Stage a_stageSource, LogicGroup.VariableGroup a_variableGroup,
            int a_sourceID, int a_ownerId, int a_agentId) {
            self.LogicStageSource = LogicElementBase.__f_m_id(a_stageSource);
            self.VariableGroup = a_variableGroup;
            self.VariableGroupGUID = a_variableGroup.GUID;
            self.SourceID = a_sourceID;
            self.Blackboard = new Blackboard.Instance(a_variableGroup.Group.m_blackboard);
            self.Blackboard.InitLogicData(a_variableGroup.Group, a_stageSource);
            self.AgentActor = a_agentId;
            self.SourceActor = a_ownerId;
            self.ParentActor = Actor.__f_m_parentId(SingletonManager<ActorManager>.Instance.m_actors[a_ownerId]);
            self.StateData = default;
        }

        [Restores(OWN, ILO + "get_Blackboard")]
        public static Blackboard.Instance Owner_get_Blackboard(ref StageGroupLogicOwner self) => self.Blackboard;

        [Restores(OWN, ILO + "get_Debugging")]
        public static bool Owner_get_Debugging(ref StageGroupLogicOwner self) => false;

        [Restores(OWN, ILO + "get_SourceGUID")]
        public static int Owner_get_SourceGUID(ref StageGroupLogicOwner self) => -1;

        [Restores(OWN, ILO + "get_Source")]
        public static LogicGroup.VariableGroup Owner_get_Source(ref StageGroupLogicOwner self) => self.VariableGroup;

        [Restores(OWN, ILO + "get_Owner")]
        public static int Owner_get_Owner(ref StageGroupLogicOwner self) => self.SourceActor;

        [Restores(OWN, ILO + "get_Parent")]
        public static int Owner_get_Parent(ref StageGroupLogicOwner self) => self.ParentActor;

        [Restores(OWN, ILO + "get_Agent")]
        public static int Owner_get_Agent(ref StageGroupLogicOwner self) => self.AgentActor;

        [Restores(OWN, ILO + "get_LogicComponentId")]
        public static int Owner_get_LogicComponentId(ref StageGroupLogicOwner self) => -1;

        [Restores(OWN, "Serialize")]
        public static void Owner_Serialize(ref StageGroupLogicOwner self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);

        // On read the variable group is looked up again and a fresh blackboard instance (on the group's blackboard) is
        // created before its data is read (closure <>c__DisplayClass27_0.<SerializeChild>b__0).
        [Restores(OWN, "SerializeChild")]
        public static void Owner_SerializeChild(ref StageGroupLogicOwner self, Serializer a_serializer) {
            self.LogicStageSource.AddSerialize(a_serializer, 14);
            a_serializer.AddInt(14, ref self.SourceActor, 0);
            a_serializer.AddInt(14, ref self.AgentActor, 0);
            a_serializer.AddInt(14, ref self.ParentActor, 0);
            self.VariableGroupGUID.AddSerialize(a_serializer, 14);
            a_serializer.AddInt(14, ref self.SourceID, 0);
            if (Serializer.__f_m_isReading(a_serializer))
                self.VariableGroup = LogicComponent.GetVariableGroup(self.SourceID, self.AgentActor, self.SourceActor, self.VariableGroupGUID);
            Blackboard source = self.VariableGroup.Group.m_blackboard;
            a_serializer.AddChildSerialize(14, ref self.Blackboard, () => new Blackboard.Instance(source));
            a_serializer.AddChildSerialize(14, ref self.StateData);
        }

        // The stage group acts as a sequential group for this owner.
        [Restores(OWN, "Execute")]
        public static bool Owner_Execute(ref StageGroupLogicOwner self, LogicElementGroup_Stage a_stage, TimeManager.LocalTimeTicker a_time, out bool a_success) =>
            LogicElementGroup.Execute(ref self.StateData, a_stage, self, a_time, out a_success);

        [Restores(OWN, "CanExecute")]
        public static bool Owner_CanExecute(ref StageGroupLogicOwner self, LogicElementGroup_Stage a_stage) {
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(self.SourceActor, out Actor _)) return false;
            foreach (LogicElementBase element in LogicElementGroup_Stage.__f_m_elements(a_stage)) {
                if (!element.CanExecute(self) && !LogicElementBase.__f_m_continueOnFail(element)) return false;
            }
            return true;
        }

        [Restores(OWN, "TrySetup")]
        public static bool Owner_TrySetup(ref StageGroupLogicOwner self, LogicElementGroup_Stage a_stage) {
            foreach (LogicElementBase element in LogicElementGroup_Stage.__f_m_elements(a_stage)) {
                if (!element.TrySetup(self)) return false;
            }
            return true;
        }

        // ================================================================ LogicElementGroup_Stage

        [Restores(GRP, ".ctor")]
        public static void Group_Ctor(LogicElementGroup_Stage self) {
            LogicElementGroup_Stage.__f_m_elements(self) = new List<LogicElementBase>();
        }

        // Compiler-generated iterator <get_AllElements>d__8 in native: the group, then every child's AllElements.
        [Restores(GRP, "get_AllElements")]
        public static IEnumerable<ILogicElement> Group_get_AllElements(LogicElementGroup_Stage self) {
            yield return self;
            foreach (LogicElementBase element in LogicElementGroup_Stage.__f_m_elements(self)) {
                foreach (ILogicElement child in element.AllElements) yield return child;
            }
        }

        [Restores(GRP, "GetAllElements")]
        public static void Group_GetAllElements(LogicElementGroup_Stage self, List<ILogicElement> a_elements) {
            a_elements.Add(self);
            foreach (LogicElementBase element in LogicElementGroup_Stage.__f_m_elements(self)) element.GetAllElements(a_elements);
        }

        [Restores(GRP, "IsValidPerformer")]
        public static bool Group_IsValidPerformer(LogicElementGroup_Stage self, ref StageC a_component, ActionStagePerformer a_performer) {
            if (!SingletonManager<ActorManager>.Instance.HasActor(a_performer.ActorId, true)) return false;
            switch (LogicElementGroup_Stage.__f_m_target(self)) {
                case LogicElementGroup_Stage.ETarget.AllPerformers:
                    return true;
                case LogicElementGroup_Stage.ETarget.OwnerOnly:
                    return a_performer.ActorId == a_component.Owner;
                case LogicElementGroup_Stage.ETarget.NoOwner:
                    return a_performer.ActorId != a_component.Owner;
                case LogicElementGroup_Stage.ETarget.RunningPerformers:
                    return a_performer.Phase == ActionStagePerformer.EPerformerPhase.Running;
                case LogicElementGroup_Stage.ETarget.ExitedPerformers:
                    return a_performer.Phase == ActionStagePerformer.EPerformerPhase.Exit
                        || a_performer.Phase == ActionStagePerformer.EPerformerPhase.Exiting;
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }

        [Restores(GRP, "GetLogicData")]
        public static ILogicStateData Group_GetLogicData(LogicElementGroup_Stage self) => default(StageState);

        [Restores(GRP, "CanTerminateInternal")]
        public static bool Group_CanTerminateInternal<T>(LogicElementGroup_Stage self, T a_owner, LogicElementBase.ExecutionState a_state)
            where T : ILogicOwner => false;

        [Restores(GRP, "ExecuteOnTerminate")]
        public static void Group_ExecuteOnTerminate<T>(LogicElementGroup_Stage self, T a_owner, LogicElementBase.ExecutionState a_state)
            where T : ILogicOwner { }

        // Resets the per-performer owners and sets each one up; fails as soon as one performer's setup fails.
        [Restores(GRP, "TrySetup")]
        public static bool Group_TrySetup<T>(LogicElementGroup_Stage self, T a_owner) where T : ILogicOwner {
            if (!StageC.Components.TryGet(a_owner.Owner, out StageC stageC)) {
                Log.Error(NOT_STAGE, null);
                return false;
            }
            ref StageState state = ref a_owner.Blackboard.GetStateDataRef<StageState>(LogicElementBase.__f_m_id(self));
            state.RunState = new Dictionary<int, StageGroupLogicOwner>();
            foreach (ActionStagePerformer performer in stageC.Performers) {
                if (!self.IsValidPerformer(ref stageC, performer)) continue;
                StageGroupLogicOwner owner = state.Get(self, a_owner.SourceGUID, a_owner.Source, a_owner.Owner, performer.ActorId);
                if (!owner.TrySetup(self)) return false;
                state.RunState[performer.ActorId] = owner;
            }
            return true;
        }

        [Restores(GRP, "CanExecute")]
        public static bool Group_CanExecute<T>(LogicElementGroup_Stage self, T a_owner) where T : ILogicOwner {
            if (!StageC.Components.TryGet(a_owner.Owner, out StageC stageC)) {
                Log.Error(NOT_STAGE, null);
                return false;
            }
            ref StageState state = ref a_owner.Blackboard.GetStateDataRef<StageState>(LogicElementBase.__f_m_id(self));
            foreach (ActionStagePerformer performer in stageC.Performers) {
                if (!self.IsValidPerformer(ref stageC, performer)) continue;
                StageGroupLogicOwner owner = state.Get(self, a_owner.SourceGUID, a_owner.Source, a_owner.Owner, performer.ActorId);
                if (!owner.CanExecute(self)) return false;
                state.RunState[performer.ActorId] = owner;
            }
            return true;
        }

        // Runs every valid performer's owner that has not ended; finished when all are finished, or at once (failed)
        // when one finishes unsuccessfully.
        [Restores(GRP, "Execute")]
        public static bool Group_Execute<T>(LogicElementGroup_Stage self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            if (!StageC.Components.TryGet(a_owner.Owner, out StageC stageC)) {
                Log.Error(NOT_STAGE, null);
                a_success = false;
                return true;
            }
            ref StageState state = ref a_owner.Blackboard.GetStateDataRef<StageState>(LogicElementBase.__f_m_id(self));
            bool allFinished = true;
            a_success = false;
            using (ThreadSafeListPool<int>.Get(out List<int> performerIds)) {
                stageC.GetPerformerIds(ref performerIds);
                foreach (int performerId in performerIds) {
                    if (!ActionStageHelper.TryGetPerformer(ref stageC, performerId, out ActionStagePerformer performer)) continue;
                    if (!self.IsValidPerformer(ref stageC, performer)) continue;
                    StageGroupLogicOwner owner = state.Get(self, a_owner.SourceGUID, a_owner.Source, a_owner.Owner, performer.ActorId);
                    if (owner.StateData.Phase == GroupState.EPhase.End) continue;
                    bool finished = owner.Execute(self, a_time, out a_success);
                    state.RunState[performer.ActorId] = owner;
                    if (finished && !a_success) {
                        a_success = false;
                        return true;
                    }
                    allFinished &= finished;
                }
                return allFinished;
            }
        }

        [Restores(GRP, "IndexOf")]
        public static int Group_IndexOf(LogicElementGroup_Stage self, INestedElement a_element) {
            if (a_element is LogicElementBase element) return LogicElementGroup_Stage.__f_m_elements(self).IndexOf(element);
            throw new Exception(string.Format("Invalid Element Type. Got:{0}, expected {1}", a_element.GetType(), typeof(LogicElementBase)));
        }

        // The IGroup steps used by LogicElementGroup.Execute for each StageGroupLogicOwner (same bodies as the
        // sequential LogicElementGroup; DoSetup shares its native code).
        [Restores(GRP, "DoInit")]
        public static bool Group_DoInit<T>(LogicElementGroup_Stage self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success,
            ref GroupState a_stateData) where T : ILogicOwner {
            a_stateData.ActiveElementGUID = LogicElementBase.__f_m_id(LogicElementGroup_Stage.__f_m_elements(self)[0]);
            a_stateData.Phase = GroupState.EPhase.Setup;
            a_success = true;
            return true;
        }

        [Restores(GRP, "DoSetup")]
        public static bool Group_DoSetup<T>(LogicElementGroup_Stage self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success,
            ref GroupState a_stateData) where T : ILogicOwner {
            a_stateData.Phase = GroupState.EPhase.Execute;
            a_success = true;
            return true;
        }

        [Restores(GRP, "DoExecute")]
        public static bool Group_DoExecute<T>(LogicElementGroup_Stage self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success,
            ref GroupState a_stateData) where T : ILogicOwner {
            int index = self.GetElementIndexWithGUID(a_stateData.ActiveElementGUID);
            LogicElementBase element = LogicElementGroup_Stage.__f_m_elements(self)[index];
            a_stateData.ActiveTime += Mathf.Max(0f, TimeManager.LocalTimeTicker.__f_m_calendarTime(a_time).LastDeltaMinutes);
            return element.Execute(a_owner, a_time, out a_success);
        }

        [Restores(GRP, "DoEnd")]
        public static void Group_DoEnd<T>(LogicElementGroup_Stage self, T a_owner, bool a_success, ref GroupState a_stateData)
            where T : ILogicOwner { }

        [Restores(GRP, "GetElementIndexWithGUID")]
        public static int Group_GetElementIndexWithGUID(LogicElementGroup_Stage self, UID a_guid) {
            List<LogicElementBase> elements = LogicElementGroup_Stage.__f_m_elements(self);
            for (int i = 0; i < elements.Count; i++) {
                if (LogicElementBase.__f_m_id(elements[i]) == a_guid) return i;
            }
            return -1;
        }
    }
}
