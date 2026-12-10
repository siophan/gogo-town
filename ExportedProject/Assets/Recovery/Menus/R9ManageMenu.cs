using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Components;
using Core.Actors.Managed;
using Core.Actors.Modules;
using Core.Actors.Modules.Inventories;
using Core.Actors.Types;
using Core.Assets;
using Core.Commands;
using Core.Common;
using Core.Couriers;
using Core.Debugging;
using Core.Input.Wrapper;
using Core.Localization;
using Core.Localization.Components;
using Core.Managers;
using Core.Networking;
using Core.Recipes;
using Core.Tools.Extensions;
using Core.UI;
using Core.UI.Menus;
using Core.UI.Menus.Manage;
using Core.UI.Visuals;
using Core.UISelection;
using DG.Tweening;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using ManagerModule = Core.Actors.Modules.ManagerModule;
using Menu = Core.UI.Menus.Manage.UIMenu_Manage;
using TState = Core.UI.UIBehaviour.ETransitioningState;
using HoverMode = Core.UI.Menus.Manage.UIV_ManageHoverInfo.EMode;
using CompDelegate = Core.Actors.ComponentManagerEvents.ComponentEvents.Delegate;

namespace GGT.Recovery.Menus {
    // The first-generation "Manage" menu (ISIL Core/UI/Menus/Manage/UIMenu_Manage.txt): a row of UIV_ManageItem slot
    // buttons (one per ManageGroup of the bound actor), an optional courier priority button in front of them, an
    // optional managed output slider, and the slot inventory that opens when a slot is submitted.
    // Fields: 0xD0 BindTarget, 0xD8 m_courierPriority, 0xE0 m_titleLabel, 0xE8 m_hoverInfo, 0xF0 m_manageInfo,
    // 0xF8 m_recipeInfo, 0x100 m_itemPrefab, 0x108 m_container, 0x110 m_itemPadding, 0x114 m_separationPadding,
    // 0x118 m_inventory, 0x120 m_outputSlider, 0x128 m_permissionBlocker, 0x130 m_isDirty, 0x138 m_subscribedList,
    // 0x140 m_rebuildSubscriberList, 0x148 m_itemList, 0x150 m_currentSelection, 0x158 m_lastSelectedItem,
    // 0x160 m_target, 0x164 m_hasCourier.
    public static class R9ManageMenu {
        const string T = "Core.UI.Menus.Manage.UIMenu_Manage";

        // Inlined UIV_MPPermission.get_HasPermission.
        static bool HasPermission(UIV_MPPermission a_blocker) =>
            PlayerPermissionSO.HasPermission(a_blocker.m_parent.OwnerActorId, a_blocker.m_permission);

        // Inlined ManageGroup.Equals(ManageGroup): `self` is dereferenced (NRE when null), `other` may be null.
        static bool SameGroup(ManageGroup self, ManageGroup other) {
            int actorId = self.ActorId;
            if (other == null) return false;
            return actorId == other.ActorId && self.SlotId == other.SlotId && self.ManagedType == other.ManagedType;
        }

        // Inlined UIV_ManageHoverInfo.ClearTarget: Clear, Deactivate, mode None.
        static void ClearHover(UIV_ManageHoverInfo hover) {
            hover.Clear();
            hover.Deactivate(true);
            hover.m_mode = HoverMode.None;
        }

        [Restores(T, ".ctor")]
        public static void Ctor(Menu self) {
            self.m_itemPadding = 5f;
            self.m_separationPadding = 25f;
            self.m_subscribedList = new Dictionary<Type, HashSet<int>>();
            self.m_rebuildSubscriberList = new Dictionary<Type, HashSet<int>>();
            self.m_itemList = new List<UIV_ManageItem>();
            UIMenu_ActorBind.__bf_BindTarget(self) = -1; // UIMenu_ActorBind field initialiser (inlined base .ctor)
        }

        [Restores(T, "AddBinds")]
        public static void AddBinds(Menu self) => self.Set(UIMenu_ActorBind.__bf_BindTarget(self));

