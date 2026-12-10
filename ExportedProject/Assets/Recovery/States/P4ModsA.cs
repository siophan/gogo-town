using System;
using System.Collections.Generic;
using System.Text;
using Core.Actors;
using Core.Actors.Actions;
using Core.Actors.Actions.Positions;
using Core.Actors.Actions.Positions.Queue;
using Core.Actors.Modules;
using Core.Common.UIDValidation;
using Core.GameLogic;
using Core.Pooling;
using Core.Utils;
using ActionDefinition = Core.Actors.Modules.ActionsModule.ActionDefinition;
using ActionsC = Core.Actors.Modules.ActionsModule.Component;
using ActionMapC = Core.Actors.Modules.ActionMapModule.Component;
using ActorEventC = Core.Actors.Modules.ActorEventModule.Component;

namespace GGT.Recovery.States {
    // Pass par4, area modsA (Core.Actors.Modules.[A-I]*): the UID validation / dirty-check half of ActionsModule and the
    // debug text of the action, action-map and actor-event components. Translated from the disassembly of
    // GameAssembly.dll (objdis) cross-checked with the annotated ISIL.
    public static class P4ModsA {
        const string AM = "Core.Actors.Modules.ActionsModule";
        const string AD = "Core.Actors.Modules.ActionsModule/ActionDefinition";
        const string AC = "Core.Actors.Modules.ActionsModule/Component";
        const string MAPC = "Core.Actors.Modules.ActionMapModule/Component";
        const string EVC = "Core.Actors.Modules.ActorEventModule/Component";
        const string VALIDATOR = "Core.Common.UIDValidation.IUIDValidator.";

        // ======================= ActionsModule : IUIDValidator =======================
        // Validator 0 = the action definitions, validator 1 = their variable groups (UIDValidatorCount is 2).
        [Restores(AM, VALIDATOR + "UIDSourceCount")]
        public static int ActionsModule_UIDSourceCount(ActionsModule self, int a_validatorIndex) {
            return ActionsModule.__f_m_actions(self).Length;
        }

        [Restores(AM, VALIDATOR + "GetUIDSourceAt")]
        public static IUIDSource ActionsModule_GetUIDSourceAt(ActionsModule self, int a_validatorIndex, int a_index) {
            if (a_validatorIndex == 0) return ActionsModule.__f_m_actions(self)[a_index];
            if (a_validatorIndex == 1) return ActionsModule.__f_m_actions(self)[a_index].VariableGroup;
            throw new IndexOutOfRangeException();
        }

        [Restores(AM, VALIDATOR + "SetUIDSourceAt")]
        public static void ActionsModule_SetUIDSourceAt(ActionsModule self, int a_validatorIndex, int a_index, UID a_uid) {
            if (a_validatorIndex == 0) {
                ActionDefinition definition = ActionsModule.__f_m_actions(self)[a_index];
                ActionDefinition.__f_m_uid(definition) = a_uid; // ActionDefinition.set_ID, inlined by native (m_uid = value)
                ActionsModule.__f_m_actions(self)[a_index] = definition;
                return;
            }
            if (a_validatorIndex == 1) {
                LogicGroup.VariableGroup group = ActionsModule.__f_m_actions(self)[a_index].VariableGroup;
                group.ID = a_uid;
                ActionsModule.__f_m_actions(self)[a_index].VariableGroup = group;
                return;
            }
            throw new IndexOutOfRangeException();
        }

        // ======================= ActionsModule validation =======================
        // Every position reference of every action must resolve against this module's Positions.
        [Restores(AM, "ValidateModule")]
        public static bool ActionsModule_ValidateModule(ActionsModule self, out string a_reason) {
            a_reason = "";
            ActionPosition position = null;
            for (int i = 0; i < ActionsModule.__f_m_actions(self).Length; i++) {
                ActionDefinition definition = ActionsModule.__f_m_actions(self)[i];
                for (int j = 0; j < definition.PositionInfo.Positions.Length; j++) {
                    ActionPositionRef positionRef = definition.PositionInfo.Positions[j];
                    if (!positionRef.TryResolve(self, out position)) {
                        a_reason = string.Format("Invalid position on action {0}, position {1}", i, j);
                        return false;
                    }
                }
            }
            return true;
        }

        // Native compares the UID's two longs in place (the inlined body of UID.IsValid).
        static bool IsValidUid(ref UID a_uid) {
            long[] data = UID.__f_m_data(ref a_uid);
            return data != null && data.Length == 2 && data[0] != 0 && (ulong)data[1] > 0;
        }

