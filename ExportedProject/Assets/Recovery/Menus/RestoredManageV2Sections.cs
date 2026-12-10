using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Treasure;
using Core.Actors.Types;
using Core.Audio;
using Core.Data;
using Core.Input.Wrapper;
using Core.Localization;
using Core.Localization.Components;
using Core.Managers;
using Core.Recipes;
using Core.UI;
using Core.UI.Menus.Manage;
using Core.UI.Menus.ManageV2;
using Core.UI.Menus.ManageV2.Types;
using Core.UI.Visuals.Buttons;
using Core.UISelection;
using UnityEngine;
using UnityEngine.InputSystem;
using CallbackContext = UnityEngine.InputSystem.InputAction.CallbackContext;
using TreasureRange = Core.Actors.Treasure.TreasureVariableRangeModule.Component;

namespace GGT.Recovery.Menus {
    // Section views of the Manage V2 menu (UIMenu_ManageV2 itself is in RestoredManageV2Menu.cs):
    // UIV_ManageSectionBase, the list section (one UIV_ManageSection_List_Item per ManageGroup slot, e.g. a
    // planter's seed slot), the grid section (one UIV_ManageSection_Grid_Item per IManageItem the slot offers)
    // and the enum stepper item. Translated from native code
    // (Recovery/native-analysis/IsilDump/DWC.Core/Core/UI/Menus/ManageV2/UIV_ManageSectionBase.txt, .../Types/*.txt).
    //
    // Native inlines ManageGroup.Equals(ManageGroup) everywhere (other != null && ActorId, SlotId and
    // ManagedType equal); it is reproduced by SameGroup so these views do not depend on ManageGroup's own
    // (placeholder) Equals. LocalizedTextComponent.Set(text) is inlined the same way (SetText).
    public static class RestoredManageV2Sections {
        const string T_Base = "Core.UI.Menus.ManageV2.UIV_ManageSectionBase";
        const string T_List = "Core.UI.Menus.ManageV2.Types.UIV_ManageSection_List";
        const string T_ListItem = "Core.UI.Menus.ManageV2.Types.UIV_ManageSection_List_Item";
        const string T_Grid = "Core.UI.Menus.ManageV2.Types.UIV_ManageSection_Grid";
        const string T_GridItem = "Core.UI.Menus.ManageV2.Types.UIV_ManageSection_Grid_Item";
        const string T_Enum = "Core.UI.Menus.ManageV2.Types.UIV_ManageSection_Enum_Item";

        // Inlined ManageGroup.Equals(ManageGroup): `self` is dereferenced (NRE when null), `other` may be null.
        static bool SameGroup(ManageGroup self, ManageGroup other) {
            int actorId = self.ActorId;
            if (other == null) return false;
            return actorId == other.ActorId && self.SlotId == other.SlotId && self.ManagedType == other.ManagedType;
        }

        // Inlined LocalizedTextComponent.Set(LocalizedString, ELocalPlayerId.None).
        static void SetText(LocalizedTextComponent c, LocalizedString text) {
            c.m_ownerIdentifier = ELocalPlayerId.None;
            c.m_text.Set(text);
            c.RefreshText();
        }

        // ================= UIV_ManageSectionBase =================

        [Restores(T_Base, ".ctor")]
        public static void Base_Ctor(UIV_ManageSectionBase self) {
            self.m_activeManagedGroups = new List<ManageGroup>();
        }

        [Restores(T_Base, "OnReturnToPoolInternal")]
        public static void Base_OnReturnToPoolInternal(UIV_ManageSectionBase self) {
            self.__base_OnReturnToPoolInternal(); // inlined UIVisualBase: m_desiredActiveState = 0
            self.m_activeManagedGroups.Clear();
        }

        [Restores(T_Base, "AddSlot")]
        public static bool Base_AddSlot(UIV_ManageSectionBase self, ManageGroup a_group) {
            foreach (var group in self.m_activeManagedGroups) {
                if (SameGroup(group, a_group)) return false;
            }
            self.m_activeManagedGroups.Add(a_group);
            self.OnGroupAdded(a_group);
            return true;
        }