        [Restores(T, "RemoveBinds")]
        public static void RemoveBinds(Menu self) { }

        [Restores(T, "OnActivateInternal")]
        public static void OnActivateInternal(Menu self, bool a_saveDesiredState) {
            self.__base_OnActivateInternal(a_saveDesiredState);
            if (self.m_itemList.Count != 0 && HasPermission(self.m_permissionBlocker)) return;
            ClearHover(self.m_hoverInfo);
        }

        // Inlined UIMenu_ActorBind.Clear after the base call.
        [Restores(T, "OnDeactivateInternal")]
        public static void OnDeactivateInternal(Menu self, bool a_saveDesiredState) {
            self.__base_OnDeactivateInternal(a_saveDesiredState);
            if (UIMenu_ActorBind.__bf_BindTarget(self) != -1) {
                self.RemoveBinds();
                UIMenu_ActorBind.__bf_BindTarget(self) = -1;
            }
            self.m_inventory.Deactivate(true);
            self.LowerSelectedItem();
            self.ClearSetup();
            self.m_manageInfo.Deactivate(true);
            self.m_recipeInfo.Deactivate(true);
        }

        // Native does not call the base implementation: selects the first slot and shows its hover info
        // (inlined UIV_ManageItem.SetHoverTarget).
        [Restores(T, "OnFocusSetInternal")]
        public static void OnFocusSetInternal(Menu self) {
            if (self.m_itemList.Count == 0) return;
            UIV_ManageItem item = self.m_itemList[0];
            Selectable selectable = item.GetComponent<Selectable>();
            SelectionManager selectionManager = SingletonManager<SelectionManager>.Instance;
            var playerId = self.OwnerPlayerId;
            GameObject target = selectable.gameObject;
            selectionManager.Get(playerId).SetSelectedObject(target, true);
            UIMenu_Manage parent = item.ManageParent;
            parent.SetTarget(item, item.m_group, item.RectTransform);
        }

        [Restores(T, "DoLateUpdateInternal")]
        public static void DoLateUpdateInternal(Menu self, float a_deltaTime) {
            self.__base_DoLateUpdateInternal(a_deltaTime);
            if (!self.m_isDirty) return;
            self.m_isDirty = false;
            self.RebuildIfRequired();
        }

        [Restores(T, "RegisterEventsInternal")]
        public static void RegisterEventsInternal(Menu self) {
            self.__base_RegisterEventsInternal();
            self.m_inventory.OnItemSubmitted.AddListener(new Action<UIV_ManageInventoryItem, IManageItem>(self.INPUT_OnItemSubmitted));
            self.m_inventory.OnItemSelected.AddListener(new Action<UIV_ManageInventoryItem, IManageItem>(self.INPUT_OnInventoryItemSelected));
        }

        [Restores(T, "DeregisterEventsInternal")]
        public static void DeregisterEventsInternal(Menu self) {
            self.__base_DeregisterEventsInternal();
            self.m_inventory.OnItemSubmitted.RemoveListener(new Action<UIV_ManageInventoryItem, IManageItem>(self.INPUT_OnItemSubmitted));
            self.m_inventory.OnItemSelected.RemoveListener(new Action<UIV_ManageInventoryItem, IManageItem>(self.INPUT_OnInventoryItemSelected));
            self.Unsubscribe();
            self.m_isDirty = false;
        }

        // Closes the slot inventory when it is open; otherwise submits a changed courier priority (inlined
        // TrySubmitCourierChanges) and closes the menu.
        [Restores(T, "INPUT_OnCancel")]
        public static bool INPUT_OnCancel(Menu self, InputAction.CallbackContext a_obj) {
            if (self.m_inventory.m_active != TState.True) {
                TrySubmitCourierChanges(self);
                return self.TryClose();
            }
            self.m_inventory.Deactivate(true);
            self.LowerSelectedItem();
            self.ResumeSelection();
            return true;
        }

