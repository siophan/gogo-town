using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Categories;
using Core.Actors.Components;
using Core.Actors.Modules;
using Core.Actors.Modules.PlayerModules;
using Core.Actors.Placement;
using Core.Actors.Types;
using Core.Assets;
using Core.Common;
using Core.Debugging;
using Core.GameData;
using Core.GameData.Data;
using Core.Input.Wrapper;
using Core.Localization;
using Core.Managers;
using Core.TechTree;
using Core.UI;
using Core.UI.Inventory;
using Core.UI.Inventory.Modes;
using Core.UI.Visuals.Carousel;
using Core.UI.Visuals.Prompts;
using Core.UI.WorldSpace;
using Core.UI.WorldSpace.Validation;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.InputSystem;

namespace GGT.Recovery.Menus {
    // InventoryMode_Generic_ActorType<TItem, TData, TCategory, TInventory> (+ActorTypeItem)
    // (ISIL InventoryMode_Generic_ActorType`4*.txt, shared generic code).
    // Mode fields: +0x30 m_selectedIndex, +0x38 m_list, +0x40 CurrentItem, +0x48 m_allItems, +0x50 m_currentGroup,
    // +0x58 m_ghostActorType, +0x60 Customisation, +0x68 ColourId, +0x70 Quantities.
    // Mode virtual slots: 55 Cache, 56 OnEnterGroupInternal_BeforeRefresh, 60 TryAddChildItems, 62 UseGhostEffect,
    // 63 GetCategory, 64 Sort, 65 TryPlaceProp, 66 BeforeHoverVisualChange, 67 SetValidationMode.
    // Item fields: +0x60 m_parent, +0x68 GroupType, +0xA8 Group, +0xB0 Data, +0xB8 VariationIndex.
    // Item slots: 20 CanRotate, 21 HasVisualVariants.
    // Shared-generic callees identified from their bytes: 0x18014A330 = SetVisualVariation(int),
    // 0x18014A3D0 = RefreshQuantity(TData), 0x18014A530 = InventoryMode_Grouped.ReturnGrouped.
    public static class R7InvAActorType {
        const string AT = "Core.UI.Inventory.Modes.InventoryMode_Generic_ActorType`4";
        const string ATI = "Core.UI.Inventory.Modes.InventoryMode_Generic_ActorType`4/ActorTypeItem";

        // ================= ActorTypeItem =================

        [Restores(ATI, "get_TParent")]
        public static InventoryMode_Generic_ActorType<TItem, TData, TCategory, TInventory> ATI_get_TParent<TItem, TData, TCategory, TInventory>(InventoryMode_Generic_ActorType<TItem, TData, TCategory, TInventory>.ActorTypeItem self) where TItem : InventoryMode_Generic_ActorType<TItem, TData, TCategory, TInventory>.ActorTypeItem, new() where TData : ActorType where TCategory : ActorCategory where TInventory : GameData_Inventory<TData> => (InventoryMode_Generic_ActorType<TItem, TData, TCategory, TInventory>)self.m_parent;

        [Restores(ATI, "get_CanRotate")]
        public static bool ATI_get_CanRotate<TItem, TData, TCategory, TInventory>(InventoryMode_Generic_ActorType<TItem, TData, TCategory, TInventory>.ActorTypeItem self) where TItem : InventoryMode_Generic_ActorType<TItem, TData, TCategory, TInventory>.ActorTypeItem, new() where TData : ActorType where TCategory : ActorCategory where TInventory : GameData_Inventory<TData> {
            if ((int)self.GroupType != 0) return false;
            if (self.Data == null) return false;
            return self.Data.CanRotate;
        }

        [Restores(ATI, "get_HasVisualVariants")]
        public static bool ATI_get_HasVisualVariants<TItem, TData, TCategory, TInventory>(InventoryMode_Generic_ActorType<TItem, TData, TCategory, TInventory>.ActorTypeItem self) where TItem : InventoryMode_Generic_ActorType<TItem, TData, TCategory, TInventory>.ActorTypeItem, new() where TData : ActorType where TCategory : ActorCategory where TInventory : GameData_Inventory<TData> {
            if ((int)self.GroupType != 0) return false;
            return VisualModule.VisualModeSelectable.HasVisualVariants(self.Data);
        }

        [Restores(ATI, "get_DisplayName")]
        public static LocalizedString ATI_get_DisplayName<TItem, TData, TCategory, TInventory>(InventoryMode_Generic_ActorType<TItem, TData, TCategory, TInventory>.ActorTypeItem self) where TItem : InventoryMode_Generic_ActorType<TItem, TData, TCategory, TInventory>.ActorTypeItem, new() where TData : ActorType where TCategory : ActorCategory where TInventory : GameData_Inventory<TData> {
            if ((int)self.GroupType != 0) return self.GroupDisplayName;
            return self.Data.m_displayName;
        }

