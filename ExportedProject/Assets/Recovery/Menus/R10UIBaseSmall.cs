using System;
using System.Collections.Generic;
using Core.Actors.Types;
using Core.Input.Wrapper;
using Core.Localization;
using Core.Localization.Components;
using Core.Localization.Data;
using Core.Localization.Libraries;
using Core.Pooling;
using Core.UI;
using Core.UI.Alignment;
using Core.UI.Components;
using Core.UI.Menus.ItemTagIcons;
using Core.UI.Style;
using Core.Utils;
using UnityEngine;
using UnityEngine.TextCore;

namespace GGT.Recovery.Menus {
    // Pass 10, area uibase: small methods of Core.Localization.*, Core.Pooling.*, Core.UI.Alignment.*,
    // Core.UI.Components.*, Core.UI.Style.*, Core.UI.Menus.ItemTagIcons.* and Core.UI.ActionMapBindableMenu.
    public static class R10UIBaseSmall {
        // ==== Core.Localization ====================================================================

        [Restores("Core.Localization.Components.LocalizedTextComponent", ".ctor")]
        public static void LocalizedTextComponent_Ctor(LocalizedTextComponent self) {
            self.m_ownerIdentifier = ELocalPlayerId.None;
        }

        [Restores("Core.Localization.Data.LocalizedDataItem", ".ctor")]
        public static void LocalizedDataItem_Ctor(LocalizedDataItem self) {
            // native: field initialiser, a list holding one element whose value is 0
            self.FontFeatures = new List<OTL_FeatureTag> { (OTL_FeatureTag)0 };
        }

        [Restores("Core.Localization.Libraries.DynamicStringLibrary", "GetRandomKey")]
        public static string DynamicStringLibrary_GetRandomKey(DynamicStringLibrary self) {
            // native: InternalCall UnityEngine.Random::RandomRangeInt(0, m_strings.Length), which is the body of
            // Random.Range(int minInclusive, int maxExclusive)
            int index = UnityEngine.Random.Range(0, self.m_strings.Length);
            // approx: unverified, the second boxed value's class (TypeInfo slot 0x184F250B8, not annotated) is taken
            // to be System.Int32: the value boxed is the 4-byte RandomRangeInt result
            return string.Format("Dynamic/{0}/{1}", self.GUID, index);
        }

        [Restores("Core.Localization.LocalizedString", "SetDefaultValues")]
        public static void LocalizedString_SetDefaultValues(ref LocalizedString self) {
            LocalizedString.__f_m_uid(ref self) = UID.Invalid;
        }

        [Restores("Core.Localization.LocalizedStringDrawer", "DrawGUI")]
        public static bool LocalizedStringDrawer_DrawGUI(Rect a_rect, ref LocalizedString a_string) {
            GUIHelper.Label(a_rect, a_string.GetTranslation(ELocalPlayerId.None));
            return false;
        }

        [Restores("Core.Localization.LocalizedStringPathAttribute", ".ctor")]
        public static void LocalizedStringPathAttribute_Ctor(LocalizedStringPathAttribute self, string a_path, bool a_absolutePath) {
            LocalizedStringPathAttribute.__bf_Path(self) = a_path;
            LocalizedStringPathAttribute.__bf_PathType(self) = LocalizedStringPathAttribute.EType.Default;
            if (a_absolutePath)
                LocalizedStringPathAttribute.__bf_PathType(self) = LocalizedStringPathAttribute.EType.Absolute;
        }

        [Restores("Core.Localization.LocalizedStringPathAttribute", ".ctor")]
        public static void LocalizedStringPathAttribute_Ctor2(LocalizedStringPathAttribute self, string a_path, LocalizedStringPathAttribute.EType a_pathType) {
            LocalizedStringPathAttribute.__bf_Path(self) = a_path;
            LocalizedStringPathAttribute.__bf_PathType(self) = a_pathType;
        }

        // ==== Core.Pooling =========================================================================

