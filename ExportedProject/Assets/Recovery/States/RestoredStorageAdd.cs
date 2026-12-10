using System;
using System.Collections.Generic;
using System.Linq;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Modules.Interaction;
using Core.Actors.Types;
using Core.Common;
using Core.Events;
using Core.GameData.Data;
using Core.GameEvents.Collections;
using Core.Managers;
using Core.Recipes;
using Core.Sandbox;
using UnityEngine;

namespace GGT.Recovery.States {
    // Item-storage half of StorageModule.Component needed to put items into a storage
    // (CanAdd overloads + static Add) and the small placeholder callees on that path.
    // Translated from native objdump (scratchpad storage/*.c.txt):
    //   CanAdd(ItemActorType,out,bool) 0x180e542e0, CanAdd(Actor,out) 0x180e53f40, CanAdd(int,int,out) 0x180e54030,
    //   CanAdd(int,ItemActorType,out) 0x180e541c0, Add(int,int) 0x180e56a10, get_IsFull 0x180e53820,
    //   ContainsQuantity 0x180e55230, GetQuantity 0x180e552d0,
    //   InventoryModuleBase`1.Component IsValidStorage 0x181f65af0 / GetInputs 0x181f66980,
    //   ConstructionActorType.Component.get_ConstructionCost 0x180d5ead0, PropActorType.get_ConstructionCost 0x180d63d90,
    //   MaintenanceRepairModule.Component.get_Ingredients 0x180dde060.
    public static class RestoredStorageAdd {
        const string C = "Core.Actors.Modules.Interaction.StorageModule/Component";
        const string IC = "Core.Actors.Modules.InventoryModuleBase`1/Component";

        // ======================= StorageModule.Component getters =======================

        // Zero storage size counts as "never full"; otherwise ItemStorage.AvailableStorage (inlined natively:
        // 0 when at max quantity, else m_availableStorage) must be 0.
        [Restores(C, "get_IsFull")]
        public static bool Storage_get_IsFull(ref StorageModule.Component self) {
            Vector3Int size = StorageModule.__f_m_storageSize(self.Source);
            if (size.x == 0 && size.y == 0 && size.z == 0) return false;
            return self.StoredItems.AvailableStorage == 0;
        }

        [Restores(C, "GetQuantity")]
        public static int Storage_GetQuantity(ref StorageModule.Component self, ItemActorType a_actorType) =>
            self.StoredItems.GetQuantity(a_actorType);

        [Restores(C, "ContainsQuantity")]
        public static bool Storage_ContainsQuantity(ref StorageModule.Component self, ItemActorType a_actorType, int a_quantity) =>
            self.StoredItems.GetQuantity(a_actorType) >= a_quantity;

        // ======================= CanAdd overloads =======================