        [Restores(ATI, "get_DisplayDescription")]
        public static LocalizedString ATI_get_DisplayDescription<TItem, TData, TCategory, TInventory>(InventoryMode_Generic_ActorType<TItem, TData, TCategory, TInventory>.ActorTypeItem self) where TItem : InventoryMode_Generic_ActorType<TItem, TData, TCategory, TInventory>.ActorTypeItem, new() where TData : ActorType where TCategory : ActorCategory where TInventory : GameData_Inventory<TData> {
            if ((int)self.GroupType != 0) return LocalizedString.Empty;
            return self.Data.m_displayDescription;
        }

        [Restores(ATI, "get_DisplayTag")]
        public static LocalizedString ATI_get_DisplayTag<TItem, TData, TCategory, TInventory>(InventoryMode_Generic_ActorType<TItem, TData, TCategory, TInventory>.ActorTypeItem self) where TItem : InventoryMode_Generic_ActorType<TItem, TData, TCategory, TInventory>.ActorTypeItem, new() where TData : ActorType where TCategory : ActorCategory where TInventory : GameData_Inventory<TData> {
            if ((int)self.GroupType == 0 && self.Data is PropActorType prop) return prop.DisplayTag;
            return LocalizedString.Empty;
        }

        [Restores(ATI, "get_Colour")]
        public static Color ATI_get_Colour<TItem, TData, TCategory, TInventory>(InventoryMode_Generic_ActorType<TItem, TData, TCategory, TInventory>.ActorTypeItem self) where TItem : InventoryMode_Generic_ActorType<TItem, TData, TCategory, TInventory>.ActorTypeItem, new() where TData : ActorType where TCategory : ActorCategory where TInventory : GameData_Inventory<TData> {
            if ((int)self.GroupType == 0 && !self.MeetsPlacementRequirements) return new Color(1f, 0f, 0f, 1f);
            return new Color(1f, 1f, 1f, 1f);
        }

        [Restores(ATI, "get_Icon")]
        public static AssetReferenceSprite ATI_get_Icon<TItem, TData, TCategory, TInventory>(InventoryMode_Generic_ActorType<TItem, TData, TCategory, TInventory>.ActorTypeItem self) where TItem : InventoryMode_Generic_ActorType<TItem, TData, TCategory, TInventory>.ActorTypeItem, new() where TData : ActorType where TCategory : ActorCategory where TInventory : GameData_Inventory<TData> {
            if ((int)self.GroupType != 0) return self.GroupIcon;
            IconModule icon = self.Data.GetModule<IconModule>();
            if (icon == null) return null;
            return icon.m_iconSprite;
        }

        [Restores(ATI, "get_ItemState")]
        public static UIV_CarouselItem.EVisualState ATI_get_ItemState<TItem, TData, TCategory, TInventory>(InventoryMode_Generic_ActorType<TItem, TData, TCategory, TInventory>.ActorTypeItem self) where TItem : InventoryMode_Generic_ActorType<TItem, TData, TCategory, TInventory>.ActorTypeItem, new() where TData : ActorType where TCategory : ActorCategory where TInventory : GameData_Inventory<TData> {
            if ((int)self.GroupType != 0) return UIV_CarouselItem.EVisualState.Valid;
            return self.MeetsPlacementRequirements ? UIV_CarouselItem.EVisualState.Valid : UIV_CarouselItem.EVisualState.Invalid;
        }

        [Restores(ATI, "get_Quantity")]
        public static int ATI_get_Quantity<TItem, TData, TCategory, TInventory>(InventoryMode_Generic_ActorType<TItem, TData, TCategory, TInventory>.ActorTypeItem self) where TItem : InventoryMode_Generic_ActorType<TItem, TData, TCategory, TInventory>.ActorTypeItem, new() where TData : ActorType where TCategory : ActorCategory where TInventory : GameData_Inventory<TData> {
            if ((int)self.GroupType != 0) return -1;
            if (DebugOptions.IgnoreBuildLimits) return 1;
            (int count, int total) quantity = self.TParent.Quantities[self.Data];
            if (quantity.total == -1) return -1;
            return quantity.total - quantity.count;
        }

        [Restores(ATI, "get_MeetsPlacementRequirements")]
        public static bool ATI_get_MeetsPlacementRequirements<TItem, TData, TCategory, TInventory>(InventoryMode_Generic_ActorType<TItem, TData, TCategory, TInventory>.ActorTypeItem self) where TItem : InventoryMode_Generic_ActorType<TItem, TData, TCategory, TInventory>.ActorTypeItem, new() where TData : ActorType where TCategory : ActorCategory where TInventory : GameData_Inventory<TData> {
            if ((int)self.GroupType != 0) return true;
            (int count, int total) quantity = self.TParent.Quantities[self.Data];
            if (!DebugOptions.IgnoreBuildLimits && quantity.total != -1 && quantity.count + 1 > quantity.total) return false;
            if (DebugOptions.IgnoreBuildingCosts) return true;
            return GameData_Coins.CanAfford(self.Cost);
        }