        [Restores(T_Base, "CleanGroups")]
        public static bool Base_CleanGroups(UIV_ManageSectionBase self, List<ManageGroup> a_groups, out bool a_isEmpty) {
            bool changed = false;
            for (int i = self.m_activeManagedGroups.Count - 1; i >= 0; i--) {
                var group = self.m_activeManagedGroups[i];
                if (!self.IsInGroup(group, a_groups)) {
                    self.OnGroupRemoved(group);
                    self.m_activeManagedGroups.RemoveAt(i);
                    changed = true;
                }
            }
            a_isEmpty = self.m_activeManagedGroups.Count == 0;
            return changed;
        }

        [Restores(T_Base, "IsInGroup")]
        public static bool Base_IsInGroup(UIV_ManageSectionBase self, ManageGroup a_group, List<ManageGroup> a_groups) {
            foreach (var group in a_groups) {
                if (SameGroup(a_group, group)) return true;
            }
            return false;
        }

        [Restores(T_Base, "Setup")]
        public static void Base_Setup(UIV_ManageSectionBase self, System.Type a_managedType, UIMenu_ManageV2 a_parent, UIMenu_ManageV2.StyleInfo a_style) {
            self.ManagedType = a_managedType;
            self.ManageParent = a_parent;
            self.Style = a_style;
            if (self.Style != null) SetText(self.m_label, self.Style.Label);
        }

        // ================= UIV_ManageSection_List =================

        [Restores(T_List, ".ctor")]
        public static void List_Ctor(UIV_ManageSection_List self) {
            self.m_activeItems = new List<UIV_ManageSection_List_Item>();
        }

        [Restores(T_List, "OnReturnToPoolInternal")]
        public static void List_OnReturnToPoolInternal(UIV_ManageSection_List self) {
            self.__base_OnReturnToPoolInternal();
            self.m_parent.ReturnAllChildren(self.m_itemPrefab, ref self.m_activeItems);
        }

        [Restores(T_List, "OnGroupAdded")]
        public static void List_OnGroupAdded(UIV_ManageSection_List self, ManageGroup a_group) {
            var item = self.m_parent.CreatePooledChild(self.m_itemPrefab, (Transform)self.m_itemContainer);
            item.Set(a_group); // inlined natively
            self.m_activeItems.Add(item);
            item.OnHover.AddListener(self.EVENT_OnItemHover);
            item.OnSubmitted.AddListener(self.EVENT_OnItemSubmitted);
        }

        [Restores(T_List, "OnGroupRemoved")]
        public static void List_OnGroupRemoved(UIV_ManageSection_List self, ManageGroup a_group) {
            if (!self.TryGetVisualForGroup(a_group, out var item)) return;
            item.OnHover.RemoveListener(self.EVENT_OnItemHover);
            item.OnSubmitted.RemoveListener(self.EVENT_OnItemSubmitted);
            self.m_parent.ReturnPooledChild(self.m_itemPrefab, item);
            self.m_activeItems.Remove(item);
        }

        [Restores(T_List, "TryGetVisualForGroup")]
        public static bool List_TryGetVisualForGroup(UIV_ManageSection_List self, ManageGroup a_group, out UIV_ManageSection_List_Item a_item) {
            foreach (var item in self.m_activeItems) {
                if (SameGroup(item.ManageGroup, a_group)) {
                    a_item = item;
                    return true;
                }
            }
            a_item = null;
            return false;
        }

        [Restores(T_List, "EVENT_OnItemSubmitted")]
        public static void List_EVENT_OnItemSubmitted(UIV_ManageSection_List self, UIV_ButtonWrapper a_wrapper) {
            if (a_wrapper is UIV_ManageSection_List_Item item)
                self.ManageParent.OnGroupSubmitted(item.ManageGroup);
        }

        [Restores(T_List, "EVENT_OnItemHover")]
        public static void List_EVENT_OnItemHover(UIV_ManageSection_List self, UIV_ButtonWrapper a_wrapper, bool a_hoverOver) {
            if (a_wrapper is UIV_ManageSection_List_Item item)
                self.ManageParent.OnGroupHovered(item, self.Style, item.ManageGroup, a_hoverOver);
        }

