using System;
using System.Collections.Generic;
using Core.Common;
using Core.Managers.Common;
using Core.States;
using Core.Tools.Extensions;
using Core.UI;
using Core.UI.Menus;
using UnityEngine;
using UnityEngine.UI;
using EState = Core.UI.UIBehaviour.EState;
using TState = Core.UI.UIBehaviour.ETransitioningState;
using MC = Core.UI.UIMenuController;
using Object = UnityEngine.Object;

namespace GGT.Recovery.UI {
    // Core.UI.UIStack, translated from native code (Recovery/isil-annotated/UIStack.txt).
    // Where ISIL shows "Compare rA, rB" between two booleans the native instruction is `test`
    // (bitwise AND); those sites were checked against the raw disassembly.
    public static class RestoredUIStack {
        static bool ActiveOrTransitioning(UIBehaviour b) => b.m_active == TState.FalseToTrue || b.m_active == TState.TrueToFalse || b.m_active == TState.True;

        [Restores("Core.UI.UIStack", "get_RootCanvas")] public static Canvas get_RootCanvas(UIStack self) => self.m_canvas;
        [Restores("Core.UI.UIStack", "get_Layers")] public static List<UILayer> get_Layers(UIStack self) => self.m_layers;
        [Restores("Core.UI.UIStack", "get_OwnerId")] public static Core.Input.Wrapper.ELocalPlayerId get_OwnerId(UIStack self) => self.m_ownerId;
        [Restores("Core.UI.UIStack", "get_Container")] public static RectTransform get_Container(UIStack self) => self.m_container;
        [Restores("Core.UI.UIStack", "get_IsDebugUIHidden")] public static bool get_IsDebugUIHidden(UIStack self) => self.m_hiddenDebug;

        [Restores("Core.UI.UIStack", "get_Scaler")]
        public static CanvasScaler get_Scaler(UIStack self) {
            if (!self.m_scaler) self.m_scaler = self.m_canvas.GetComponent<CanvasScaler>();
            return self.m_scaler;
        }

        [Restores("Core.UI.UIStack", "get_CanPause")]
        public static bool get_CanPause(UIStack self) {
            if (self.m_closedThisFrame) return false;
            foreach (var layer in self.m_layers) {
                var layerMenu = layer.LayerMenuInstance;
                if (layerMenu && ActiveOrTransitioning(layerMenu) && !layerMenu.CanPause) return false;
                foreach (var menu in layer.Menus)
                    if (ActiveOrTransitioning(menu) && !menu.CanPause) return false;
            }
            return true;
        }

        [Restores("Core.UI.UIStack", "get_HasMouseInteraction")]
        public static bool get_HasMouseInteraction(UIStack self) => self.m_focusMenu ? self.m_focusMenu.m_hasMouseInteraction : false;

        [Restores("Core.UI.UIStack", "SetRectMaskState")]
        public static void SetRectMaskState(UIStack self, bool enabled) { if (self.m_rectMask2D) self.m_rectMask2D.enabled = enabled; }

        [Restores("Core.UI.UIStack", "Dispose")]
        public static void Dispose(UIStack self) {
            foreach (var layer in self.m_layers) self.CloseAll(layer, false);
            UIStack.__bf_Transitions(self).Dispose();
            Object.Destroy(self.m_canvas.gameObject);
        }

        [Restores("Core.UI.UIStack", "OnGameExit")]
        public static void OnGameExit(UIStack self, bool close) {
            foreach (var layer in self.m_layers) {
                if (layer.LayerMenuInstance) layer.LayerMenuInstance.OnGameExitInternal();
                for (int i = layer.Menus.Count - 1; i >= 0; i--) layer.Menus[i].OnGameExitInternal();
                for (int i = layer.PooledMenus.Count - 1; i >= 0; i--) layer.PooledMenus[i].OnGameExitInternal();
            }
            if (close) foreach (var layer in self.m_layers) self.CloseAll(layer, false);
        }

        [Restores("Core.UI.UIStack", "HideScreenshotUI")]
        public static void HideScreenshotUI(UIStack self, bool hidden, bool useLayerRules) { self.m_hiddenScreenshot = hidden; self.UpdateHideState(useLayerRules); }

