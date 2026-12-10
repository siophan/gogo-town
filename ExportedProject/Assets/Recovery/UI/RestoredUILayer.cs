using System;
using System.Collections.Generic;
using Core.UI;
using Core.UI.Transitions;
using UnityEngine;
using MC = Core.UI.UIMenuController;
using Object = UnityEngine.Object;

namespace GGT.Recovery.UI {
    // Core.UI.UILayer, translated from native code (Recovery/isil-annotated/UILayer.txt).
    public static class RestoredUILayer {
        [Restores("Core.UI.UILayer", "IsTransitioning")]
        public static bool IsTransitioning(UILayer self) {
            var transitions = UIStack.__bf_Transitions(self.Stack);
            if (transitions.IsTransitioning(self.LayerMenuInstance)) return true;
            foreach (var menu in self.Menus)
                if (UIStack.__bf_Transitions(self.Stack).IsTransitioning(menu)) return true;
            return false;
        }

        [Restores("Core.UI.UILayer", "Instantiate")]
        public static T Instantiate<T>(UILayer self, T menuPrefab) where T : MC {
            Transform parent = self.Transform;
            if (menuPrefab.m_type != MC.EType.Layer && self.LayerMenuInstance && self.LayerMenuInstance.m_layerContainer)
                parent = self.LayerMenuInstance.m_layerContainer;
            return Object.Instantiate(menuPrefab, parent, false);
        }

        [Restores("Core.UI.UILayer", "OnHideForScreenshot")]
        public static void OnHideForScreenshot(UILayer self, bool hidden) {
            if (self.LayerMenuInstance) self.LayerMenuInstance.OnHideForScreenshot(hidden);
            foreach (var menu in self.Menus) menu.OnHideForScreenshot(hidden);
        }

        [Restores("Core.UI.UILayer", "GetFirstLoadedMenuOfType")]
        public static bool GetFirstLoadedMenuOfType(UILayer self, Type type, MC menuPrefab, out MC menu, bool removeFromList) {
            menu = null;
            switch (menuPrefab.m_type) {
                case MC.EType.InstancedMenu:
                case MC.EType.UniqueMenu:
                    if (self.TryGetMenu(type, self.Menus, out menu, removeFromList)) return true;
                    return self.TryGetMenu(type, self.PooledMenus, out menu, removeFromList);
                case MC.EType.Layer:
                    var layerMenu = self.LayerMenuInstance;
                    if (layerMenu) {
                        if (layerMenu.GetType() != type)
                            throw new Exception(string.Format("Layer {0} as LayerMenu of non matching type: {1}.  Expected {2}", self.Def, layerMenu.GetType(), type));
                        menu = layerMenu;
                        return true;
                    }
                    if (!self.TryGetMenu(type, self.PooledMenus, out menu, removeFromList)) return false;
                    return menu.m_type == MC.EType.Layer;
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }

        [Restores("Core.UI.UILayer", "TryGetMenu")]
        public static bool TryGetMenu(UILayer self, Type type, List<MC> list, out MC menu, bool removeFromList) {
            for (int i = 0; i < list.Count; i++) {
                if (list[i].GetType() != type) continue;
                menu = list[i];
                if (removeFromList) list.RemoveAt(i);
                return true;
            }
            menu = null;
            return false;
        }

        [Restores("Core.UI.UILayer", "AddToLayer")]
        public static void AddToLayer(UILayer self, MC menu) {
            while (true) {
                if (menu.m_type != MC.EType.Layer) self.Menus.Add(menu);
                else self.LayerMenuInstance = menu;
                if (self.LayerMenuInstance) return;
                var stack = self.Stack;
                var layerMenu = UIManager.Instance.m_registry.GetLayerMenu(self.Def);
                if (!layerMenu) return;
                menu = stack.GetOrCreateMenu(layerMenu.GetType());   // native: tail call folded into a loop
            }
        }

        [Restores("Core.UI.UILayer", "RemoveFromLayer")]
        public static void RemoveFromLayer(UILayer self, MC menu, out bool wasLayerMenu) {
            if (menu.m_type == MC.EType.Layer && self.LayerMenuInstance == menu) { self.LayerMenuInstance = null; wasLayerMenu = true; }
            else { self.Menus.Remove(menu); wasLayerMenu = false; }   // native: the Remove result is discarded
            if (menu.m_type == MC.EType.InstancedMenu) {
                var transitions = UIStack.__bf_Transitions(self.Stack);
                TransitionManager.Clear(menu, ref transitions.m_newTransitions, "new");
                TransitionManager.Clear(menu, ref transitions.m_completedTransitions, "completed");
                TransitionManager.Clear(menu, ref transitions.m_activeTransitions, "active");
                Object.Destroy(menu.gameObject);
                return;
            }
            self.PooledMenus.Add(menu);
        }
    }
}
