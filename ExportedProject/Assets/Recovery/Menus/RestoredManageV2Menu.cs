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
using Core.Couriers;
using Core.Managers;
using Core.Networking;
using Core.Recipes;
using Core.Story;
using Core.Tools.Extensions;
using Core.UI;
using Core.UI.Menus;
using Core.UI.Menus.Manage;
using Core.UI.Menus.ManageV2;
using Core.UI.Menus.ManageV2.Custom;
using Core.UI.Menus.ManageV2.Types;
using Core.UI.Visuals;
using Core.UI.Visuals.Buttons;
using Core.UISelection;
using ManagerModule = Core.Actors.Modules.ManagerModule;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Menu = Core.UI.Menus.ManageV2.UIMenu_ManageV2;
using TState = Core.UI.UIBehaviour.ETransitioningState;
using CompDelegate = Core.Actors.ComponentManagerEvents.ComponentEvents.Delegate;

namespace GGT.Recovery.Menus {
    // The "Manage" menu opened on a building / farm plot (LogicElement_OpenMenu -> UIMenu_ManageV2).
    // Translated from native code (Recovery/native-analysis/IsilDump/DWC.Core/Core/UI/Menus/ManageV2/UIMenu_ManageV2.txt).
    //
    // Flow: UIMenu_ActorBind.Bind -> AddBinds -> Set(BindTarget): ManagerModule.GetManagement collects one ManageGroup
    // per managed slot (IManaged providers such as PlanterModule.Component); Setup creates one UIV_ManageSection_List
    // (m_listSectionPrefab) per ManagedType and AddSlots each group; the fixed Rename / Courier / Output sections are
    // toggled by TryUpdate*. Submitting a list item -> OnGroupSubmitted fills m_displayItems via
    // IManaged.PopulateDisplayItems and shows m_inventory; submitting an inventory item ->
    // INPUT_OnInventoryItemSubmitted -> IManageItem.EquipItem(actor, slot, owner) -> HideInventory.
    //
    // Not restored here: get_AddCancelAction (RestoredNativePropertyConstantsCodex), RemoveBinds (native body is empty,
    // same as the placeholder), StyleInfo .ctor and <>c .ctor/.cctor (empty / closure singleton); the <>c lambda
    // <ResumeSelection>b__43_0 (s => s.Button) is reproduced inline in ResumeSelection.
    public static class RestoredManageV2Menu {
        const string T = "Core.UI.Menus.ManageV2.UIMenu_ManageV2";

        static bool IsActiveState(TState a_state) => a_state == TState.FalseToTrue || a_state == TState.True;

        // Inlined UIV_MPPermission.get_HasPermission.
        static bool HasPermission(UIV_MPPermission a_blocker) =>
            PlayerPermissionSO.HasPermission(a_blocker.m_parent.OwnerActorId, a_blocker.m_permission);

        [Restores(T, ".ctor")]
        public static void Ctor(Menu self) {
            self.m_uniqueActors = new HashSet<int>();
            self.m_subscribedList = new Dictionary<Type, HashSet<int>>();
            self.m_rebuildSubscriberList = new Dictionary<Type, HashSet<int>>();
            self.m_activeSections = new Dictionary<Type, UIV_ManageSectionBase>();
            self.m_activeLists = new List<UIV_ManageSection_List>();
            self.m_displayItems = new List<IManageItem>();
            UIMenu_ActorBind.__bf_BindTarget(self) = -1;   // UIMenu_ActorBind field initialiser (inlined base .ctor)
        }

        [Restores(T, "CreateInternal")]
        public static void CreateInternal(Menu self) {
            self.__base_CreateInternal();
            self.m_selectionGroup = new UISelectionGroupList<UIV_ButtonWrapper, ManageGroup>(self.OwnerPlayerId, Menu.GetData, false);
        }

        [Restores(T, "GetData")]
        public static ManageGroup GetData(UIV_ButtonWrapper a_obj) => (a_obj as UIV_ManageSection_List_Item)?.ManageGroup;

        [Restores(T, "OnDeactivateInternal")]
        public static void OnDeactivateInternal(Menu self, bool a_saveDesiredState) {
            self.__base_OnDeactivateInternal(a_saveDesiredState);
            self.ClearSetup();
            self.m_currentHoverTarget = null;
            self.m_currentSelectTarget = null;
        }