        [Restores("Core.UI.UIStack", "HideDebugUI")]
        public static void HideDebugUI(UIStack self, bool hidden, bool useLayerRules) { self.m_hiddenDebug = hidden; self.UpdateHideState(useLayerRules); }

        [Restores("Core.UI.UIStack", "UpdateHideState")]
        public static void UpdateHideState(UIStack self, bool useLayerRules) {
            bool hidden = self.m_hiddenScreenshot || self.m_hiddenDebug;
            if (!useLayerRules) {
                self.m_canvas.enabled = !hidden;
                foreach (var layer in self.m_layers) layer.OnHideForScreenshot(hidden);
                return;
            }
            foreach (var layer in self.m_layers) {
                if (layer.Def.EnabledInScreenshots) continue;
                layer.Transform.GetComponent<Canvas>().enabled = !hidden;
                layer.OnHideForScreenshot(hidden);
            }
        }

        [Restores("Core.UI.UIStack", "InitLayers")]
        public static void InitLayers(UIStack self) {
            var defs = UIManager.Instance.m_layerDefinitions;
            for (int i = 0; i < defs.Length; i++) {
                var def = defs[i];
                if (self.m_isShared && !def.IsGlobal) continue;
                var go = new GameObject(string.Format("LAYER_{0}_{1}", i, def.Name));
                go.transform.SetParent(self.m_container.transform, false);
                go.layer = self.m_canvas.gameObject.layer;
                var canvas = go.AddComponent<Canvas>();
                go.AddComponent<GraphicRaycaster>();
                var rect = canvas.transform as RectTransform;
                if (rect) {
                    rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
                    rect.offsetMin = Vector2.zero; rect.offsetMax = Vector2.zero;
                }
                var layer = new UILayer(self, def, go.transform as RectTransform);
                layer.HasLayerMenu = UIManager.Instance.m_registry.GetLayerMenu(def);
                self.m_layers.Add(layer);
            }
        }

        [Restores("Core.UI.UIStack", "GetLayer")]
        public static UILayer GetLayer(UIStack self, UILayerDef def) {
            foreach (var layer in self.m_layers) if (layer.Def == def) return layer;
            throw new Exception(string.Format("Unable to find layer for def {0}", def));
        }

        [Restores("Core.UI.UIStack", "DoUpdate")]
        public static void DoUpdate(UIStack self, float deltaTime) {
            UIStack.__bf_Transitions(self).TickTransitions(deltaTime);
            self.m_closedThisFrame = false;
            for (int i = self.m_layers.Count - 1; i >= 0; i--) {
                var layer = self.m_layers[i];
                if (layer.LayerMenuInstance) layer.LayerMenuInstance.DoUpdateInternal(deltaTime);
                for (int j = layer.Menus.Count - 1; j >= 0; j--) layer.Menus[j].DoUpdateInternal(deltaTime);
            }
        }

        [Restores("Core.UI.UIStack", "DoLateUpdate")]
        public static void DoLateUpdate(UIStack self, float deltaTime) {
            for (int i = self.m_layers.Count - 1; i >= 0; i--) {
                var layer = self.m_layers[i];
                if (layer.LayerMenuInstance) layer.LayerMenuInstance.DoLateUpdateInternal(deltaTime);
                foreach (var menu in layer.Menus) menu.DoLateUpdateInternal(deltaTime);
            }
            if (!self.m_hasDeferredCloses) return;
            bool closed = false;
            for (int i = self.m_deferredClose.Count - 1; i >= 0; i--) {
                var menu = self.m_deferredClose[i];
                var layer = self.GetLayer(menu.m_layer);
                if ((layer.Menus.Count != 0 && layer.Menus.Contains(menu)) || layer.LayerMenuInstance == menu) {
                    self.CloseMenuInternal(layer, menu);
                    closed = true;
                }
            }
            if (closed) { self.RecalculateVisibility(); self.m_closedThisFrame = true; }
            self.m_deferredClose.Clear();
            self.m_hasDeferredCloses = false;
        }

