using System;
using System.Collections.Generic;
using System.Linq;
using Core.States;
using Core.Tools.Extensions;
using Core.UI;
using MC = Core.UI.UIMenuController;

namespace GGT.Recovery.UI {
    // Core.UI.UIRegistry and Core.UI.UILayerDef, translated from native code
    // (Recovery/isil-annotated/UIRegistry.txt, UILayerDef.txt).
    // Not restored here: UIRegistry.Preload / OnMenusLoaded. They load the menu prefabs through an
    // Addressables label; the exported project has no Addressables catalog, so the Editor adapter
    // in BootServices.UI fills the same collections from the exported assets instead.
    public static class RestoredUIRegistry {
        [Restores("Core.UI.UIRegistry", "get_Menus")]
        public static List<Type> get_Menus(UIRegistry self) => self.m_menus;

        [Restores("Core.UI.UIRegistry", "GetMenuId")]
        public static int GetMenuId(UIRegistry self, Type type, out MC prefab) {
            for (int i = 0; i < self.m_menus.Count; i++) {
                if (self.m_menus[i] != type) continue;
                prefab = self.m_menuCollection[type];
                return i;
            }
            prefab = null;
            return -1;
        }

        [Restores("Core.UI.UIRegistry", "TryGetMenuFromId")]
        public static bool TryGetMenuFromId(UIRegistry self, int index, out Type type) {
            type = null;
            if (index < 0 || index >= self.m_menus.Count) return false;
            type = self.m_menus[index];
            return true;
        }

        [Restores("Core.UI.UIRegistry", "GetMenu")]
        public static T GetMenu<T>(UIRegistry self) where T : MC {
            foreach (var pair in self.m_menuCollection) if (pair.Key == typeof(T)) return (T)pair.Value;
            throw new Exception(string.Format("Unable to find menu with type {0}", typeof(T)));
        }

        [Restores("Core.UI.UIRegistry", "GetMenu")]
        public static MC GetMenu(UIRegistry self, Type type) {
            foreach (var pair in self.m_menuCollection) if (pair.Key == type) return pair.Value;
            throw new Exception(string.Format("Unable to find menu with type {0}", type));
        }

        [Restores("Core.UI.UIRegistry", "GetLayerMenu")]
        public static MC GetLayerMenu(UIRegistry self, UILayerDef layerDef) {
            foreach (var menu in self.m_menuCollection.Values)
                if (menu.m_layer == layerDef && menu.m_type == MC.EType.Layer) return menu;
            return null;
        }

        [Restores("Core.UI.UIRegistry", "GetLayerForMenuType")]
        public static UILayerDef GetLayerForMenuType(UIRegistry self, Type type) => self.GetMenu(type).m_layer;

        // --- UILayerDef ----------------------------------------------------------------
        [Restores("Core.UI.UILayerDef", "get_IsGlobal")]
        public static bool get_IsGlobal(UILayerDef self) => self.Targets.Contains(UILayerDef.ETarget.Global);

        [Restores("Core.UI.UILayerDef", "get_IsOnlyGlobal")]
        public static bool get_IsOnlyGlobal(UILayerDef self) => self.Targets.Contains(UILayerDef.ETarget.Global) && self.Targets.Length == 1;

        [Restores("Core.UI.UILayerDef", "get_IsPlayer")]
        public static bool get_IsPlayer(UILayerDef self) => self.Targets.Contains(UILayerDef.ETarget.Player);

        [Restores("Core.UI.UILayerDef", "get_IsPlayerOnly")]
        public static bool get_IsPlayerOnly(UILayerDef self) => self.Targets.Contains(UILayerDef.ETarget.Player) && self.Targets.Length == 1;

        [Restores("Core.UI.UILayerDef", "IsAllowedInState")]
        public static bool IsAllowedInState(UILayerDef self, IState state) {
            if (self.m_allowedStates == null || self.m_allowedStates.Length == 0) return true;
            var stateType = state.GetType();
            foreach (var typeRef in self.m_allowedStates)
                if (Core.Data.TypeRef.__f_m_type(typeRef).InheritsFrom(stateType)) return true;
            return false;
        }
    }
}
