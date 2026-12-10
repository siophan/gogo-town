using System;
using System.Collections.Generic;
using System.Text;
using Core.Common;
using Core.Conditions;
using Core.Feelings;
using Core.Feelings.ExitChecks;
using Core.Stats;
using Core.Managers;
using Core.Story.Elements.Conditions;
using Core.Todo;
using Core.TownInfo;
using Core.Input.Wrapper;
using Core.Localization.Libraries;
using Core.Nesting;
using Core.Pooling;
using Core.ResearchTree;
using Core.Story;
using Core.TechTree;
using Core.TechTree.Package;
using Core.Tools.Extensions;
using Core.Unlockables.Types;
using Core.Utils;
using UnityEngine;

namespace GGT.Recovery.States {
    // Pass par6, area "math" (part B): debug text / editor GUI methods. Translated from the native ISIL.
    public static class P6MathB {
        // ---------------- Core.Story.StoryElementBase ----------------

        // Virtual slot 18 = get_ElementEditorTitle.
        [Restores("Core.Story.StoryElementBase", "DrawEditorGUIInternal")]
        public static void StoryElementBase_DrawEditorGUIInternal(StoryElementBase self, INestedElementGroup a_root, Rect a_rect, ref bool a_isDirty) {
            GUIHelper.Label(a_rect, self.ElementEditorTitle);
        }

        // Virtual slot 21 = DrawEditorGUIInternal; a_isExpanded is unused natively.
        [Restores("Core.Story.StoryElementBase", "GUI_DrawGUI")]
        public static void StoryElementBase_GUI_DrawGUI(StoryElementBase self, INestedElementGroup a_root, Rect a_rect, ref bool a_isDirty, bool a_isExpanded) {
            self.DrawEditorGUIInternal(a_root, a_rect, ref a_isDirty);
        }

        // ---------------- Core.Utils.Callback`2 ----------------

        // Native iterates the listeners with an empty body (the logging was compiled out).
        [Restores("Core.Utils.Callback`2", "PrintListeners")]
        public static void Callback2_PrintListeners<T1, T2>(Callback<T1, T2> self) {
            foreach (Action<T1, T2> listener in CallbackBase<Action<T1, T2>>.__f_m_listeners(self)) { }
        }

        // ---------------- Core.TechTree ----------------

        [Restores("Core.TechTree.TechTreeSO/Package", "ToString")]
        public static string TechTreeSO_Package_ToString(TechTreeSO.Package self) {
            return string.Format("Package: {0}, {1}", TechTreeSO.Package.__f_m_id(self), self.Name.GetTranslation(ELocalPlayerId.None));
        }

        [Restores("Core.TechTree.Package.PackageContents_InventoryItem`1", "GetDebugDescription")]
        public static string PackageContents_InventoryItem_GetDebugDescription<T>(PackageContents_InventoryItem<T> self) where T : ScriptableObjectWithGUID {
            if (PackageContents_InventoryItem<T>.__f_m_item(self))
                return "Add " + PackageContents_InventoryItem<T>.__f_m_item(self).name;
            return typeof(T).GetFriendlyName() + "Inventory";
        }

        [Restores("Core.TechTree.Package.PackageContents_InventoryItemWithQuantity`1", "GetDebugDescription")]
        public static string PackageContents_InventoryItemWithQuantity_GetDebugDescription<T>(PackageContents_InventoryItemWithQuantity<T> self) where T : ScriptableObjectWithGUID {
            if (PackageContents_InventoryItemWithQuantity<T>.__f_m_item(self)) {
                if (PackageContents_InventoryItemWithQuantity<T>.__f_m_quantity(self) == -1)
                    return "Unlock " + PackageContents_InventoryItemWithQuantity<T>.__f_m_item(self).name;
                return string.Format("Add {0} {1}", PackageContents_InventoryItemWithQuantity<T>.__f_m_quantity(self),
                    PackageContents_InventoryItemWithQuantity<T>.__f_m_item(self).name);
            }
            return typeof(T).GetFriendlyName() + "Inventory";
        }

        [Restores("Core.TechTree.Package.PackageContents_Group", "GetDebugDescription")]
        public static string PackageContents_Group_GetDebugDescription(PackageContents_Group self) {
            if (PackageContents_Group.__f_m_contentsList(self) == null) return "";
            using (StringBuilderPool.Get(out StringBuilder builder)) {
                for (int i = 0; i < PackageContents_Group.__f_m_contentsList(self).Count; i++)
                    builder.Append(string.Format("{0}: {1}", i, PackageContents_Group.__f_m_contentsList(self)[i]));
                return builder.ToString();
            }
        }

