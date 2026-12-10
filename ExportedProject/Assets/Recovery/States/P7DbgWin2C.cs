using System;
using System.Collections.Generic;
using Core.Actors.Debugging;
using Core.Managers;
using Core.Managers.Common;
using UnityEngine;

namespace GGT.Recovery.States
{
    // par7 dbgwin2: IMGUI Draw methods of the debug windows.
    public static class P7DbgWin2C
    {
        // ================================================================ MascotDebugWindow

        [Restores("Core.Actors.Debugging.MascotDebugWindow", "Draw")]
        public static void MascotDebugWindow_Draw(MascotDebugWindow self, float a_windowWidth, float a_windowHeight)
        {
            GUILayout.BeginVertical("box", Array.Empty<GUILayoutOption>());
            if (SingletonManager<MascotManager>.Instance != null)
            {
                global::Core.NPC.NPCVisualDefinition_OutfitSO outfit = SingletonManager<MascotManager>.Instance.GetMascotRuntimeOutfit();
                if (outfit != null)
                {
                    GUILayout.Box("MASCOT OUTFIT", Array.Empty<GUILayoutOption>());
                    global::Core.NPC.NPCVisualData data = outfit.GetVisualData;
                    self.DrawOutfitItemDebug("Head:", data.m_head);
                    self.DrawOutfitItemDebug("Torso:", data.m_torso);
                    self.DrawOutfitItemDebug("Legs:", data.m_legs);
                }
                else
                {
                    GUILayout.Label("Mascot outfit isn't invalid.", Array.Empty<GUILayoutOption>());
                }

                RenderTexture[] textures = SingletonManager<MascotManager>.Instance.m_mascotRTTArray;
                if (textures != null)
                {
                    for (int i = 0; i < textures.Length; i++)
                    {
                        RenderTexture texture = textures[i];
                        if (texture != null)
                        {
                            Rect rect = GUILayoutUtility.GetRect(new GUIContent(string.Empty, Texture2D.whiteTexture, string.Empty), GUIStyle.none,
                                new GUILayoutOption[] { GUILayout.Width(texture.width), GUILayout.Height(texture.height) });
                            GUI.DrawTexture(rect, texture, ScaleMode.ScaleAndCrop, false, 0f, Color.white, 0f, 0f);
                            GUILayout.Label("Format: " + texture.format.ToString(), Array.Empty<GUILayoutOption>());
                            GUILayout.Label("Size: " + texture.width.ToString() + " x " + texture.height.ToString(), Array.Empty<GUILayoutOption>());
                        }
                    }
                }
                else
                {
                    GUILayout.Label("Mascot rendertextures are invalid.", Array.Empty<GUILayoutOption>());
                }
            }
            else
            {
                GUILayout.Label("'MascotManager' IS NOT ACTIVE.", Array.Empty<GUILayoutOption>());
            }
            GUILayout.FlexibleSpace();
            GUILayout.EndVertical();
        }

        // ================================================================ OptionsDebugWindow

        [Restores("Core.Options.OptionsDebugWindow", "Draw")]
        public static void OptionsDebugWindow_Draw(global::Core.Options.OptionsDebugWindow self, float a_windowWidth, float a_windowHeight)
        {
            if (!global::Core.Options.GameOptions.Initialised)
                return;
            GUILayout.BeginArea(new Rect(0f, 0f, 200f, a_windowHeight));
            if (GUILayout.Button("Load", Array.Empty<GUILayoutOption>()))
                global::Core.Options.GameOptions.Load();
            if (GUILayout.Button("Save", Array.Empty<GUILayoutOption>()))
                global::Core.Options.GameOptions.Save();
            GUILayout.Space(10f);
            for (int i = 0; i < global::Core.Options.PlatformOptions.__f_m_paramGroups(global::Core.Options.GameOptions.Options).Length; i++)
            {
                int active = global::Core.Options.OptionsDebugWindow.__f_m_activeGroup(self);
                string name = global::Core.Options.PlatformOptions.__f_m_paramGroups(global::Core.Options.GameOptions.Options)[i].Name;
                if (GUILayout.Toggle(active == i, name, "Button", Array.Empty<GUILayoutOption>()))
                    global::Core.Options.OptionsDebugWindow.__f_m_activeGroup(self) = i;
            }
            GUILayout.EndArea();

            // approx: inlined Mathf.Clamp
            global::Core.Options.OptionsDebugWindow.__f_m_activeGroup(self) = Mathf.Clamp(global::Core.Options.OptionsDebugWindow.__f_m_activeGroup(self), 0,
                global::Core.Options.PlatformOptions.__f_m_paramGroups(global::Core.Options.GameOptions.Options).Length - 1);

            GUILayout.BeginArea(new Rect(205f, 0f, a_windowWidth - 205f, a_windowHeight), GUIContent.none, GUIStyle.none);
            foreach (global::Core.Options.ParamTypes.OptionParamBase param in global::Core.Options.PlatformOptions.__f_m_paramGroups(global::Core.Options.GameOptions.Options)[global::Core.Options.OptionsDebugWindow.__f_m_activeGroup(self)].VisibleOptions)
            {
                param.DrawGUI(new global::Core.Options.ParamTypes.OptionParamBase.BoolDelegate(self.JoystickTest));
            }
            GUILayout.EndArea();
        }