        // Inlined UIV_ManageItemCourierPriority.TrySubmitChanges.
        [Restores(T, "TrySubmitCourierChanges")]
        public static void TrySubmitCourierChanges(Menu self) {
            if (!self.m_hasCourier) return;
            UIV_ManageItemCourierPriority courier = self.m_courierPriority;
            CourierClientModule.Component comp = CourierClientModule.Component.Components.Get(courier.BindTarget);
            if (comp.ManagedPriority == courier.m_activePriority) return;
            CMD_Manage_CourierPriority.Run(courier.OwnerActorId, courier.BindTarget, courier.m_activePriority);
        }

        [Restores(T, "LowerSelectedItem")]
        public static void LowerSelectedItem(Menu self) {
            if (self.m_currentSelection == null) return;
            Vector2 position = self.m_currentSelection.RectTransform.anchoredPosition;
            self.m_currentSelection.RectTransform.anchoredPosition = new Vector2(position.x, 0f);
            self.m_lastSelectedItem = self.m_currentSelection;
            self.m_currentSelection = null;
        }

        [Restores(T, "Set")]
        public static void Set(Menu self, int a_actor) {
            self.m_target = a_actor;
            ActorComponent.Components.TryGet(self.m_target, out ActorComponent actor);
            LocalizedTextComponent title = self.m_titleLabel;
            LocalizedString name = actor.DisplayName;
            title.m_ownerIdentifier = ELocalPlayerId.None; // inlined LocalizedTextComponent.Set(text, None)
            title.m_text.Set(name);
            title.RefreshText();
            self.m_subscribedList.Clear();
            List<ManageGroup> groups;
            using (ThreadSafeListPool<ManageGroup>.Get(out groups)) {
                ManagerModule.GetManagement(a_actor, ref groups, ref self.m_subscribedList, true);
                if (CourierClientModule.Component.Components.TryGetInChildren(a_actor, out CourierClientModule.Component courier, out int courierActor)
                    && courier.Source.CanManage
                    && HasPermission(self.m_permissionBlocker)) {
                    self.m_hasCourier = true;
                    self.m_courierPriority.Activate(true);
                    self.m_courierPriority.Bind(courierActor); // inlined natively
                } else {
                    self.m_hasCourier = false;
                    self.m_courierPriority.Deactivate(true);
                }
                self.ClearSetup();
                int count = groups.Count;
                for (int i = 0; i < count; i++) {
                    UIV_ManageItem item = self.CreatePooledChild(self.m_itemPrefab, (Transform)self.m_container);
                    item.Set(groups[i]);
                    self.m_itemList.Add(item);
                }
                self.ArrangeItems();
                if (ManagedOutputModule.Component.Components.TryGetInChildren(a_actor, out ManagedOutputModule.Component output, out int _)
                    && output.Source.OutputData != null) {
                    self.m_outputSlider.Set(output);
                }
                self.Subscribe();
            }
        }

        [Restores(T, "SetupManagedOutput")]
        public static void SetupManagedOutput(Menu self, ref ManagedOutputModule.Component a_component) =>
            self.m_outputSlider.Set(a_component);

        [Restores(T, "Setup")]
        public static void Setup(Menu self, List<ManageGroup> a_groups) {
            self.ClearSetup();
            int count = a_groups.Count;
            for (int i = 0; i < count; i++) {
                UIV_ManageItem item = self.CreatePooledChild(self.m_itemPrefab, (Transform)self.m_container);
                item.Set(a_groups[i]);
                self.m_itemList.Add(item);
            }
            self.ArrangeItems();
        }