        [Restores("Core.TechTree.Package.PackageContents_CycleGroup", "GetDebugDescription")]
        public static string PackageContents_CycleGroup_GetDebugDescription(PackageContents_CycleGroup self) {
            using (StringBuilderPool.Get(out StringBuilder builder)) {
                for (int i = 0; i < PackageContents_CycleGroup.__f_m_contentsList(self).Count; i++)
                    builder.Append(string.Format("{0}: {1}", i, PackageContents_CycleGroup.__f_m_contentsList(self)[i]));
                return builder.ToString();
            }
        }

        [Restores("Core.TechTree.Package.PackageContents_ResearchStreamUnlock", "GetDebugDescription")]
        public static string PackageContents_ResearchStreamUnlock_GetDebugDescription(PackageContents_ResearchStreamUnlock self) {
            using (StringBuilderPool.Get(out StringBuilder builder)) {
                ResearchStreamRef[] streams = PackageContents_ResearchStreamUnlock.__f_m_streams(self);
                for (int i = 0; i < streams.Length; i++) {
                    if (streams[i].TryResolveStream(out ResearchTreeSO.ResearchStream stream))
                        builder.Append(stream.Name).Append(", ");
                }
                if (builder.Length <= 0) return "Invalid streams...";
                builder.Length = builder.Length - 2;
                return string.Format("Unlock Streams: {0}", builder);
            }
        }

        // ---------------- Core.Unlockables.Types.UnlockableInventoryItem`1 ----------------

        [Restores("Core.Unlockables.Types.UnlockableInventoryItem`1", "get_DebugContentsText")]
        public static string UnlockableInventoryItem_get_DebugContentsText<T>(UnlockableInventoryItem<T> self) where T : ScriptableObjectWithGUID {
            if (self.m_items == null) return string.Empty;
            StringBuilder builder = new StringBuilder();
            for (int i = 0; i < self.m_items.Length; i++) {
                builder.Append(self.m_items[i].name);
                builder.Append(Environment.NewLine);
            }
            if (builder.Length > 0) builder.Length = builder.Length - 2;
            return builder.ToString();
        }
        // 0x184808274 = 5f; colours read with pe_read: Pending (0.5,0.5,0.5), Active (0.38,0.53,0.76),
        // ReadyToComplete (0.85,1,0.48), Complete (0.28,0.62,0.29). Virtual slot 20 = GUI_DrawStateInternal.
        [Restores("Core.Story.StoryElementBase", "GUI_DrawState")]
        public static void StoryElementBase_GUI_DrawState(StoryElementBase self, Rect a_rect, UID a_runtimeSource) {
            StoryExecutor executor = null;
            a_rect.x -= 5f;
            if (!SingletonManager<StoryManager>.Instance) return;
            if (!SingletonManager<StoryManager>.Instance.TryGetStoryExecutor(a_runtimeSource, out executor)) return;
            StoryExecutor.EState state = executor.GetState(self);
            self.GUI_DrawStateInternal(a_rect, executor, state);
            Color colour;
            switch (state) {
                case StoryExecutor.EState.Pending: colour = new Color(0.5f, 0.5f, 0.5f, 1f); break;
                case StoryExecutor.EState.Active: colour = new Color(0.38f, 0.53f, 0.76f, 1f); break;
                case StoryExecutor.EState.ReadyToComplete: colour = new Color(0.85f, 1f, 0.48f, 1f); break;
                case StoryExecutor.EState.Complete: colour = new Color(0.28f, 0.62f, 0.29f, 1f); break;
                default: throw new ArgumentOutOfRangeException();
            }
            a_rect.width = 5f;
            GUIHelper.ColouredBox(a_rect, colour);
        }

        [Restores("Core.Story.Elements.Conditions.StoryElement_Condition_WaitForStub", "GUI_DrawStateInternal")]
        public static void StoryElement_Condition_WaitForStub_GUI_DrawStateInternal(StoryElement_Condition_WaitForStub self, Rect a_rect, StoryExecutor a_executor, StoryExecutor.EState a_eState) {
            a_rect.x += 5f;
            a_rect.width -= 5f;
            if (a_eState == StoryExecutor.EState.Active && GUIHelper.Button(a_rect, "Complete")) {
                var data = a_executor.GetInstanceData(self);
                SingletonManager<StoryManager>.Instance.CompleteElement(data);
            }
        }

