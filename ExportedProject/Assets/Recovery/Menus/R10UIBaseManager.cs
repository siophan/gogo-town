using System;
using System.Collections.Generic;
using Core.Cameras;
using Core.Input.Wrapper;
using Core.Managers;
using Core.Managers.Common;
using Core.Options;
using Core.Player;
using Core.States;
using Core.UI;
using Core.UI.Menus;
using Core.UI.Menus.ChatHUD;
using DG.Tweening;
using UnityEngine;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.UI;
using MC = Core.UI.UIMenuController;

namespace GGT.Recovery.Menus {
    // Pass 10, area uibase: the rest of Core.UI.UIManager (player stacks, canvas scale) and
    // Core.UI.UIRegistry (Preload / OnMenusLoaded).
    public static class R10UIBaseManager {
        const string T = "Core.UI.UIManager";

        [Restores(T, "Awake")]
        public static void Awake(UIManager self) {
            if (self.m_testAreas == null) return;
            Transform[] areas = self.m_testAreas;
            for (int i = 0; i < areas.Length; i++)
                areas[i].gameObject.SetActive(false);
        }

        [Restores(T, "PostInitInternal")]
        public static void PostInitInternal(UIManager self) {
            SingletonManager<PlayerManager>.Instance.OnLocalPlayerJoined.AddListener(new Action<ELocalPlayerId>(self.EVENT_OnLocalPlayerJoined));
            SingletonManager<PlayerManager>.Instance.OnLocalPlayerLeft.AddListener(new Action<ELocalPlayerId>(self.EVENT_OnLocalPlayerLeft));
            GameOptions.AddEventListener(EOptionsKeys.ui_scaling, new Action<EOptionsKeys>(self.EVENT_OnUIScaleChange));
            self.SetCanvasScale();
        }

        [Restores(T, "EVENT_OnLocalPlayerJoined")]
        public static void EVENT_OnLocalPlayerJoined(UIManager self, ELocalPlayerId a_playerId) {
            self.CreateStackForPlayer(a_playerId);
            self.LayoutPlayerStacks();
        }

        [Restores(T, "EVENT_OnUIScaleChange")]
        public static void EVENT_OnUIScaleChange(UIManager self, EOptionsKeys a_obj) {
            self.SetCanvasScale();
        }

        [Restores(T, "EVENT_OnLocalPlayerLeft")]
        public static void EVENT_OnLocalPlayerLeft(UIManager self, ELocalPlayerId a_playerId) {
            self.LayoutPlayerStacks();
        }

        [Restores(T, "SetCanvasScale")]
        public static void SetCanvasScale(UIManager self) {
            float value = GameOptions.Options.GetOption(EOptionsKeys.ui_scaling, 1f);
            if (0.5f > value) value = 0.5f;
            else if (value > 1f) value = 1f;
            float scale = 1f / value;
            if (Mathf.Approximately(value, 1f)) scale = 1f;
            float y = scale * self.m_defaultUIResolution.y;
            float x = scale * self.m_defaultUIResolution.x;
            Vector2 resolution = new Vector2(x, y);
            self.m_rootCanvas.GetComponent<CanvasScaler>().referenceResolution = resolution;
            foreach (ELocalPlayerId id in SingletonManager<PlayerManager>.Instance.LocalPlayerIds) {
                UIStack stack = self.GetStackForPlayer(id);
                CanvasScaler scaler = stack.Scaler; // approx: inlined UIStack.get_Scaler (same lazy GetComponent body)
                if (SingletonManager<PlayerManager>.Instance.LocalPlayerIds.Count <= 2)
                    scaler.referenceResolution = resolution;
                else
                    scaler.referenceResolution = new Vector2(x + x, y + y);
            }
        }

        [Restores(T, "CreateStackForPlayer")]
        public static void CreateStackForPlayer(UIManager self, ELocalPlayerId a_localId) {
            if (self.m_playerStacks.TryGetValue(a_localId, out UIStack existing))
                throw new Exception(string.Format("Already have a UIStack for {0}", a_localId));
            Transform parent = self.m_playerCanvasContainer;
            if (a_localId == ELocalPlayerId.Primary) parent = self.m_primaryContainer;
            Canvas canvas = UnityEngine.Object.Instantiate(self.m_playerUICanvasPrefab, parent);
            UIStack stack = new UIStack(a_localId, canvas, false);
            self.m_playerStacks[a_localId] = stack;
            if (a_localId == ELocalPlayerId.Primary) stack.SetRectMaskState(false);
            if (SingletonManager<GameManager>.Instance.StateMachine.CurrentState is GameState_Run) {
                self.LayoutPlayerStacks();
                stack.Open<UIMenu_HUD>(null);
            }
            IState state = SingletonManager<GameManager>.Instance.StateMachine.CurrentState;
            if (state is GameState_Run || state is GameState_Cinematic || state is GameState_Pause)
                stack.Open<UIMenu_ChatHUD>(null);
        }