        [Restores(T_List, "GetSelectables")]
        public static void List_GetSelectables(UIV_ManageSection_List self, ref List<UIV_ButtonWrapper> a_selectables) {
            foreach (var item in self.m_activeItems) a_selectables.Add(item);
        }

        // ================= UIV_ManageSection_List_Item =================

        [Restores(T_ListItem, ".ctor")]
        public static void ListItem_Ctor(UIV_ManageSection_List_Item self) {
            self.m_displayItems = new List<IManageItem>();
        }

        [Restores(T_ListItem, "OnReturnToPoolInternal")]
        public static void ListItem_OnReturnToPoolInternal(UIV_ManageSection_List_Item self) {
            self.__base_OnReturnToPoolInternal();
            self.Unsubscribe();
        }

        // Native quirk: no null check, so an item without a ManageGroup throws NRE here (also when it is
        // returned to the pool twice).
        [Restores(T_ListItem, "Unsubscribe")]
        public static void ListItem_Unsubscribe(UIV_ManageSection_List_Item self) {
            self.ManageGroup.OnChanged.RemoveListener(self.EVENT_OnChanged);
            self.ManageGroup.Unsubscribe();
            self.ManageGroup = null;
        }

        [Restores(T_ListItem, "Set")]
        public static void ListItem_Set(UIV_ManageSection_List_Item self, ManageGroup a_group) {
            if (self.ManageGroup != null) self.Unsubscribe();
            self.ManageGroup = a_group;
            self.ManageGroup.Subscribe();
            self.ManageGroup.OnChanged.AddListener(self.EVENT_OnChanged);
            self.Refresh();
        }

        [Restores(T_ListItem, "EVENT_OnChanged")]
        public static void ListItem_EVENT_OnChanged(UIV_ManageSection_List_Item self) => self.Refresh();

        [Restores(T_ListItem, "Refresh")]
        public static void ListItem_Refresh(UIV_ManageSection_List_Item self) {
            self.RefreshCounts();
            if (!self.ManageGroup.TryGetManaged(out var managed)) {
                self.m_emptyContainer.SetActive(false);
                self.m_equippedContainer.SetActive(false);
                self.m_lockedContainer.SetActive(false);
                self.m_itemTagIcons.SetEmpty();
                return;
            }
            var group = self.ManageGroup;
            if (group.IsManaged) {
                self.m_emptyContainer.SetActive(false);
                self.m_equippedContainer.SetActive(true);
                self.m_lockedContainer.SetActive(false);
                SetText(self.m_equippedLabel, managed.GetEquippedLabel(self.ManageGroup.SlotId));
                self.m_equippedImage.Load(managed.GetEquippedIcon(self.ManageGroup.SlotId));
            } else if (!group.IsLocked) {
                self.m_emptyContainer.SetActive(true);
                self.m_equippedContainer.SetActive(false);
                self.m_lockedContainer.SetActive(false);
            } else {
                self.m_emptyContainer.SetActive(false);
                self.m_equippedContainer.SetActive(false);
                self.m_lockedContainer.SetActive(true);
            }
            self.TryRefreshItemTags();
            self.TryRefreshTreasure();
            var button = self.Button;
            button.interactable = !self.ManageGroup.IsBlocked;
        }

        [Restores(T_ListItem, "RefreshCounts")]
        public static void ListItem_RefreshCounts(UIV_ManageSection_List_Item self) {
            self.m_displayItems.Clear();
            self.AvailableCount = 0;
            if (!self.ManageGroup.TryGetManaged(out var managed)) return;
            managed.PopulateDisplayItems(self.ManageGroup.SlotId, ref self.m_displayItems);
            foreach (var item in self.m_displayItems) {
                if (!item.IsEmpty) self.AvailableCount++;
            }
        }

        [Restores(T_ListItem, "TryGetDisplayItem")]
        public static bool ListItem_TryGetDisplayItem(UIV_ManageSection_List_Item self, out IManageItem a_managed) {
            a_managed = null;
            if (!self.ManageGroup.TryGetManaged(out var managed)) return false;
            return managed.TryGetEquippedItem(self.ManageGroup.SlotId, out a_managed);
        }

