using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Core.Actors.Actions;
using Core.Actors.Actions.Positions;
using Core.Actors.Actions.Positions.Queue;
using Core.Actors.Actions.Scheduling;
using Core.Actors.Components;
using Core.Actors.Modules;
using Core.Common;
using Core.Common.Data;
using Core.GameLogic;
using Core.Pooling;
using Core.Stats;
using Core.Utils;
using UnityEngine;

namespace GGT.Recovery.States {
    // Core.Actors.Actions.*: debug names / ToString / debug dumps of the action area, translated from native code
    // (objdump + ISIL). Native really contains these (tourist debug file, clipboard dump); nothing is added.
    public static class P4ActionsB {
        const string ALINK = "Core.Actors.Actions.ActionLink";
        const string APRIO = "Core.Actors.Actions.ActionPriority";
        const string APOSITION = "Core.Actors.Actions.Positions.ActionPosition";
        const string APMAP = "Core.Actors.Actions.Positions.ActionPositionMap";
        const string AQ = "Core.Actors.Actions.Positions.Queue.ActionQueue";
        const string PA = "Core.Actors.Actions.PotentialAction";
        const string PAC = "Core.Actors.Actions.PotentialAction/Collection";
        const string SERACT = "Core.Actors.Actions.SerializedAction";
        const string TS_INST = "Core.Actors.Actions.Scheduling.TouristScheduleManager/Instance";
        const string TSORT = "Core.Actors.Actions.Scheduling.TouristSorter";

        // ================================================================ ActionLink

        [Restores(ALINK, "get_DebugName")]
        public static string ActionLink_get_DebugName(ref ActionLink self) {
            string maps = "";
            if (self.RequiredActionMaps != null && self.RequiredActionMaps.Length != 0) {
                maps = "RequiredActionMaps: ";
                ActionMap[] required = self.RequiredActionMaps;
                for (int i = 0; i < required.Length; i++) maps = maps + required[i].name + ",";
            }
            return string.Format("{0}:{1} ({2},{3}) - {4}", self.OwnerId, self.ActionGUID, self.Index, self.ActionIndex, maps);
        }

        // ================================================================ ActionPriority

        // {2}: inlined Ref.DebugName (reads Ref.Name)
        [Restores(APRIO, "ToString")]
        public static string ActionPriority_ToString(ref ActionPriority self) =>
            string.Format("{0} - {1} ({2})", self.SortMode, ActionPriority.__f_Priority(ref self), ActionPriority.__f_BasePriority(ref self).Name);

        // ================================================================ ActionPosition