        // Gives every action a unique GUID and every position, queue, queue position and variable group a unique UID;
        // true when anything had to be changed.
        [Restores(AM, "CheckIfDirty")]
        public static bool ActionsModule_CheckIfDirty(ActionsModule self) {
            ActionDefinition[] actions = ActionsModule.__f_m_actions(self);
            ValidationHelper.GetGUIDDelegate getGuid = a_index => ActionsModule_CheckIfDirty_b0(self, a_index);
            ValidationHelper.SetGUIDDelegate setGuid = (a_index, a_guid) => ActionsModule_CheckIfDirty_b1(self, a_index, a_guid);
            bool dirty = ValidationHelper.ValidateGUIDS(actions.Length, getGuid, setGuid);
            ValidationHelper.s_UIDScratch.Clear();
            if (self.Positions != null) {
                ActionPosition[] positions = self.Positions;
                ValidationHelper.GetUIDDelegate get = a_index => ActionsModule_CheckIfDirty_b2(self, a_index);
                ValidationHelper.SetUIDDelegate set = (a_index, a_guid) => ActionsModule_CheckIfDirty_b3(self, a_index, a_guid);
                // ValidationHelper.ValidateUIDS(ref s_UIDScratch, length, get, set), inlined by native: written out because
                // that method is still a placeholder.
                int length = positions.Length;
                bool changed = false;
                for (int i = 0; i < length; i++) {
                    UID uid = get(i);
                    if (ValidationHelper.ValidateUID(ref ValidationHelper.s_UIDScratch, ref uid)) {
                        set(i, uid);
                        changed = true;
                    }
                }
                dirty = changed | dirty;
            }
            if (self.Queues != null) {
                ActionQueue[] queues = self.Queues;
                ValidationHelper.GetUIDDelegate get = a_index => ActionsModule_CheckIfDirty_b4(self, a_index);
                ValidationHelper.SetUIDDelegate set = (a_index, a_guid) => ActionsModule_CheckIfDirty_b5(self, a_index, a_guid);
                dirty |= ValidationHelper.ValidateUIDS(queues.Length, get, set);
                for (int i = 0; i < self.Queues.Length; i++) {
                    // <>c__DisplayClass34_0: captures the queue's position array.
                    if (self.Queues[i].Positions == null) continue;
                    ActionQueue.QueuePosition[] queuePositions = self.Queues[i].Positions;
                    int count = queuePositions.Length;
                    ValidationHelper.GetUIDDelegate getPosition = a_index => ActionQueue.QueuePosition.__f_m_uid(queuePositions[a_index]); // <CheckIfDirty>b__6
                    ValidationHelper.SetUIDDelegate setPosition = (a_index, a_guid) => ActionQueue.QueuePosition.__f_m_uid(queuePositions[a_index]) = a_guid; // <CheckIfDirty>b__7
                    if (ValidationHelper.ValidateUIDS(ref ValidationHelper.s_UIDScratch, count, getPosition, setPosition)) {
                        self.Queues[i].Positions = queuePositions;
                        dirty = true;
                    }
                }
            }
            ActionDefinition[] definitions = ActionsModule.__f_m_actions(self);
            for (int i = 0; i < definitions.Length; i++) {
                ActionDefinition definition = definitions[i];
                if (IsValidUid(ref definition.VariableGroup.GUID)) continue;
                LogicGroup.VariableGroup group = definition.VariableGroup;
                group.GUID = UID.Create();
                dirty = true;
            }
            return dirty;
        }

        [Restores(AM, "<CheckIfDirty>b__34_0")]
        public static int ActionsModule_CheckIfDirty_b0(ActionsModule self, int a_index) {
            return ActionsModule.__f_m_actions(self)[a_index].GUID;
        }

        [Restores(AM, "<CheckIfDirty>b__34_1")]
        public static void ActionsModule_CheckIfDirty_b1(ActionsModule self, int a_index, int a_guid) {
            ActionsModule.__f_m_actions(self)[a_index].GUID = a_guid;
        }

        [Restores(AM, "<CheckIfDirty>b__34_2")]
        public static UID ActionsModule_CheckIfDirty_b2(ActionsModule self, int a_index) {
            return ActionPosition.__f_m_uid(self.Positions[a_index]);
        }

        [Restores(AM, "<CheckIfDirty>b__34_3")]
        public static void ActionsModule_CheckIfDirty_b3(ActionsModule self, int a_index, UID a_guid) {
            ActionPosition.__f_m_uid(self.Positions[a_index]) = a_guid;
        }

        [Restores(AM, "<CheckIfDirty>b__34_4")]
        public static UID ActionsModule_CheckIfDirty_b4(ActionsModule self, int a_index) {
            return self.Queues[a_index].UID;
        }