        // ================================================================ GameDataDebugWindow

        [Restores("Core.GameData.Data.Debugging.GameDataDebugWindow", "Draw")]
        public static void GameDataDebugWindow_Draw(global::Core.GameData.Data.Debugging.GameDataDebugWindow self, float a_windowWidth, float a_windowHeight)
        {
            if (SingletonManager<global::Core.GameData.GameDataManager>.Instance == null)
                return;
            // approx: inlined accessor of the active world (GameModeData.Instance.m_activeWorldData)
            if (global::Core.Level.GameModeData.Instance.__f_m_activeWorldData(SingletonManager<global::Core.GameData.GameDataManager>.Instance.m_worldInstanceData) == null)
                return;

            GUILayout.BeginArea(new Rect(0f, 0f, 200f, a_windowHeight));
            global::Core.GameData.Data.Debugging.GameDataDebugWindow.__f_m_leftScroll(self) =
                GUILayout.BeginScrollView(global::Core.GameData.Data.Debugging.GameDataDebugWindow.__f_m_leftScroll(self), Array.Empty<GUILayoutOption>());
            for (int i = 0; i < SingletonManager<global::Core.GameData.GameDataManager>.Instance.m_gameData.Count; i++)
            {
                global::Core.GameData.GameData data = SingletonManager<global::Core.GameData.GameDataManager>.Instance.m_gameData[i];
                int selected = global::Core.GameData.Data.Debugging.GameDataDebugWindow.__f_m_selectedIndex(self);
                if (GUILayout.Toggle(selected == i, global::Core.Tools.Extensions.TypeExtensions.GetFriendlyName(data.GetType()), "Button", Array.Empty<GUILayoutOption>()))
                    global::Core.GameData.Data.Debugging.GameDataDebugWindow.__f_m_selectedIndex(self) = i;
            }
            GUILayout.EndScrollView();
            GUILayout.EndArea();

            float width = a_windowWidth - 200f - 10f;
            GUILayout.BeginArea(new Rect(210f, 0f, width, a_windowHeight), GUIContent.none, GUIStyle.none);
            global::Core.GameData.Data.Debugging.GameDataDebugWindow.__f_m_scroll(self) =
                GUILayout.BeginScrollView(global::Core.GameData.Data.Debugging.GameDataDebugWindow.__f_m_scroll(self), Array.Empty<GUILayoutOption>());
            global::Core.GameData.Data.Debugging.GameDataDebugWindow.__f_m_rightScroll(self) =
                GUILayout.BeginScrollView(global::Core.GameData.Data.Debugging.GameDataDebugWindow.__f_m_rightScroll(self), Array.Empty<GUILayoutOption>());
            if (global::Core.GameData.Data.Debugging.GameDataDebugWindow.__f_m_selectedIndex(self) != -1)
            {
                // approx: inlined DrawOption (restored by dbgwin)
                self.DrawOption(SingletonManager<global::Core.GameData.GameDataManager>.Instance.m_gameData[global::Core.GameData.Data.Debugging.GameDataDebugWindow.__f_m_selectedIndex(self)], width);
            }
            // native closes only one of the two scroll views here
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        // ================================================================ CinematicDebugWindow

        [Restores("Core.Actors.Debugging.CinematicDebugWindow", "Draw")]
        public static void CinematicDebugWindow_Draw(CinematicDebugWindow self, float a_windowWidth, float a_windowHeight)
        {
            GUILayout.BeginVertical("box", Array.Empty<GUILayoutOption>());
            CinematicDebugWindow.__f_m_listScrollPosition(self) = GUILayout.BeginScrollView(CinematicDebugWindow.__f_m_listScrollPosition(self), Array.Empty<GUILayoutOption>());
            if (SingletonManager<CinematicManager>.Instance != null)
            {
                GUILayout.BeginVertical("box", Array.Empty<GUILayoutOption>());
                global::Core.Cinematics.CinematicSO[] all = SingletonManager<CinematicManager>.Instance.m_allCinematicSO;
                for (int i = 0; i < all.Length; i++)
                {
                    global::Core.Cinematics.CinematicSO cinematic = all[i];
                    GUILayout.Box(GUIContent.none, global::Core.Utils.GUIStyleHelper.GetStyle("HorizontalLine"), Array.Empty<GUILayoutOption>());
                    GUILayout.BeginHorizontal(Array.Empty<GUILayoutOption>());
                    GUIStyle subHeader = "SubHeader";
                    GUILayout.Box(cinematic.name, subHeader, new GUILayoutOption[] { GUILayout.MinWidth(512f), GUILayout.ExpandWidth(false), GUILayout.Height(22f) });
                    if (GUILayout.Button("►", new GUILayoutOption[] { GUILayout.MaxWidth(64f), GUILayout.ExpandWidth(false), GUILayout.Height(22f) }))
                        SingletonManager<CinematicManager>.Instance.QueuePlayCinematic(cinematic, null);
                    GUILayout.EndHorizontal();
                }
                GUILayout.EndVertical();
            }
            else
            {
                GUILayout.Label("NO REGISTERED CINEMATIC MANAGER.", Array.Empty<GUILayoutOption>());
            }
            GUILayout.FlexibleSpace();
            GUILayout.EndScrollView();
            GUILayout.EndVertical();
        }

        // ================================================================ StoryDebugWindow

        [Restores("Core.Story.StoryDebugWindow", "Draw")]
        public static void StoryDebugWindow_Draw(global::Core.Story.StoryDebugWindow self, float a_windowWidth, float a_windowHeight)
        {
            if (SingletonManager<global::Core.Story.StoryManager>.Instance == null)
                return;
            if (SingletonManager<global::Core.Story.StoryManager>.Instance.Collection == null)
                return;

            GUILayout.BeginArea(new Rect(0f, 0f, global::Core.Story.StoryDebugWindow.__f_m_columnWidth(self) - 10f, a_windowHeight));
            GUILayout.BeginVertical("box", Array.Empty<GUILayoutOption>());
            global::Core.Story.StoryDebugWindow.__f_m_groupScrollPosition(self) = GUILayout.BeginScrollView(global::Core.Story.StoryDebugWindow.__f_m_groupScrollPosition(self), Array.Empty<GUILayoutOption>());
            global::Core.Story.StoryDebugWindow.__f_m_cache(self).Clear();
            SingletonManager<global::Core.Assets.AssetManager>.Instance.GetAssetsOfType<global::Core.Story.Story>(ref global::Core.Story.StoryDebugWindow.__f_m_cache(self));
            foreach (global::Core.Story.Story story in global::Core.Story.StoryDebugWindow.__f_m_cache(self))
            {
                global::Core.Story.StoryDebugWindow.__f_m_storyExecutors(self).Clear();
                SingletonManager<global::Core.Story.StoryManager>.Instance.GetExecutors(story, ref global::Core.Story.StoryDebugWindow.__f_m_storyExecutors(self));
                GUILayout.BeginVertical("box", Array.Empty<GUILayoutOption>());
                GUILayout.Label(story.name, Array.Empty<GUILayoutOption>());
                bool hasPlayerInstance = false;
                foreach (global::Core.Story.StoryExecutor executor in global::Core.Story.StoryDebugWindow.__f_m_storyExecutors(self))
                {
                    if (executor.TargetActor == 1)
                        hasPlayerInstance = true;
                    if (GUILayout.Toggle(global::Core.Story.StoryDebugWindow.__f_m_selectedStory(self) == executor, executor.ToString(), "Button", new GUILayoutOption[] { GUILayout.Height(global::Core.Story.StoryDebugWindow.__f_m_itemHeight(self)) }))
                        global::Core.Story.StoryDebugWindow.__f_m_selectedStory(self) = executor;
                    if (executor.State != global::Core.Story.StoryExecutor.EState.Complete)
                    {
                        GUI.color = Color.yellow;
                        if (GUILayout.Button("Complete", Array.Empty<GUILayoutOption>()))
                            executor.Complete();
                        GUI.color = Color.white;
                    }
                }
                if (!hasPlayerInstance)
                {
                    if (GUILayout.Button("New Instance", new GUILayoutOption[] { GUILayout.Height(global::Core.Story.StoryDebugWindow.__f_m_itemHeight(self)) }))
                        SingletonManager<global::Core.Story.StoryManager>.Instance.Begin(story, null, -1);
                }
                GUILayout.EndVertical();
            }
            GUILayout.EndScrollView();
            GUILayout.EndVertical();
            GUILayout.EndArea();

            if (global::Core.Story.StoryDebugWindow.__f_m_selectedStory(self) != null)
            {
                float width = a_windowWidth - global::Core.Story.StoryDebugWindow.__f_m_columnWidth(self);
                GUILayout.BeginArea(new Rect(global::Core.Story.StoryDebugWindow.__f_m_columnWidth(self), 0f, width, a_windowHeight));
                // approx: inlined Story.RootElement (m_collection.Group)
                self.DrawElement(global::Core.Story.StoryDebugWindow.__f_m_selectedStory(self), global::Core.Story.StoryDebugWindow.__f_m_selectedStory(self).Target.m_collection.Group, null, new Rect(0f, 0f, width, 20f));
                GUILayout.EndArea();
            }
        }

        // ================================================================ GuideDebugWindow

        [Restores("Core.Guide.GuideDebugWindow", "Draw")]
        public static void GuideDebugWindow_Draw(global::Core.Guide.GuideDebugWindow self, float a_windowWidth, float a_windowHeight)
        {
            if (SingletonManager<global::Core.GameData.GameDataManager>.Instance == null)
                return;
            global::Core.Guide.GuideDebugWindow.__f_m_scrollPosition(self) =
                GUILayout.BeginScrollView(global::Core.Guide.GuideDebugWindow.__f_m_scrollPosition(self), Array.Empty<GUILayoutOption>());
            if (global::Core.Guide.GuideDebugWindow.__f_s_dictionary(self) == null)
            {
                global::Core.Guide.GuideDebugWindow.__f_s_dictionary(self) = new Dictionary<global::Core.Guide.GuideCategory, List<global::Core.Guide.GuideCollection.GuideEntry>>();
                foreach (global::Core.Guide.GuideCollection.GuideEntry entry in SingletonManager<global::Core.GameData.GameDataManager>.Instance.m_guideInstance.Source.m_values)
                {
                    if (!global::Core.Guide.GuideDebugWindow.__f_s_dictionary(self).ContainsKey(entry.Category))
                        global::Core.Guide.GuideDebugWindow.__f_s_dictionary(self)[entry.Category] = new List<global::Core.Guide.GuideCollection.GuideEntry>();
                    global::Core.Guide.GuideDebugWindow.__f_s_dictionary(self)[entry.Category].Add(entry);
                }
            }

            if (GUILayout.Button("Unlock All", Array.Empty<GUILayoutOption>()))
            {
                foreach (KeyValuePair<global::Core.Guide.GuideCategory, List<global::Core.Guide.GuideCollection.GuideEntry>> pair in global::Core.Guide.GuideDebugWindow.__f_s_dictionary(self))
                {
                    foreach (global::Core.Guide.GuideCollection.GuideEntry entry in pair.Value)
                    {
                        global::Core.Guide.GuideCollection.GuideEntry current = entry;
                        global::Core.GameData.GameDataManager gdm = SingletonManager<global::Core.GameData.GameDataManager>.Instance;
                        gdm.m_guideInstance.Source.Unlock(global::Core.Guide.GuideCollection.GuideEntry.__f_m_id(ref current), ref gdm.m_guideInstance, true);
                    }
                }
            }
            GUILayout.Space(20f);

            foreach (KeyValuePair<global::Core.Guide.GuideCategory, List<global::Core.Guide.GuideCollection.GuideEntry>> pair in global::Core.Guide.GuideDebugWindow.__f_s_dictionary(self))
            {
                GUILayout.Label(pair.Key.name, Array.Empty<GUILayoutOption>());
                GUILayout.BeginVertical("box", Array.Empty<GUILayoutOption>());
                foreach (global::Core.Guide.GuideCollection.GuideEntry entry in pair.Value)
                    self.DrawEntry(entry);
                GUILayout.EndVertical();
            }
            GUILayout.EndScrollView();
        }

        // ================================================================ UIV_OptionsControl_Rebind.DebugWindow

        [Restores("Core.Options.UI.Controls.UIV_OptionsControl_Rebind/DebugWindow", "Draw")]
        public static void RebindDebugWindow_Draw(global::Core.Options.UI.Controls.UIV_OptionsControl_Rebind.DebugWindow self, float a_windowWidth, float a_windowHeight)
        {
            global::Core.Options.UI.Controls.UIV_OptionsControl_Rebind.DebugWindow.__f_m_scrollPos(self) =
                GUILayout.BeginScrollView(global::Core.Options.UI.Controls.UIV_OptionsControl_Rebind.DebugWindow.__f_m_scrollPos(self), Array.Empty<GUILayoutOption>());
            // approx: inlined PlayerInput.actions getter (InitializeActions when needed, then m_Actions)
            UnityEngine.InputSystem.InputActionAsset asset = SingletonManager<global::Core.Player.PlayerManager>.Instance.LocalPrimaryPlayerWrapper.PlayerInput.actions;
            foreach (UnityEngine.InputSystem.InputActionMap map in asset.actionMaps)
            {
                Dictionary<UnityEngine.InputSystem.InputActionMap, Vector2> scrolls = global::Core.Options.UI.Controls.UIV_OptionsControl_Rebind.DebugWindow.__f_m_mapScrollPos(self);
                if (!scrolls.ContainsKey(map))
                    global::Core.Options.UI.Controls.UIV_OptionsControl_Rebind.DebugWindow.__f_m_mapScrollPos(self)[map] = new Vector2(0f, 0f);
                Dictionary<UnityEngine.InputSystem.InputActionMap, Vector2> mapScrolls = global::Core.Options.UI.Controls.UIV_OptionsControl_Rebind.DebugWindow.__f_m_mapScrollPos(self);
                mapScrolls[map] = GUILayout.BeginScrollView(mapScrolls[map], new GUILayoutOption[] { GUILayout.MinHeight(200f) });
                GUILayout.BeginHorizontal("box", Array.Empty<GUILayoutOption>());
                foreach (UnityEngine.InputSystem.InputAction action in map.actions)
                {
                    Color previous = GUI.color;
                    GUI.color = action.enabled ? Color.green : previous;
                    if (global::Core.Input.RebindOperation.CurrentAction == action)
                        GUI.color = new Color(1f, 0.73f, 0.31f, 1f);
                    GUILayout.BeginVertical("box", new GUILayoutOption[] { GUILayout.Width(200f), GUILayout.MinHeight(200f) });
                    global::Core.Utils.GUILayoutHelper.CentreLabel(action.actionMap.name + "/" + action.name);
                    GUI.enabled = !global::Core.Input.RebindOperation.IsInProgress;
                    if (GUILayout.Button("Bind Gamepad", Array.Empty<GUILayoutOption>()))
                        global::Core.Input.RebindOperation.StartBind(action, global::Core.Localization.LocalizedString.Empty, "Gamepad", -1);
                    GUI.enabled = true;
                    GUI.enabled = !global::Core.Input.RebindOperation.IsInProgress;
                    // native passes "Gamepad" for the keyboard button as well
                    if (GUILayout.Button("Bind Keyboard", Array.Empty<GUILayoutOption>()))
                        global::Core.Input.RebindOperation.StartBind(action, global::Core.Localization.LocalizedString.Empty, "Gamepad", -1);
                    GUI.enabled = true;
                    if (global::Core.Input.RebindOperation.IsInProgress && GUILayout.Button("Cancel", Array.Empty<GUILayoutOption>()))
                        global::Core.Input.RebindOperation.Cancel();
                    global::Core.Utils.GUILayoutHelper.Label("<b>BINDINGS</b>");
                    foreach (UnityEngine.InputSystem.InputBinding binding in action.bindings)
                    {
                        global::Core.Utils.GUILayoutHelper.Label("- (" + binding.groups + ")" + binding.path);
                        if (binding.hasOverrides)
                            global::Core.Utils.GUILayoutHelper.Label("<b>-- Override: " + binding.overridePath + "</b>");
                    }
                    GUILayout.EndVertical();
                    GUI.color = previous;
                    GUILayout.Space(10f);
                }
                GUILayout.EndHorizontal();
                GUILayout.EndScrollView();
            }
            GUILayout.EndScrollView();
        }
    }
}
