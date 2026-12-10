using System;
using System.Collections.Generic;
using Core.Debugging;
using Core.GameData;
using Core.GameData.Data;
using Core.Managers;
using Core.Unlockables;
using UnityEngine;

namespace GGT.Recovery.States
{
    // par7 dbgwin3: IMGUI Draw methods of UnlockablesDebugWindow (and later windows).
    public static class P7DbgWin3A
    {
        // ================================================================ UnlockablesDebugWindow

        [Restores("Core.Unlockables.UnlockablesDebugWindow", "Draw")]
        public static void UnlockablesDebugWindow_Draw(UnlockablesDebugWindow self, float a_windowWidth, float a_windowHeight)
        {
            GameData_EGO ego = null;
            // approx: inlined SingletonManager<GameDataManager>.Instance (read of s_instance)
            if (SingletonManager<GameDataManager>.Instance.m_techTree == null)
                return;

            if (Event.current.type == EventType.ScrollWheel)
            {
                PlayerPrefFloat scalePref = UnlockablesDebugWindow.__f_m_scale(self);
                // approx: PlayerPrefValue<float>.Value getter inlined natively (read of m_value)
                float oldScale = PlayerPrefValue<float>.__f_m_value(scalePref);
                Vector2 delta = Event.current.delta;
                scalePref.Value = oldScale - delta.y / 100f;
                scalePref = UnlockablesDebugWindow.__f_m_scale(self);
                float s = PlayerPrefValue<float>.__f_m_value(scalePref);
                float clamped = 0.001f;
                if (!(s < 0.001f))
                {
                    clamped = s;
                    if (s > 1f)
                        clamped = 1f;
                }
                scalePref.Value = clamped;
                Vector2 mouse = Event.current.mousePosition;
                float newScale = PlayerPrefValue<float>.__f_m_value(UnlockablesDebugWindow.__f_m_scale(self));
                float mx = mouse.x / newScale;
                float my = mouse.y / newScale;
                PlayerPrefVector2 offsetPref = UnlockablesDebugWindow.__f_m_offset(self);
                // approx: PlayerPrefSerializedValue<Vector2,string>.Value getter inlined natively (read of m_value)
                Vector2 off = PlayerPrefSerializedValue<Vector2, string>.__f_m_value(offsetPref);
                float scaleNow = PlayerPrefValue<float>.__f_m_value(UnlockablesDebugWindow.__f_m_scale(self));
                float nx = ((mx + off.x) - ((mx / oldScale) * scaleNow + off.x)) + off.x;
                float ny = ((my + off.y) - ((my / oldScale) * scaleNow + off.y)) + off.y;
                UnlockablesDebugWindow.__f_m_offset(self).Value = new Vector2(nx, ny);
            }

            if (Event.current.type == EventType.MouseDown && Event.current.button == 2)
            {
                if (!UnlockablesDebugWindow.__f_m_panning(self))
                {
                    UnlockablesDebugWindow.__f_m_storedOffset(self) = PlayerPrefSerializedValue<Vector2, string>.__f_m_value(UnlockablesDebugWindow.__f_m_offset(self));
                    UnlockablesDebugWindow.__f_m_startPanPosition(self) = Event.current.mousePosition;
                    UnlockablesDebugWindow.__f_m_panning(self) = true;
                }
            }
            else if (Event.current.type == EventType.MouseUp && Event.current.button == 2)
            {
                UnlockablesDebugWindow.__f_m_panning(self) = false;
            }

            if (UnlockablesDebugWindow.__f_m_panning(self))
            {
                Vector2 start = UnlockablesDebugWindow.__f_m_startPanPosition(self);
                Vector2 mouse = Event.current.mousePosition;
                float scale = PlayerPrefValue<float>.__f_m_value(UnlockablesDebugWindow.__f_m_scale(self));
                PlayerPrefVector2 offsetPref = UnlockablesDebugWindow.__f_m_offset(self);
                Vector2 stored = UnlockablesDebugWindow.__f_m_storedOffset(self);
                offsetPref.Value = new Vector2(stored.x - (start.x - mouse.x) / scale, stored.y - (start.y - mouse.y) / scale);
            }

            if (GUI.Button(new Rect(0f, 0f, 200f, 20f), "Reset"))
            {
                UnlockablesDebugWindow.__f_m_offset(self).Value = Vector2.zero;
                UnlockablesDebugWindow.__f_m_scale(self).Value = 1f;
            }

            if (!SingletonManager<GameDataManager>.Instance.TryGetData<GameData_EGO>(out ego) || ego == null)
                throw new NullReferenceException();
            // approx: GameData_Currency.Value getter inlined natively (read of m_amount)
            GUI.Label(new Rect(0f, 40f, 200f, 20f), string.Format("EGO: {0}", ego.Value));
            if (GUI.Button(new Rect(0f, 60f, 200f, 20f), "Add 10 EGO"))
                ego.Value = ego.Value + 10; // approx: inlined GameData_Currency.set_Value (clamp to cap, TriggerOnChanged on change)
            PlayerPrefBool ignoreCost = UnlockablesDebugWindow.__f_m_ignoreEGOCost(self);
            // approx: PlayerPrefBool.Value getters inlined natively (read of m_value)
            ignoreCost.Value = GUI.Toggle(new Rect(0f, 80f, 200f, 20f), PlayerPrefSerializedValue<bool, int>.__f_m_value(ignoreCost), "Ignore EGO Cost");
            PlayerPrefBool ignoreReq = UnlockablesDebugWindow.__f_m_ignoreRequirements(self);
            ignoreReq.Value = GUI.Toggle(new Rect(0f, 100f, 200f, 20f), PlayerPrefSerializedValue<bool, int>.__f_m_value(ignoreReq), "Ignore Requirements");
        }