        // ---------------- Core.Conditions.ConditionElement ----------------

        // 0x42A00000 = 80f, 0x184808440 = 85f; INestedElementGroup slot 1 = IndexOf.
        [Restores("Core.Conditions.ConditionElement", "GUI_DrawOptions")]
        public static void ConditionElement_GUI_DrawOptions(ConditionElement self, ref Rect a_rect, float a_buttonSize, INestedElementGroup a_parent, ref bool a_isDirty) {
            Rect[] rects = GUIHelper.GetHorizontalRects(new Rect(a_rect.x, a_rect.y, 80f, a_rect.height), 5f, new float[2] { a_buttonSize, 0f });
            if (GUIHelper.Button(rects[0], self.Invert ? "!" : "")) {
                self.Invert = !self.Invert;
                a_isDirty = true;
            }
            if (a_parent != null && a_parent.IndexOf(self) != 0) {
                ConditionElement.EOperation previous = self.Operation;
                self.Operation = (ConditionElement.EOperation)GUIHelper.EditorSafePopup(rects[1], previous);
                if (self.Operation != previous) a_isDirty = true;
            }
            a_rect.width -= 85f;
            a_rect.x += 85f;
        }

        // ---------------- Core.Todo.TodoGroup ----------------

        // Virtual slot 14 = get_ElementEditorTitle (called twice natively).
        [Restores("Core.Todo.TodoGroup", "GUI_DrawGUIInternal")]
        public static void TodoGroup_GUI_DrawGUIInternal(TodoGroup self, INestedElementGroup a_root, Rect a_rect, ref bool a_isDirty) {
            Rect original = a_rect;
            string title = self.ElementEditorTitle;
            Vector2 size = GUIStyleHelper.GetStyle("Label").CalcSize(new GUIContent(title));
            GUIHelper.Label(new Rect(original.x, original.y, size.x, size.y), self.ElementEditorTitle);
            a_rect.x += size.x;
            a_rect.width -= size.x;
            GUIHelper.Label(a_rect, TodoGroup.__f_m_title(self).GetTranslation(ELocalPlayerId.None));
            a_isDirty = false;
        }
        // ---------------- Core.Tools.Extensions ----------------

        [Restores("Core.Tools.Extensions.ListExtensions", "Print")]
        public static string ListExtensions_Print<T>(List<T> a_list) where T : ScriptableObject {
            using (StringBuilderPool.Get(out StringBuilder builder)) {
                for (int i = 0; i < a_list.Count; i++) {
                    builder.Append(a_list[i] ? a_list[i].name : "null");
                    if (i < a_list.Count - 1) builder.Append(", ");
                }
                return builder.ToString();
            }
        }

        [Restores("Core.Tools.Extensions.DictionaryExtensions", "Print")]
        public static string DictionaryExtensions_Print<TKey>(Dictionary<TKey, int> a_dictionary, bool a_newline) {
            string result = "";
            foreach (KeyValuePair<TKey, int> pair in a_dictionary) {
                result = result + string.Format("{0} x {1}", pair.Key, pair.Value);
                if (a_newline) result = result + "\n";
                else result = result + ", ";
            }
            return result;
        }
        // ---------------- Core.Localization.Libraries.StringLibrary ----------------

        // a_targetCode is not used natively; the NumRemoved result is discarded.
        [Restores("Core.Localization.Libraries.StringLibrary", "Validate")]
        public static void StringLibrary_Validate(StringLibrary self, StringLibrarySource a_sourceLibrary, string a_targetCode) {
            List<StringLibrary.Entry> entries = new List<StringLibrary.Entry>();
            StringLibrarySource.Entry[] source = a_sourceLibrary.Entries;
            for (int i = 0; i < source.Length; i++) {
                StringLibrarySource.Entry sourceEntry = source[i];
                if (self.TryGetEntries(sourceEntry.UID, out List<StringLibrary.Entry> found)) {
                    if (found.Count == 1) entries.Add(found[0]);
                } else {
                    entries.Add(new StringLibrary.Entry { UID = sourceEntry.UID });
                }
            }
            StringLibrary.NumRemoved(self.Entries, entries);
            self.Entries = entries.ToArray();
        }
        // ---------------- Core.TownInfo.DataViewer ----------------