        [Restores(T, "RegisterEventsInternal")]
        public static void RegisterEventsInternal(Menu self) {
            self.__base_RegisterEventsInternal();
            self.m_inventory.OnItemSubmitted.AddListener(self.INPUT_OnInventoryItemSubmitted);
            self.m_inventory.OnItemSelected.AddListener(self.INPUT_OnInventoryItemSelected);
            self.m_selectionGroup.RegisterEvents(true);
        }

        [Restores(T, "DeregisterEventsInternal")]
        public static void DeregisterEventsInternal(Menu self) {
            self.__base_DeregisterEventsInternal();
            self.m_inventory.OnItemSubmitted.RemoveListener(self.INPUT_OnInventoryItemSubmitted);   // native inlines m_listeners?.Remove
            self.m_inventory.OnItemSelected.RemoveListener(self.INPUT_OnInventoryItemSelected);
            self.m_selectionGroup.DeregisterEvents();
            self.m_currentHoverTarget = null;
            self.Unsubscribe();
            self.m_isDirty = false;
        }

        // Native does not call the base implementation.
        [Restores(T, "OnFocusSetInternal")]
        public static void OnFocusSetInternal(Menu self) => self.ResumeSelection();

        [Restores(T, "INPUT_OnCancel")]
        public static bool INPUT_OnCancel(Menu self, InputAction.CallbackContext a_obj) {
            if (self.m_inventory.m_active == TState.True) {
                self.HideInventory(true);
                return true;
            }
            self.TrySavePost();
            return self.TryClose();
        }

        // Native reads the BindTarget backing field directly.
        [Restores(T, "AddBinds")]
        public static void AddBinds(Menu self) => self.Set(UIMenu_ActorBind.__bf_BindTarget(self));

        // Native inlines UIV_ManageSection_Courier.HasPriorityChanged, UIV_ManageSection_Output.TrySave and
        // UIV_ManageSection_Rename.TrySave; reproduced inline here.
        [Restores(T, "TrySavePost")]
        public static void TrySavePost(Menu self) {
            if (!HasPermission(self.m_permissionBlocker))
                return;

            if (self.m_hasCourier) {
                UIV_ManageSection_Courier courier = self.m_courierSection;
                CourierClientModule.Component component = CourierClientModule.Component.Components.Get(courier.BindTarget);
                UIV_ManageSection_Courier.Element[] values = courier.m_values;
                int index = courier.m_enum.m_currentIndex;
                index = index < 0 ? 0 : (index > values.Length - 1 ? values.Length - 1 : index);
                CourierClientModule.EManagedPriority priority = values[index].Priority;
                if (component.ManagedPriority != priority)
                    CMD_Manage_CourierPriority.Run(self.OwnerActorId, self.m_courierSection.BindTarget, priority);
            }

            if (self.m_hasOutput) {
                UIV_ManageSection_Output output = self.m_outputSection;
                ManagedOutputModule.Component component = ManagedOutputModule.Component.Components.Get(output.BindTarget);
                int value = output.m_dataList[output.m_enum.m_currentIndex];
                OutputSO data = component.Source.OutputData;
                int min = data.OutputRange.Min;
                if (value < min) value = min;
                else if (value > data.OutputRange.Max) value = data.OutputRange.Max;
                float normalized = (float)(value - min) / (float)(data.OutputRange.Max - min);
                CMD_Manage_SetManagedOutput.Run(output.OwnerActorId, output.BindTarget, normalized);
            }

            if (self.m_hasRename) {
                UIV_ManageSection_Rename rename = self.m_renameSection;
                UIV_ManageSection_TextEntry_Item item = rename.m_item;
                string text = item.m_textInput.m_inputField.text;   // native reads TMP_InputField.m_Text
                if (item.m_startingName != text)
                    CMD_SetCustomName.Run(rename.OwnerActorId, rename.BindTarget, text);
            }
        }

        [Restores(T, "HasCourierBuilding")]
        public static bool HasCourierBuilding() {
            if (Menu.s_courierBuildingCache == null)
                Menu.s_courierBuildingCache = SingletonManager<AssetManager>.Instance.GetAssetWithName<PropActorType>("ActorType_Building_Courier", false);
            if (!SingletonManager<ActorManager>.Instance.m_actorsByType.TryGetValue(Menu.s_courierBuildingCache, out HashSet<int> actors))
                return false;
            return actors.Count > 0;
        }