        [Restores("Core.Unlockables.UnlockablesDebugWindow", "DrawTree")]
        public static void UnlockablesDebugWindow_DrawTree(UnlockablesDebugWindow self, UnlockTreeSO.UnlockTree a_tree)
        {
            GameData_EGO ego = null;
            SingletonManager<GameDataManager>.Instance.TryGetData<GameData_EGO>(out ego);
            List<Unlockable> all = UnlockTreeSO.GetAllLinkedUnlockables(a_tree);

            // requirement links
            foreach (Unlockable unlockable in all)
            {
                Unlockable[] requirements = unlockable.m_requirements;
                for (int i = 0; i < requirements.Length; i++)
                {
                    Unlockable req = requirements[i];
                    Vector2 reqPos = req.Position;
                    Vector2 pos = unlockable.Position;
                    Vector2 offset = self.Offset;
                    float scale = PlayerPrefValue<float>.__f_m_value(UnlockablesDebugWindow.__f_m_scale(self));
                    Vector2 from = new Vector2((reqPos.x * 100f + 100f) * scale + offset.x, (reqPos.y * 100f + 50f) * scale + offset.y);
                    offset = self.Offset;
                    scale = PlayerPrefValue<float>.__f_m_value(UnlockablesDebugWindow.__f_m_scale(self));
                    Vector2 to = new Vector2(pos.x * 100f * scale + offset.x, (pos.y * 100f + 50f) * scale + offset.y);
                    global::Core.GUIVisuals.GUIVisualUtils.DrawLine(from, to, Color.yellow, 1f);
                }
            }

            // links from the tree root to its starting unlocks
            Unlockable[] starting = a_tree.StartingUnlocks;
            for (int i = 0; i < starting.Length; i++)
            {
                Vector2 treePos = a_tree.Position;
                Vector2 pos = starting[i].Position;
                // approx: inlined get_Offset (m_offset.Value * m_scale.Value)
                Vector2 off = PlayerPrefSerializedValue<Vector2, string>.__f_m_value(UnlockablesDebugWindow.__f_m_offset(self));
                float scale = PlayerPrefValue<float>.__f_m_value(UnlockablesDebugWindow.__f_m_scale(self));
                Vector2 off2 = PlayerPrefSerializedValue<Vector2, string>.__f_m_value(UnlockablesDebugWindow.__f_m_offset(self));
                float scale2 = PlayerPrefValue<float>.__f_m_value(UnlockablesDebugWindow.__f_m_scale(self));
                Vector2 from = new Vector2((treePos.x * 100f + 100f) * scale + off.x * scale, (treePos.y * 100f + 50f) * scale + off.y * scale);
                Vector2 to = new Vector2(pos.x * 100f * scale2 + off2.x * scale2, (pos.y * 100f + 50f) * scale2 + off2.y * scale2);
                global::Core.GUIVisuals.GUIVisualUtils.DrawLine(from, to, Color.yellow, 1f);
            }

            // tree root button (result unused natively)
            {
                // approx: inlined get_Offset (m_offset.Value * m_scale.Value)
                Vector2 off = PlayerPrefSerializedValue<Vector2, string>.__f_m_value(UnlockablesDebugWindow.__f_m_offset(self));
                float scale = PlayerPrefValue<float>.__f_m_value(UnlockablesDebugWindow.__f_m_scale(self));
                Vector2 one = Vector2.one;
                Rect rootRect = new Rect(a_tree.Position.x * 100f * scale + off.x * scale, a_tree.Position.y * 100f * scale + off.y * scale,
                    one.x * 100f * scale, one.y * 100f * scale);
                GUI.Button(rootRect, a_tree.Name);
            }

            // one box per unlockable
            foreach (Unlockable unlockable in all)
            {
                bool canAfford = ego.Value >= unlockable.m_cost; // approx: GameData_Currency.Value getter inlined (read of m_amount)
                // approx: PlayerPrefBool.Value getters inlined natively (read of m_value)
                if (PlayerPrefSerializedValue<bool, int>.__f_m_value(UnlockablesDebugWindow.__f_m_ignoreEGOCost(self)))
                    canAfford = true;
                bool ready = PlayerPrefSerializedValue<bool, int>.__f_m_value(UnlockablesDebugWindow.__f_m_ignoreRequirements(self));
                Color colour = ready ? new Color(0.64f, 0.51f, 0.28f, 1f) : new Color(0.66f, 0.66f, 0.66f, 1f);
                Vector2 offset = self.Offset;
                float scale = PlayerPrefValue<float>.__f_m_value(UnlockablesDebugWindow.__f_m_scale(self));
                float x = scale * (unlockable.Position.x * 100f) + offset.x;
                float y = scale * (unlockable.Position.y * 100f) + offset.y;
                Vector2 one = Vector2.one;
                scale = PlayerPrefValue<float>.__f_m_value(UnlockablesDebugWindow.__f_m_scale(self));
                float w = scale * (one.x * 100f);
                float h = scale * (one.y * 100f);
                global::Core.Utils.GUIHelper.ColouredBox(new Rect(x, y, w, h), colour);
                float half = h * 0.5f;
                global::Core.Utils.GUIHelper.Label(new Rect(x, y, w, half), unlockable.name);
                GUI.enabled = ready && canAfford;
                string text = string.Format("Unlock (e{0})", unlockable.m_cost);
                if (!ready)
                    text = "Not Ready";
                if (!canAfford)
                    text = string.Format("No EGO (e{0})", unlockable.m_cost);
                global::Core.Utils.GUIHelper.Button(new Rect(x, half + y, w, half), text);
                GUI.enabled = true;
            }
        }