        [Restores(ATI, "SetPlacementVisual")]
        public static void ATI_SetPlacementVisual<TItem, TData, TCategory, TInventory>(InventoryMode_Generic_ActorType<TItem, TData, TCategory, TInventory>.ActorTypeItem self, PlacementVisual a_visual) where TItem : InventoryMode_Generic_ActorType<TItem, TData, TCategory, TInventory>.ActorTypeItem, new() where TData : ActorType where TCategory : ActorCategory where TInventory : GameData_Inventory<TData> {
            if ((int)self.GroupType != 0) return;
            PlacementValidation_ActorMove validation = a_visual.SetValidationMode<PlacementValidation_ActorMove>();
            PlacementValidation_ActorMove.__bf_IsCreate(validation) = true;
            validation.Set(self.Data, false);
        }

        [Restores(ATI, "get_IsSeen")]
        public static bool ATI_get_IsSeen<TItem, TData, TCategory, TInventory>(InventoryMode_Generic_ActorType<TItem, TData, TCategory, TInventory>.ActorTypeItem self) where TItem : InventoryMode_Generic_ActorType<TItem, TData, TCategory, TInventory>.ActorTypeItem, new() where TData : ActorType where TCategory : ActorCategory where TInventory : GameData_Inventory<TData> {
            if (!SingletonManager<GameDataManager>.Instance.TryGetData<TInventory>(out TInventory _)) return false;
            if ((int)self.GroupType != 0) {
                foreach (TItem item in self.Group) {
                    if (!item.IsSeen) return false;
                }
                return true;
            }
            return SeenDataModule.Component.IsSeen<TData>(self.m_parent.Inventory.OwnerActorId, self.Data);
        }

        [Restores(ATI, "MarkAsSeen")]
        public static void ATI_MarkAsSeen<TItem, TData, TCategory, TInventory>(InventoryMode_Generic_ActorType<TItem, TData, TCategory, TInventory>.ActorTypeItem self) where TItem : InventoryMode_Generic_ActorType<TItem, TData, TCategory, TInventory>.ActorTypeItem, new() where TData : ActorType where TCategory : ActorCategory where TInventory : GameData_Inventory<TData> {
            if ((int)self.GroupType != 0) return;
            if (!SingletonManager<GameDataManager>.Instance.TryGetData<TInventory>(out TInventory inventory)) return;
            int ownerId = self.m_parent.Inventory.OwnerActorId;
            inventory.MarkAsSeen(ownerId, self.Data);
        }

        [Restores(ATI, ".ctor")]
        public static void ATI_Ctor<TItem, TData, TCategory, TInventory>(InventoryMode_Generic_ActorType<TItem, TData, TCategory, TInventory>.ActorTypeItem self) where TItem : InventoryMode_Generic_ActorType<TItem, TData, TCategory, TInventory>.ActorTypeItem, new() where TData : ActorType where TCategory : ActorCategory where TInventory : GameData_Inventory<TData> {
            // native: base .ctor only
        }

        // ================= InventoryMode_Generic_ActorType =================

        [Restores(AT, "get_UseGhostEffect")]
        public static bool get_UseGhostEffect<TItem, TData, TCategory, TInventory>(InventoryMode_Generic_ActorType<TItem, TData, TCategory, TInventory> self) where TItem : InventoryMode_Generic_ActorType<TItem, TData, TCategory, TInventory>.ActorTypeItem, new() where TData : ActorType where TCategory : ActorCategory where TInventory : GameData_Inventory<TData> => true;

        [Restores(AT, "RegisterEventListenersInternal")]
        public static void RegisterEventListenersInternal<TItem, TData, TCategory, TInventory>(InventoryMode_Generic_ActorType<TItem, TData, TCategory, TInventory> self) where TItem : InventoryMode_Generic_ActorType<TItem, TData, TCategory, TInventory>.ActorTypeItem, new() where TData : ActorType where TCategory : ActorCategory where TInventory : GameData_Inventory<TData> {
            SingletonManager<ActorManager>.Instance.OnActorCreated.AddListener(new Action<Actor>(self.EVENT_OnActorCreated));
            SingletonManager<ActorManager>.Instance.OnActorDestroyed.AddListener(new Action<int, ActorType>(self.EVENT_OnActorDestroyed));
            SingletonManager<ActorManager>.Instance.OnConstructionDestroyed.AddListener(new Action<int, ActorType>(self.EVENT_OnActorDestroyed));
            PlayerInputActions actions = self.Inventory.OwnerPlayer.m_actions;
            InputActionReference reference = self.Inventory.m_cycleVariantsDef.ActionReference;
            InputAction action = reference != (object)null ? reference.action : null;
            actions.AddEventListener(action, new PlayerInputActions.InputDelegate(self.INPUT_OnCycleVisualVariation), PlayerInputActions.EEventType.PERFORMED, true);
            if (SingletonManager<GameDataManager>.Instance.TechTree == null) return;
            if (TechTreeSO.Instance.__f_m_techTreeRebuy(SingletonManager<GameDataManager>.Instance.TechTree) == null) return;
            TechTreeSO.Instance.__f_m_techTreeRebuy(SingletonManager<GameDataManager>.Instance.TechTree).OnEntryUnlocked.AddListener(new Action<TechTreeRebuySO.Entry>(self.EVENT_OnRebuy));
        }