        [Restores("Core.UI.UIStack", "TryOpenLayerMenu")]
        public static void TryOpenLayerMenu(UIStack self, UILayer layer) {
            var layerMenu = UIManager.Instance.m_registry.GetLayerMenu(layer.Def);
            if (!layerMenu) return;
            layer.AddToLayer(self.GetOrCreateMenu(layerMenu.GetType()));
        }

        [Restores("Core.UI.UIStack", "Open")]
        public static MC Open(UIStack self, Type menuType, MC.Delegate initDelegate) {
            var menu = self.GetOrCreateMenu(menuType);
            initDelegate?.Invoke(menu);
            self.GetLayer(menu.m_layer).AddToLayer(menu);
            self.RecalculateVisibility();
            return menu;
        }

        [Restores("Core.UI.UIStack", "Open")]
        public static T Open<T>(UIStack self, MC.Delegate initDelegate) where T : MC {
            var menu = self.GetOrCreateMenu(typeof(T));
            initDelegate?.Invoke(menu);
            self.GetLayer(menu.m_layer).AddToLayer(menu);
            self.RecalculateVisibility();
            return (T)menu;
        }

        [Restores("Core.UI.UIStack", "IsMenuActive")]
        public static bool IsMenuActive(UIStack self, Type menuType, bool checkTransitioning) {
            foreach (var layer in self.m_layers) {
                var layerMenu = layer.LayerMenuInstance;
                if (layer.HasLayerMenu && layerMenu && layerMenu.GetType().InheritsFrom(menuType))
                    return !checkTransitioning || ActiveOrTransitioning(layerMenu);
                foreach (var menu in layer.Menus)
                    if (menu.GetType().InheritsFrom(menuType)) return !checkTransitioning || ActiveOrTransitioning(menu);
            }
            return false;
        }

        [Restores("Core.UI.UIStack", "IsMenuActive")]
        public static bool IsMenuActive(UIStack self, Type menuType, int bindId, bool checkTransitioning) {
            foreach (var layer in self.m_layers)
                foreach (var menu in layer.Menus) {
                    if (!menu.GetType().InheritsFrom(menuType)) continue;
                    if (menu is UIMenu_ActorBind bind && UIMenu_ActorBind.__bf_BindTarget(bind) != bindId) continue;
                    return !checkTransitioning || ActiveOrTransitioning(menu);
                }
            return false;
        }

        [Restores("Core.UI.UIStack", "GetTopInstance")]
        public static MC GetTopInstance(UIStack self, Type type) {
            var prefab = UIManager.Instance.m_registry.GetMenu(type);
            var layer = self.GetLayer(prefab.m_layer);
            return layer.GetFirstLoadedMenuOfType(type, prefab, out var menu, false) ? menu : null;
        }

        [Restores("Core.UI.UIStack", "GetTopInstance")]
        public static T GetTopInstance<T>(UIStack self) where T : MC {
            var type = typeof(T);
            var prefab = UIManager.Instance.m_registry.GetMenu(type);
            var layer = self.GetLayer(prefab.m_layer);
            return layer.GetFirstLoadedMenuOfType(type, prefab, out var menu, false) ? menu as T : null;
        }

        [Restores("Core.UI.UIStack", "CloseTopInstance")]
        public static void CloseTopInstance<T>(UIStack self) where T : MC => self.CloseTopInstance(typeof(T));

        [Restores("Core.UI.UIStack", "CloseTopInstance")]
        public static void CloseTopInstance(UIStack self, Type menuType) {
            foreach (var layer in self.m_layers) {
                var layerMenu = layer.LayerMenuInstance;
                if (layerMenu && layerMenu.GetType() == menuType) { CloseAndRefresh(self, layerMenu); return; }
                foreach (var menu in layer.Menus)
                    if (menu.GetType() == menuType) { CloseAndRefresh(self, menu); return; }
            }
        }

        static void CloseAndRefresh(UIStack self, MC menu) {
            self.CloseMenuInternal(self.GetLayer(menu.m_layer), menu);
            self.RecalculateVisibility();
            self.m_closedThisFrame = true;
        }