        // ================================================================ SpawnDebugWindow

        [Restores("Core.Actors.Debugging.SpawnDebugWindow", "Draw")]
        public static void SpawnDebugWindow_Draw(global::Core.Actors.Debugging.SpawnDebugWindow self, float a_windowWidth, float a_windowHeight)
        {
            GUILayout.BeginArea(new Rect(0f, 0f, global::Core.Actors.Debugging.SpawnDebugWindow.__f_m_panelWidth(self), a_windowHeight));
            GUILayout.BeginVertical("box", Array.Empty<GUILayoutOption>());
            global::Core.Actors.Debugging.SpawnDebugWindow.__f_m_listScrollPosition(self) = GUILayout.BeginScrollView(global::Core.Actors.Debugging.SpawnDebugWindow.__f_m_listScrollPosition(self), Array.Empty<GUILayoutOption>());
            Dictionary<Type, HashSet<global::Core.Actors.ActorType>> actorTypes = global::Core.Actors.Debugging.SpawnDebugWindow.__f_m_actorTypes(self);
            if (actorTypes != null && actorTypes.Count > 0)
            {
                foreach (KeyValuePair<Type, HashSet<global::Core.Actors.ActorType>> pair in actorTypes)
                {
                    Type key = pair.Key;
                    int index = global::Core.Actors.Debugging.SpawnDebugWindow.__f_m_selectedTypes(self).IndexOf(key);
                    bool selected = index != -1;
                    bool toggled = GUILayout.Toggle(selected, key.Name, Array.Empty<GUILayoutOption>());
                    if (selected == toggled && global::Core.Debugging.UI.DebugGUILayout.TryLayoutHit())
                        toggled = index == -1;
                    if ((index != -1) != toggled)
                    {
                        if (toggled)
                            global::Core.Actors.Debugging.SpawnDebugWindow.__f_m_selectedTypes(self).Add(key);
                        else
                            global::Core.Actors.Debugging.SpawnDebugWindow.__f_m_selectedTypes(self).Remove(key);
                    }
                }
            }
            GUILayout.FlexibleSpace();
            GUILayout.EndScrollView();
            GUILayout.EndVertical();
            GUILayout.EndArea();

            float panelWidth = global::Core.Actors.Debugging.SpawnDebugWindow.__f_m_panelWidth(self);
            GUILayout.BeginArea(new Rect(global::Core.Actors.Debugging.SpawnDebugWindow.__f_m_padding(self) + panelWidth, 0f,
                global::Core.Actors.Debugging.SpawnDebugWindow.__f_m_contentWidth(self), a_windowHeight));
            GUILayout.BeginVertical("box", Array.Empty<GUILayoutOption>()); // approx: inlined as BeginVertical(GUIContent.none, style, options)
            global::Core.Actors.Debugging.SpawnDebugWindow.__f_m_contentScrollPosition(self) = GUILayout.BeginScrollView(global::Core.Actors.Debugging.SpawnDebugWindow.__f_m_contentScrollPosition(self), Array.Empty<GUILayoutOption>());
            List<Type> selectedTypes = global::Core.Actors.Debugging.SpawnDebugWindow.__f_m_selectedTypes(self);
            if (selectedTypes != null && selectedTypes.Count > 0)
            {
                foreach (Type type in selectedTypes)
                {
                    actorTypes = global::Core.Actors.Debugging.SpawnDebugWindow.__f_m_actorTypes(self);
                    if (actorTypes == null || actorTypes.Count <= 0 || actorTypes[type] == null)
                        continue;
                    if (global::Core.Actors.Debugging.SpawnDebugWindow.__f_m_actorTypes(self)[type].Count <= 0)
                        continue;
                    foreach (global::Core.Actors.ActorType actorType in global::Core.Actors.Debugging.SpawnDebugWindow.__f_m_actorTypes(self)[type])
                    {
                        if (GUILayout.Button(actorType.name, Array.Empty<GUILayoutOption>()) || global::Core.Debugging.UI.DebugGUILayout.TryLayoutHit())
                        {
                            var positions = global::Core.Actors.Modules.PositionModule.Component.Components;
                            global::Core.Actors.Actor player = SingletonManager<global::Core.Player.PlayerManager>.Instance.LocalPrimaryPlayer;
                            global::Core.Actors.Modules.PositionModule.Component comp = positions.Get(player.Id);
                            global::Core.Actors.Modules.PositionModule.Component.LevelPosition pos = global::Core.Actors.Modules.PositionModule.Component.__f_m_levelPosition(ref comp);
                            // approx: inlined LevelPosition.get_WorldPosition and LevelPosition.Set(Vector3) (both restored; same statements)
                            pos.Set(pos.WorldPosition + Vector3.forward);
                            SingletonManager<global::Core.Actors.ActorManager>.Instance.CreateActorWithPosition(actorType, pos, -1, null, "", -1, false, false, false, 0);
                        }
                    }
                }
            }
            GUILayout.FlexibleSpace();
            GUILayout.EndScrollView();
            GUILayout.EndVertical();
            GUILayout.EndArea();
        }
        // ================================================================ MapDebugWindow