        [Restores(AT, "DeregisterEventListenersInternal")]
        public static void DeregisterEventListenersInternal<TItem, TData, TCategory, TInventory>(InventoryMode_Generic_ActorType<TItem, TData, TCategory, TInventory> self) where TItem : InventoryMode_Generic_ActorType<TItem, TData, TCategory, TInventory>.ActorTypeItem, new() where TData : ActorType where TCategory : ActorCategory where TInventory : GameData_Inventory<TData> {
            SingletonManager<ActorManager>.Instance.OnActorCreated.RemoveListener(new Action<Actor>(self.EVENT_OnActorCreated));
            SingletonManager<ActorManager>.Instance.OnActorDestroyed.RemoveListener(new Action<int, ActorType>(self.EVENT_OnActorDestroyed));
            SingletonManager<ActorManager>.Instance.OnConstructionDestroyed.RemoveListener(new Action<int, ActorType>(self.EVENT_OnActorDestroyed));
            PlayerInputActions actions = self.Inventory.OwnerPlayer.m_actions;
            InputActionReference reference = self.Inventory.m_cycleVariantsDef.ActionReference;
            InputAction action = reference != (object)null ? reference.action : null;
            actions.RemoveEventListener(action, new PlayerInputActions.InputDelegate(self.INPUT_OnCycleVisualVariation), PlayerInputActions.EEventType.PERFORMED, true);
            if (SingletonManager<GameDataManager>.Instance.TechTree == null) return;
            if (TechTreeSO.Instance.__f_m_techTreeRebuy(SingletonManager<GameDataManager>.Instance.TechTree) == null) return;
            TechTreeSO.Instance.__f_m_techTreeRebuy(SingletonManager<GameDataManager>.Instance.TechTree).OnEntryUnlocked.RemoveListener(new Action<TechTreeRebuySO.Entry>(self.EVENT_OnRebuy));
        }

        [Restores(AT, "INPUT_OnCycleVisualVariation")]
        public static bool INPUT_OnCycleVisualVariation<TItem, TData, TCategory, TInventory>(InventoryMode_Generic_ActorType<TItem, TData, TCategory, TInventory> self, InputAction.CallbackContext a_context) where TItem : InventoryMode_Generic_ActorType<TItem, TData, TCategory, TInventory>.ActorTypeItem, new() where TData : ActorType where TCategory : ActorCategory where TInventory : GameData_Inventory<TData> {
            if ((int)self.Inventory.m_parent.m_focus != (int)UIBehaviour.EState.True) return false;
            if (self.CurrentItem == null || !self.CurrentItem.HasVisualVariants) return false;
            if (!VisualModule.VisualModeSelectable.TryCycleVisual(self.CurrentItem.Data, self.CurrentItem.VariationIndex, out int next)) return false;
            self.SetVisualVariation(next);
            return true;
        }

        // Inlined RefreshActiveQuantities.
        [Restores(AT, "OnActivateInternal")]
        public static void OnActivateInternal<TItem, TData, TCategory, TInventory>(InventoryMode_Generic_ActorType<TItem, TData, TCategory, TInventory> self) where TItem : InventoryMode_Generic_ActorType<TItem, TData, TCategory, TInventory>.ActorTypeItem, new() where TData : ActorType where TCategory : ActorCategory where TInventory : GameData_Inventory<TData> => RefreshActiveQuantities(self);

        [Restores(AT, "OnDeactivateInternal")]
        public static void OnDeactivateInternal<TItem, TData, TCategory, TInventory>(InventoryMode_Generic_ActorType<TItem, TData, TCategory, TInventory> self) where TItem : InventoryMode_Generic_ActorType<TItem, TData, TCategory, TInventory>.ActorTypeItem, new() where TData : ActorType where TCategory : ActorCategory where TInventory : GameData_Inventory<TData> {
            self.Inventory.ValidVisual.ClearValidationMode();
            self.m_selectedIndex = -1;
        }

        [Restores(AT, "ResolveActualType")]
        public static ActorType ResolveActualType<TItem, TData, TCategory, TInventory>(InventoryMode_Generic_ActorType<TItem, TData, TCategory, TInventory> self, Actor a_actor) where TItem : InventoryMode_Generic_ActorType<TItem, TData, TCategory, TInventory>.ActorTypeItem, new() where TData : ActorType where TCategory : ActorCategory where TInventory : GameData_Inventory<TData> {
            if (Actor.__f_m_actorType(a_actor) is ConstructionActorType
                && ConstructionActorType.Component.Components.TryGet(Actor.__f_m_id(a_actor), out ConstructionActorType.Component construction))
                return construction.Target;
            return Actor.__f_m_actorType(a_actor);
        }

        [Restores(AT, "EVENT_OnRebuy")]
        public static void EVENT_OnRebuy<TItem, TData, TCategory, TInventory>(InventoryMode_Generic_ActorType<TItem, TData, TCategory, TInventory> self, TechTreeRebuySO.Entry a_obj) where TItem : InventoryMode_Generic_ActorType<TItem, TData, TCategory, TInventory>.ActorTypeItem, new() where TData : ActorType where TCategory : ActorCategory where TInventory : GameData_Inventory<TData> => self.EVENT_OnActorStateChanged(TechTreeRebuySO.Entry.__f_m_item(a_obj));