        [Restores("Core.Pooling.PrefabPool`1", "get_Pool")]
        public static Stack<T> PrefabPool_get_Pool<T>(PrefabPool<T> self) where T : MonoBehaviour, IPoolItem {
            if (PrefabPool<T>.__f_m_pool(self) == null)
                PrefabPool<T>.__f_m_pool(self) = new Stack<T>();
            return PrefabPool<T>.__f_m_pool(self);
        }

        // ==== Core.UI ==============================================================================

        [Restores("Core.UI.ActionMapBindableMenu", "OnActivateInternal")]
        public static void ActionMapBindableMenu_OnActivateInternal(ActionMapBindableMenu self, bool a_saveDesiredState) {
            self.__base_OnActivateInternal(a_saveDesiredState);
            ActionMapMenu.IActionMapMenu.PushMap(self.OwnerActorId, self);
        }

        [Restores("Core.UI.ActionMapBindableMenu", "OnDeactivateInternal")]
        public static void ActionMapBindableMenu_OnDeactivateInternal(ActionMapBindableMenu self, bool a_saveDesiredState) {
            self.__base_OnDeactivateInternal(a_saveDesiredState);
            ActionMapMenu.IActionMapMenu.PopMap(self.OwnerActorId, self);
        }

        [Restores("Core.UI.Alignment.UIC_Alignable", "OnAlignmentChanged")]
        public static void UIC_Alignable_OnAlignmentChanged(UIC_Alignable self, IAlignable.EHorizontal a_horizontal, IAlignable.EVertical a_vertical) {
            self.OnAlignmentChangedInternal(a_horizontal, a_vertical);
        }

        [Restores("Core.UI.Components.UIC_FitText", "DEBUG_Trigger")]
        public static void UIC_FitText_DEBUG_Trigger(UIC_FitText self) {
            self.Refresh();
        }

        [Restores("Core.UI.Components.UIC_FitToText", "DEBUG_Trigger")]
        public static void UIC_FitToText_DEBUG_Trigger(UIC_FitToText self) {
            self.Refresh();
        }

        [Restores("Core.UI.Style.UIStyleRef", ".ctor")]
        public static void UIStyleRef_Ctor(UIStyleRef self, Type a_propertyType) {
            self.PropertyType = a_propertyType;
        }

        // ==== Core.UI.Menus.ItemTagIcons ===========================================================

        [Restores("Core.UI.Menus.ItemTagIcons.UIV_ItemTagIcons/TagToField", ".ctor")]
        public static void TagToField_Ctor(UIV_ItemTagIcons.TagToField self) {
            self.m_tier = -1;
        }

        [Restores("Core.UI.Menus.ItemTagIcons.UIV_ItemTagIcons", "SetEmpty")]
        public static void UIV_ItemTagIcons_SetEmpty(UIV_ItemTagIcons self) {
            UIV_ItemTagIcons.TagToField[] fields = self.m_tagToFields;
            for (int i = 0; i < fields.Length; i++)
                fields[i].m_displayField.SetActive(false);
        }

        [Restores("Core.UI.Menus.ItemTagIcons.UIV_ItemTagIcons", "EvaluateFromActorItemType")]
        public static void UIV_ItemTagIcons_EvaluateFromActorItemType(UIV_ItemTagIcons self, ItemActorType a_itemType) {
            if (!a_itemType) {
                self.SetEmpty();
                return;
            }
            UIV_ItemTagIcons.TagToField[] fields = self.m_tagToFields;
            for (int i = 0; i < fields.Length; i++) {
                UIV_ItemTagIcons.TagToField field = fields[i];
                GameObject display = field.m_displayField;
                bool active;
                if (field.m_tier < 0)
                    active = a_itemType.ItemTags.Contains(field.m_itemTag);
                else
                    active = a_itemType.Tier == field.m_tier;
                display.SetActive(active);
            }
        }
    }
}