        [Restores("Core.UI.UIStack", "CloseMenusForCinematic")]
        public static void CloseMenusForCinematic(UIStack self) {
            bool closed = false;
            foreach (var layer in self.m_layers) if (layer.Def.CloseOnCinematic) closed |= self.CloseAll(layer, true);
            if (closed) self.RecalculateVisibility();
        }

        [Restores("Core.UI.UIStack", "HasOpenCinematicLayers")]
        public static bool HasOpenCinematicLayers(UIStack self) {
            foreach (var layer in self.m_layers) if (layer.Def.CloseOnCinematic && layer.Menus.Count > 0) return true;
            return false;
        }

        [Restores("Core.UI.UIStack", "CloseMenuInternal")]
        public static void CloseMenuInternal(UIStack self, UILayer layer, MC view) {
            layer.RemoveFromLayer(view, out bool wasLayerMenu);
            view.OnCloseMenuInternal();
            view.Deactivate(false);
            if (wasLayerMenu && layer.Def.CloseAllOnLayerMenuClose)
                for (int i = layer.Menus.Count - 1; i >= 0; i--) self.CloseMenuInternal(layer, layer.Menus[i]);
        }

        [Restores("Core.UI.UIStack", "DeferredClose")]
        public static void DeferredClose(UIStack self, MC view) { self.m_deferredClose.Add(view); self.m_hasDeferredCloses = true; }

        [Restores("Core.UI.UIStack", "Close")]
        public static void Close(UIStack self, MC view) => CloseAndRefresh(self, view);

        [Restores("Core.UI.UIStack", "CloseAll")]
        public static bool CloseAll(UIStack self, UILayer layer, bool onlyCloseParentLayer) {
            bool closed = false;
            if (layer.LayerMenuInstance) { self.CloseMenuInternal(layer, layer.LayerMenuInstance); closed = true; }
            if (onlyCloseParentLayer && closed) return true;   // native: test sil,bpl
            for (int i = layer.Menus.Count - 1; i >= 0; i--) { self.CloseMenuInternal(layer, layer.Menus[i]); closed = true; }
            return closed;
        }

        [Restores("Core.UI.UIStack", "RecalculateVisibility")]
        public static void RecalculateVisibility(UIStack self) {
            var active = self.m_activeViewCache; var old = self.m_oldViewCache; var fresh = self.m_newViewCache;
            old.Clear(); old.AddRange(active); active.Clear();
            self.GetMenusForLayer(self.m_layers.Count - 1, ref self.m_activeViewCache);
            active = self.m_activeViewCache;
            fresh.Clear(); fresh.AddRange(active);
            for (int i = fresh.Count - 1; i >= 0; i--) {
                int index = old.IndexOf(fresh[i]);
                if (index == -1) continue;
                old.RemoveAt(index); fresh.RemoveAt(i);
            }
            foreach (var menu in old) menu.Deactivate(false);

            var focus = self.GetCurrentFocus();
            if (self.m_focusMenu != focus) {
                if (self.m_focusMenu && self.m_focusMenu.m_focus == EState.True) {
                    self.m_focusMenu.m_focus = EState.False;
                    self.m_focusMenu.OnFocusClearedInternal();
                }
                self.m_focusMenu = focus;
            }
            foreach (var menu in fresh) {
                self.GetLayer(menu.m_layer);
                if (MC.__bf_IsOpen(menu)) menu.Activate(true);
                else menu.OnOpenMenuInternal();
            }
            bool pause = false;
            foreach (var menu in active) if (menu.m_layer.PauseGame) { pause = true; break; }

            var focused = self.m_focusMenu;
            if (focused && focused.m_focus != EState.True && focused.m_active == TState.True &&
                (focused.m_focus == EState.False || focused.m_focus == EState.None)) {
                focused.m_focus = EState.True;
                focused.OnFocusSetInternal();
            }
            var time = TimeManager.Instance;
            if (!pause) { time.m_timePauseOverrides.Clear(self.m_timeHandle); return; }
            if (self.m_timeHandle.Value <= 0) self.m_timeHandle = StateHandler.HandleId.Create();
            time.m_timePauseOverrides.Set(self.m_timeHandle, true);
        }