        // Sizes the container to the row (courier button + separation + one prefab width and padding per slot) and
        // lays the courier button and the slots out from x = 0. Native adds the padding twice per step unless there is
        // exactly one slot, and leaves the courier width out of the size in that case.
        [Restores(T, "ArrangeItems")]
        public static void ArrangeItems(Menu self) {
            float itemWidth = self.m_itemPrefab.RectTransform.rect.width + self.m_itemPadding;
            float courierWidth = 0f;
            if (self.m_itemList.Count == 1) {
                itemWidth = self.m_itemPrefab.RectTransform.rect.width;
            } else if (self.m_hasCourier) {
                courierWidth = self.m_courierPriority.RectTransform.rect.width + self.m_separationPadding;
            }
            RectTransform container = self.m_container;
            // approx: inlined RectTransform.SetSizeWithCurrentAnchors(Horizontal, size): sizeDelta.x = size - parentSize.x * (anchorMax.x - anchorMin.x), y kept
            container.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, self.m_itemList.Count * itemWidth + courierWidth);
            Vector2 zero = Vector2.zero;
            float x = zero.x;
            float y = zero.y;
            if (self.m_hasCourier) {
                self.m_courierPriority.RectTransform.anchoredPosition = new Vector2(x, y);
                x = self.m_courierPriority.RectTransform.rect.width + self.m_separationPadding + x;
            }
            for (int i = 0; i < self.m_itemList.Count; i++) {
                self.m_itemList[i].RectTransform.anchoredPosition = new Vector2(x, y);
                x = itemWidth + self.m_itemPadding + x;
            }
        }

        // Re-reads the management of the target: adds slots for new groups, returns slots whose group is gone, and when
        // anything changed re-arranges, re-subscribes and resumes the selection. The error log is in the native code.
        [Restores(T, "RebuildIfRequired")]
        public static void RebuildIfRequired(Menu self) {
            Log.Error((object)string.Format("RebuildIfRequired: {0}", self.m_target), (UnityEngine.Object)null);
            self.m_rebuildSubscriberList.Clear();
            List<ManageGroup> groups;
            using (ThreadSafeListPool<ManageGroup>.Get(out groups)) {
                ManagerModule.GetManagement(self.m_target, ref groups, ref self.m_rebuildSubscriberList, false);
                bool changed = false;
                int count = groups.Count;
                for (int i = 0; i < count; i++) {
                    ManageGroup group = groups[i];
                    if (self.HasItem(group)) continue;
                    UIV_ManageItem item = self.CreatePooledChild(self.m_itemPrefab, (Transform)self.m_container);
                    item.Set(group);
                    self.m_itemList.Add(item);
                    changed = true;
                }
                for (int i = self.m_itemList.Count - 1; i >= 0; i--) {
                    UIV_ManageItem item = self.m_itemList[i];
                    if (self.IsInGroup(item, groups)) continue;
                    if (item == self.m_currentSelection) self.m_currentSelection = null;
                    if (item == self.m_lastSelectedItem) self.m_lastSelectedItem = null;
                    self.ReturnPooledChild(self.m_itemPrefab, item);
                    self.m_itemList.RemoveAt(i);
                    changed = true;
                }
                if (changed) {
                    self.ArrangeItems();
                    self.Unsubscribe();
                    self.m_subscribedList = self.m_rebuildSubscriberList.CloneDictionaryHashset();
                    self.m_rebuildSubscriberList.Clear();
                    self.Subscribe();
                    self.ResumeSelection();
                }
            }
        }

        [Restores(T, "IsInGroup")]
        public static bool IsInGroup(Menu self, UIV_ManageItem a_item, List<ManageGroup> a_groups) {
            foreach (ManageGroup group in a_groups) {
                if (SameGroup(a_item.m_group, group)) return true;
            }
            return false;
        }

        [Restores(T, "HasItem")]
        public static bool HasItem(Menu self, ManageGroup a_group) {
            foreach (UIV_ManageItem item in self.m_itemList) {
                if (SameGroup(item.m_group, a_group)) return true;
            }
            return false;
        }

        [Restores(T, "ClearSetup")]
        public static void ClearSetup(Menu self) {
            foreach (UIV_ManageItem item in self.m_itemList) self.ReturnPooledChild(self.m_itemPrefab, item);
            self.m_itemList.Clear();
            self.m_currentSelection = null;
            self.m_lastSelectedItem = null;
        }