        [Restores(AT, "EVENT_OnActorCreated")]
        public static void EVENT_OnActorCreated<TItem, TData, TCategory, TInventory>(InventoryMode_Generic_ActorType<TItem, TData, TCategory, TInventory> self, Actor a_actor) where TItem : InventoryMode_Generic_ActorType<TItem, TData, TCategory, TInventory>.ActorTypeItem, new() where TData : ActorType where TCategory : ActorCategory where TInventory : GameData_Inventory<TData> {
            // Inlined ResolveActualType.
            self.EVENT_OnActorStateChanged(ResolveActualType(self, a_actor));
        }

        [Restores(AT, "EVENT_OnActorDestroyed")]
        public static void EVENT_OnActorDestroyed<TItem, TData, TCategory, TInventory>(InventoryMode_Generic_ActorType<TItem, TData, TCategory, TInventory> self, int a_actorId, ActorType a_actorType) where TItem : InventoryMode_Generic_ActorType<TItem, TData, TCategory, TInventory>.ActorTypeItem, new() where TData : ActorType where TCategory : ActorCategory where TInventory : GameData_Inventory<TData> => self.EVENT_OnActorStateChanged(a_actorType);

        [Restores(AT, "EVENT_OnActorStateChanged")]
        public static void EVENT_OnActorStateChanged<TItem, TData, TCategory, TInventory>(InventoryMode_Generic_ActorType<TItem, TData, TCategory, TInventory> self, ActorType a_actorType) where TItem : InventoryMode_Generic_ActorType<TItem, TData, TCategory, TInventory>.ActorTypeItem, new() where TData : ActorType where TCategory : ActorCategory where TInventory : GameData_Inventory<TData> {
            if (self.ActiveList == null) return;
            TData data = a_actorType as TData;
            if (data == (object)null) return;
            if (!self.Contains(data)) return;
            self.RefreshQuantity(data);
            int index = 0;
            for (; index < self.ActiveList.Count; index++) {
                TItem item = self.ActiveList[index];
                if ((int)item.GroupType != 0) continue;
                if (item.Data == data) break;
            }
            if (index >= self.ActiveList.Count) return;
            UIV_Inventory inventory = self.Inventory;
            if (inventory.m_activeMode != self) return;
            inventory.m_carousel.RefreshItem(index);
        }

        [Restores(AT, "RefreshActiveQuantities")]
        public static void RefreshActiveQuantities<TItem, TData, TCategory, TInventory>(InventoryMode_Generic_ActorType<TItem, TData, TCategory, TInventory> self) where TItem : InventoryMode_Generic_ActorType<TItem, TData, TCategory, TInventory>.ActorTypeItem, new() where TData : ActorType where TCategory : ActorCategory where TInventory : GameData_Inventory<TData> {
            // Native returns after the first item that is not a group.
            for (int i = 0; i < self.ActiveList.Count; i++) {
                TItem item = self.ActiveList[i];
                if ((int)item.GroupType != 0) continue;
                self.RefreshQuantity(item.Data);
                return;
            }
        }

        [Restores(AT, "OnEnterGroupInternal_BeforeRefresh")]
        public static void OnEnterGroupInternal_BeforeRefresh<TItem, TData, TCategory, TInventory>(InventoryMode_Generic_ActorType<TItem, TData, TCategory, TInventory> self) where TItem : InventoryMode_Generic_ActorType<TItem, TData, TCategory, TInventory>.ActorTypeItem, new() where TData : ActorType where TCategory : ActorCategory where TInventory : GameData_Inventory<TData> => self.RefreshQuantities(self.ActiveList);

        [Restores(AT, "RefreshQuantities")]
        public static void RefreshQuantities<TItem, TData, TCategory, TInventory>(InventoryMode_Generic_ActorType<TItem, TData, TCategory, TInventory> self, bool a_activeOnly) where TItem : InventoryMode_Generic_ActorType<TItem, TData, TCategory, TInventory>.ActorTypeItem, new() where TData : ActorType where TCategory : ActorCategory where TInventory : GameData_Inventory<TData> {
            if (!a_activeOnly) {
                self.Quantities.Clear();
                self.RefreshQuantities(self.m_list);
                return;
            }
            for (int i = 0; i < self.ActiveList.Count; i++) {
                TItem item = self.ActiveList[i];
                // Inlined RefreshQuantity(TItem).
                if ((int)item.GroupType != 0) self.RefreshQuantities(item.Group);
                else self.RefreshQuantity(item.Data);
                UIV_Inventory inventory = self.Inventory;
                if (inventory.m_activeMode == self) inventory.m_carousel.RefreshItem(i);
            }
        }

        [Restores(AT, "RefreshQuantities")]
        public static void RefreshQuantitiesList<TItem, TData, TCategory, TInventory>(InventoryMode_Generic_ActorType<TItem, TData, TCategory, TInventory> self, List<TItem> a_items) where TItem : InventoryMode_Generic_ActorType<TItem, TData, TCategory, TInventory>.ActorTypeItem, new() where TData : ActorType where TCategory : ActorCategory where TInventory : GameData_Inventory<TData> {
            foreach (TItem item in a_items) {
                if ((int)item.GroupType != 0) self.RefreshQuantities(item.Group);
                else self.RefreshQuantity(item.Data);
            }
        }