        [Restores(T, "RemoveStackForPlayer")]
        public static void RemoveStackForPlayer(UIManager self, ELocalPlayerId a_playerId) {
            if (self.m_playerStacks.TryGetValue(a_playerId, out UIStack stack)) {
                stack.Dispose();
                self.m_playerStacks.Remove(a_playerId);
            }
        }

        [Restores(T, "LayoutPlayerStacks")]
        public static void LayoutPlayerStacks(UIManager self) {
            if (self.m_playerStacks.TryGetValue(ELocalPlayerId.Primary, out UIStack primary))
                primary.SetRectMaskState(SingletonManager<PlayerManager>.Instance.ActiveLocalActors.Count > 1);
            foreach (KeyValuePair<ELocalPlayerId, UIStack> pair in self.m_playerStacks) {
                Rect rect = SingletonManager<CameraManager>.Instance.GetRectForPlayer(pair.Key);
                self.SetRectForPlayer(pair.Value, rect);
                pair.Value.m_canvas.gameObject.SetActive(true);
            }
        }

        [Restores(T, "SetRectForPlayer")]
        public static void SetRectForPlayer(UIManager self, UIStack a_stack, Rect a_rect) {
            a_stack.m_container.anchorMin = new Vector2(a_rect.x, a_rect.y);
            a_stack.m_container.anchorMax = new Vector2(a_rect.width + a_rect.x, a_rect.height + a_rect.y);
            Vector2 resolution = self.m_rootCanvas.GetComponent<CanvasScaler>().referenceResolution;
            CanvasScaler scaler = a_stack.m_canvas.GetComponent<CanvasScaler>();
            if (SingletonManager<PlayerManager>.Instance.ActiveLocalActors.Count <= 2)
                scaler.referenceResolution = resolution;
            else
                scaler.referenceResolution = new Vector2(resolution.x + resolution.x, resolution.y + resolution.y);
            a_stack.m_canvas.gameObject.SetActive(false);
            a_stack.m_canvas.gameObject.SetActive(true);
        }

        [Restores(T, "IsCurtainAnimating")]
        public static bool IsCurtainAnimating(UIManager self) {
            return DOTween.IsTweening(self.m_curtain, false);
        }

        // ==== Core.UI.UIRegistry ===================================================================

        // UIRegistry.Preload is deliberately left a placeholder: native calls
        // Addressables.LoadAssetsAsync<GameObject>(label, null) and adds OnMenusLoaded to Completed; the exported
        // project has no Addressables catalog, and the menus are provided at boot by the BootServices.UI adapter,
        // which replaces UIManager.DoPreloadInternal. OnMenusLoaded below is therefore not reached at boot.

        [Restores("Core.UI.UIRegistry", "OnMenusLoaded")]
        public static void Registry_OnMenusLoaded(UIRegistry self, AsyncOperationHandle<IList<GameObject>> a_results) {
            self.m_menuCollection = new Dictionary<Type, MC>();
            self.m_layerMenus = new Dictionary<UILayerDef, MC>();
            foreach (GameObject prefab in a_results.Result) {
                MC menu = prefab.GetComponent<MC>();
                if (!menu) continue;
                Type type = menu.GetType();
                if (self.m_menuCollection.ContainsKey(type))
                    throw new Exception(string.Format("Menu already exists with type {0} on {1}", type, menu));
                self.m_menuCollection.Add(type, menu);
                if (menu.m_type != MC.EType.Layer) continue;
                if (self.m_layerMenus.ContainsKey(menu.m_layer))
                    throw new Exception(string.Format("Layer menu already exists for {0} ({1}), unable to add {2}",
                        menu.m_layer, self.m_layerMenus[menu.m_layer], menu));
                self.m_layerMenus[menu.m_layer] = menu;
            }
            self.m_menus.Clear();
            self.m_menus.AddRange(self.m_menuCollection.Keys);
            self.m_menus.Sort((a, b) => string.CompareOrdinal(a.FullName, b.FullName)); // <>c.<OnMenusLoaded>b__10_0
            self.Preloading = false;
        }
    }
}