        [Restores(C, "CanAdd")]
        public static bool Storage_CanAdd(ref StorageModule.Component self, ItemActorType a_actorType,
                                          out StorageModule.Component.EAddStatus a_reason, bool a_checkIfFull) {
            if (a_actorType == null) { a_reason = StorageModule.Component.EAddStatus.NoItem; return false; }

            if (a_checkIfFull) {
                if (Storage_get_IsFull(ref self)) { a_reason = StorageModule.Component.EAddStatus.Full; return false; }
                // Native: raw (non-Unity) null derefs on the module and its ItemSize.
                ItemSizeModule sizeModule = a_actorType.GetModule<ItemSizeModule>();
                Vector3Int itemSize = ItemSizeModule.__f_m_itemSize(sizeModule).m_itemSize;
                if (!self.StoredItems.CanAdd(itemSize)) { a_reason = StorageModule.Component.EAddStatus.NoSpace; return false; }
            }

            ActorManager manager = SingletonManager<ActorManager>.Instance;
            int parentId = Actor.GetParentActor(self.ActorId);
            manager.m_actors.TryGetValue(parentId, out Actor parentActor);
            a_reason = StorageModule.Component.EAddStatus.Success;

            switch (StorageModule.__f_m_storageType(self.Source)) {
                case StorageModule.EStorageType.Anything: {
                    ActorCollection disallowed = StorageModule.__f_m_disallowedItems(self.Source);
                    if (disallowed != null && Enumerable.Contains(disallowed.Actors, (ActorType)a_actorType)) {
                        a_reason = StorageModule.Component.EAddStatus.RestrictedItems;
                        return false;
                    }
                    if (!StorageModule.__f_m_canLock(self.Source)) return true;
                    List<ItemActorType> locked = self.LockedItems;
                    if (locked == null || locked.Count <= 0) return true;
                    // Native quirk: a lock mismatch returns false with a_reason left at Success.
                    return locked.Contains(a_actorType);
                }

                case StorageModule.EStorageType.SpecificItems: {
                    ActorCollection allowed = StorageModule.__f_m_allowedItems(self.Source);
                    if (allowed != null && Enumerable.Contains(allowed.Actors, (ActorType)a_actorType)) return true;
                    a_reason = StorageModule.Component.EAddStatus.RestrictedItems;
                    return false;
                }

                case StorageModule.EStorageType.Inventory_Input:
                case StorageModule.EStorageType.Inventory_Output: {
                    // parentActor may be null: native derefs it raw (NRE), same here.
                    var recipeComponents = InventoryModuleBase<Recipe>.Components;
                    int parentActorId = Actor.__f_m_id(parentActor);
                    if (recipeComponents.TryGet(parentActorId, out InventoryModuleBase<Recipe>.Component recipeInventory)
                        && Inventory_IsValidStorage(ref recipeInventory, StorageModule.__f_m_storageType(self.Source), a_actorType)) {
                        if (!StorageModule.__f_m_singleInputOnly(self.Source)) return true;
                        int stored = Storage_GetQuantity(ref self, a_actorType);
                        using (ThreadSafeListPool<ActorType>.Get(out List<ActorType> inputs)) {
                            // Component.GetInputs inlined natively (virtual Source.GetInputs, a_unique = false).
                            Inventory_GetInputs(ref recipeInventory, ref inputs, false);
                            int inputCount = 0;
                            foreach (ActorType input in inputs) if (input == a_actorType) inputCount++;
                            if (stored >= inputCount) {
                                a_reason = StorageModule.Component.EAddStatus.RestrictedItems;
                                return false;
                            }
                            return true;
                        }
                    }

                    var itemComponents = InventoryModuleBase<ItemActorType>.Components;
                    if (itemComponents.TryGet(Actor.__f_m_id(parentActor), out InventoryModuleBase<ItemActorType>.Component itemInventory)
                        && Inventory_IsValidStorage(ref itemInventory, StorageModule.__f_m_storageType(self.Source), a_actorType))
                        return true;

                    // Repair storage: keyed by the storage actor itself (not its parent).
                    if (!MaintenanceRepairModule.Component.Components.TryGet(self.ActorId, out MaintenanceRepairModule.Component repair)) {
                        a_reason = StorageModule.Component.EAddStatus.RestrictedItems;
                        return false;
                    }
                    MaintenanceRepairModule.Ingredient[] ingredients = Repair_get_Ingredients(ref repair);
                    for (int i = 0; i < ingredients.Length; i++) {
                        MaintenanceRepairModule.Ingredient ingredient = ingredients[i];
                        if (ingredient.Item != a_actorType) continue;
                        if (Storage_GetQuantity(ref self, a_actorType) >= ingredient.Quantity) {
                            a_reason = StorageModule.Component.EAddStatus.RestrictedItems;
                            return false;
                        }
                        return true;
                    }
                    a_reason = StorageModule.Component.EAddStatus.RestrictedItems;
                    return false;
                }

                case StorageModule.EStorageType.CalculatedFromConstruction: {
                    if (!ConstructionActorType.Component.Components.TryGet(Actor.__f_m_id(parentActor), out ConstructionActorType.Component construction)) {
                        a_reason = StorageModule.Component.EAddStatus.NoConstructionModule;
                        return false;
                    }
                    Recipe.Ingredient[] cost = Construction_get_ConstructionCost(ref construction);
                    for (int i = 0; i < cost.Length; i++) {
                        Recipe.Ingredient ingredient = cost[i];
                        if (ingredient.Item != a_actorType) continue;
                        bool alreadyHas = Storage_ContainsQuantity(ref self, ingredient.Item, ingredient.Quantity);
                        // Native quirk (0x180e548ba): when the storage already holds the full quantity it returns
                        // false with a_reason still Success; otherwise it sets ConstructionLimitReached AND returns true.
                        if (!alreadyHas) a_reason = StorageModule.Component.EAddStatus.ConstructionLimitReached;
                        return !alreadyHas;
                    }
                    a_reason = StorageModule.Component.EAddStatus.RestrictedItems;
                    return false;
                }

                default:
                    throw new ArgumentOutOfRangeException();
            }
        }

