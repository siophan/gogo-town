using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Schedules;
using Core.Actors.Types;
using Core.Common;
using Core.GameData.Data;
using Core.GameEvents.Collections;
using Core.Localization;
using Core.Recipes;
using Core.Tools.Extensions;
using Core.UI;
using Core.UI.Menus.Manage;
using Core.UI.Menus.ManageV2;
using Core.UI.Menus.ManageV2.Custom;
using Core.UI.Menus.ManageV2.Types;
using Core.UI.Selectables;
using UnityEngine;
using UnityEngine.AddressableAssets;

namespace GGT.Recovery.Menus {
    // UIV_ManageItem: one slot button of the (V1) Manage menu (ISIL Core/UI/Menus/Manage/UIV_ManageItem.txt), plus the
    // constructors of the Manage / ManageV2 views that only chain to their base constructor.
    // Fields: 0x78 m_styleData, 0x80 m_slotCategoryIcon, 0x88 m_slotCategoryBG, 0x90 m_count, 0x98 m_itemTagIcons,
    // 0xA0 m_equippedIcon, 0xA8 m_lockedContainer, 0xB0 m_unlockedContainer, 0xB8 m_noModifyContainer, 0xC0 m_button,
    // 0xC8 m_displayItems, 0xD0 m_group, 0xD8 m_style (96 bytes), 0x138 Owner.
    public static class R9ManageItem {
        const string MI = "Core.UI.Menus.Manage.UIV_ManageItem";

        [Restores(MI, ".ctor")]
        public static void Ctor(UIV_ManageItem self) => self.m_displayItems = new List<IManageItem>();

        [Restores(MI, "get_ManageParent")]
        public static UIMenu_Manage get_ManageParent(UIV_ManageItem self) => (UIMenu_Manage)self.m_parent;

        [Restores(MI, "get_NoModify")]
        public static bool get_NoModify(UIV_ManageItem self) => self.m_group.IsBlocked;

        [Restores(MI, "get_Style")]
        public static UIV_ManageItem.StyleData get_Style(UIV_ManageItem self) => self.m_style;

        [Restores(MI, "get_AvailableCount")]
        public static int get_AvailableCount(UIV_ManageItem self) {
            int count = 0;
            foreach (IManageItem item in self.m_displayItems) {
                if (!item.IsEmpty) count++;
            }
            return count;
        }

        [Restores(MI, "CreateInternal")]
        public static void CreateInternal(UIV_ManageItem self) {
            self.__base_CreateInternal();
            self.m_button = self.GetComponent<UIS_Button>();
            self.m_count.ShowIfZero = true;
        }

        [Restores(MI, "RegisterEventsInternal")]
        public static void RegisterEventsInternal(UIV_ManageItem self) {
            self.m_button.OnSubmitted.AddListener(new Action<UIS_Button>(self.OnSubmit));
            self.m_button.OnHoverIn.AddListener(new Action<UIS_Button>(self.INPUT_OnHoverIn));
        }

        [Restores(MI, "DeregisterEventsInternal")]
        public static void DeregisterEventsInternal(UIV_ManageItem self) {
            self.m_button.OnSubmitted.RemoveListener(new Action<UIS_Button>(self.OnSubmit));
            self.m_button.OnHoverIn.RemoveListener(new Action<UIS_Button>(self.INPUT_OnHoverIn));
        }

        // Inlined base: m_desiredActiveState = None.
        [Restores(MI, "OnReturnToPoolInternal")]
        public static void OnReturnToPoolInternal(UIV_ManageItem self) {
            self.m_desiredActiveState = UIBehaviour.EState.None;
            self.Unsubscribe();
        }

        [Restores(MI, "Unsubscribe")]
        public static void Unsubscribe(UIV_ManageItem self) {
            if (self.m_group == null) return;
            self.m_group.Unsubscribe();
            self.m_group.OnChanged.RemoveListener(new Action(self.EVENT_OnChanged));
            self.m_group = null;
        }

        [Restores(MI, "Set")]
        public static void Set(UIV_ManageItem self, ManageGroup a_group) {
            if (self.m_group != null) self.Unsubscribe();
            self.m_group = a_group;
            self.m_group.Subscribe();
            self.m_group.OnChanged.AddListener(new Action(self.EVENT_OnChanged));
            self.Refresh();
        }

        [Restores(MI, "EVENT_OnChanged")]
        public static void EVENT_OnChanged(UIV_ManageItem self) => self.Refresh();

        // Inlined TryApplyStyle, then counts and the locked / unlocked / no-modify containers.
        [Restores(MI, "Refresh")]
        public static void Refresh(UIV_ManageItem self) {
            TryApplyStyle(self);
            self.RefreshCounts();
            self.m_lockedContainer.SetActive(self.m_group.IsLocked);
            self.m_unlockedContainer.SetActive(!self.m_group.IsLocked);
            GameObject noModify = self.m_noModifyContainer;
            ManageGroup group = self.m_group;
            noModify.SetActive(group.IsLocked ? false : group.IsBlocked);
        }