        [Restores("Core.UI.UIStack", "GetCurrentFocus")]
        public static MC GetCurrentFocus(UIStack self) {
            for (int i = self.m_layers.Count - 1; i >= 0; i--) {
                var layer = self.m_layers[i];
                if (layer.Def.IgnoreFocus) continue;
                foreach (var menu in layer.Menus) if (self.m_activeViewCache.Contains(menu)) return menu;
                var layerMenu = layer.LayerMenuInstance;
                if (layerMenu && self.m_activeViewCache.Contains(layerMenu)) return layerMenu;
            }
            return null;
        }

        [Restores("Core.UI.UIStack", "GetMenus")]
        public static void GetMenus(UIStack self, ref List<MC> viewMenus) => self.GetMenusForLayer(self.m_layers.Count - 1, ref viewMenus);

        static bool AddLayerMenus(UILayer layer, List<MC> viewMenus) {
            bool added = false;
            if (layer.LayerMenuInstance) viewMenus.Add(layer.LayerMenuInstance);
            if (!layer.HasLayerMenu || layer.LayerMenuInstance) {
                for (int j = layer.Menus.Count - 1; j >= 0; j--) {
                    viewMenus.Add(layer.Menus[j]); added = true;
                    if (layer.Def.OnlyDisplayTop) break;
                }
            }
            return added;
        }

        [Restores("Core.UI.UIStack", "GetMenusForLayer")]
        public static void GetMenusForLayer(UIStack self, int layerIndex, ref List<MC> viewMenus) {
            for (int i = layerIndex; i >= 0; i--) {
                var layer = self.m_layers[i];
                bool added = AddLayerMenus(layer, viewMenus);
                if (layer.Def.HideOtherLayersWhenActive && added) {   // native: test [rax+42h],r14b
                    self.GetAlwaysActiveMenusForLayer(i - 1, ref viewMenus);
                    return;
                }
            }
        }

        [Restores("Core.UI.UIStack", "GetAlwaysActiveMenusForLayer")]
        public static void GetAlwaysActiveMenusForLayer(UIStack self, int layerIndex, ref List<MC> viewMenus) {
            for (int i = layerIndex; i >= 0; i--) {
                var layer = self.m_layers[i];
                if (!layer.Def.AlwaysVisible) continue;
                AddLayerMenus(layer, viewMenus);
            }
        }

        [Restores("Core.UI.UIStack", "GetOrCreateMenu")]
        public static MC GetOrCreateMenu(UIStack self, Type type) {
            var prefab = UIManager.Instance.m_registry.GetMenu(type);
            var layer = self.GetLayer(prefab.m_layer);
            if (layer.GetFirstLoadedMenuOfType(type, prefab, out var existing, true)) return existing;
            var menu = layer.Instantiate<MC>(prefab);
            var parent = layer.LayerMenuInstance == menu ? null : layer.LayerMenuInstance;
            menu.OnMenuCreated(self, parent);
            return menu;
        }

        [Restores("Core.UI.UIStack", "GetFirstChild")]
        public static MC GetFirstChild(UIStack self, UILayerDef layerDef) {
            var menus = self.GetLayer(layerDef).Menus;
            return menus.Count == 0 ? null : menus[menus.Count - 1];
        }

        [Restores("Core.UI.UIStack", "HasFocus")]
        public static bool HasFocus(UIStack self, MC menu) => self.m_focusMenu == menu;

        [Restores("Core.UI.UIStack", "OnStateChange")]
        public static void OnStateChange(UIStack self, IState newState) {
            bool closed = false;
            foreach (var layer in self.m_layers) {
                var allowed = layer.Def.m_allowedStates;
                if (allowed == null || allowed.Length == 0) continue;
                var stateType = newState.GetType();
                bool ok = false;
                foreach (var typeRef in allowed)
                    if (Core.Data.TypeRef.__f_m_type(typeRef).InheritsFrom(stateType)) { ok = true; break; }
                if (!ok) closed |= self.CloseAll(layer, false);
            }
            if (closed) self.RecalculateVisibility();
        }
    }
}