        [Restores(T, "ResumeSelection")]
        public static void ResumeSelection(Menu self) {
            List<UIV_ButtonWrapper> selectables;
            using (ThreadSafeListPool<UIV_ButtonWrapper>.Get(out selectables)) {
                if (self.m_hasRename) selectables.Add(self.m_renameSection.m_item);
                if (self.m_hasCourier) selectables.Add(self.m_courierSection.m_enum);
                if (self.m_hasOutput) selectables.Add(self.m_outputSection.m_enum);
                foreach (UIV_ManageSection_List section in self.m_activeLists)
                    section.GetSelectables(ref selectables);
                for (int i = selectables.Count - 1; i >= 0; i--) {
                    if (!selectables[i].Button.interactable)   // native reads Selectable.m_Interactable
                        selectables.Remove(selectables[i]);
                }
                // approx: <>c.<ResumeSelection>b__43_0 is the cached lambda s => s.Button; native inlines
                // VerticalNavigation<UIV_ButtonWrapper> as ConvertAll + VerticalNavigation<Selectable>(list, 1, true).
                UINavigationHelper.VerticalNavigation(selectables, s => s.Button, 1, true);
                self.m_selectionGroup.Set(selectables);
                self.m_selectionGroup.ResumeSelection();
            }
        }

        [Restores(T, "Set")]
        public static void Set(Menu self, int a_actor) {
            // Native uses the bound target (not a_actor) for the title.
            ActorComponent actor = ActorComponent.Components.Get(UIMenu_ActorBind.__bf_BindTarget(self));
            self.m_titleLabel.Set(actor.DisplayName);       // native inlines LocalizedTextComponent.Set(text, None)
            self.m_inventoryTitle.Set(actor.DisplayName);
            self.m_subscribedList.Clear();
            self.m_uniqueActors.Clear();
            List<ManageGroup> groups;
            using (ThreadSafeListPool<ManageGroup>.Get(out groups)) {
                ManagerModule.GetManagement(a_actor, ref groups, ref self.m_subscribedList, true);
                self.Setup(groups, true);
                self.TryUpdateCourier(a_actor);
                self.TryUpdateManagedOutput(a_actor);
                self.TryUpdateRename(a_actor);
                LayoutRebuilder.ForceRebuildLayoutImmediate(self.RectTransform);
                self.Subscribe();
            }
        }

        // UIV_ManageSection_Courier.Setup(this) is inlined natively as ManageParent = this.
        [Restores(T, "TryUpdateCourier")]
        public static bool TryUpdateCourier(Menu self, int a_actor) {
            bool wasActive = IsActiveState(self.m_courierSection.m_active);
            if (CourierClientModule.Component.Components.TryGetInChildren(a_actor, out CourierClientModule.Component component, out int courierActor)
                && component.Source.CanManage
                && HasPermission(self.m_permissionBlocker)
                && !SingletonManager<StoryManager>.Instance.IsFlagActive("MANAGE_HIDE_COURIER")
                && Menu.HasCourierBuilding()) {
                self.m_hasCourier = true;
                self.m_courierSection.Activate(false);
                self.m_courierSection.Bind(courierActor);
                self.m_courierSection.ManageParent = self;
            } else {
                self.m_hasCourier = false;
                self.m_courierSection.Deactivate(false);
            }
            return wasActive != IsActiveState(self.m_courierSection.m_active);
        }

        // UIV_ManageSection_Output.Setup(this) is inlined natively as ManageParent = this.
        [Restores(T, "TryUpdateManagedOutput")]
        public static void TryUpdateManagedOutput(Menu self, int a_actor) {
            if (ManagedOutputModule.Component.Components.TryGetInChildren(a_actor, out ManagedOutputModule.Component component, out int outputActor)
                && HasPermission(self.m_permissionBlocker)
                && !SingletonManager<StoryManager>.Instance.IsFlagActive("MANAGE_HIDE_OUTPUT")) {
                self.m_hasOutput = true;
                self.m_outputSection.Activate(false);
                self.m_outputSection.Bind(outputActor);
                self.m_outputSection.ManageParent = self;
            } else {
                self.m_hasOutput = false;
                self.m_outputSection.Deactivate(false);
            }
        }

