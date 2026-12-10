using System;
using Core.Data;
using Core.Input.Wrapper;
using Core.Items;
using UnityEngine;
using UnityEngine.AddressableAssets;
namespace GGT.Recovery.States {
    public static class RestoredItemDimensionsCodex {
        const string I = "Core.Items.ItemSize";
        const string G = "Core.Items.GlobalVars_Items";
        [Restores(I,"get_Area")]
        public static int Area(ItemSize self) => unchecked(self.m_itemSize.z * self.m_itemSize.y * self.m_itemSize.x);
        [Restores(I,"get_Size")]
        public static Vector3Int Size(ItemSize self) => self.m_itemSize;
        [Restores(I,"get_UISprite")]
        public static AssetReferenceSprite UISprite(ItemSize self) => self.m_uiSprite;
        [Restores(I,"GetWorldSize")]
        public static Vector3 WorldSize(ItemSize self) {
            if (!GlobalVariableManager.TryGet<GlobalVars_Items>(out var vars)) throw new Exception("Unable to load GlobalVars_Items");
            float scale = vars.ItemUnitSize;
            return new Vector3(self.m_itemSize.x * scale,self.m_itemSize.y * scale,self.m_itemSize.z * scale);
        }
        [Restores(I,"GetWorldSize")]
        public static Vector3 WorldSizeScaled(ItemSize self, float a_scale) => new Vector3(self.m_itemSize.x * a_scale,self.m_itemSize.y * a_scale,self.m_itemSize.z * a_scale);
        [Restores(G,"get_DockableUnitSize")]
        public static float DockableUnitSize(GlobalVars_Items self) => 1f / self.DockableDivisor;
        [Restores(G,"GetItemUnitSize")]
        public static float GetItemUnitSize() {
            GlobalVariableManager.TryGet<GlobalVars_Items>(out var vars);
            return vars.ItemUnitSize;
        }
        [Restores(G,"GetDockableUnitSize")]
        public static float GetDockableUnitSize() {
            GlobalVariableManager.TryGet<GlobalVars_Items>(out var vars);
            return 1f / vars.DockableDivisor;
        }
        [Restores(G,".ctor")]
        public static void Construct(GlobalVars_Items self) {
            self.ItemUnitSize = .15f;
            self.DockableDivisor = 8;
            self.DefaultDisposeItemInMinutes = 4320;
        }
        [Restores("Core.Items.ItemTag","get_DisplayName")]
        public static string TagName(ItemTag self) => self.m_displayName.GetTranslation(ELocalPlayerId.None);
        [Restores("Core.Items.ItemTag","get_DisplayColor")]
        public static Color TagColor(ItemTag self) => self.m_colour;
    }
}
