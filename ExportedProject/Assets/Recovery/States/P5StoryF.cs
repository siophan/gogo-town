using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using Core.Actors.Actions.Scheduling;
using Core.AI;
using Core.Items;
using Core.Sim;
using Core.Level;
using Core.Reactions;
using Core.Common.UIDValidation;
using Core.Bags;
using Core.Common;
using Core.NPC;
using Core.Tools.Extensions;
using Core.Trader;
using Core.Story;
using Core.Story.Elements.Triggers;
using Core.Transitions.Subways;
using Core.Utils;
using UnityEngine;
using Unity.Profiling;

namespace GGT.Recovery.States {
    // par5 "story" area, part F: Core.AI.SchedulePerformance ([Conditional("LOGGING")] timing recorder, gated by RecordTimings),
    // ItemStorage`1 static ctor, StoryDebugWindow field initialisers.
    // Translated from isil-annotated/<Type>.txt.
    public static class P5StoryF {
        const string PERF = "Core.AI.SchedulePerformance";

        [Restores(PERF, ".cctor", IsStatic = true)]
        public static void Perf_cctor() {
            SchedulePerformance.TickTimings = new Dictionary<IScheduleManagerInstance, List<SchedulePerformance.Timing>>();
            SchedulePerformance.ActionTimings = new Dictionary<IScheduleManagerInstance, Dictionary<int, List<SchedulePerformance.Timing>>>();
            SchedulePerformance.GenericTiming = new Dictionary<int, List<SchedulePerformance.Timing>>();
            SchedulePerformance.TrackedManagers = new HashSet<IScheduleManagerInstance>();
            SchedulePerformance.TrackedActors = new HashSet<int>();
            SchedulePerformance.Timer = new Stopwatch();
            SchedulePerformance.TimingBuilder = new StringBuilder();
        }

        [Restores(PERF + "/Timing", ".ctor")]
        public static void Timing_ctor(ref SchedulePerformance.Timing self, long a_time, string a_details) {
            self.Duration = a_time;
            self.Frame = SimThreadSafeVars.FrameCount;
            self.Details = a_details;
        }

        [Restores(PERF, "TryStartTiming", IsStatic = true)]
        public static void Perf_TryStartTiming() {
            if (!SchedulePerformance.RecordTimings) return;
            SchedulePerformance.Timer.Restart();
            SchedulePerformance.TimingBuilder.Length = 0;
        }

        [Restores(PERF, "AddTimingLog", IsStatic = true)]
        public static void Perf_AddTimingLog(string a_value) {
            SchedulePerformance.TimingBuilder.AppendLine(a_value);
        }

        [Restores(PERF, "AddTickTiming", IsStatic = true)]
        public static void Perf_AddTickTiming(IScheduleManagerInstance a_manager) {
            if (!SchedulePerformance.RecordTimings) return;
            SchedulePerformance.Timer.Stop();
            SchedulePerformance.TrackedManagers.Add(a_manager);
            SchedulePerformance.TickTimings.TryAdd(a_manager, new List<SchedulePerformance.Timing>());
            SchedulePerformance.TickTimings[a_manager].Add(new SchedulePerformance.Timing(SchedulePerformance.Timer.ElapsedMilliseconds, SchedulePerformance.TimingBuilder.ToString()));
            if (SchedulePerformance.TickTimings[a_manager].Count > 100) SchedulePerformance.TickTimings[a_manager].RemoveAt(0);
        }

        [Restores(PERF, "AddActionTiming", IsStatic = true)]
        public static void Perf_AddActionTiming(IScheduleManagerInstance a_manager, int a_actorId) {
            if (!SchedulePerformance.RecordTimings) return;
            SchedulePerformance.Timer.Stop();
            SchedulePerformance.TrackedManagers.Add(a_manager);
            SchedulePerformance.TrackedActors.Add(a_actorId);
            SchedulePerformance.ActionTimings.TryAdd(a_manager, new Dictionary<int, List<SchedulePerformance.Timing>>());
            SchedulePerformance.ActionTimings[a_manager].TryAdd(a_actorId, new List<SchedulePerformance.Timing>());
            SchedulePerformance.ActionTimings[a_manager][a_actorId].Add(new SchedulePerformance.Timing(SchedulePerformance.Timer.ElapsedMilliseconds, SchedulePerformance.TimingBuilder.ToString()));
            if (SchedulePerformance.ActionTimings[a_manager][a_actorId].Count > 100) SchedulePerformance.ActionTimings[a_manager][a_actorId].RemoveAt(0);
        }