        // SectionData virtual slot 5 = get_DisplayName.
        [Restores("Core.TownInfo.DataViewer", "PrintDebug")]
        public static string DataViewer_PrintDebug(DataViewer self) {
            StringBuilder builder = new StringBuilder();
            builder.Append(DataViewer.__f_m_section(self).ToString());
            builder.Append(Environment.NewLine);
            builder.Append(string.Format("{0} visible items", DataViewer.__f_m_visibleList(self).Count));
            builder.Append(Environment.NewLine);
            builder.Append(string.Format("{0} total items", DataViewer.__f_m_fullList(self).Count));
            builder.Append(Environment.NewLine);
            builder.Append(string.Format("{0} watched items", DataViewer.__f_m_watchedList(self).Count));
            builder.Append(Environment.NewLine);
            foreach (TownInfoRuntimeData.SectionData data in DataViewer.__f_m_watchedList(self)) {
                builder.Append(" - " + data.DisplayName.GetTranslation(ELocalPlayerId.None));
                builder.Append(Environment.NewLine);
            }
            return builder.ToString();
        }
        // ---------------- Core.Feelings.ExitScore ----------------

        // GetRemainingDesires is inlined natively (written out here); 0x184808274 = 5f, 0x184807F40 = 0.5f.
        // IExitValue slot 0 = get_IsEarlyExitValue, slot 2 = IsMet.
        [Restores("Core.Feelings.ExitScore", "ToString")]
        public static string ExitScore_ToString(ref ExitScore self) {
            using (StringBuilderPool.Get(out StringBuilder builder)) {
                (int, int) metDesires = self.GetMetDesires();
                float minutesFactor = (float)self.MinutesSpentInTown / 5f * 0.5f;
                using (ThreadSafeListPool<StatType>.Get(out List<StatType> remaining)) {
                    int checkedCount = 0;
                    int earlyMetCount = 0;
                    StatType[] desires = self.CustomDesires;
                    for (int i = 0; i < desires.Length; i++) {
                        StatType stat = desires[i];
                        if (!self.CheckExitValue(stat, true, out IExitValue value)) continue;
                        checkedCount++;
                        if (value.IsEarlyExitValue && value.IsMet(stat, ref self)) {
                            earlyMetCount++;
                            continue;
                        }
                        remaining.Add(stat);
                    }
                    bool allEarlyDesiresMet = checkedCount == earlyMetCount;
                    builder.Append(string.Format("Met Desires: {0} / {1}", metDesires.Item1, metDesires.Item2));
                    builder.Append(Environment.NewLine);
                    builder.Append(string.Format("Early Desires Met:{0}", allEarlyDesiresMet));
                    builder.Append(Environment.NewLine);
                    builder.Append("Remaining Desires: " + remaining.Print());
                    builder.Append(Environment.NewLine);
                    builder.Append(string.Format("Thumbs Up: {0} ({1}: Feelings Tally: [-{2}, {3}, {4}+])",
                        self.IsPass ? "Y" : "N", self.OverallFeeling, self.NegTally, self.NeutralTally, self.PositiveTally));
                    builder.Append(Environment.NewLine);
                    builder.Append(string.Format("Mood:{0} ({1} to {2}) {3}",
                        self.Mood, self.MoodRange.Min, self.MoodRange.Max, self.MoodCapReached ? "Cap Reached" : ""));
                    builder.Append(Environment.NewLine);
                    builder.Append(string.Format("Minutes In Town:{0}", self.MinutesSpentInTown));
                    builder.Append(Environment.NewLine);
                    builder.Append(string.Format("Money:{0:P}, Bags:{1:P}", self.MoneySpent, self.BagFillPercent));
                    builder.Append(Environment.NewLine);
                    if (self.UnmetDesires == null) {
                        builder.Append("No Stats");
                        builder.Append(Environment.NewLine);
                    } else {
                        foreach (KeyValuePair<StatType, int> pair in self.UnmetDesires) {
                            StatType stat = pair.Key;
                            if (!self.CheckExitValue(stat, false, out IExitValue value)) continue;
                            self.UnmetDesires.TryGetValue(stat, out int unmet);
                            int tally = 0;
                            if (self.StatTally != null) self.StatTally.TryGetValue(stat, out tally);
                            builder.Append(string.Format("- {0} {1} [Is Met:{2} ({3} / {4})]",
                                tally, stat.EditorName, value.IsMet(stat, ref self), unmet, minutesFactor));
                            builder.Append(Environment.NewLine);
                        }
                        if (self.UnmetDesires.Count > 0) builder.Length = builder.Length - 1;
                    }
                    return builder.ToString();
                }
            }
        }
    }
}
