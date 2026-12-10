using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.ActionStage;
using Core.Actors.Actions;
using Core.Actors.Actions.Scheduling;
using Core.Actors.Modules;
using Core.Actors.Treasure;
using Core.Actors.Types;
using Core.Assets;
using Core.Calendar;
using Core.Commands;
using Core.Common.UIDValidation;
using Core.GameLogic;
using Core.Managers;
using Core.Serialization;
using Core.Utils;
using Unity.Profiling;

namespace GGT.Recovery.States {
    // Commands A..L (part 1): CMD_ActionStageRequest, plus Core.AI.ScheduleSorting and StandaloneActionSO.
    // Translated from the annotated ISIL + Ghidra pseudocode of GameAssembly.dll.
    public static class RestoredCmdsA1 {
        const string ASR = "Core.Commands.CMD_ActionStageRequest";
        const string SORT = "Core.AI.ScheduleSorting";
        const string SA = "Core.GameLogic.StandaloneActionSO";

        // ---------------- CMD_ActionStageRequest (MsgType 69) ----------------

        [Restores(ASR, "Run")]
        public static void ActionStageRequest_Run(int a_playerId, ActionStageActorType a_type) {
            using (CommandPool<CMD_ActionStageRequest>.Get(a_playerId, out CMD_ActionStageRequest command)) {
                command.StageType = a_type;
                command.Execute();
            }
        }

        [Restores(ASR, "SerializeInternal")]
        public static void ActionStageRequest_SerializeInternal(CMD_ActionStageRequest self, ref SerializerNetworkWrite a_writer) =>
            BinaryExtensions.WriteSO(a_writer.BinaryWriter, self.StageType);

        // BinaryExtensions.ReadSO<ActionStageActorType> inlined: ReadInt32 then AssetManager.GetSOByNetworkIndex(index, null).
        [Restores(ASR, "DeserializeMessageInternal")]
        public static void ActionStageRequest_DeserializeMessageInternal(CMD_ActionStageRequest self, ref SerializerNetworkRead a_reader) {
            int index = a_reader.BinaryReader.ReadInt32();
            self.StageType = SingletonManager<AssetManager>.Instance.GetSOByNetworkIndex<ActionStageActorType>(index, null);
        }

        [Restores(ASR, "ValidateInternal")]
        public static bool ActionStageRequest_ValidateInternal(CMD_ActionStageRequest self) => self.StageType != null;

        [Restores(ASR, "CanExecute")]
        public static bool ActionStageRequest_CanExecute(CMD_ActionStageRequest self) => self.StageType.CanPerform(self.PlayerId);

        [Restores(ASR, "ExecuteInternal")]
        public static void ActionStageRequest_ExecuteInternal(CMD_ActionStageRequest self) =>
            ActionStageHelper.SpawnStage(self.PlayerId, self.StageType);

        [Restores(ASR, ".ctor")]
        public static void ActionStageRequest_Ctor(CMD_ActionStageRequest self) { }

        // ---------------- Core.AI.ScheduleSorting ----------------

        [Restores(SORT, ".cctor")]
        public static void ScheduleSorting_Cctor() {
            Core.AI.ScheduleSorting.__f_s_sortMarker1() = new ProfilerMarker("Sorting: Stats");
            Core.AI.ScheduleSorting.__f_s_sortMarker2() = new ProfilerMarker("Sorting: Schedule");
        }