        // UIV_ManageSection_Rename.Setup(this) is inlined natively as ManageParent = this.
        [Restores(T, "TryUpdateRename")]
        public static bool TryUpdateRename(Menu self, int a_actor) {
            bool wasActive = IsActiveState(self.m_renameSection.m_active);
            if (CustomNameModule.CanChangeName(a_actor, out int renameTarget) && HasPermission(self.m_permissionBlocker)) {
                self.m_hasRename = true;
                self.m_renameSection.Activate(false);
                self.m_renameSection.Bind(renameTarget);
                self.m_renameSection.ManageParent = self;
            } else {
                self.m_hasRename = false;
                self.m_renameSection.Deactivate(false);
            }
            return wasActive != IsActiveState(self.m_renameSection.m_active);
        }

        [Restores(T, "Subscribe")]
        public static void Subscribe(Menu self) {
            SingletonManager<ActorManager>.Instance.OnActorDestroying.AddListener(self.EVENT_OnActorDestroying);
            foreach (KeyValuePair<Type, HashSet<int>> entry in self.m_subscribedList) {
                foreach (int actorId in entry.Value) {
                    self.m_uniqueActors.Add(actorId);
                    SingletonManager<ActorManager>.Instance.m_components.Events.AddEventListenerForType(actorId, entry.Key, new CompDelegate(self.EVENT_OnComponentChanged));
                }
            }
        }

        [Restores(T, "Unsubscribe")]
        public static void Unsubscribe(Menu self) {
            SingletonManager<ActorManager>.Instance.OnActorDestroying.RemoveListener(self.EVENT_OnActorDestroying);   // native inlines m_listeners?.Remove
            foreach (KeyValuePair<Type, HashSet<int>> entry in self.m_subscribedList) {
                foreach (int actorId in entry.Value)
                    SingletonManager<ActorManager>.Instance.m_components.Events.RemoveEventListenerForType(actorId, entry.Key, new CompDelegate(self.EVENT_OnComponentChanged));
            }
            self.m_subscribedList.Clear();
            self.m_uniqueActors.Clear();
        }

        [Restores(T, "EVENT_OnActorDestroying")]
        public static void EVENT_OnActorDestroying(Menu self, int a_obj) {
            if (self.m_uniqueActors.Contains(a_obj))
                self.m_isDirty = true;
        }

        [Restores(T, "EVENT_OnComponentChanged")]
        public static void EVENT_OnComponentChanged(Menu self, int a_actorId) => self.m_isDirty = true;

        [Restores(T, "DoLateUpdateInternal")]
        public static void DoLateUpdateInternal(Menu self, float a_deltaTime) {
            self.__base_DoLateUpdateInternal(a_deltaTime);
            if (!self.m_isDirty)
                return;
            self.m_isDirty = false;
            self.RebuildIfRequired();
        }

        [Restores(T, "RebuildIfRequired")]
        public static void RebuildIfRequired(Menu self) {
            self.m_rebuildSubscriberList.Clear();
            int target = UIMenu_ActorBind.__bf_BindTarget(self);
            ActorComponent actor = ActorComponent.Components.Get(target);
            self.m_titleLabel.Set(actor.DisplayName);
            self.m_inventoryTitle.Set(actor.DisplayName);

            List<ManageGroup> groups;
            using (ThreadSafeListPool<ManageGroup>.Get(out groups)) {
                ManagerModule.GetManagement(UIMenu_ActorBind.__bf_BindTarget(self), ref groups, ref self.m_rebuildSubscriberList, false);
                bool changed = self.Setup(groups, false);
                changed |= self.TryUpdateRename(UIMenu_ActorBind.__bf_BindTarget(self));
                changed |= self.TryUpdateCourier(UIMenu_ActorBind.__bf_BindTarget(self));   // native does not re-check the output section here

                List<Type> emptyTypes;
                using (ThreadSafeListPool<Type>.Get(out emptyTypes)) {
                    foreach (KeyValuePair<Type, UIV_ManageSectionBase> entry in self.m_activeSections) {
                        UIV_ManageSectionBase section = entry.Value;
                        bool removed = false;
                        for (int i = section.m_activeManagedGroups.Count - 1; i >= 0; i--) {
                            ManageGroup group = section.m_activeManagedGroups[i];
                            if (section.IsInGroup(group, groups))
                                continue;
                            section.OnGroupRemoved(group);
                            section.m_activeManagedGroups.RemoveAt(i);
                            removed = true;
                        }
                        changed |= removed;
                        if (section.m_activeManagedGroups.Count == 0)
                            emptyTypes.Add(entry.Key);
                    }
                    foreach (Type type in emptyTypes) {
                        UIV_ManageSectionBase section = self.m_activeSections[type];
                        if (section is UIV_ManageSection_List list) {
                            self.ReturnPooledChild(self.m_listSectionPrefab, list);
                            self.m_activeLists.Remove(list);
                        }
                        self.m_activeSections.Remove(type);
                        changed = true;
                    }

                    if (changed) {
                        self.Unsubscribe();
                        self.m_subscribedList = self.m_rebuildSubscriberList.CloneDictionaryHashset();
                        self.m_rebuildSubscriberList.Clear();
                        self.Subscribe();
                        LayoutRebuilder.ForceRebuildLayoutImmediate(self.RectTransform);
                        self.ResumeSelection();
                    }
                }
            }
        }

