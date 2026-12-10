using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Debugging;
using Core.Managers;
using Core.Story;
using Core.Nesting;
using Core.Utils;
using UnityEngine;

namespace GGT.Recovery.States
{
    // par7 dbgwin: medium-size helpers of the debug windows (story, game data, guide, mascot, quick info).
    public static class P7DbgWinB
    {
        // ================================================================ StoryDebugWindow

        [Restores("Core.Story.StoryDebugWindow", "DrawStory")]
        public static void StoryDebugWindow_DrawStory(StoryDebugWindow self, StoryExecutor a_executor, Rect a_row)
        {
            // approx: inlined Story.RootElement (m_collection.Group)
            self.DrawElement(a_executor, a_executor.Target.m_collection.Group, null, a_row);
        }

        [Restores("Core.Story.StoryDebugWindow", "DrawElement")]
        public static float StoryDebugWindow_DrawElement(StoryDebugWindow self, StoryExecutor a_executor, StoryElementBase a_element, INestedElementGroup a_parent, Rect a_row)
        {
            bool isDirty = false;
            GUIHelper.ColouredBox(a_row, a_element.Colour);
            a_element.DrawEditorGUIInternal(null, a_row, ref isDirty);
            a_element.GUI_DrawState(a_row, a_executor.RuntimeId);
            INestedElementGroup<StoryElementBase> group = a_element as INestedElementGroup<StoryElementBase>;
            if (group != null)
            {
                a_row.x += 10f;
                a_row.width -= 10f;
                foreach (StoryElementBase child in group.Elements)
                {
                    if (child == a_element)
                        continue;
                    a_row.y += 20f;
                    a_row.y = self.DrawElement(a_executor, child, group, a_row);
                }
            }
            return a_row.y;
        }

        // ================================================================ GameDataDebugWindow

        [Restores("Core.GameData.Data.Debugging.GameDataDebugWindow", "DrawOption")]
        public static void GameDataDebugWindow_DrawOption(global::Core.GameData.Data.Debugging.GameDataDebugWindow self, global::Core.GameData.GameData a_data, float a_width)
        {
            GUILayout.Label(global::Core.Tools.Extensions.TypeExtensions.GetFriendlyName(a_data.GetType()), Array.Empty<GUILayoutOption>());
            a_data.DrawDebug(a_width);
        }

        // ================================================================ GuideDebugWindow

        [Restores("Core.Guide.GuideDebugWindow", "DrawEntry")]
        public static void GuideDebugWindow_DrawEntry(global::Core.Guide.GuideDebugWindow self, global::Core.Guide.GuideCollection.GuideEntry a_entry)
        {
            global::Core.GameData.GameDataManager gdm = SingletonManager<global::Core.GameData.GameDataManager>.Instance;
            // approx: inlined GameDataManager.IsUnlocked(a_entry)
            bool unlocked = gdm.m_guideInstance.Source.IsUnlocked(global::Core.Guide.GuideCollection.GuideEntry.__f_m_id(ref a_entry), ref gdm.m_guideInstance);
            string label = a_entry.Keyword + " (" + (unlocked ? "Unlocked" : "Locked") + ")";
            if (GUILayout.Button(label, Array.Empty<GUILayoutOption>()))
            {
                global::Core.GameData.GameDataManager gdm2 = SingletonManager<global::Core.GameData.GameDataManager>.Instance;
                // approx: inlined GameDataManager.DEBUG_UnlockGuideEntry(a_entry)
                gdm2.m_guideInstance.Source.Unlock(global::Core.Guide.GuideCollection.GuideEntry.__f_m_id(ref a_entry), ref gdm2.m_guideInstance, true);
            }
        }

        // ================================================================ MascotDebugWindow

        [Restores("Core.Actors.Debugging.MascotDebugWindow", "DrawOutfitItemDebug")]
        public static void MascotDebugWindow_DrawOutfitItemDebug(MascotDebugWindow self, string a_typeTitle, global::Core.Items.ItemTemplateClothing[] a_items)
        {
            GUILayout.BeginHorizontal(Array.Empty<GUILayoutOption>());
            GUILayout.Box(a_typeTitle, new GUILayoutOption[] { GUILayout.Width(196f) });
            if (a_items != null && a_items.Length != 0)
            {
                for (int i = 0; i < a_items.Length; i++)
                    GUILayout.Box(a_items[i].name, Array.Empty<GUILayoutOption>());
            }
            else
            {
                GUILayout.Box("-- NONE --", Array.Empty<GUILayoutOption>());
            }
            GUILayout.EndHorizontal();
        }

        // ================================================================ ActorDebugQuickInfo

        [Restores("Core.Actors.Debugging.ActorDebugQuickInfo", "GetDepth")]
        public static void ActorDebugQuickInfo_GetDepth(int a_actorId, ref int a_depth)
        {
            Actor actor = null;
            if (SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_actorId, out actor))
            {
                if (Actor.__f_m_parentId(actor) > 0)
                {
                    a_depth++;
                    ActorDebugQuickInfo.GetDepth(Actor.__f_m_parentId(actor), ref a_depth);
                }
            }
        }
    }
}