        // Equipped icon (or the style's fallback sprite), item tags and count of a managed slot; the count is the hired
        // time for a paid owner slot, hidden (-1) otherwise. An unmanaged slot is shown empty (inlined SetEmpty).
        [Restores(MI, "RefreshCounts")]
        public static void RefreshCounts(UIV_ManageItem self) {
            self.m_displayItems.Clear();
            if (self.m_group.TryGetManaged(out IManaged managed)) {
                managed.PopulateDisplayItems(self.m_group.SlotId, ref self.m_displayItems);
                if (managed.IsSlotManaged(self.m_group.SlotId)) {
                    AssetReferenceSprite icon = managed.GetEquippedIcon(self.m_group.SlotId);
                    if (icon == null) icon = self.m_style.FallbackFilledSprite;
                    self.m_equippedIcon.Load(icon);
                    int count = -1;
                    self.EvaluateItemTags();
                    if (managed is OwnerModule.Component owner) {
                        OwnerModule.OwnerSlot slot = owner.Source.GetSlot(self.m_group.SlotId);
                        if (slot.Definition.HasPaidSchedule) count = owner.GetHiredTime(self.m_group.SlotId, out int _);
                    }
                    self.m_count.Set(count);
                    return;
                }
            }
            SetEmpty(self);
        }

        [Restores(MI, "SetEmpty")]
        public static void SetEmpty(UIV_ManageItem self) {
            Core.UI.Components.UIC_AddressableImage icon = self.m_equippedIcon;
            icon.ReleaseBound(false);
            icon.StateHide();
            self.m_count.Set(-1);
            self.m_itemTagIcons.SetEmpty();
        }

        [Restores(MI, "EvaluateItemTags")]
        public static void EvaluateItemTags(UIV_ManageItem self) {
            if (self.TryGetDisplayItem(out IManageItem item) && item != null) {
                if (item is InventoryModuleBase<Recipe>.DisplayItem recipeItem && !recipeItem.IsEmpty
                    && recipeItem.Value.m_output is ItemActorType output) {
                    self.m_itemTagIcons.EvaluateFromActorItemType(output);
                    return;
                }
                if (item is InventoryModuleBase<ItemActorType>.DisplayItem itemItem && !itemItem.IsEmpty) {
                    self.m_itemTagIcons.EvaluateFromActorItemType(itemItem.Value);
                    return;
                }
            }
            self.m_itemTagIcons.EvaluateFromActorItemType(null);
        }

        // First style one of whose Types the group's managed type inherits from; none: no category icon, white background.
        [Restores(MI, "TryApplyStyle")]
        public static void TryApplyStyle(UIV_ManageItem self) {
            Type managedType = self.m_group.ManagedType;
            UIV_ManageItem.StyleData[] styles = self.m_styleData;
            for (int i = 0; i < styles.Length; i++) {
                UIV_ManageItem.StyleData style = styles[i];
                Core.Data.TypeRef[] types = style.Types;
                for (int j = 0; j < types.Length; j++) {
                    if (managedType.InheritsFrom(Core.Data.TypeRef.__f_m_type(types[j]))) {
                        self.ApplyStyle(style);
                        return;
                    }
                }
            }
            self.m_slotCategoryIcon.sprite = null;
            self.m_slotCategoryBG.color = Color.white;
        }

        [Restores(MI, "ApplyStyle")]
        public static void ApplyStyle(UIV_ManageItem self, UIV_ManageItem.StyleData a_style) {
            self.m_style = a_style;
            self.m_slotCategoryIcon.sprite = a_style.Icon;
            self.m_slotCategoryBG.color = a_style.Colour;
        }

        [Restores(MI, "PopulateDisplayItems")]
        public static void PopulateDisplayItems(UIV_ManageItem self, ref IManaged a_managed) {
            self.m_displayItems.Clear();
            a_managed.PopulateDisplayItems(self.m_group.SlotId, ref self.m_displayItems);
            self.ManageParent.OnSubmit(self);
        }

        [Restores(MI, "EquipItem")]
        public static void EquipItem(UIV_ManageItem self, IManageItem a_type) {
            ManageGroup group = self.m_group;
            int actorId = group.ActorId;
            int slotId = group.SlotId;
            a_type.EquipItem(actorId, slotId, self.m_parent.OwnerActorId);
            self.Refresh();
        }