        [Restores(AT, "RefreshQuantity")]
        public static void RefreshQuantityItem<TItem, TData, TCategory, TInventory>(InventoryMode_Generic_ActorType<TItem, TData, TCategory, TInventory> self, TItem a_item) where TItem : InventoryMode_Generic_ActorType<TItem, TData, TCategory, TInventory>.ActorTypeItem, new() where TData : ActorType where TCategory : ActorCategory where TInventory : GameData_Inventory<TData> {
            if ((int)a_item.GroupType != 0) self.RefreshQuantities(a_item.Group);
            else self.RefreshQuantity(a_item.Data);
        }

        [Restores(AT, "RefreshQuantity")]
        public static void RefreshQuantityData<TItem, TData, TCategory, TInventory>(InventoryMode_Generic_ActorType<TItem, TData, TCategory, TInventory> self, TData a_item) where TItem : InventoryMode_Generic_ActorType<TItem, TData, TCategory, TInventory>.ActorTypeItem, new() where TData : ActorType where TCategory : ActorCategory where TInventory : GameData_Inventory<TData> {
            Dictionary<TData, (int count, int total)> quantities = self.Quantities;
            (int, int) quantity = PropPlacementUtils.GetAvailableQuantity<TData, TInventory>(a_item, false);
            quantities[a_item] = quantity;
        }

        [Restores(AT, "RefreshQuantity")]
        public static void RefreshQuantityIndex<TItem, TData, TCategory, TInventory>(InventoryMode_Generic_ActorType<TItem, TData, TCategory, TInventory> self, int a_index) where TItem : InventoryMode_Generic_ActorType<TItem, TData, TCategory, TInventory>.ActorTypeItem, new() where TData : ActorType where TCategory : ActorCategory where TInventory : GameData_Inventory<TData> {
            if (self.ActiveList == null || a_index < 0 || a_index >= self.ActiveList.Count) return;
            TItem item = self.ActiveList[a_index];
            if ((int)item.GroupType != 0) self.RefreshQuantities(item.Group);
            else self.RefreshQuantity(item.Data);
        }

        [Restores(AT, "Populate")]
        public static void Populate<TItem, TData, TCategory, TInventory>(InventoryMode_Generic_ActorType<TItem, TData, TCategory, TInventory> self) where TItem : InventoryMode_Generic_ActorType<TItem, TData, TCategory, TInventory>.ActorTypeItem, new() where TData : ActorType where TCategory : ActorCategory where TInventory : GameData_Inventory<TData> {
            self.m_currentGroup = null;
            InventoryMode_Grouped<TItem, TData, TCategory>.ReturnGrouped(self.m_allItems, self.m_list, self.Cache);
            if (SingletonManager<GameDataManager>.Instance.TryGetData<TInventory>(out TInventory inventory)) {
                using (ThreadSafeCollectionPool<List<TData>, TData>.Get(out List<TData> entries)) {
                    inventory.GetEntries(ref entries);
                    foreach (TData data in entries) {
                        if (data.m_isHiddenContent) continue;
                        self.TryAdd(data, self.GetCategory(data));
                    }
                }
            }
            if (DebugOptions.UnlockEverything) {
                foreach (TData data in SingletonManager<AssetManager>.Instance.GetAssetsOfType<TData>())
                    self.TryAdd(data, self.GetCategory(data));
            }
            self.Sort(self.m_list);
            self.RefreshQuantities(false);
        }

        [Restores(AT, "TryAddChildItems")]
        public static void TryAddChildItems<TItem, TData, TCategory, TInventory>(InventoryMode_Generic_ActorType<TItem, TData, TCategory, TInventory> self, TItem a_item) where TItem : InventoryMode_Generic_ActorType<TItem, TData, TCategory, TInventory>.ActorTypeItem, new() where TData : ActorType where TCategory : ActorCategory where TInventory : GameData_Inventory<TData> {
            // native body is empty (ret)
        }

        [Restores(AT, "SetVisualVariation")]
        public static void SetVisualVariation<TItem, TData, TCategory, TInventory>(InventoryMode_Generic_ActorType<TItem, TData, TCategory, TInventory> self, int a_index) where TItem : InventoryMode_Generic_ActorType<TItem, TData, TCategory, TInventory>.ActorTypeItem, new() where TData : ActorType where TCategory : ActorCategory where TInventory : GameData_Inventory<TData> {
            self.CurrentItem.VariationIndex = a_index;
            PlacementVisual visual = self.Inventory.ValidVisual;
            if (visual.m_activePlacementValidation is PlacementValidation.IVariation variation)
                variation.OnVariationUpdated(a_index);
        }

        [Restores(AT, "OnRotateRight")]
        public static bool OnRotateRight<TItem, TData, TCategory, TInventory>(InventoryMode_Generic_ActorType<TItem, TData, TCategory, TInventory> self) where TItem : InventoryMode_Generic_ActorType<TItem, TData, TCategory, TInventory>.ActorTypeItem, new() where TData : ActorType where TCategory : ActorCategory where TInventory : GameData_Inventory<TData> => self.Rotate(90);