        [Restores("Core.Map.MapDebugWindow", "Draw")]
        public static void MapDebugWindow_Draw(global::Core.Map.MapDebugWindow self, float a_windowWidth, float a_windowHeight)
        {
            Texture mapTex = null;
            Texture overlayTex = null;
            if (SingletonManager<global::Core.Managers.Common.RuntimeManager>.Instance.RuntimeState != global::Core.Managers.Common.RuntimeManager.ERuntimeState.Ready)
                return;
            if (SingletonManager<global::Core.Player.PlayerManager>.Instance == null)
                return;
            global::Core.Map.MapManager mapManager = SingletonManager<global::Core.Map.MapManager>.Instance;
            if (mapManager == null)
                return;
            ref int playerIndex = ref global::Core.Map.MapDebugWindow.__f_m_playerIndex(self);
            if (playerIndex < 0 || playerIndex >= SingletonManager<global::Core.Player.PlayerManager>.Instance.ActiveLocalActors.Count)
                playerIndex = 0;
            global::Core.Input.Wrapper.ELocalPlayerId localId = SingletonManager<global::Core.Player.PlayerManager>.Instance.ActiveLocalActors[playerIndex].LocalId;

            GUILayout.BeginHorizontal(Array.Empty<GUILayoutOption>());
            if (GUILayout.Button("\u25C0", Array.Empty<GUILayoutOption>()))
            {
                playerIndex--;
                MapDebugWindow_CheckSelectionInline(self); // approx: inlined CheckSelection (same statements written out)
            }
            GUILayout.Box(string.Format("Player: {0} :: {1}", playerIndex, localId.ToString()), new GUILayoutOption[] { GUILayout.MinWidth(196f) });
            if (GUILayout.Button("\u25B6", Array.Empty<GUILayoutOption>()))
            {
                playerIndex++;
                MapDebugWindow_CheckSelectionInline(self); // approx: inlined CheckSelection (same statements written out)
            }
            GUILayout.EndHorizontal();

            if (!mapManager.GetMapRenderTextures(localId, out mapTex, out overlayTex))
            {
                GUILayout.Label("No map textures found for local player " + localId.ToString(), Array.Empty<GUILayoutOption>());
                return;
            }
            PlayerPrefFloat scalePref = global::Core.Map.MapDebugWindow.__f_m_scale(self);
            scalePref.Draw_Slider(1f, 100f, global::Core.Utils.GUIStyleHelper.GetStyle("Label"));
            // approx: MapDrawCount getter inlined natively (read of m_activeMapDrawCount)
            GUILayout.Label(string.Format("Map drawer count = {0}", mapManager.m_activeMapDrawCount), Array.Empty<GUILayoutOption>());
            if (GUILayout.Button("Regenerate Map", Array.Empty<GUILayoutOption>()))
            {
                global::Core.Grids.GridManager.Grid grid = SingletonManager<global::Core.Grids.GridManager>.Instance.GetActiveGrid(localId);
                global::Core.Map.MapManager.MapDrawResources res = mapManager.GetMapDrawResources(grid);
                res.EnsureResources(true);
                res.InvokeRedraw();
            }
            if (GUILayout.Button("Regenerate Filters", Array.Empty<GUILayoutOption>()))
            {
                global::Core.Map.MapManager.PlayerDrawResources res = mapManager.GetPlayerDrawResources(localId);
                res.FlushCellCache();
                res.EnsureResources(true);
                // approx: inlined PlayerDrawResources.InvokeRedraw (written out)
                global::Core.Map.MapManager.PlayerDrawResources.__f_m_cellIDX(res) = 0;
                global::Core.Map.MapManager.PlayerDrawResources.__f_m_totalSubNum(res) = global::Core.Map.MapManager.PlayerDrawResources.__f_m_grid(res).Cells.Length;
                global::Core.Map.MapManager.PlayerDrawResources.__f_m_needsAnotherPass(res) = false;
            }

            if (mapTex != null)
            {
                GUILayout.Label(string.Format("Map Texture: {0} x {1}", mapTex.width, mapTex.height), Array.Empty<GUILayoutOption>());
                GUIContent content = new GUIContent(string.Empty, Texture2D.whiteTexture, string.Empty);
                GUIStyle none = GUIStyle.none;
                GUILayoutOption[] options = new GUILayoutOption[2];
                options[0] = GUILayout.Width((float)mapTex.width * PlayerPrefValue<float>.__f_m_value(global::Core.Map.MapDebugWindow.__f_m_scale(self)));
                options[1] = GUILayout.Height((float)mapTex.height * PlayerPrefValue<float>.__f_m_value(global::Core.Map.MapDebugWindow.__f_m_scale(self)));
                Rect rect = GUILayoutUtility.GetRect(content, none, options);
                GUI.DrawTexture(rect, mapTex, ScaleMode.ScaleAndCrop, false, 0f, new Color(1f, 1f, 1f, 1f), 0f, 0f);
            }
            else
            {
                GUILayout.Label("No map texture found for local player " + localId.ToString(), Array.Empty<GUILayoutOption>());
            }

            if (overlayTex != null)
            {
                GUILayout.Label(string.Format("Overlay Texture: {0} x {1}", overlayTex.width, overlayTex.height), Array.Empty<GUILayoutOption>());
                GUIContent content = new GUIContent(string.Empty, Texture2D.whiteTexture, string.Empty);
                GUIStyle none = GUIStyle.none;
                GUILayoutOption[] options = new GUILayoutOption[2];
                options[0] = GUILayout.Width((float)overlayTex.width * PlayerPrefValue<float>.__f_m_value(global::Core.Map.MapDebugWindow.__f_m_scale(self)));
                options[1] = GUILayout.Height((float)overlayTex.height * PlayerPrefValue<float>.__f_m_value(global::Core.Map.MapDebugWindow.__f_m_scale(self)));
                Rect rect = GUILayoutUtility.GetRect(content, none, options);
                GUI.DrawTexture(rect, overlayTex, ScaleMode.ScaleAndCrop, false, 0f, new Color(1f, 1f, 1f, 1f), 0f, 0f);
                return;
            }
            GUILayout.Label("No overlay texture found for local player " + localId.ToString(), Array.Empty<GUILayoutOption>());
        }