        [Restores(APOSITION, "ToString")]
        public static string ActionPosition_ToString(ActionPosition self) {
            switch (self.PositionType) {
                case ActionPosition.EPositionType.Cell:
                    return string.Format("Cell @ {0}",
                        new Vector2((float)self.CellOffset.x + self.LocalOffset.x, (float)self.CellOffset.y + self.LocalOffset.y));
                case ActionPosition.EPositionType.Radius:
                    return string.Format("Radius Between {0} and {1} @ {2}", self.Range.x, self.Range.y,
                        new Vector2((float)self.CellOffset.x + self.LocalOffset.x, (float)self.CellOffset.y + self.LocalOffset.y));
                case ActionPosition.EPositionType.Forward:
                    return string.Format("Forward @ {0} @ {1} Units",
                        new Vector2((float)self.CellOffset.x + self.LocalOffset.x, (float)self.CellOffset.y + self.LocalOffset.y),
                        self.Distance);
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }

        // ================================================================ ActionPositionMap

        // One block per active position: its UID, then "► " and the potential actor ids.
        [Restores(APMAP, "GetDebugInfo")]
        public static void ActionPositionMap_GetDebugInfo(ref ActionPositionMap self, ref StringBuilder a_builder) {
            if (self.ActivePositions == null) return;
            foreach (KeyValuePair<UID, ActivePosition> pair in self.ActivePositions) {
                ActivePosition position = pair.Value;
                a_builder.AppendLine(pair.Key.ToString());
                a_builder.Append("► ");
                // inlined ActivePosition.PotentialActorIds (the keys of m_potentialActorIds)
                foreach (int actorId in (IEnumerable<int>)ActivePosition.__f_m_potentialActorIds(ref position).Keys) {
                    a_builder.Append(actorId).Append(", ");
                }
                a_builder.Length -= 2;
                a_builder.AppendLine("");
            }
        }

        // ================================================================ ActionQueue

        [Restores(AQ, "ToString")]
        public static string ActionQueue_ToString(ref ActionQueue self) {
            if (self.Positions == null || self.Positions.Length == 0) return "Empty Queue";
            return string.Format("{0} Position Queue From {1}", self.Positions.Length, self.Positions[0].Position);
        }

        // ================================================================ SerializedAction

        [Restores(SERACT, "ToString")]
        public static string SerializedAction_ToString(ref SerializedAction self) {
            if (!self.TryResolveVariableGroup(out LogicGroup.VariableGroup group)) {
                string archetype = self.Archetype != null ? self.Archetype.m_threadSafeName : "No Archetype";
                return string.Format("{0} O:{1}, G:{2}, VG:{3}", archetype, self.OwnerId, self.SourceGUID, self.VariableGroupUID);
            }
            string archetypeName = self.Archetype != null ? self.Archetype.m_threadSafeName : "No Archetype";
            return string.Format("{0} O:{1}, {2}", archetypeName, self.OwnerId, group.Group.m_threadSafeName);
        }

        // ================================================================ PotentialAction

        // native: the history is looked up only when the agent has NO schedule component (so on a default component):
        // the text is "No History" in practice. Kept as it is.
        [Restores(PA, "ToString")]
        public static string PotentialAction_ToString(PotentialAction self) {
            string history = "No History";
            if (!ScheduleModule.Component.Components.TryGet(self.AgentId, out ScheduleModule.Component scheduleC)
                && scheduleC.TryGetHistory(self.OwnerId, self.SourceGUID, out ScheduleModule.Component.HistoryInfo info)) {
                history = string.Format("History: {0} @ {1}", info.State, info.CompletionTimeInMinutes);
            }
            object[] args = new object[9];
            args[0] = self.AgentId;
            args[1] = self.OwnerId;
            args[2] = PotentialAction.__bf_Weight(self);
            args[3] = PotentialAction.__bf_WeightNoDistance(self);
            args[4] = PotentialAction.__f_m_desireWeight(self);
            args[5] = PotentialAction.__f_m_distance(self);
            args[6] = PotentialAction.__bf_PositionDesire(self);
            args[7] = history;
            args[8] = self.GetDebugName(true);
            return string.Format("A:{0} O:{1} W:{2} NDW:{3} DW:{4} D:{5} PosDes:{6} H:'{7}' Logic:{8}", args);
        }

        // Debug variant of CalculateDesireWeight: stat values / weights come from the given tables.
        [Restores(PA, "DEBUG_SetDesireWeight")]
        public static void PotentialAction_DEBUG_SetDesireWeight(PotentialAction self, Dictionary<StatType, int> a_statValues,
            Dictionary<StatType, float> a_statWeights, int a_cap) {
            float total = 0f;
            foreach (StatValueCollection.ApplyValue apply in PotentialAction.__f_m_onCompleteStats(self)) {
                int value = a_statValues.GetValueOrDefault(apply.Stat);
                float weight = a_statWeights.GetValueOrDefault(apply.Stat, 1f);
                // inlined TouristSorter.GetNormalizedStat(value, a_cap, weight)
                int weighted = Mathf.FloorToInt((float)value * weight);
                if (weighted < 0) weighted = 0;
                else if (weighted > a_cap) weighted = a_cap;
                float normalised = (float)weighted / (float)a_cap;
                total += (3f - (normalised + normalised)) * (normalised * normalised);
            }
            PotentialAction.__f_m_desireWeight(self) = total;
            self.OnWeightSet(); // approx: inlined OnWeightSet (same statements as the restored method)
        }

        [Restores(PAC, "PrintToClipboard")]
        public static void PotentialActionCollection_PrintToClipboard(PotentialAction.Collection self) {
            StringBuilder builder = new StringBuilder();
            builder.AppendLine("Source\tOwnerId\tPriority\tStats\tDistance");
            foreach (PotentialAction action in PotentialAction.Collection.__f_m_list(self)) {
                object[] args = new object[5];
                args[0] = action.SourceGUID;
                args[1] = action.OwnerId;
                // inlined PotentialAction.Priority: m_overridePriority.GetOrElse(m_calculatedPriority)
                ref OverrideValue<int> overridePriority = ref PotentialAction.__f_m_overridePriority(action);
                args[2] = overridePriority.Override
                    ? OverrideValue<int>.__f_m_value(ref overridePriority)
                    : PotentialAction.__f_m_calculatedPriority(action);
                args[3] = PotentialAction.__f_m_statValues(action);
                args[4] = PotentialAction.__f_m_distance(action);
                builder.AppendLine(string.Format("{0}\t{1}\t{2}\t{3}\t{4}", args));
            }
            GUIUtility.systemCopyBuffer = builder.ToString();
        }

        // ================================================================ TouristScheduleManager.Instance

        // Appends the choice to <persistentDataPath>/touristdata.txt. Only called when the manager asset has WriteDebugData
        // set (it is off in the shipped data). Translated as it is: Application.persistentDataPath and Time.frameCount are
        // read directly, as native does.
        [Restores(TS_INST, "Write")]
        public static void TouristInstance_Write(int a_actorId, int a_chosenIndex, float a_distanceBlendValue, PotentialAction.Collection a_pool) {
            using (StreamWriter writer = new StreamWriter(Path.Combine(Application.persistentDataPath, "touristdata.txt"), true)) {
                object[] args = new object[4];
                args[0] = a_actorId;
                args[1] = PotentialAction.Collection.__f_m_list(a_pool).Count;
                args[2] = Time.frameCount;
                args[3] = a_distanceBlendValue;
                writer.WriteLine(string.Format("{0} x {1} @ {2} - Blend Value: {3}", args));
                for (int i = 0; i < PotentialAction.Collection.__f_m_list(a_pool).Count; i++) {
                    PotentialAction action = PotentialAction.Collection.__f_m_list(a_pool)[i];
                    string[] parts = new string[5];
                    parts[0] = a_chosenIndex == i ? "*" : "-";
                    parts[1] = " ";
                    parts[2] = action.ToString();
                    parts[3] = " ";
                    parts[4] = a_chosenIndex == i ? "*" : "";
                    writer.WriteLine(string.Concat(parts));
                }
                writer.WriteLine();
                writer.WriteLine();
            }
        }

        // ================================================================ TouristSorter

        // Debug variant of Sort: stat values / weights come from the given tables instead of the actor.
        [Restores(TSORT, "DEBUG_Set")]
        public static void TouristSorter_DEBUG_Set(TouristSorter self, int a_targetId, Dictionary<StatType, int> a_statValues,
            Dictionary<StatType, float> a_statWeights, float a_distanceRelevance, ref PotentialAction.Collection a_actions,
            ref List<int> a_sortOrder) {
            self.Clear();
            TouristSorter.__f_m_distanceBlend(self) = a_distanceRelevance;
            TouristSorter.__f_m_actorId(self) = a_targetId;
            self.CollateStatCaps();
            self.Normalize(a_statValues, a_statWeights, ref TouristSorter.__f_m_statWeights(self));
            // inlined Collection.Sort(comparison)
            PotentialAction.Collection.__f_m_list(a_actions).Sort(new Comparison<PotentialAction>(self.SortPotentialActions));
            self.GenerateSortOrder(ref a_actions, ref a_sortOrder);
        }

        [Restores(TSORT, "GetWeightDisplay")]
        public static string TouristSorter_GetWeightDisplay(TouristSorter self, PotentialAction a_action, bool a_verbose) {
            // inlined a_action.GetWeight(m_distanceBlend)
            float weightNoDistance = PotentialAction.__bf_WeightNoDistance(a_action);
            float weight = (PotentialAction.__bf_Weight(a_action) - weightNoDistance) * Mathf.Clamp01(TouristSorter.__f_m_distanceBlend(self))
                           + weightNoDistance;
            // inlined CalculateDistanceFalloff(distance, 0f, 0.8f)
            float falloff = 1f / (Mathf.Pow((float)PotentialAction.__f_m_distance(a_action), 0.8f) + 1f);
            if (!a_verbose) {
                object[] args = new object[4];
                args[0] = weight;
                args[1] = PotentialAction.__f_m_distance(a_action);
                args[2] = falloff;
                args[3] = weight * falloff;
                return string.Format("W:{0:.00}, D:{1:.00} ({2:.00}) = {3:.00}", args);
            }
            using (StringBuilderPool.Get(out StringBuilder builder)) {
                builder.AppendLine(string.Format("<b>Weight:</b> {0}", weight));
                builder.AppendLine(string.Format("<b>Distance:</b> {0:0.00} ({1:0.00})", PotentialAction.__f_m_distance(a_action), falloff));
                foreach (StatValueCollection.ApplyValue apply in PotentialAction.__f_m_onCompleteStats(a_action)) {
                    int amount = 0;
                    if (apply.Amount.TryResolve(out DataSourceValue<int>.Data data, false)) amount = data.Value;
                    builder.AppendLine(string.Format("<b>Apply {0}</b>: {1}", apply.Stat.name, amount));
                }
                return builder.ToString();
            }
        }
    }
}