        // Priority (inlined getter: override or calculated) descending; HIGH sort mode first; then stat value descending,
        // then (unless the agent's schedule ignores distance) valid distance first and nearer first.
        [Restores(SORT, "BasicSort")]
        public static int ScheduleSorting_BasicSort(PotentialAction a_A, PotentialAction a_B) {
            int priorityB = PotentialAction.__f_m_overridePriority(a_B).GetOrElse(PotentialAction.__f_m_calculatedPriority(a_B));
            int priorityA = PotentialAction.__f_m_overridePriority(a_A).GetOrElse(PotentialAction.__f_m_calculatedPriority(a_A));
            int priority = priorityB.CompareTo(priorityA);
            if (a_A.SortMode == PotentialAction.PrioritySortMode.HIGH || a_B.SortMode == PotentialAction.PrioritySortMode.HIGH) {
                if (a_A.SortMode == a_B.SortMode) return priority;
                return a_A.SortMode == PotentialAction.PrioritySortMode.HIGH ? -1 : 1;
            }
            using (Core.AI.ScheduleSorting.__f_s_sortMarker1().Auto()) {
                float statA = PotentialAction.__f_m_statValues(a_A);
                float statB = PotentialAction.__f_m_statValues(a_B);
                if (Math.Abs(statA - statB) > UnityEngine.Mathf.Epsilon) return statB.CompareTo(statA);
            }
            if (priority != 0) return priority;
            using (Core.AI.ScheduleSorting.__f_s_sortMarker2().Auto()) {
                if (ScheduleModule.Component.Components.TryGet(a_A.AgentId, out ScheduleModule.Component scheduleC)
                    && ScheduleModule.__f_m_ignoreDistance(scheduleC.Source)) {
                    return 0;
                }
            }
            if (PotentialAction.__f_m_isValidDistance(a_A) != PotentialAction.__f_m_isValidDistance(a_B)) return PotentialAction.__f_m_isValidDistance(a_A) ? -1 : 1;
            return PotentialAction.__f_m_distance(a_A).CompareTo(PotentialAction.__f_m_distance(a_B));
        }

        // ---------------- Core.GameLogic.StandaloneActionSO ----------------

        [Restores(SA, "GetUIDSourceAt")]
        public static IUIDSource StandaloneAction_GetUIDSourceAt(StandaloneActionSO self, int a_validatorIndex, int a_index) {
            if (a_index == 0) return self.Logic;
            if (a_index == 1) return self.Logic.VariableGroup;
            throw new IndexOutOfRangeException();
        }

        [Restores(SA, "SetUIDSourceAt")]
        public static void StandaloneAction_SetUIDSourceAt(StandaloneActionSO self, int a_validatorIndex, int a_index, UID a_uid) {
            if (a_index == 0) {
                ActionsModule.ActionDefinition.__f_m_uid(self.Logic) = a_uid;
                return;
            }
            if (a_index == 1) {
                self.Logic.VariableGroup.ID = a_uid;
                return;
            }
            throw new IndexOutOfRangeException();
        }

        [Restores(SA, "TryGetActionDefinition")]
        public static bool StandaloneAction_TryGetActionDefinition(StandaloneActionSO self, int a_id, out ActionsModule.ActionDefinition a_definition) {
            a_definition = null;
            if (self.Logic.GUID != a_id) return false;
            a_definition = self.Logic;
            return true;
        }

        [Restores(SA, "GetActionDefinitions")]
        public static void StandaloneAction_GetActionDefinitions(StandaloneActionSO self, ref List<ActionsModule.ActionDefinition> a_definitions) =>
            a_definitions.Add(self.Logic);

        [Restores(SA, "TryExecuteFirst")]
        public static bool StandaloneAction_TryExecuteFirst(StandaloneActionSO self, int a_actorId, int a_ownerId, CalendarTime a_time,
            ref ScheduleModule.Component a_scheduleC, ref ActionMapModule.Component a_actionMapC,
            bool a_checkSuccessCooldown, bool a_checkFailureCooldown) {
            // ActorManager.TryGetActor inlined.
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_ownerId, out Actor owner)) return false;
            if (SingletonManager<ActorManager>.Instance.IsAwaitingDestruction(a_ownerId)) return false;
            ActorType type = Actor.__f_m_actorType(owner);
            if (type != null && (type is ItemActorType || type is TreasureActorType) && Actor.__f_m_parentId(owner) > 0) return false;
            if (!DisabledActors.CanProcessActions(a_ownerId, false)) return false;
            using (ThreadSafeListPool<ActionsModule.ActionDefinition>.Get(out List<ActionsModule.ActionDefinition> definitions)) {
                definitions.Add(self.Logic);
                foreach (ActionsModule.ActionDefinition definition in definitions) {
                    if (ScheduleSystemUtils.TryExecuteFirstAction(a_actorId, a_ownerId, definition, a_time, ref a_scheduleC, ref a_actionMapC,
                            a_checkSuccessCooldown, a_checkFailureCooldown)) {
                        return true;
                    }
                }
            }
            return false;
        }

        [Restores(SA, ".ctor")]
        public static void StandaloneAction_Ctor(StandaloneActionSO self) { }
    }
}