        [Restores(T_ListItem, "TryRefreshItemTags")]
        public static void ListItem_TryRefreshItemTags(UIV_ManageSection_List_Item self) {
            if (self.TryGetDisplayItem(out var item) && item != null) {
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

        [Restores(T_ListItem, "TryRefreshTreasure")]
        public static void ListItem_TryRefreshTreasure(UIV_ManageSection_List_Item self) {
            self.m_treasureContainer.SetActive(false);
            self.m_bestImage.SetActive(false);
            if (!self.TryGetDisplayItem(out var item) || item == null) return;
            if (!(item is TreasureDisplayModule.Component.DisplayItem treasureItem)) return;
            var target = treasureItem.Target;
            if (target == null) return;

            bool shown = false;
            if (!TreasureRange.Components.TryGet(Actor.__f_m_id(target), out var range)) {
                self.m_sizeLabel.gameObject.SetActive(false);
            } else {
                var text = range.Source.GetVariableType().PresentationString;
                text.SetParameter("VALUE", LocalizationUtils.FormatNumber(range.Size));
                self.m_sizeLabel.Set(text, ELocalPlayerId.None);
                self.m_sizeLabel.gameObject.SetActive(true);
                var bestImage = self.m_bestImage;
                // Native: castclass (InvalidCastException for a non-treasure actor type, null passes).
                bool best = TreasureInventory.HasMaxRange((TreasureActorType)Actor.__f_m_actorType(target), range.Source);
                shown = true;
                bestImage.SetActive(best);
            }

            if (Actor.__f_m_actorType(target) is TreasureActorType treasureType) {
                var def = GlobalVariableManager.Get<GlobalVars_Treasures>().GetDef(treasureType.Rarity);
                self.m_rarityLabel.Set(def.DisplayName);
                self.m_rarityTint.color = def.Colour;
            } else if (!shown) {
                return;
            }
            self.m_treasureContainer.SetActive(true);
        }

        [Restores(T_ListItem, "ObjectTo", IsStatic = true)]
        public static UIV_ManageSection_List_Item ListItem_ObjectTo(GameObject a_obj) {
            return a_obj.GetComponent<UIV_ManageSection_List_Item>();
        }

        // ================= UIV_ManageSection_Grid =================

        [Restores(T_Grid, ".ctor")]
        public static void Grid_Ctor(UIV_ManageSection_Grid self) {
            self.m_activeItems = new List<UIV_ManageSection_Grid_Item>();
            self.m_displayItems = new List<IManageItem>();
        }

        [Restores(T_Grid, "OnReturnToPoolInternal")]
        public static void Grid_OnReturnToPoolInternal(UIV_ManageSection_Grid self) {
            self.__base_OnReturnToPoolInternal();
            self.m_parent.ReturnAllChildren(self.m_itemPrefab, ref self.m_activeItems);
            self.m_displayItems.Clear();
        }

        [Restores(T_Grid, "OnGroupAdded")]
        public static void Grid_OnGroupAdded(UIV_ManageSection_Grid self, ManageGroup a_group) {
            self.m_displayItems.Clear();
            if (a_group.TryGetManaged(out var managed)) {
                managed.PopulateDisplayItems(a_group.SlotId, ref self.m_displayItems);
                foreach (var item in self.m_displayItems) self.TryCreateItem(item);
            }
            self.RefreshItems();
        }

        // Native: unimplemented in the game itself.
        [Restores(T_Grid, "OnGroupRemoved")]
        public static void Grid_OnGroupRemoved(UIV_ManageSection_Grid self, ManageGroup a_group) {
            throw new System.Exception("Not implemented");
        }

        [Restores(T_Grid, "RefreshItems")]
        public static void Grid_RefreshItems(UIV_ManageSection_Grid self) {
            foreach (var gridItem in self.m_activeItems) {
                foreach (var group in self.m_activeManagedGroups) {
                    if (!group.IsManaged || !group.TryGetManaged(out var managed)) continue;
                    gridItem.m_equippedCheck.SetActive(managed.IsEquipped(group.SlotId, gridItem.Data)); // inlined SetEquipped
                }
            }
        }

        [Restores(T_Grid, "TryCreateItem")]
        public static void Grid_TryCreateItem(UIV_ManageSection_Grid self, IManageItem a_item) {
            foreach (var existing in self.m_activeItems) {
                if (ReferenceEquals(existing.Data, a_item)) return;
            }
            var gridItem = self.m_parent.CreatePooledChild(self.m_itemPrefab, (Transform)self.m_itemContainer);
            gridItem.Set(a_item); // inlined natively
            self.m_activeItems.Add(gridItem);
        }

        // ================= UIV_ManageSection_Grid_Item =================

        [Restores(T_GridItem, "Set")]
        public static void GridItem_Set(UIV_ManageSection_Grid_Item self, IManageItem a_item) {
            self.Data = a_item;
            self.m_sprite.Load(a_item.Icon);
            self.EvaluateItemTags();
        }

        [Restores(T_GridItem, "EvaluateItemTags")]
        public static void GridItem_EvaluateItemTags(UIV_ManageSection_Grid_Item self) {
            if (self.Data is InventoryModuleBase<Recipe>.DisplayItem recipeItem && !recipeItem.IsEmpty
                && recipeItem.Value.m_output is ItemActorType output) {
                self.m_itemTagIcons.EvaluateFromActorItemType(output);
                return;
            }
            if (self.Data is InventoryModuleBase<ItemActorType>.DisplayItem itemItem && !itemItem.IsEmpty) {
                self.m_itemTagIcons.EvaluateFromActorItemType(itemItem.Value);
                return;
            }
            self.m_itemTagIcons.EvaluateFromActorItemType(null);
        }

        [Restores(T_GridItem, "SetEquipped")]
        public static void GridItem_SetEquipped(UIV_ManageSection_Grid_Item self, bool a_isEquipped) {
            self.m_equippedCheck.SetActive(a_isEquipped);
        }

        // ================= UIV_ManageSection_Enum_Item =================

        [Restores(T_Enum, "get_HasFocus")]
        public static bool Enum_get_HasFocus(UIV_ManageSection_Enum_Item self) {
            var selectionManager = SingletonManager<SelectionManager>.Instance;
            var playerId = self.OwnerPlayerId;
            var selection = selectionManager.Get(playerId);
            var module = selection.ActiveModule;
            GameObject current = module != null ? module.CurrentSelectedObject : null;
            GameObject own = self.Button.gameObject;
            return current == own;
        }

        [Restores(T_Enum, "get_CurrentNormalizedValue")]
        public static float Enum_get_CurrentNormalizedValue(UIV_ManageSection_Enum_Item self) {
            return (float)self.m_currentIndex / (float)self.m_labels.Count;
        }

        [Restores(T_Enum, "ClearLabels")]
        public static void Enum_ClearLabels(UIV_ManageSection_Enum_Item self) {
            if (self.m_labels == null) self.m_labels = new List<LocalizedString>();
            self.m_labels.Clear();
        }

        [Restores(T_Enum, "AddLabel")]
        public static void Enum_AddLabel(UIV_ManageSection_Enum_Item self, LocalizedString a_label) {
            if (self.m_labels == null) self.m_labels = new List<LocalizedString>();
            self.m_labels.Add(a_label);
            self.m_pips.Set(self.m_labels.Count, self.m_currentIndex, null);
        }

        // Shared clamp of SetIndex / ChangeValue (count is only read when the value is not negative,
        // so an empty list yields -1 natively).
        static int ClampIndex(UIV_ManageSection_Enum_Item self, int a_value) {
            var labels = self.m_labels;
            if (labels == null) throw new System.NullReferenceException();
            if (a_value < 0) return 0;
            int max = labels.Count - 1;
            return a_value > max ? max : a_value;
        }

        [Restores(T_Enum, "SetIndex")]
        public static void Enum_SetIndex(UIV_ManageSection_Enum_Item self, int a_index) {
            self.m_currentIndex = ClampIndex(self, a_index);
            self.Refresh();
        }

        [Restores(T_Enum, "ChangeValue")]
        public static void Enum_ChangeValue(UIV_ManageSection_Enum_Item self, int a_amount) {
            self.m_currentIndex = ClampIndex(self, self.m_currentIndex + a_amount);
            self.Refresh();
        }

        [Restores(T_Enum, "RegisterEventsInternal")]
        public static void Enum_RegisterEventsInternal(UIV_ManageSection_Enum_Item self) {
            self.__base_RegisterEventsInternal();
            self.m_leftButton.OnSubmitted.AddListener(self.EVENT_OnLeft);
            self.m_rightButton.OnSubmitted.AddListener(self.EVENT_OnRight);
            self.AddControlListeners(); // inlined natively
        }

        [Restores(T_Enum, "DeregisterEventsInternal")]
        public static void Enum_DeregisterEventsInternal(UIV_ManageSection_Enum_Item self) {
            self.__base_DeregisterEventsInternal();
            self.m_leftButton.OnSubmitted.RemoveListener(self.EVENT_OnLeft);
            self.m_rightButton.OnSubmitted.RemoveListener(self.EVENT_OnRight);
            self.RemoveControlListeners(); // inlined natively
        }

        [Restores(T_Enum, "AddControlListeners")]
        public static void Enum_AddControlListeners(UIV_ManageSection_Enum_Item self) {
            self.m_leftAction.Enable();
            self.m_rightAction.Enable();
            self.m_leftAction.performed += self.INPUT_OnLeft;
            self.m_rightAction.performed += self.INPUT_OnRight;
        }

        [Restores(T_Enum, "RemoveControlListeners")]
        public static void Enum_RemoveControlListeners(UIV_ManageSection_Enum_Item self) {
            self.m_leftAction.Disable();
            self.m_rightAction.Disable();
            self.m_leftAction.performed -= self.INPUT_OnLeft;
            self.m_rightAction.performed -= self.INPUT_OnRight;
        }

        static void StepFromInput(UIV_ManageSection_Enum_Item self, CallbackContext a_obj, SoundData a_sound, int a_amount) {
            if (!self.HasFocus) return;
            var owner = self.OwnerPlayer;
            var control = a_obj.control;
            if (!owner.OwnsControl(control)) return;
            if (a_sound) UIManager.Instance.PlaySound(a_sound);
            self.ChangeValue(a_amount);
        }

        [Restores(T_Enum, "INPUT_OnLeft")]
        public static void Enum_INPUT_OnLeft(UIV_ManageSection_Enum_Item self, CallbackContext a_obj) =>
            StepFromInput(self, a_obj, self.m_leftSound, -1);

        [Restores(T_Enum, "INPUT_OnRight")]
        public static void Enum_INPUT_OnRight(UIV_ManageSection_Enum_Item self, CallbackContext a_obj) =>
            StepFromInput(self, a_obj, self.m_rightSound, 1);

        // Native: the on-screen arrow buttons step without a sound.
        [Restores(T_Enum, "EVENT_OnLeft")]
        public static void Enum_EVENT_OnLeft(UIV_ManageSection_Enum_Item self, UIV_ButtonWrapper a_obj) => self.ChangeValue(-1);

        [Restores(T_Enum, "EVENT_OnRight")]
        public static void Enum_EVENT_OnRight(UIV_ManageSection_Enum_Item self, UIV_ButtonWrapper a_obj) => self.ChangeValue(1);

        [Restores(T_Enum, "Refresh")]
        public static void Enum_Refresh(UIV_ManageSection_Enum_Item self) {
            self.m_pips.SetIndex(self.m_currentIndex);
            var label = self.m_labels[self.m_currentIndex];
            SetText(self.m_text, label);
            if (self.m_currentIndex > 0) self.m_leftButton.Activate(true);
            else self.m_leftButton.Deactivate(true);
            if (self.m_currentIndex < self.m_labels.Count - 1) self.m_rightButton.Activate(true);
            else self.m_rightButton.Deactivate(true);
        }
    }
}