        [Restores(T, "Subscribe")]
        public static void Subscribe(Menu self) {
            foreach (KeyValuePair<Type, HashSet<int>> entry in self.m_subscribedList) {
                foreach (int actorId in entry.Value) {
                    SingletonManager<ActorManager>.Instance.m_components.Events.AddEventListenerForType(actorId, entry.Key, new CompDelegate(self.EVENT_OnComponentChanged));
                }
            }
        }

        [Restores(T, "Unsubscribe")]
        public static void Unsubscribe(Menu self) {
            foreach (KeyValuePair<Type, HashSet<int>> entry in self.m_subscribedList) {
                foreach (int actorId in entry.Value) {
                    SingletonManager<ActorManager>.Instance.m_components.Events.RemoveEventListenerForType(actorId, entry.Key, new CompDelegate(self.EVENT_OnComponentChanged));
                }
            }
            self.m_subscribedList.Clear();
        }

        [Restores(T, "EVENT_OnComponentChanged")]
        public static void EVENT_OnComponentChanged(Menu self, int a_actorId) => self.m_isDirty = true;

        // Opens the inventory of a usable slot (needs the manage permission) and raises that slot's button by 25.
        [Restores(T, "OnSubmit")]
        public static void OnSubmit(Menu self, UIV_ManageItem a_item) {
            ManageGroup group = a_item.m_group;
            if (group.IsLocked || group.IsBlocked) return;
            if (self.m_inventory.m_active == TState.True) {
                self.m_inventory.Deactivate(true);
                self.LowerSelectedItem();
            }
            if (!HasPermission(self.m_permissionBlocker)) return;
            self.m_currentSelection = a_item;
            self.m_hoverInfo.Deactivate(true);
            UIV_ManageInventory inventory = self.m_inventory;
            UIV_ManageItem current = self.m_currentSelection;
            inventory.Set(current.m_group, current.m_displayItems);
            self.m_inventory.Activate(true);
            foreach (UIV_ManageItem item in self.m_itemList) {
                if (self.m_currentSelection == item) item.RectTransform.DOAnchorPosY(25f, 0.3f, false);
                else item.RectTransform.DOAnchorPosY(0f, 0.3f, false);
            }
        }

        [Restores(T, "HideInventory")]
        public static void HideInventory(Menu self) {
            self.m_inventory.Deactivate(true);
            self.LowerSelectedItem();
        }

        // Inlined UIV_ManageItem.EquipItem on the selected slot.
        [Restores(T, "INPUT_OnItemSubmitted")]
        public static void INPUT_OnItemSubmitted(Menu self, UIV_ManageInventoryItem a_visual, IManageItem a_data) {
            UIV_ManageItem item = self.m_currentSelection;
            ManageGroup group = item.m_group;
            int actorId = group.ActorId;
            int slotId = group.SlotId;
            a_data.EquipItem(actorId, slotId, item.m_parent.OwnerActorId);
            item.Refresh();
            self.m_inventory.Deactivate(true);
            self.LowerSelectedItem();
            self.ResumeSelection();
        }

        [Restores(T, "INPUT_OnInventoryItemSelected")]
        public static void INPUT_OnInventoryItemSelected(Menu self, UIV_ManageInventoryItem a_visual, IManageItem a_data) {
            ClearHover(self.m_hoverInfo);
            self.UpdateInfo(a_data, a_visual.RectTransform);
        }