        // A managed paid owner slot extends the hire by a day when affordable; any other usable slot opens the
        // inventory of its display items (inlined PopulateDisplayItems). Locked / blocked slots do nothing.
        [Restores(MI, "OnSubmit")]
        public static void OnSubmit(UIV_ManageItem self, UIS_Button a_button) {
            ManageGroup group = self.m_group;
            if (group.IsLocked || group.IsBlocked) return;
            if (!self.m_group.TryGetManaged(out IManaged managed)) return;
            if (managed.IsSlotManaged(self.m_group.SlotId) && managed is OwnerModule.Component owner) {
                OwnerModule.OwnerSlot slot = owner.Source.GetSlot(self.m_group.SlotId);
                int actor = OwnerModule.Component.__f_m_managedSlots(ref owner)[self.m_group.SlotId];
                var def = slot.Definition;
                if (def.HasPaidSchedule) {
                    if (GameData_Coins.CanAfford(def.CostPerDay)) {
                        GameData_Coins.AddCoins(-def.CostPerDay);
                        ActorSchedule.Component.AddTimedSchedule(actor, def.PaidInjectedSchedule, 1);
                        GameEvent_Tally.Trigger("HIRE_WORKER", actor, 1, def.GUID);
                    }
                    self.Refresh();
                    return;
                }
            }
            self.m_displayItems.Clear();
            managed.PopulateDisplayItems(self.m_group.SlotId, ref self.m_displayItems);
            self.ManageParent.OnSubmit(self);
        }

        [Restores(MI, "INPUT_OnHoverIn")]
        public static void INPUT_OnHoverIn(UIV_ManageItem self, UIS_Button a_button) {
            UIMenu_Manage parent = self.ManageParent;
            parent.SetTarget(self, self.m_group, self.RectTransform);
        }

        [Restores(MI, "SetHoverTarget")]
        public static void SetHoverTarget(UIV_ManageItem self) {
            UIMenu_Manage parent = self.ManageParent;
            parent.SetTarget(self, self.m_group, self.RectTransform);
        }

        [Restores(MI, "TryGetDisplayItem")]
        public static bool TryGetDisplayItem(UIV_ManageItem self, out IManageItem a_managed) {
            a_managed = null;
            if (!self.m_group.TryGetManaged(out IManaged managed)) return false;
            return managed.TryGetEquippedItem(self.m_group.SlotId, out a_managed);
        }

        [Restores("Core.UI.Menus.Manage.UIV_ManageItem/StyleData", "GetSelectPrompt")]
        public static LocalizedString Style_GetSelectPrompt(ref UIV_ManageItem.StyleData self, LocalizedString a_default) =>
            self.CallToActionLabel.Override ? OverrideValue<LocalizedString>.__f_m_value(ref self.CallToActionLabel) : a_default;

        // ---- constructors that only chain to the base constructor, and empty overrides ----

        [Restores("Core.UI.Menus.Manage.UIV_ManageItemCourierPriority", ".ctor")]
        public static void CourierPriority_Ctor(UIV_ManageItemCourierPriority self) { }

        [Restores("Core.UI.Menus.Manage.UIV_ManageItemCourierPriority/Display", ".ctor")]
        public static void CourierDisplay_Ctor(UIV_ManageItemCourierPriority.Display self) { }

        [Restores("Core.UI.Menus.Manage.UIV_ManagedOutputSliderMarker", ".ctor")]
        public static void SliderMarker_Ctor(UIV_ManagedOutputSliderMarker self) { }

        [Restores("Core.UI.Menus.Manage.UIV_ManageInfo_StorageItem", ".ctor")]
        public static void StorageItem_Ctor(UIV_ManageInfo_StorageItem self) { }

        [Restores("Core.UI.Menus.Manage.UIV_ManageInventory", ".ctor")]
        public static void Inventory_Ctor(UIV_ManageInventory self) { }

        [Restores("Core.UI.Menus.Manage.UIV_ManageInventoryItem", ".ctor")]
        public static void InventoryItem_Ctor(UIV_ManageInventoryItem self) { }

        [Restores("Core.UI.Menus.ManageV2.Custom.UIV_ManageSection_Courier", ".ctor")]
        public static void V2Courier_Ctor(UIV_ManageSection_Courier self) { }

        [Restores("Core.UI.Menus.ManageV2.Custom.UIV_ManageSection_Rename", ".ctor")]
        public static void V2Rename_Ctor(UIV_ManageSection_Rename self) { }

        [Restores("Core.UI.Menus.ManageV2.Types.UIV_ManageSection_Enum_Item", ".ctor")]
        public static void V2EnumItem_Ctor(UIV_ManageSection_Enum_Item self) { }

        [Restores("Core.UI.Menus.ManageV2.Types.UIV_ManageSection_Grid_Item", ".ctor")]
        public static void V2GridItem_Ctor(UIV_ManageSection_Grid_Item self) { }

        [Restores("Core.UI.Menus.ManageV2.Types.UIV_ManageSection_TextEntry_Item", ".ctor")]
        public static void V2TextEntry_Ctor(UIV_ManageSection_TextEntry_Item self) { }

        [Restores("Core.UI.Menus.ManageV2.UIMenu_ManageV2/StyleInfo", ".ctor")]
        public static void V2StyleInfo_Ctor(UIMenu_ManageV2.StyleInfo self) { }

        [Restores("Core.UI.Menus.ManageV2.UIMenu_ManageV2", "RemoveBinds")]
        public static void V2Menu_RemoveBinds(UIMenu_ManageV2 self) { }
    }
}