        // statements of MapDebugWindow.CheckSelection as native inlines them into Draw
        private static void MapDebugWindow_CheckSelectionInline(global::Core.Map.MapDebugWindow self)
        {
            ref int playerIndex = ref global::Core.Map.MapDebugWindow.__f_m_playerIndex(self);
            if (playerIndex < 0)
                playerIndex = SingletonManager<global::Core.Player.PlayerManager>.Instance.ActiveLocalActors.Count - 1;
            else if (playerIndex >= SingletonManager<global::Core.Player.PlayerManager>.Instance.ActiveLocalActors.Count)
                playerIndex = 0;
        }
        // ================================================================ TechTreeDebugWindow

        [Restores("Core.TechTree.TechTreeDebugWindow", "Draw")]
        public static void TechTreeDebugWindow_Draw(global::Core.TechTree.TechTreeDebugWindow self, float a_windowWidth, float a_windowHeight)
        {
            // approx: inlined SingletonManager<GameDataManager>.Instance (Unity null check on s_instance)
            if (SingletonManager<GameDataManager>.Instance == null)
                return;
            global::Core.TechTree.TechTreeSO.Instance techTree = SingletonManager<GameDataManager>.Instance.m_techTree;
            if (techTree == null)
                return;
            int currentTier = global::Core.TechTree.TechTreeSO.Instance.__f_m_currentTier(techTree);
            float columnWidth = a_windowWidth * 0.25f;
            bool validTier = false;

            // first column: tiers
            GUILayout.BeginArea(new Rect(0f, 0f, columnWidth, a_windowHeight));
            global::Core.TechTree.TechTreeDebugWindow.__f_m_firstColumn(self) = GUILayout.BeginScrollView(global::Core.TechTree.TechTreeDebugWindow.__f_m_firstColumn(self), Array.Empty<GUILayoutOption>());
            for (int i = 0; i < techTree.Source.Tiers.Count; i++)
            {
                global::Core.TechTree.TechTreeSO.Tier tier = techTree.Source.Tiers[i];
                _ = tier;
                float r = 1f, g = 1f, b = 1f;
                if (i < currentTier)
                {
                    r = 0f; g = 1f; b = 0f;
                }
                else if (currentTier < i)
                {
                    g = 0f; b = 0f;
                }
                GUI.color = new Color(r, g, b, 1f);
                int selectedTier = global::Core.TechTree.TechTreeDebugWindow.__f_m_selectedTier(self);
                if (GUILayout.Toggle(selectedTier == i, string.Format("Tier {0}", i), "Button", Array.Empty<GUILayoutOption>()))
                    global::Core.TechTree.TechTreeDebugWindow.__f_m_selectedTier(self) = i;
                GUI.color = new Color(1f, 1f, 1f, 1f);
            }
            GUILayout.EndScrollView();
            GUILayout.EndArea();

            // second column: packages of the selected tier
            GUILayout.BeginArea(new Rect(columnWidth, 0f, columnWidth, a_windowHeight));
            global::Core.TechTree.TechTreeDebugWindow.__f_m_secondColumn(self) = GUILayout.BeginScrollView(global::Core.TechTree.TechTreeDebugWindow.__f_m_secondColumn(self), Array.Empty<GUILayoutOption>());
            int sel = global::Core.TechTree.TechTreeDebugWindow.__f_m_selectedTier(self);
            if (sel >= 0 && sel < techTree.Source.Tiers.Count)
            {
                validTier = true;
                global::Core.TechTree.TechTreeSO.Tier tier = techTree.Source.Tiers[sel];
                for (int j = 0; j < tier.Packages.Count; j++)
                {
                    global::Core.TechTree.TechTreeSO.Package package = tier.Packages[j];
                    float r = 1f, b = 1f;
                    if (techTree.IsUnlocked(global::Core.TechTree.TechTreeSO.Package.__f_m_id(package)))
                    {
                        r = 0f; b = 0f;
                    }
                    GUI.color = new Color(r, 1f, b, 1f);
                    int selectedPackage = global::Core.TechTree.TechTreeDebugWindow.__f_m_selectedPackage(self);
                    string label = string.Format("Package {0} ({1})", j, package.Name.GetTranslation(global::Core.Input.Wrapper.ELocalPlayerId.None));
                    if (GUILayout.Toggle(selectedPackage == j, label, "button", Array.Empty<GUILayoutOption>()))
                        global::Core.TechTree.TechTreeDebugWindow.__f_m_selectedPackage(self) = j;
                    GUI.color = new Color(1f, 1f, 1f, 1f);
                }
            }
            GUILayout.EndScrollView();
            GUILayout.EndArea();

            bool validPackage = false;
            if (validTier && global::Core.TechTree.TechTreeDebugWindow.__f_m_selectedPackage(self) >= 0)
            {
                validPackage = global::Core.TechTree.TechTreeDebugWindow.__f_m_selectedPackage(self)
                    < techTree.Source.Tiers[global::Core.TechTree.TechTreeDebugWindow.__f_m_selectedTier(self)].Packages.Count;
            }

            // third column: the selected package
            GUILayout.BeginArea(new Rect(columnWidth + columnWidth, 0f, (a_windowWidth - columnWidth) - columnWidth, a_windowHeight));
            global::Core.TechTree.TechTreeDebugWindow.__f_m_thirdColumn(self) = GUILayout.BeginScrollView(global::Core.TechTree.TechTreeDebugWindow.__f_m_thirdColumn(self), Array.Empty<GUILayoutOption>());
            if (validPackage)
            {
                global::Core.TechTree.TechTreeSO.Package package = techTree.Source.Tiers[global::Core.TechTree.TechTreeDebugWindow.__f_m_selectedTier(self)]
                    .Packages[global::Core.TechTree.TechTreeDebugWindow.__f_m_selectedPackage(self)];
                GUILayout.Label(package.Name.GetTranslation(global::Core.Input.Wrapper.ELocalPlayerId.None), Array.Empty<GUILayoutOption>());
                GUILayout.Space(10f);
                foreach (global::Core.TechTree.Package.PackageContents contents in package.Contents)
                {
                    // approx: inlined PackageContents.Description (m_overrideDescription.GetOrElse(GetDescriptionInternal()))
                    global::Core.Localization.LocalizedString fallback = contents.GetDescriptionInternal();
                    ref global::Core.Common.OverrideValue<global::Core.Localization.LocalizedString> ov = ref global::Core.TechTree.Package.PackageContents.__f_m_overrideDescription(contents);
                    global::Core.Localization.LocalizedString description = ov.Override ? global::Core.Common.OverrideValue<global::Core.Localization.LocalizedString>.__f_m_value(ref ov) : fallback;
                    GUILayout.Label("- " + description.GetTranslation(global::Core.Input.Wrapper.ELocalPlayerId.None), Array.Empty<GUILayoutOption>());
                }
                GUILayout.Space(10f);
                if (currentTier < global::Core.TechTree.TechTreeDebugWindow.__f_m_selectedTier(self))
                {
                    GUI.enabled = false;
                    GUILayout.Button("Tier Locked", Array.Empty<GUILayoutOption>());
                    GUI.enabled = true;
                }
                else if (global::Core.TechTree.TechTreeSO.Instance.__f_m_purchasedPackages(techTree).Contains(global::Core.TechTree.TechTreeSO.Package.__f_m_id(package)))
                {
                    GUI.enabled = false;
                    GUILayout.Button("Unlocked", Array.Empty<GUILayoutOption>());
                    GUI.enabled = true;
                }
                else
                {
                    if (GUILayout.Button(string.Format("Purchase for {0}", package.EGOCost), Array.Empty<GUILayoutOption>()))
                        global::Core.Commands.CMD_TechTree_UnlockPackage.PurchasePackage(global::Core.TechTree.TechTreeSO.Package.__f_m_id(package), true);
                    if (GUILayout.Button("Purchase for free", Array.Empty<GUILayoutOption>()))
                        global::Core.Commands.CMD_TechTree_UnlockPackage.PurchasePackage(global::Core.TechTree.TechTreeSO.Package.__f_m_id(package), false);
                }
                if (GUILayout.Button("Unlock all packages", Array.Empty<GUILayoutOption>()) && techTree != null)
                {
                    global::Core.TechTree.TechTreeSO.HostInstance host = techTree as global::Core.TechTree.TechTreeSO.HostInstance;
                    if (host != null)
                        host.DEBUG_UnlockAll();
                }
            }
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }
    }
}