        [Restores(T, "ClearSetup")]
        public static void ClearSetup(Menu self) {
            self.ReturnAllChildren(self.m_listSectionPrefab, ref self.m_activeLists);
            self.m_activeSections.Clear();
        }

        [Restores(T, "Setup")]
        public static bool Setup(Menu self, List<ManageGroup> a_groups, bool a_fullClear) {
            bool changed = false;
            if (a_fullClear) {
                changed = true;
                self.ClearSetup();
            }
            foreach (ManageGroup group in a_groups) {
                Type managedType = group.ManagedType;
                if (!self.m_activeSections.TryGetValue(managedType, out UIV_ManageSectionBase section)) {
                    UIV_ManageSection_List list = self.CreatePooledChild(self.m_listSectionPrefab, self.m_sectionContainer);
                    self.m_activeLists.Add(list);
                    self.m_activeSections.Add(managedType, list);
                    list.Setup(managedType, self, self.GetStyle(managedType));
                    section = list;
                }
                changed |= section.AddSlot(group);
            }
            return changed;
        }

        [Restores(T, "GetStyle")]
        public static Menu.StyleInfo GetStyle(Menu self, Type a_managedType) {
            foreach (Menu.StyleInfo style in self.m_styleInfo) {
                foreach (Core.Data.TypeRef typeRef in style.Types) {
                    // approx: native reads TypeRef.m_type directly; the restored TypeRef.Type getter re-resolves lazily.
                    if (a_managedType.InheritsFrom(typeRef.Type))
                        return style;
                }
            }
            return null;
        }

        [Restores(T, "TryGetDisplayItem")]
        public static bool TryGetDisplayItem(ManageGroup a_group, out IManageItem a_managed) {
            a_managed = null;
            if (!a_group.TryGetManaged(out IManaged managed))
                return false;
            return managed.TryGetEquippedItem(a_group.SlotId, out a_managed);
        }

        // Native ignores both arguments.
        [Restores(T, "OnCustomHover")]
        public static void OnCustomHover(Menu self, UIV_ButtonWrapper a_wrapper, bool a_hoverOver) {
            self.m_manageInfo.Deactivate(true);
            self.m_recipeCard.Deactivate(true);
            self.m_hoverInfo.Deactivate(true);
        }

        [Restores(T, "OnGroupHovered")]
        public static void OnGroupHovered(Menu self, UIV_ManageSection_List_Item a_item, Menu.StyleInfo a_style, ManageGroup a_itemGroup, bool a_hoverOver) {
            if (!a_hoverOver) {
                // Inlined ManageGroup equality (ActorId, SlotId, ManagedType by reference).
                int actorId = a_itemGroup.ActorId;
                ManageGroup current = self.m_currentHoverTarget;
                if (current == null || current.ActorId != actorId || current.SlotId != a_itemGroup.SlotId
                    || !ReferenceEquals(current.ManagedType, a_itemGroup.ManagedType))
                    return;
                self.m_manageInfo.Deactivate(true);
                self.m_recipeCard.Deactivate(true);
                self.m_hoverInfo.Deactivate(true);
                self.m_currentHoverTarget = null;
                return;
            }

            self.m_currentHoverTarget = a_itemGroup;
            if (Menu.TryGetDisplayItem(a_itemGroup, out IManageItem item)) {   // inlined natively
                self.UpdateInfo(item);
            } else {
                self.m_manageInfo.Deactivate(true);
                self.m_recipeCard.Deactivate(true);
                self.m_hoverInfo.Deactivate(true);
            }
            self.m_hoverInfo.SetGroupTarget(a_item, a_style);
        }