        [Restores(C, "CanAdd")]
        public static bool Storage_CanAdd(ref StorageModule.Component self, Actor a_actor, out StorageModule.Component.EAddStatus a_reason) {
            a_reason = StorageModule.Component.EAddStatus.NoItem;
            if ((object)a_actor == null) throw new NullReferenceException();
            if (!(Actor.__f_m_actorType(a_actor) is ItemActorType itemType)) return false;
            return Storage_CanAdd(ref self, itemType, out a_reason, true);
        }

        [Restores(C, "CanAdd", IsStatic = true)]
        public static bool Storage_CanAdd(int a_storageActorId, int a_itemId, out StorageModule.Component.EAddStatus a_addStatus) {
            a_addStatus = StorageModule.Component.EAddStatus.NoItem;
            // ActorManager.TryGetActor inlined natively as m_actors.TryGetValue.
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_itemId, out Actor itemActor)) return false;
            if ((object)itemActor == null) throw new NullReferenceException();
            if (!(Actor.__f_m_actorType(itemActor) is ItemActorType itemType)) return false;
            return Storage_CanAdd(a_storageActorId, itemType, out a_addStatus);
        }

        [Restores(C, "CanAdd", IsStatic = true)]
        public static bool Storage_CanAdd(int a_storageActorId, ItemActorType a_type, out StorageModule.Component.EAddStatus a_addStatus) {
            if (StorageModule.Component.Components.TryGetInChildren(a_storageActorId, out StorageModule.Component storage, out _))
                return Storage_CanAdd(ref storage, a_type, out a_addStatus, true);
            a_addStatus = StorageModule.Component.EAddStatus.NoStorageModule;
            return false;
        }

        // ======================= static Add =======================

        [Restores(C, "Add", IsStatic = true)]
        public static bool Storage_Add(int a_targetActor, int a_itemActor) {
            ActorManager manager = SingletonManager<ActorManager>.Instance;
            if (!manager.m_actors.TryGetValue(a_itemActor, out Actor itemActor)) return false;
            if ((object)itemActor == null) throw new NullReferenceException();
            if (!(Actor.__f_m_actorType(itemActor) is ItemActorType itemType)) return false;

            if (!StorageModule.Component.Components.TryGetInChildren(a_targetActor, out StorageModule.Component storage, out int storageActorId))
                return false;
            // CanAdd(Actor, out) inlined natively (re-reads the item's actor type).
            if (!Storage_CanAdd(ref storage, itemActor, out _)) return false;

            ItemSizeModule.Component size = ItemSizeModule.Component.Components.Get(a_itemActor);
            Vector3Int itemSize = ItemSizeModule.__f_m_itemSize(size.Source).m_itemSize;
            storage.StoredItems.Add(itemSize, a_itemActor);   // ItemStorage.Add -> TryAdd
            StorageModule.Component.Components.Commit(storage, true);

            Actor.AddChild(storageActorId, a_itemActor, true, false, false);
            PositionModule.Component position = PositionModule.Component.Components.Get(a_itemActor);
            PositionModule.Component.SetPosition(a_itemActor, PositionModule.Component.__f_m_levelPosition(ref position), true, false, true);

            GameEvent_ActorAction.Trigger("ADD_ITEM", a_targetActor, a_itemActor, 0, 1);
            if (a_targetActor >= 1 && a_targetActor <= 4)   // inlined "is player" (ids 1..4)
                GameData_Inventory_GenericCollection.Instance.Discover(a_targetActor, itemType, false);
            GlobalEvents.OnItemEnterStorage?.Invoke(a_itemActor, storageActorId);
            return true;
        }

        // ======================= non-StorageModule callees on the CanAdd path =======================

        [Restores(IC, "IsValidStorage")]
        public static bool Inventory_IsValidStorage<T>(ref InventoryModuleBase<T>.Component self, StorageModule.EStorageType a_type, ItemActorType a_item)
            where T : ScriptableObjectWithGUID, IInventoryItem {
            if (a_type == StorageModule.EStorageType.Inventory_Input) return self.IsInput(a_item);
            if (a_type == StorageModule.EStorageType.Inventory_Output) return self.IsOutput(a_item);
            throw new Exception("Should only call this with types of Inventory_Input / Inventory_Output");
        }

        // Virtual call on the module with a copy of the component, then "any inputs?".
        [Restores(IC, "GetInputs")]
        public static bool Inventory_GetInputs<T>(ref InventoryModuleBase<T>.Component self, ref List<ActorType> a_items, bool a_unique)
            where T : ScriptableObjectWithGUID, IInventoryItem {
            self.Source.GetInputs(self, ref a_items, a_unique);
            return a_items.Count > 0;
        }

        // Fallback is the target prop's cost (Unity-null checked); OverrideValue.GetOrElse inlined.
        [Restores("Core.Actors.Types.ConstructionActorType/Component", "get_ConstructionCost")]
        public static Recipe.Ingredient[] Construction_get_ConstructionCost(ref ConstructionActorType.Component self) {
            ConstructionActorType source = self.Source;
            if ((object)source == null) throw new NullReferenceException();
            Recipe.Ingredient[] fallback = self.Target != null ? self.Target.ConstructionCost : null;
            ref OverrideValue<Recipe.Ingredient[]> overrideCost = ref source.m_overrideConstructionCost;
            return overrideCost.Override ? OverrideValue<Recipe.Ingredient[]>.__f_m_value(ref overrideCost) : fallback;
        }

        // Note: PropActorType.s_emptyConstructionCost is set by PropActorType..cctor (not restored here).
        [Restores("Core.Actors.Types.PropActorType", "get_ConstructionCost")]
        public static Recipe.Ingredient[] Prop_get_ConstructionCost(PropActorType self) =>
            SandboxModeHelper.IsSandboxMode ? PropActorType.s_emptyConstructionCost : self.m_constructionCost;

        // The repaired actor's MaintenanceModule.RepairIngredients win when non-empty, else this module's list.
        [Restores("Core.Actors.Modules.MaintenanceRepairModule/Component", "get_Ingredients")]
        public static MaintenanceRepairModule.Ingredient[] Repair_get_Ingredients(ref MaintenanceRepairModule.Component self) {
            if (self.ActorToRepairId > 0
                && MaintenanceModule.Component.Components.TryGet(self.ActorToRepairId, out MaintenanceModule.Component maintenance)) {
                MaintenanceRepairModule.Ingredient[] repairIngredients = maintenance.Source.RepairIngredients;
                if (repairIngredients != null && repairIngredients.Length > 0) return repairIngredients;
            }
            return self.Source.Ingredients;
        }
    }
}