        [Restores(PERF, "AddGenericTiming", IsStatic = true)]
        public static void Perf_AddGenericTiming(int a_actorId) {
            if (!SchedulePerformance.RecordTimings) return;
            SchedulePerformance.Timer.Stop();
            SchedulePerformance.TrackedActors.Add(a_actorId);
            SchedulePerformance.GenericTiming.TryAdd(a_actorId, new List<SchedulePerformance.Timing>());
            SchedulePerformance.GenericTiming[a_actorId].Add(new SchedulePerformance.Timing(SchedulePerformance.Timer.ElapsedMilliseconds, SchedulePerformance.TimingBuilder.ToString()));
            if (SchedulePerformance.GenericTiming[a_actorId].Count > 100) SchedulePerformance.GenericTiming[a_actorId].RemoveAt(0);
        }

        // ================================================================ ItemStorage`1

        [Restores("Core.Items.ItemStorage`1", ".cctor", IsStatic = true)]
        public static void ItemStorage_cctor<T>() {
            ItemStorage<T>.__f_s_canAddMarker() = new ProfilerMarker("ItemStorage: CanAdd");
        }

        // ================================================================ StoryDebugWindow

        [Restores("Core.Story.StoryDebugWindow", ".ctor")]
        public static void StoryDebugWindow_ctor(StoryDebugWindow self) {
            StoryDebugWindow.__f_m_itemHeight(self) = 25f;
            StoryDebugWindow.__f_m_columnWidth(self) = 400f;
            StoryDebugWindow.__f_m_storyExecutors(self) = new List<StoryExecutor>();
            StoryDebugWindow.__f_m_cache(self) = new List<Story>();
        }
        // ================================================================ ReactionsModule : IUIDValidator

        [Restores("Core.Reactions.ReactionsModule", "UIDSourceCount")]
        public static int Reactions_UIDSourceCount(ReactionsModule self, int a_validatorIndex) {
            if (self.Reactions == null) return 0;
            return self.Reactions.Length;
        }

        [Restores("Core.Reactions.ReactionsModule", "GetUIDSourceAt")]
        public static IUIDSource Reactions_GetUIDSourceAt(ReactionsModule self, int a_validatorIndex, int a_index) {
            return self.Reactions[a_index];
        }

        [Restores("Core.Reactions.ReactionsModule", "SetUIDSourceAt")]
        public static void Reactions_SetUIDSourceAt(ReactionsModule self, int a_validatorIndex, int a_index, UID a_uid) {
            ReactionSO.Ref reaction = self.Reactions[a_index];
            ReactionSO.Ref.__f_m_id(ref reaction) = a_uid; // inlined Ref.set_ID
            self.Reactions[a_index] = reaction;
        }

        // ================================================================ SubwayLineDef

        [Restores("Core.Transitions.Subways.SubwayLineDef", "OnBeforeSerializeInternal")]
        public static void SubwayLineDef_OnBeforeSerializeInternal(SubwayLineDef self, bool a_isNewOrDupe) {
            bool isPlaying = Application.isPlaying; // native only evaluates the property (editor-only body stripped)
        }

        // ================================================================ StoryElement_Trigger_*.ElementEditorDescription

        const string TRIG = "Core.Story.Elements.Triggers.StoryElement_Trigger_";

        [Restores(TRIG + "HideShowActor", "get_ElementEditorDescription")]
        public static string HideShowActor_get_ElementEditorDescription(StoryElement_Trigger_HideShowActor self) {
            string action = StoryElement_Trigger_HideShowActor.__f_m_enable(self) ? "Enable" : "Disable";
            LevelData.LevelRef[] targets = StoryElement_Trigger_HideShowActor.__f_m_targetStoryActor(self);
            object target;
            if (targets.Length == 0) target = "NONE";
            else if (targets.Length > 1) target = targets.Length.ToString() + " Actors";
            else target = targets[0];
            return string.Format("{0} {1}", action, target);
        }