        [Restores(AM, "<CheckIfDirty>b__34_5")]
        public static void ActionsModule_CheckIfDirty_b5(ActionsModule self, int a_index, UID a_guid) {
            self.Queues[a_index].UID = a_guid;
        }

        // ======================= ActionsModule.ActionDefinition =======================
        [Restores(AD, "get_DebugName")]
        public static string ActionDefinition_get_DebugName(ActionDefinition self) {
            switch (self.Mode) {
                case ActionDefinition.EMode.Action:
                    return self.Action != null ? self.Action.name : "Null Action";
                case ActionDefinition.EMode.VariableGroup:
                    return self.VariableGroup.Group != null ? self.VariableGroup.Group.name : "Null Variable Group";
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }

        // ======================= ActionsModule.Component =======================
        [Restores(AC, "ToString")]
        public static string ActionsC_ToString(ref ActionsC self) {
            if (ActionsModule.__f_m_actions(self.Source).Length == 0) return "[ActionsModule] No Actions";
            using (StringBuilderPool.Get(out StringBuilder builder)) {
                // Native formats the action array itself into {0} (not its length).
                builder.Append(string.Format("[ActionsModule] {0} actions: ", (object)ActionsModule.__f_m_actions(self.Source)));
                ActionDefinition[] actions = ActionsModule.__f_m_actions(self.Source);
                for (int i = 0; i < actions.Length; i++) {
                    builder.Append(actions[i].DebugName).Append(", ");
                }
                builder.Length -= 2;
                return builder.ToString();
            }
        }

        [Restores(AC, "GetDebugInfo")]
        public static void ActionsC_GetDebugInfo(ref ActionsC self, ref StringBuilder a_builder) {
            if (self.CurrentActiveActors != null && self.CurrentActiveActors.Count > 0) {
                a_builder.AppendLine("Current Active Actors: " + string.Join<int>(", ", self.CurrentActiveActors));
            }
            self.Map.GetDebugInfo(ref a_builder);
        }

        // ======================= ActionMapModule.Component =======================
        [Restores(MAPC, "GetDebugInfo")]
        public static void ActionMapC_GetDebugInfo(ref ActionMapC self, ref StringBuilder a_builder) {
            PotentialAction.Collection temp = null;
            ActionMap activeMap = ActionMapC.__f_m_activeActionMapInfo(ref self).Map;
            string mapName = activeMap != null ? ActionMapC.__f_m_activeActionMapInfo(ref self).Map.name : "null";
            if (ActionMapC.__f_m_actionMapInfo(ref self) != null) {
                a_builder.Append(string.Format("<b>Map:</b> {0} actions count:{1}", mapName, ActionMapC.__f_m_actionMapInfo(ref self).Count))
                    .AppendLine((self.Activated ? "(Activated)" : "") ?? "");
            }
            if (ActionMapModule.TryGetTemp(self.ActorId, out temp) // approx: inlined ActionMapModule.TryGetTemp(int, out Collection) (TEMP.TryGetValue)
                && temp != null
                && temp.Count > 0) { // approx: inlined PotentialAction.Collection.get_Count (m_list.Count)
                a_builder.AppendLine("<b>Temp</b>");
                for (int i = 0; i < temp.Count; i++) { // approx: inlined PotentialAction.Collection.get_Count
                    PotentialAction action = temp[i]; // approx: inlined PotentialAction.Collection.get_Item (m_list[i])
                    StringBuilder builder = a_builder;
                    object ownerId = action.OwnerId;
                    builder.AppendLine(string.Format("► ({0}) {1}", ownerId, action.GetDebugName(true)));
                }
            }
        }

        // ======================= ActorEventModule.Component =======================
        [Restores(EVC, "GetDebugInfo")]
        public static void ActorEventC_GetDebugInfo(ref ActorEventC self, ref StringBuilder a_builder) {
            foreach (ActorEventSO.Instance instance in self.Events) {
                StringBuilder builder = a_builder;
                string eventName = instance.eventRef.name; // approx: inlined ActorEventSO.Instance.get_eventRef ((ActorEventSO)m_source)
                object time = instance.Data.Time; // approx: inlined ActorEventSO.Instance.get_Data (m_data as InstanceData)
                builder.Append(string.Format("Current Action: {0} : {1}", eventName, time));
            }
            foreach (ActorEventSO.Instance instance in self.QueuedEvents) {
                StringBuilder builder = a_builder;
                string eventName = instance.eventRef.name; // approx: inlined ActorEventSO.Instance.get_eventRef ((ActorEventSO)m_source)
                object time = instance.Data.Time; // approx: inlined ActorEventSO.Instance.get_Data (m_data as InstanceData)
                builder.Append(string.Format("Queued Action: {0} : {1}", eventName, time));
            }
        }
    }
}