        [Restores(AT, "OnRotateLeft")]
        public static bool OnRotateLeft<TItem, TData, TCategory, TInventory>(InventoryMode_Generic_ActorType<TItem, TData, TCategory, TInventory> self) where TItem : InventoryMode_Generic_ActorType<TItem, TData, TCategory, TInventory>.ActorTypeItem, new() where TData : ActorType where TCategory : ActorCategory where TInventory : GameData_Inventory<TData> => self.Rotate(-90);

        [Restores(AT, "Rotate")]
        public static bool Rotate<TItem, TData, TCategory, TInventory>(InventoryMode_Generic_ActorType<TItem, TData, TCategory, TInventory> self, int a_direction) where TItem : InventoryMode_Generic_ActorType<TItem, TData, TCategory, TInventory>.ActorTypeItem, new() where TData : ActorType where TCategory : ActorCategory where TInventory : GameData_Inventory<TData> {
            if (self.CurrentItem.CanRotate) {
                PlacementVisual visual = self.Inventory.ValidVisual;
                int current = visual.m_activePlacementValidation is PlacementValidation.IRotateable rotateable ? rotateable.Rotation : 0;
                int rotation = current + a_direction;
                // Inlined wrap of the rotation into [0, 360).
                int wrapped = ((1 - rotation / 360) * 360 + rotation) % 360;
                self.Inventory.ValidVisual.OnRotationUpdated(wrapped);
                return true;
            }
            self.Inventory.ValidVisual.OnRotationUpdated(0);
            return false;
        }

        [Restores(AT, "SetCurrentIndexInternal")]
        public static void SetCurrentIndexInternal<TItem, TData, TCategory, TInventory>(InventoryMode_Generic_ActorType<TItem, TData, TCategory, TInventory> self, int a_index, bool a_silent) where TItem : InventoryMode_Generic_ActorType<TItem, TData, TCategory, TInventory>.ActorTypeItem, new() where TData : ActorType where TCategory : ActorCategory where TInventory : GameData_Inventory<TData> {
            self.Customisation.Clear();
            self.ColourId = 0;
            self.__base_SetCurrentIndexInternal(a_index, a_silent);
            self.Inventory.SetPromptForMode();
        }

        [Restores(AT, "RefreshPrompt")]
        public static void RefreshPrompt<TItem, TData, TCategory, TInventory>(InventoryMode_Generic_ActorType<TItem, TData, TCategory, TInventory> self, UIV_PromptGroup a_group) where TItem : InventoryMode_Generic_ActorType<TItem, TData, TCategory, TInventory>.ActorTypeItem, new() where TData : ActorType where TCategory : ActorCategory where TInventory : GameData_Inventory<TData> {
            using (ThreadSafeListPool<UIV_Prompt.Data>.Get(out List<UIV_Prompt.Data> prompts)) {
                prompts.Add(self.Inventory.m_placeDef);
                if (self.CurrentItem != null && self.CurrentItem.CanRotate) prompts.Add(self.Inventory.m_rotateDef);
                if (self.CurrentItem != null && self.CurrentItem.HasVisualVariants) prompts.Add(self.Inventory.m_cycleVariantsDef);
                if (a_group != null) a_group.Set(prompts);
            }
        }

        [Restores(AT, "OnSelect")]
        public static bool OnSelect<TItem, TData, TCategory, TInventory>(InventoryMode_Generic_ActorType<TItem, TData, TCategory, TInventory> self, int a_index) where TItem : InventoryMode_Generic_ActorType<TItem, TData, TCategory, TInventory>.ActorTypeItem, new() where TData : ActorType where TCategory : ActorCategory where TInventory : GameData_Inventory<TData> {
            TItem item = self.ActiveList[a_index];
            if ((int)item.GroupType != 0 && self.Inventory.OwnerPlayer.ActiveControllerType == Core.Input.InputManager.EControlType.Controller) {
                self.OnSubmit(a_index);
                return false;
            }
            // Inlined RefreshQuantity(int).
            if (self.ActiveList != null && a_index >= 0 && a_index < self.ActiveList.Count) {
                TItem target = self.ActiveList[a_index];
                if ((int)target.GroupType != 0) self.RefreshQuantities(target.Group);
                else self.RefreshQuantity(target.Data);
            }
            if (!self.MeetsPlacementRequirements(a_index)) return false;
            return self.TryPlaceProp(item);
        }

        [Restores(AT, "SetHoverVisual")]
        public static void SetHoverVisual<TItem, TData, TCategory, TInventory>(InventoryMode_Generic_ActorType<TItem, TData, TCategory, TInventory> self, int a_index) where TItem : InventoryMode_Generic_ActorType<TItem, TData, TCategory, TInventory>.ActorTypeItem, new() where TData : ActorType where TCategory : ActorCategory where TInventory : GameData_Inventory<TData> {
            TItem item = self.ActiveList[a_index];
            if ((int)item.GroupType != 0) {
                PlacementVisual visual = self.Inventory.ValidVisual;
                visual.ClearCells(false, true);
                if (visual.m_activePlacementValidation != null) visual.m_activePlacementValidation.ClearAll();
                visual.ClearValidationMode();
                PlacementVisual.__bf_IsValid(visual) = false;
                return;
            }
            TItem hovered = self.ActiveList[a_index];
            self.BeforeHoverVisualChange(hovered);
            self.SetValidationMode(hovered.Data, a_index);
        }