        [Restores(TRIG + "InjectStoryDialogue", "get_ElementEditorDescription")]
        public static string InjectStoryDialogue_get_ElementEditorDescription(StoryElement_Trigger_InjectStoryDialogue self) {
            string[] parts = new string[6];
            parts[0] = "Inject ";
            parts[1] = StoryElement_Trigger_InjectStoryDialogue.__f_m_dialogue(self) != null ? StoryElement_Trigger_InjectStoryDialogue.__f_m_dialogue(self).name : "---";
            parts[2] = " into ";
            parts[3] = StoryElement_Trigger_InjectStoryDialogue.__f_m_targetActor(self) != null ? StoryElement_Trigger_InjectStoryDialogue.__f_m_targetActor(self).name : "---";
            parts[4] = " ";
            parts[5] = StoryElement_Trigger_InjectStoryDialogue.__f_m_waitForComplete(self) ? " & wait" : "";
            return string.Concat(parts);
        }

        [Restores(TRIG + "SetActorActivated", "get_ElementEditorDescription")]
        public static string SetActorActivated_get_ElementEditorDescription(StoryElement_Trigger_SetActorActivated self) {
            return string.Format("{0} ActorComponent on {1}",
                StoryElement_Trigger_SetActorActivated.__f_m_setActive(self) ? "Enable" : "Disable",
                StoryElement_Trigger_SetActorActivated.__f_m_targetStoryActor(self));
        }

        [Restores(TRIG + "SetTutorialStateModule", "get_ElementEditorDescription")]
        public static string SetTutorialStateModule_get_ElementEditorDescription(StoryElement_Trigger_SetTutorialStateModule self) {
            return string.Format("Tutorial State [{0}] on {1}",
                StoryElement_Trigger_SetTutorialStateModule.__f_m_state(self).ToString(),
                StoryElement_Trigger_SetTutorialStateModule.__f_m_targetStoryActor(self));
        }

        [Restores(TRIG + "Story", "get_ElementEditorDescription")]
        public static string Story_get_ElementEditorDescription(StoryElement_Trigger_Story self) {
            string name = StoryElement_Trigger_Story.__f_m_story(self) != null ? StoryElement_Trigger_Story.__f_m_story(self).name : "---";
            return name + " " + (StoryElement_Trigger_Story.__f_m_waitForComplete(self) ? " & wait" : "");
        }

        [Restores(TRIG + "Todo", "get_ElementEditorDescription")]
        public static string Todo_get_ElementEditorDescription(StoryElement_Trigger_Todo self) {
            string name = StoryElement_Trigger_Todo.__f_m_todoList(self) != null ? StoryElement_Trigger_Todo.__f_m_todoList(self).name : "";
            return name + (StoryElement_Trigger_Todo.__f_m_waitForComplete(self) ? " and wait" : "");
        }
        // ================================================================ ToString

        [Restores("Core.NPC.NPCDefSO", "ToString")]
        public static string NPCDefSO_ToString(NPCDefSO self) {
            string name = self.m_threadSafeName;
            return name != null ? name : "";
        }

        [Restores("Core.Story.StoryExecutor", "ToString")]
        public static string StoryExecutor_ToString(StoryExecutor self) {
            return string.Format("({0}) {1}", self.TargetActor, self.Target.name);
        }

        [Restores("Core.Story.StoryElementBase", "ToString")]
        public static string StoryElementBase_ToString(StoryElementBase self) {
            return string.Format("[{0} - {1}]", self.GetType().GetFriendlyName(), StoryElementBase.__f_m_id(self));
        }

        [Restores("Core.Trader.TraderState", "ToString")]
        public static string TraderState_ToString(TraderState self) {
            return string.Format("Trader:{0}, TraderArea:{1}, TraderStall:{2}", self.TraderId, self.TraderAreaId, self.TraderStallId);
        }

        [Restores("Core.Bags.BagModule/BagSlot", "ToString")]
        public static string BagSlot_ToString(ref BagModule.BagSlot self) {
            return string.Format("{0} ({1}) on {2}", self.BagDef, BagModule.BagSlot.__f_m_id(ref self), self.AttachPoint);
        }
    }
}