        // Recipe items show the recipe card; other items the info panel and, when that panel has nothing to show and a
        // transform is given, the hover info in Item mode attached to it.
        [Restores(T, "UpdateInfo")]
        public static void UpdateInfo(Menu self, IManageItem a_data, RectTransform a_transform) {
            if (a_data == null || a_data.IsEmpty) {
                self.m_manageInfo.Deactivate(true);
                self.m_recipeInfo.Deactivate(true);
                return;
            }
            if (!(a_data is InventoryModuleBase<Recipe>.DisplayItem recipeItem)) {
                self.m_manageInfo.Activate(true);
                self.m_recipeInfo.Deactivate(true);
                if (self.m_manageInfo.SetTarget(a_data)) return;
                if (a_transform == null) return;
                UIV_ManageHoverInfo hover = self.m_hoverInfo;
                hover.Clear();
                bool snap = hover.m_mode != HoverMode.Item;
                hover.m_mode = HoverMode.Item;
                hover.m_itemTarget = a_data;
                hover.SetManageGroup(null);
                hover.Attach(a_transform, snap);
                hover.Refresh();
                return;
            }
            Recipe recipe = recipeItem.Value;
            int storage = InventoryModuleHelper.GetInputStorage(UIMenu_ActorBind.__bf_BindTarget(self));
            self.m_recipeInfo.Set(recipe, storage);
            self.m_recipeInfo.Activate(true);
            self.m_manageInfo.Deactivate(true);
        }

        // Selects the current slot, else the last selected one if it still exists, else the first empty slot.
        [Restores(T, "ResumeSelection")]
        public static void ResumeSelection(Menu self) {
            if (self.m_itemList.Count == 0) return;
            if (self.m_currentSelection == null && self.m_lastSelectedItem != null
                && self.m_itemList.Count != 0 && self.m_itemList.Contains(self.m_lastSelectedItem)) {
                self.m_currentSelection = self.m_lastSelectedItem;
            }
            if (self.m_currentSelection == null) self.m_currentSelection = self.GetFirstEmptySlot();
            if (self.m_currentSelection == null) return;
            SelectionManager selectionManager = SingletonManager<SelectionManager>.Instance;
            var playerId = self.OwnerPlayerId;
            Core.UI.Selectables.UIS_Button button = self.m_currentSelection.m_button;
            PlayerSelection selection = selectionManager.Get(playerId);
            selection.SetSelectedObject(button.gameObject, true);
        }

        [Restores(T, "GetFirstEmptySlot")]
        public static UIV_ManageItem GetFirstEmptySlot(Menu self) {
            if (self.m_itemList.Count == 0) return null;
            foreach (UIV_ManageItem item in self.m_itemList) {
                if (!item.m_group.IsManaged) return item;
            }
            return self.m_itemList[0];
        }

        // Hover info in Courier mode (native compares the previous mode with Item for the snap flag).
        [Restores(T, "SetTarget")]
        public static void SetTarget(Menu self, UIV_ManageItemCourierPriority a_courierPriority, RectTransform a_transform) {
            if (HasPermission(self.m_permissionBlocker)) {
                UIV_ManageHoverInfo hover = self.m_hoverInfo;
                hover.Clear();
                bool snap = hover.m_mode != HoverMode.Item;
                hover.m_mode = HoverMode.Courier;
                hover.m_itemTarget = null;
                hover.m_manageItem = null;
                hover.m_courierItem = a_courierPriority;
                hover.Attach(a_transform, snap);
                hover.Refresh();
            }
            self.m_manageInfo.Deactivate(true);
            self.m_recipeInfo.Deactivate(true);
        }

        // Hover info in Group mode for a slot, plus the info panels of the slot's equipped item.
        [Restores(T, "SetTarget")]
        public static void SetTarget(Menu self, UIV_ManageItem a_item, ManageGroup a_group, RectTransform a_rectTransform) {
            if (HasPermission(self.m_permissionBlocker)) {
                UIV_ManageHoverInfo hover = self.m_hoverInfo;
                hover.Clear();
                hover.m_manageItem = a_item;
                HoverMode previous = hover.m_mode;
                hover.m_mode = HoverMode.Group;
                hover.SetManageGroup(a_group);
                hover.Attach(a_rectTransform, previous != HoverMode.Group);
                hover.Refresh();
            }
            if (a_item.TryGetDisplayItem(out IManageItem data)) {
                self.UpdateInfo(data, null);
            } else {
                self.m_manageInfo.Deactivate(true);
                self.m_recipeInfo.Deactivate(true);
            }
        }
    }
}