        [Restores(T, "UpdateInfo")]
        public static void UpdateInfo(Menu self, IManageItem a_manageItem) {
            if (a_manageItem == null || a_manageItem.IsEmpty) {
                self.m_manageInfo.Deactivate(true);
                self.m_recipeCard.Deactivate(true);
                self.m_hoverInfo.Deactivate(true);
                return;
            }

            if (!(a_manageItem is InventoryModuleBase<Recipe>.DisplayItem recipeItem)) {
                self.m_manageInfo.Activate(true);
                self.m_recipeCard.Deactivate(true);
                self.m_manageInfo.SetTarget(a_manageItem);
                UIV_ManageInfo_Storage storage = self.m_storageInfo;
                if (a_manageItem is FitoutModule.Component.DisplayItem fitout)
                    storage.Set(fitout.Item);
                else if (a_manageItem is PlanterModule.Component.DisplayItem planter)
                    storage.Set(planter.Item);
                else
                    storage.Deactivate(false);
                return;
            }

            Recipe recipe = recipeItem.Value;
            if (recipe != null) {
                int inputStorage = InventoryModuleHelper.GetInputStorage(UIMenu_ActorBind.__bf_BindTarget(self));
                self.m_recipeCard.Set(recipe, inputStorage);
                self.m_recipeCard.Activate(true);
                self.m_storageInfo.Set(recipe);
            } else {
                self.m_recipeCard.Deactivate(true);
                self.m_storageInfo.Deactivate(true);
            }
            self.m_manageInfo.Deactivate(true);
        }

        [Restores(T, "OnGroupSubmitted")]
        public static void OnGroupSubmitted(Menu self, ManageGroup a_itemGroup) {
            if (!HasPermission(self.m_permissionBlocker))
                return;
            if (a_itemGroup.IsBlocked)
                return;
            if (!a_itemGroup.TryGetManaged(out IManaged managed))
                return;
            self.m_currentSelectTarget = a_itemGroup;
            if (managed.IsSlotLocked(a_itemGroup.SlotId))
                return;
            self.m_displayItems.Clear();
            managed.PopulateDisplayItems(a_itemGroup.SlotId, ref self.m_displayItems);
            self.m_hoverInfo.Deactivate(true);
            self.m_recipeCard.Deactivate(true);
            self.m_manageInfo.Deactivate(true);
            self.m_inventory.Set(a_itemGroup, self.m_displayItems);
            self.m_inventory.Activate(true);
            self.m_sectionContainer.gameObject.SetActive(false);
        }

        [Restores(T, "HideInventory")]
        public static void HideInventory(Menu self, bool a_andResumeSelection) {
            self.m_sectionContainer.gameObject.SetActive(true);
            self.m_hoverInfo.Deactivate(true);
            self.m_inventory.Deactivate(true);
            self.m_recipeCard.Deactivate(true);
            self.m_manageInfo.Deactivate(true);
            if (a_andResumeSelection)
                self.ResumeSelection();
        }

        [Restores(T, "INPUT_OnInventoryItemSubmitted")]
        public static void INPUT_OnInventoryItemSubmitted(Menu self, UIV_ManageInventoryItem a_visual, IManageItem a_data) {
            ManageGroup target = self.m_currentSelectTarget;
            int actorId = target.ActorId;
            int slotId = target.SlotId;
            a_data.EquipItem(actorId, slotId, self.OwnerActorId);
            self.HideInventory(true);
        }

        // Native inlines UIV_ManageV2_HoverInfo.SetItemTarget(a_data, a_visual.RectTransform) (+ Activate); reproduced
        // field by field so it does not depend on that placeholder.
        [Restores(T, "INPUT_OnInventoryItemSelected")]
        public static void INPUT_OnInventoryItemSelected(Menu self, UIV_ManageInventoryItem a_visual, IManageItem a_data) {
            self.UpdateInfo(a_data);
            UIV_ManageV2_HoverInfo hover = self.m_hoverInfo;
            RectTransform target = a_visual.RectTransform;
            bool modeChanged = hover.m_mode != UIV_ManageV2_HoverInfo.EMode.Item;
            hover.m_rarityContainer.SetActive(false);
            hover.m_itemTarget = a_data;
            hover.m_groupTarget = null;
            hover.m_style = null;
            hover.m_mode = UIV_ManageV2_HoverInfo.EMode.Item;
            hover.Refresh();
            hover.Attach(target, modeChanged);
            hover.Activate(true);
        }
    }
}