        [Restores(AT, "BeforeHoverVisualChange")]
        public static void BeforeHoverVisualChange<TItem, TData, TCategory, TInventory>(InventoryMode_Generic_ActorType<TItem, TData, TCategory, TInventory> self, TItem a_item) where TItem : InventoryMode_Generic_ActorType<TItem, TData, TCategory, TInventory>.ActorTypeItem, new() where TData : ActorType where TCategory : ActorCategory where TInventory : GameData_Inventory<TData> {
            if (a_item.CanRotate) return;
            if (!self.Inventory.ValidVisual.TryGetValidationMode<PlacementValidation_ActorMove>(out PlacementValidation_ActorMove validation)) return;
            validation.m_rotation = 0;
        }

        [Restores(AT, "SetValidationMode")]
        public static void SetValidationMode<TItem, TData, TCategory, TInventory>(InventoryMode_Generic_ActorType<TItem, TData, TCategory, TInventory> self, TData a_prop, int a_index) where TItem : InventoryMode_Generic_ActorType<TItem, TData, TCategory, TInventory>.ActorTypeItem, new() where TData : ActorType where TCategory : ActorCategory where TInventory : GameData_Inventory<TData> {
            PlacementValidation_ActorMove validation = self.Inventory.ValidVisual.SetValidationMode<PlacementValidation_ActorMove>();
            PlacementValidation_ActorMove.__bf_IsCreate(validation) = true;
            validation.Set(a_prop, false);
        }

        [Restores(AT, "HasVisualVariants")]
        public static bool HasVisualVariants<TItem, TData, TCategory, TInventory>(InventoryMode_Generic_ActorType<TItem, TData, TCategory, TInventory> self, int a_index) where TItem : InventoryMode_Generic_ActorType<TItem, TData, TCategory, TInventory>.ActorTypeItem, new() where TData : ActorType where TCategory : ActorCategory where TInventory : GameData_Inventory<TData> {
            if (self.ActiveList == null || a_index < 0 || a_index >= self.ActiveList.Count) return false;
            return self.ActiveList[a_index].HasVisualVariants;
        }

        [Restores(AT, "JumpTo")]
        public static void JumpTo<TItem, TData, TCategory, TInventory>(InventoryMode_Generic_ActorType<TItem, TData, TCategory, TInventory> self, int a_actorId, TData a_actorType) where TItem : InventoryMode_Generic_ActorType<TItem, TData, TCategory, TInventory>.ActorTypeItem, new() where TData : ActorType where TCategory : ActorCategory where TInventory : GameData_Inventory<TData> {
            if (self.TrySelect(a_actorType, null)) self.Match(a_actorId, a_actorType);
        }

        [Restores(AT, "Match")]
        public static void Match<TItem, TData, TCategory, TInventory>(InventoryMode_Generic_ActorType<TItem, TData, TCategory, TInventory> self, int a_actorId, TData a_actorType) where TItem : InventoryMode_Generic_ActorType<TItem, TData, TCategory, TInventory>.ActorTypeItem, new() where TData : ActorType where TCategory : ActorCategory where TInventory : GameData_Inventory<TData> {
            if (FootprintModule.Component.Components.TryGet(a_actorId, out FootprintModule.Component footprint))
                self.Rotate(footprint.LocalRotation);
            if (self.Inventory.ValidVisual.m_activePlacementValidation is PlacementValidation.IVariation
                && VisualModule.VisualModeSelectable.HasVisualVariants(a_actorType)
                && VisualModule.VisualModeSelectable.TryGetVariationIndex(a_actorId, out int variation))
                self.SetVisualVariation(variation);
            if (self.Inventory.ValidVisual.m_activePlacementValidation is PlacementValidation.ICustomisation customisation) {
                self.Customisation.Clear();
                if (CustomisationComponent.Components.TryGet(a_actorId, out CustomisationComponent customisationC))
                    customisationC.CopyDataTo(ref self.Customisation, ref self.ColourId);
                customisation.OnCustomisationUpdate(self.Customisation, self.ColourId);
            }
        }

        [Restores(AT, ".ctor")]
        public static void Ctor<TItem, TData, TCategory, TInventory>(InventoryMode_Generic_ActorType<TItem, TData, TCategory, TInventory> self) where TItem : InventoryMode_Generic_ActorType<TItem, TData, TCategory, TInventory>.ActorTypeItem, new() where TData : ActorType where TCategory : ActorCategory where TInventory : GameData_Inventory<TData> {
            self.Customisation = new Dictionary<VisualSpiceBind.SpiceBindMapping, CustomisationComponent.Data>();
            self.Quantities = new Dictionary<TData, (int count, int total)>();
        }
    }
}
