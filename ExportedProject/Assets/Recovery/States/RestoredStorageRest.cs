using System;
using System.Collections.Generic;
using System.Text;
using Core.Actors;
using Core.Actors.Makers;
using Core.Actors.Modules;
using Core.Actors.Modules.Interaction;
using Core.Actors.Modules.Inventories;
using Core.Actors.Permissions;
using Core.Actors.Types;
using Core.Events;
using Core.GameEvents.Collections;
using Core.GameLogic.Variables.Types;
using Core.Items;
using Core.Managers;
using Core.Managers.Common;
using Core.Pooling;
using Core.Recipes;
using Core.Serialization;
using Core.Types;
using Core.Visuals.Types.Components;
using UnityEngine;
using StorageC = Core.Actors.Modules.Interaction.StorageModule.Component;
using RecipeC = Core.Actors.Modules.InventoryModuleBase<Core.Recipes.Recipe>.Component;
using ItemC = Core.Actors.Modules.InventoryModuleBase<Core.Actors.Types.ItemActorType>.Component;

namespace GGT.Recovery.States {
    // Rest of StorageModule.Component (native objdump 0x180e531c0 .. 0x180e5a1d0): content getters, taking / dropping /
    // transferring stored item actors, recursive quantity queries and the save-game child serialisation.
    // StoredItems (ActorItemStorage) is a reference shared by every copy of the component struct, so the natives
    // mutate it through a copy and then Commit that copy to raise the change event.
    public static class RestoredStorageRest {
        const string C = "Core.Actors.Modules.Interaction.StorageModule/Component";
        const string G = "Core.GameLogic.Variables.Types.ActorComponentGroup`1";

        static ActorManager Actors => SingletonManager<ActorManager>.Instance;

        // ======================= serialisation / setup =======================

        // After a load the stored grid is resized when the module's storage size changed since the save.
        [Restores(C, "SerializeChild")]
        public static void SerializeChild(ref StorageC self, Serializer a_serializer) {
            a_serializer.AddChildSerialize(14, ref self.StoredItems);
            a_serializer.AddListSO(14, ref self.LockedItems, new List<ItemActorType>());
            if (!Serializer.__f_m_isReading(a_serializer) || self.Source == null || self.StoredItems == null) return;
            if (StorageModule.__f_m_storageSize(self.Source) != self.StoredItems.Size)
                self.UpdateStorageSize(StorageModule.__f_m_storageSize(self.Source));
        }

        [Restores(C, "SetDefaultValues")]
        public static void SetDefaultValues(ref StorageC self) { }

        [Restores(C, "UpdateStorageSize")]
        public static void UpdateStorageSize(ref StorageC self, Vector3Int a_storageSize) => self.StoredItems.ChangeSize(a_storageSize);

        // ======================= getters =======================

        [Restores(C, "get_Bottom")]
        public static int get_Bottom(ref StorageC self) {
            List<ItemStorage<ItemActorType>.Item> items = self.StoredItems?.Items;
            if (items == null || items.Count <= 0) return -1;
            return items[0].Value;
        }

        [Restores(C, "get_Top")]
        public static int get_Top(ref StorageC self) {
            List<ItemStorage<ItemActorType>.Item> items = self.StoredItems?.Items;
            if (items == null || items.Count <= 0) return -1;
            return items[items.Count - 1].Value;
        }

        [Restores(C, "get_TopActorType")]
        public static ItemActorType get_TopActorType(ref StorageC self) {
            int top = self.Top;
            if (top == -1) return null;
            if (!Actors.m_actors.TryGetValue(top, out Actor actor)) return null;
            return (ItemActorType)Actor.__f_m_actorType(actor);
        }

        // Used area over the module's storage volume; a zero-size (unlimited) storage reads 0.
        [Restores(C, "get_PercentageFull")]
        public static float get_PercentageFull(ref StorageC self) {
            Vector3Int size = StorageModule.__f_m_storageSize(self.Source);
            if (size.x * size.y * size.z == 0) return 0f;
            ActorItemStorage stored = self.StoredItems;
            int used = stored.Area - stored.AvailableStorage;
            size = StorageModule.__f_m_storageSize(self.Source);
            return Mathf.Clamp01((float)used / (float)(size.x * size.y * size.z));
        }

        [Restores(C, "get_ItemCount")]
        public static int get_ItemCount(ref StorageC self) => self.StoredItems.Count;

        [Restores(C, "get_IsEmpty")]
        public static bool get_IsEmpty(ref StorageC self) => self.StoredItems.Count == 0;

        [Restores(C, "get_ItemVisualPosition")]
        public static Vector3 get_ItemVisualPosition(ref StorageC self) => StorageModule.__f_m_itemVisualPosition(self.Source);

        [Restores(C, "Sort")]
        public static void Sort(ref StorageC self) => self.StoredItems.Sort(self.ActorId);

        // ======================= lifetime =======================

        // A deleted storage (unless it is a recipe output) un-ghosts and re-enables its items, then drops them all.
        [Restores(C, "OnDeleted")]
        public static void OnDeleted(ref StorageC self) {
            if (InventoryModuleHelper.IsOutputStorage(self)) return;
            if (StorageC.Components.TryGet(self.ActorId, out StorageC storage)) {
                for (int i = storage.StoredItems.Count - 1; i >= 0; i--) {
                    int item = storage.StoredItems.Get(i);
                    GhostingModule.Component.SetGhostedObjectRecursive(false, false, item);
                    DisabledActors.SetActions(item, false, true);
                }
            }
            StorageC.DropAll(self.ActorId, true);
        }

        // ======================= queries =======================

        // a_addStatus keeps the reason of the last rejected item.
        [Restores(C, "CanTransferAny")]
        public static bool CanTransferAny(ref StorageC self, StorageC a_storage, out StorageC.EAddStatus a_addStatus) {
            a_addStatus = StorageC.EAddStatus.NoItem;
            foreach (int id in a_storage.StoredItems.Values) {
                ItemActorType type = Actors.GetActorType(id) as ItemActorType;
                if (self.CanAdd(type, out a_addStatus, true)) return true;
            }
            return false;
        }

        [Restores(C, "Contains")]
        public static bool Contains(ref StorageC self, ItemActorType a_actorType) => self.StoredItems.GetQuantity(a_actorType) > 0;

        [Restores(C, "Contains")]
        public static bool Contains(ref StorageC self, int a_actorId) => self.StoredItems.Contains(a_actorId);

        // Newest matching item actor id, or -1.
        [Restores(C, "GetItem")]
        public static int GetItem(ref StorageC self, ItemActorType a_actorType) {
            for (int i = self.StoredItems.Count - 1; i >= 0; i--) {
                int id = self.StoredItems.Get(i);
                if (!Actors.m_actors.TryGetValue(id, out Actor actor)) continue;
                if ((ItemActorType)Actor.__f_m_actorType(actor) == a_actorType) return id;
            }
            return -1;
        }

        [Restores(C, "TryGetFirstItemOfType")]
        public static bool TryGetFirstItemOfType(ref StorageC self, ItemActorType a_type, out int a_actorId) {
            a_actorId = -1;
            if (self.StoredItems.Count == 0) return false;
            foreach (int id in self.StoredItems.Values) {
                if (!Actors.m_actors.TryGetValue(id, out Actor actor)) continue;
                if (Actor.__f_m_actorType(actor) != a_type) continue;
                a_actorId = id;
                return true;
            }
            return false;
        }

        // The storage's own actor always may; otherwise the module's permission group decides (none = nobody).
        [Restores(C, "CanAgentDeposit")]
        public static bool CanAgentDeposit(ref StorageC self, int a_agentId) {
            if (a_agentId == self.ActorId) return true;
            PermissionsGroupDef group = StorageModule.__f_m_allowedToDeposit(self.Source);
            if (group == null) return false;
            return StorageModule.__f_m_allowedToDeposit(self.Source).CheckPermissions(a_agentId);
        }

        [Restores(C, "CanAgentWithdraw")]
        public static bool CanAgentWithdraw(ref StorageC self, int a_agentId) {
            if (a_agentId == self.ActorId) return true;
            PermissionsGroupDef group = StorageModule.__f_m_allowedToWithdraw(self.Source);
            if (group == null) return false;
            return StorageModule.__f_m_allowedToWithdraw(self.Source).CheckPermissions(a_agentId);
        }

        // Tallies the stored item actors per type; returns how many were counted.
        [Restores(C, "GetAllStoredItems")]
        public static int GetAllStoredItems(ref StorageC self, ref Dictionary<ItemActorType, int> a_out) {
            int count = 0;
            foreach (int id in self.StoredItems.Values) {
                if (!Actors.m_actors.TryGetValue(id, out Actor actor)) continue;
                ItemActorType type = (ItemActorType)Actor.__f_m_actorType(actor);
                a_out.TryAdd(type, 0);
                a_out[type] = a_out[type] + 1;
                count++;
            }
            return count;
        }

        // Quantity in this storage plus, recursively, in the storages of every child actor.
        [Restores(C, "GetStoredQuantity")]
        public static int GetStoredQuantity(int a_actorId, ItemActorType a_item) {
            if (!StorageC.Components.TryGet(a_actorId, out StorageC storage)) return 0;
            int quantity = storage.StoredItems.GetQuantity(a_item);
            Actors.m_actors.TryGetValue(a_actorId, out Actor actor);
            foreach (int child in Actor.__f_m_children(actor))
                quantity += StorageC.GetStoredQuantity(child, a_item);
            return quantity;
        }

        // Same, also listing every storage actor that holds some.
        [Restores(C, "GetStoredQuantity")]
        public static int GetStoredQuantity(int a_actorId, ItemActorType a_item, ref List<int> a_breakdown) {
            if (!StorageC.Components.TryGet(a_actorId, out StorageC storage)) return 0;
            int quantity = storage.StoredItems.GetQuantity(a_item);
            if (quantity > 0) a_breakdown.Add(a_actorId);
            Actors.m_actors.TryGetValue(a_actorId, out Actor actor);
            foreach (int child in Actor.__f_m_children(actor))
                quantity += StorageC.GetStoredQuantity(child, a_item, ref a_breakdown);
            return quantity;
        }

        [Restores(C, "GetStored")]
        public static void GetStored(int a_actorId, ref List<ActorType> a_items) {
            if (!StorageC.Components.TryGet(a_actorId, out StorageC storage)) return;
            foreach (int id in storage.StoredItems.Values)
                a_items.Add(Actors.GetActorType(id));
        }

        [Restores(C, "GetInput")]
        public static ActorType GetInput(StorageC a_fromStorage, StorageC a_toStorage) => null;

        [Restores(C, "GetValue")]
        public static T GetValue<T>(ref StorageC self, string a_command, T a_default) => a_default;

        [Restores(C, "GetDebugInfo")]
        public static void GetDebugInfo(ref StorageC self, ref StringBuilder a_builder) {
            a_builder.AppendLine(string.Format("Total Capacity: {0} ({1})", self.StoredItems.Area, self.StoredItems.Size));
            a_builder.Append("Items:");
            foreach (int id in self.StoredItems.Values)
                a_builder.Append(id).Append(", ");
            if (self.StoredItems.Count > 0) a_builder.Length -= 2;
            a_builder.AppendLine();
        }

        // ======================= take =======================

        // Removes the stored item actor with that id (searching from the newest) and returns it.
        [Restores(C, "Take")]
        public static Actor Take(ref StorageC self, int a_actorId) {
            for (int i = self.StoredItems.Count - 1; i >= 0; i--) {
                if (!Actors.m_actors.TryGetValue(self.StoredItems.Get(i), out Actor actor)) continue;
                if (Actor.__f_m_id(actor) != a_actorId) continue;
                self.StoredItems.Remove(self.StoredItems.Get(i));
                return actor;
            }
            return null;
        }

        // Removes and returns the newest stored item of that type.
        [Restores(C, "Take")]
        public static Actor Take(ref StorageC self, ItemActorType a_actorType) {
            for (int i = self.StoredItems.Count - 1; i >= 0; i--) {
                if (!Actors.m_actors.TryGetValue(self.StoredItems.Get(i), out Actor actor)) continue;
                if ((ItemActorType)Actor.__f_m_actorType(actor) != a_actorType) continue;
                self.StoredItems.Remove(self.StoredItems.Get(i));
                return actor;
            }
            return null;
        }

        // ======================= drop =======================

        // Shared tail of every drop: the item leaves its parent, gets a random facing and the drop is announced.
        static void FinishDrop(ref StorageC a_storage, int a_item, int a_storageId) {
            StorageC.Components.Commit(a_storage, true);
            Actor.DetachChild(a_item, false, false);
            RotationModule.Component.RandomiseRotation(a_item);
            GlobalEvents.OnItemDropped?.Invoke(a_item, a_storageId);
        }

        // Drops one item of the type next to the storage; returns its actor id or -1.
        [Restores(C, "DropItem")]
        public static int DropItem(int a_storageActorId, ItemActorType a_item, bool a_doFluxOperation) {
            if (!StorageC.Components.TryGetInChildren(a_storageActorId, out StorageC storage, out int storageId)) return -1;
            if (storage.StoredItems.Count == 0) return -1;
            Actor actor = storage.Take(a_item);
            if (actor == null) return -1;
            PositionModule.Component.ShufflePosition(actor.Id, 0.25f, 0.5f, true);
            if (a_doFluxOperation) FluxOp_ItemLaunch.From(actor.Id, a_storageActorId, -1, true);
            FinishDrop(ref storage, actor.Id, storageId);
            return actor.Id;
        }

        [Restores(C, "DropItem")]
        public static void DropItem(int a_storageActorId, int a_itemActorId, bool a_doFluxOperation) {
            if (!StorageC.Components.TryGetInChildren(a_storageActorId, out StorageC storage, out int storageId)) return;
            if (storage.StoredItems.Count == 0) return;
            PositionModule.Component.ShufflePosition(a_itemActorId, 0.25f, 0.5f, true);
            if (a_doFluxOperation) FluxOp_ItemLaunch.From(a_itemActorId, a_storageActorId, -1, true);
            storage.StoredItems.Remove(a_itemActorId);
            FinishDrop(ref storage, a_itemActorId, storageId);
        }

        [Restores(C, "DropTopItem")]
        public static void DropTopItem(int a_actorId) {
            if (!StorageC.Components.TryGetInChildren(a_actorId, out StorageC storage, out int storageId)) return;
            if (storage.StoredItems.Count == 0) return;
            int top = storage.StoredItems.Get(storage.StoredItems.Count - 1);
            PositionModule.Component.ShufflePosition(top, 0.25f, 0.5f, true);
            FluxOp_ItemLaunch.From(top, a_actorId, -1, true);
            storage.StoredItems.Remove(top);
            FinishDrop(ref storage, top, storageId);
        }

        [Restores(C, "DropItem")]
        public static void DropItem(ref StorageC targetStorage, int topItem, bool a_flux) {
            PositionModule.Component.ShufflePosition(topItem, 0.25f, 0.5f, true);
            if (a_flux) FluxOp_ItemLaunch.From(topItem, targetStorage.ActorId, -1, true);
            targetStorage.StoredItems.Remove(topItem);
            FinishDrop(ref targetStorage, topItem, targetStorage.ActorId);
        }

        [Restores(C, "DropAll")]
        public static void DropAll(int a_actorId, bool a_flux) {
            if (!StorageC.Components.TryGet(a_actorId, out StorageC storage)) return;
            while (storage.StoredItems.Count != 0) {
                int top = storage.StoredItems.Get(storage.StoredItems.Count - 1);
                StorageC.DropItem(ref storage, top, a_flux);
            }
        }

        // Drops every stored item the storage no longer accepts (lock list / recipe changed).
        [Restores(C, "DumpInvalidStorage")]
        public static void DumpInvalidStorage(ref StorageC self) {
            if (self.StoredItems.Count == 0) return;
            using (ThreadSafeListPool<ItemActorType>.Get(out List<ItemActorType> allowed)) {
                self.TryGetAllowedItems(ref allowed, out bool allowAnything, true);
                if (allowAnything) return;
                for (int i = self.StoredItems.Count - 1; i >= 0; i--) {
                    int id = self.StoredItems.Get(i);
                    ItemActorType type = Actors.GetActorType(id) as ItemActorType;
                    if (allowed.Contains(type)) continue;
                    StorageC.DropItem(self.ActorId, id, true);
                }
            }
        }

        // Destroys every stored item actor (ActorManager.DestroyActor is inlined natively).
        [Restores(C, "ConsumeAll")]
        public static void ConsumeAll(int a_actorId) {
            StorageC storage = StorageC.Components.Get(a_actorId);
            while (!storage.IsEmpty) {
                int top = storage.Top;
                storage.StoredItems.Remove(top);
                Actors.DestroyActor(top, false);
            }
            StorageC.Components.Commit(storage, true);
        }

        // ======================= transfer =======================

        // Flies the item towards the receiving storage's item position (or the actor itself without a storage).
        [Restores(C, "LaunchTransferFlux")]
        public static void LaunchTransferFlux(int a_itemId, int a_toActor) {
            Vector3 offset = Vector3.zero;
            if (StorageC.Components.TryGetInChildren(a_toActor, out StorageC storage, out int storageId) && storage.Source != null) {
                a_toActor = storageId;
                offset = StorageModule.__f_m_itemVisualPosition(storage.Source);
            }
            FluxOp_ItemLaunch.FromToDestination(a_itemId, a_toActor, offset, true);
        }

        // Makers (or their children) receive the item at their storage's item position, everything else at the actor.
        static void LaunchFlux(int a_item, int a_from, int a_to) {
            if (!MakerModule.Component.Components.HasInParent(a_to)) FluxOp_ItemLaunch.From(a_item, a_from, a_to, true);
            else StorageC.LaunchTransferFlux(a_item, a_to);
        }

        [Restores(C, "Transfer")]
        public static bool Transfer(ItemActorType a_type, ActorComponentGroup<StorageC> a_fromStorage,
            ActorComponentGroup<StorageC> a_toStorage, int a_quantity) {
            for (int i = 0; i < a_quantity; i++) {
                int item = a_fromStorage.Component.GetItem(a_type);
                if (item > 0) LaunchFlux(item, a_fromStorage.Actor, a_toStorage.Actor);
                Actor taken = a_fromStorage.Component.Take(a_type);
                if (taken == null) return false;
                StorageC.Add(a_toStorage.Actor, taken.Id);
                a_fromStorage.Commit();
                GameEvent_ActorAction.Trigger("TRANSFER_ITEM", a_fromStorage.Actor, item, a_toStorage.Actor, 0);
            }
            return true;
        }

        [Restores(C, "Transfer")]
        public static bool Transfer(ItemActorType a_type, int a_fromActor, int a_toActor, int a_quantity) {
            for (int i = 0; i < a_quantity; i++)
                if (!StorageC.Transfer(a_type, a_fromActor, a_toActor)) return false;
            return true;
        }

        // Native ignores both TryGet results (a missing source storage is a null dereference in GetItem).
        [Restores(C, "Transfer")]
        public static bool Transfer(ItemActorType a_type, int a_fromActor, int a_toActor) {
            StorageC.Components.TryGet(a_fromActor, out StorageC from);
            StorageC.Components.TryGet(a_toActor, out StorageC to);
            int item = from.GetItem(a_type);
            if (item > 0) {
                if (!MakerModule.Component.Components.HasInParent(to.ActorId)) FluxOp_ItemLaunch.From(item, a_fromActor, a_toActor, true);
                else StorageC.LaunchTransferFlux(item, a_toActor);
            }
            Actor taken = from.Take(a_type);
            if (taken == null) return false;
            StorageC.Add(a_toActor, taken.Id);
            StorageC.Components.Commit(from, true);
            GameEvent_ActorAction.Trigger("TRANSFER_ITEM", a_fromActor, item, a_toActor, 0);
            return true;
        }

        // Moves everything from the top down; what the target rejects is dropped on the floor instead.
        [Restores(C, "TransferAll")]
        public static void TransferAll(int a_fromId, int a_toId) {
            if (!StorageC.Components.TryGet(a_fromId, out StorageC from)) return;
            if (!StorageC.Components.TryGet(a_toId, out StorageC to)) return;
            while (from.StoredItems.Count != 0) {
                int top = from.StoredItems.Get(from.StoredItems.Count - 1);
                Actor actor = from.Take(top);
                if (actor == null) continue;
                if (to.CanAdd(actor, out _)) {
                    StorageC.Add(a_toId, actor.Id);
                    to = StorageC.Components.Get(a_toId);
                } else {
                    StorageC.DropItem(ref from, top, true);
                }
            }
        }

        // ======================= ActorComponentGroup<T> (leaf used by Transfer) =======================

        [Restores(G, "Commit")]
        public static void Group_Commit<T>(ActorComponentGroup<T> self) where T : IActorComponent, new() => self.Component.Commit(true);

        [Restores(G, "Refresh")]
        public static void Group_Refresh<T>(ActorComponentGroup<T> self) where T : IActorComponent, new() {
            self.Component = Activator.CreateInstance<T>();
            self.Component.TryGet(self.Actor);
        }
    }

    // InventoryModuleHelper (native objdump 0x180e45af0 .. 0x180e48a50): queries over the recipe / item inventory of a
    // maker building (InventoryModuleBase<Recipe> / <ItemActorType>) and its customer orders. Orders are keyed by the
    // ordering agent's id: Requested -> InProgress (a carrier accepted) -> Ready (result actor made).
    public static class RestoredStorageRestInventory {
        const string IH = "Core.Actors.Modules.Inventories.InventoryModuleHelper";

        static ComponentCollection<RecipeC> Recipes => InventoryModuleBase<Recipe>.Components;

        [Restores(IH, "IsInputStorage")]
        public static bool IsInputStorage(StorageC a_storageC) =>
            InventoryModuleHelper.TryGetRecipeInventoryFromInputStorage(a_storageC.ActorId, out _);

        // The storage is the output storage of its own (or its parent's) recipe inventory.
        [Restores(IH, "TryGetRecipeInventoryFromOutputStorage")]
        public static bool TryGetRecipeInventoryFromOutputStorage(int a_ownerId, out RecipeC a_component) {
            if (Recipes.TryGet(a_ownerId, out a_component)) return true;
            int parent = Actor.GetParentActor(a_ownerId);
            if (parent == -1 || parent == a_ownerId) return false;
            if (!Recipes.TryGet(parent, out a_component)) return false;
            Actor output = a_component.GetOutputStorage();
            return output != null && output.Id == a_ownerId;
        }

        [Restores(IH, "HasInventory")]
        public static bool HasInventory(int a_ownerId) =>
            InventoryModuleHelper.TryGetRecipeInventory(a_ownerId, out _) || InventoryModuleHelper.TryGetItemInventory(a_ownerId, out _);

        [Restores(IH, "GetInputs")]
        public static bool GetInputs(int a_ownerId, ref List<ActorType> a_returnList, bool a_unique) {
            if (InventoryModuleHelper.TryGetRecipeInventory(a_ownerId, out RecipeC recipeC)) return recipeC.GetInputs(ref a_returnList, a_unique);
            if (InventoryModuleHelper.TryGetItemInventory(a_ownerId, out ItemC itemC)) return itemC.GetInputs(ref a_returnList, a_unique);
            return false;
        }

        [Restores(IH, "GetPotentialOutputs")]
        public static bool GetPotentialOutputs(int a_ownerId, ref List<ActorType> a_returnList, bool a_unique) {
            if (InventoryModuleHelper.TryGetRecipeInventory(a_ownerId, out RecipeC recipeC)) return recipeC.GetOutputs(ref a_returnList, a_unique);
            if (InventoryModuleHelper.TryGetItemInventory(a_ownerId, out ItemC itemC)) return itemC.GetOutputs(ref a_returnList, a_unique);
            return false;
        }

        // Component.GetOutputs(ref, false) is inlined natively: virtual Source.GetOutputs, then "any outputs?".
        [Restores(IH, "GetPotentialRecipeOutputs")]
        public static bool GetPotentialRecipeOutputs(int a_ownerId, ref List<ActorType> a_returnList) {
            if (!Recipes.TryGet(a_ownerId, out RecipeC recipeC)) return false;
            recipeC.Source.GetOutputs(recipeC, ref a_returnList, false);
            return a_returnList.Count > 0;
        }

        // True without a recipe inventory or without any recipe set; otherwise some set recipe must be makeable
        // from the input storage.
        [Restores(IH, "HasIngredientsForRecipe")]
        public static bool HasIngredientsForRecipe(int a_ownerId) {
            if (!Recipes.TryGetInChildren(a_ownerId, out RecipeC recipeC, out int inventoryActor)) return true;
            int inputStorage = InventoryModuleHelper.GetInputStorage(inventoryActor);
            bool hasRecipe = false;
            foreach (KeyValuePair<int, Recipe> slot in RecipeC.__f_m_slots(ref recipeC)) {
                Recipe recipe = slot.Value;
                if (recipe == null) continue;
                hasRecipe = true;
                if (recipe.HasIngredients(inputStorage, -1)) return true;
            }
            return !hasRecipe;
        }

        // (cheapest, dearest) purchase cost over the item types of the list.
        [Restores(IH, "GetPriceRange")]
        public static Vector2Int GetPriceRange(List<ActorType> a_items) {
            int min = int.MaxValue, max = 0;
            foreach (ActorType type in a_items) {
                if (!(type is ItemActorType item)) continue;
                if (min >= item.PurchaseCost) min = item.PurchaseCost;
                if (max <= item.PurchaseCost) max = item.PurchaseCost;
            }
            return new Vector2Int(min, max);
        }

        [Restores(IH, "HasPendingOrder")]
        public static bool HasPendingOrder(int a_agentId, int a_ownerId, bool a_checkHasIngredients) {
            if (!Recipes.TryGet(a_ownerId, out RecipeC recipeC)) return false;
            foreach (KeyValuePair<int, RecipeOrder> order in recipeC.Orders) {
                if (order.Value.Status != RecipeOrder.EStatus.Requested) continue;
                if (!a_checkHasIngredients) return true;
                if (InventoryModuleHelper.FindRecipeForOrder(a_agentId, a_ownerId, order.Value)) return true;
            }
            return false;
        }

        // Native iterator <GetPendingOrders>d__15: the Requested orders of the owner's recipe inventory.
        [Restores(IH, "GetPendingOrders")]
        public static IEnumerable<RecipeOrder> GetPendingOrders(int a_ownerId) {
            if (!Recipes.TryGet(a_ownerId, out RecipeC recipeC)) yield break;
            foreach (KeyValuePair<int, RecipeOrder> order in recipeC.Orders) {
                if (order.Value.Status != RecipeOrder.EStatus.Requested) continue;
                yield return order.Value;
            }
        }

        [Restores(IH, "GetPendingOrders")]
        public static void GetPendingOrders(int a_ownerId, ref List<RecipeOrder> a_orders) {
            if (!Recipes.TryGet(a_ownerId, out RecipeC recipeC)) return;
            foreach (KeyValuePair<int, RecipeOrder> order in recipeC.Orders) {
                if (order.Value.Status != RecipeOrder.EStatus.Requested) continue;
                a_orders.Add(order.Value);
            }
        }

        [Restores(IH, "TryGetOrder")]
        public static bool TryGetOrder(int a_agentId, int a_ownerId, out RecipeOrder a_recipeOrder) {
            if (Recipes.TryGet(a_ownerId, out RecipeC recipeC)) return recipeC.Orders.TryGetValue(a_agentId, out a_recipeOrder);
            a_recipeOrder = default;
            return false;
        }

        // The agent orders anything costing up to its wallet's coin count.
        [Restores(IH, "SetOrder")]
        public static bool SetOrder(int a_agentId, int a_ownerId) {
            if (!Recipes.TryGet(a_ownerId, out RecipeC recipeC)) return false;
            WalletModule.Component wallet = WalletModule.Component.Components.Get(a_agentId);
            recipeC.AddOrder(a_agentId, new IntRange(0, wallet.Count));
            Recipes.Commit(recipeC, true);
            return true;
        }

        [Restores(IH, "SetOrderReady")]
        public static void SetOrderReady(int a_ownerId, int a_orderId, int a_actorId) {
            if (!Recipes.TryGet(a_ownerId, out RecipeC recipeC)) return;
            if (!recipeC.Orders.TryGetValue(a_orderId, out RecipeOrder order)) return;
            order.Status = RecipeOrder.EStatus.Ready;
            order.ResultId = a_actorId;
            recipeC.Orders[a_orderId] = order;
            Recipes.Commit(recipeC, true);
        }

        // First set recipe whose item output is within the order's price range, can be made now (output storage
        // included) and can be consumed by the ordering agent.
        [Restores(IH, "FindRecipeForOrder")]
        public static Recipe FindRecipeForOrder(int a_agentId, int a_ownerId, RecipeOrder a_order) {
            if (!Recipes.TryGet(a_ownerId, out RecipeC recipeC)) return null;
            foreach (KeyValuePair<int, Recipe> slot in RecipeC.__f_m_slots(ref recipeC)) {
                Recipe recipe = slot.Value;
                if (recipe == null) continue;
                if (!(recipe.m_output is ItemActorType output)) continue;
                if (!a_order.CostRange.InRange(output.PurchaseCost)) continue;
                if (!RecipeProgressComponent.CanProgress(a_agentId, a_ownerId, recipe, true)) continue;
                if (!ItemActorType.CanConsume(a_order.AgentId, output)) continue;
                return recipe;
            }
            return null;
        }

        [Restores(IH, "AcceptOrder")]
        public static void AcceptOrder(int a_ownerId, int a_orderId, int a_carrierId) {
            if (!Recipes.TryGet(a_ownerId, out RecipeC recipeC)) return;
            RecipeOrder order = recipeC.Orders[a_orderId];
            order.CarrierId = a_carrierId;
            order.Status = RecipeOrder.EStatus.InProgress;
            recipeC.Orders[a_orderId] = order;
            Recipes.Commit(recipeC, true);
        }

        [Restores(IH, "CloseOrder")]
        public static void CloseOrder(int a_agentId, int a_ownerId) {
            if (!Recipes.TryGet(a_ownerId, out RecipeC recipeC)) return;
            recipeC.Orders.Remove(a_agentId);
            Recipes.Commit(recipeC, true);
        }

        // Back to Requested with no carrier.
        [Restores(IH, "ClearOrder")]
        public static void ClearOrder(int a_agentId, int a_ownerId) {
            if (!Recipes.TryGet(a_ownerId, out RecipeC recipeC)) return;
            if (!recipeC.Orders.TryGetValue(a_agentId, out RecipeOrder order)) return;
            order.CarrierId = 0;
            order.Status = RecipeOrder.EStatus.Requested;
            recipeC.Orders[a_agentId] = order;
            recipeC.Commit(true);
        }

        [Restores(IH, "GetFilledSlotCount")]
        public static int GetFilledSlotCount(int a_ownerId) {
            int count = 0;
            if (InventoryModuleHelper.TryGetRecipeInventory(a_ownerId, out RecipeC recipeC)) {
                foreach (KeyValuePair<int, Recipe> slot in RecipeC.__f_m_slots(ref recipeC))
                    if (slot.Value != null) count++;
                return count;
            }
            if (InventoryModuleHelper.TryGetItemInventory(a_ownerId, out ItemC itemC)) {
                foreach (KeyValuePair<int, ItemActorType> slot in ItemC.__f_m_slots(ref itemC))
                    if (slot.Value != null) count++;
                return count;
            }
            return 0;
        }

        // Any slot of the recipe or item inventory has something set.
        [Restores(IH, "IsManaged")]
        public static bool IsManaged(int a_ownerId) {
            if (InventoryModuleHelper.TryGetRecipeInventory(a_ownerId, out RecipeC recipeC))
                foreach (KeyValuePair<int, Recipe> slot in RecipeC.__f_m_slots(ref recipeC))
                    if (slot.Value) return true;
            if (InventoryModuleHelper.TryGetItemInventory(a_ownerId, out ItemC itemC))
                foreach (KeyValuePair<int, ItemActorType> slot in ItemC.__f_m_slots(ref itemC))
                    if (slot.Value) return true;
            return false;
        }
    }

    // StorageLockHelper (native 0x180e50260 .. 0x180e508f0): the lock list of an "Anything" storage whose module
    // allows locking; a locked storage only accepts the listed item types (up to m_numLockSlots of them).
    public static class RestoredStorageRestLocks {
        const string LH = "Core.Actors.Modules.Interaction.StorageLockHelper";
        const string LV = "Core.Actors.Modules.Interaction.StorageLockVisualContainer";
        const string SL = "Core.Actors.Modules.Interaction.StorageLockVisualContainer/StorageLock";

        static bool Lockable(ref StorageC a_storageC) {
            StorageModule source = a_storageC.Source;
            return StorageModule.__f_m_storageType(source) == StorageModule.EStorageType.Anything && StorageModule.__f_m_canLock(source);
        }

        // No slot limit (m_numLockSlots <= 0) or nothing locked yet always leaves room.
        [Restores(LH, "CanLock")]
        public static bool CanLock(ref StorageC a_storageC) {
            if (!Lockable(ref a_storageC)) return false;
            int slots = StorageModule.__f_m_numLockSlots(a_storageC.Source);
            if (a_storageC.LockedItems == null || slots <= 0) return true;
            return a_storageC.LockedItems.Count < slots;
        }

        [Restores(LH, "TryLock")]
        public static bool TryLock(ref StorageC a_storageC, ItemActorType a_item) {
            if (!Lockable(ref a_storageC)) return false;
            if (a_storageC.LockedItems == null) a_storageC.LockedItems = new List<ItemActorType>();
            if (a_storageC.LockedItems.Count >= StorageModule.__f_m_numLockSlots(a_storageC.Source)) return false;
            if (a_storageC.LockedItems.Contains(a_item)) return false;
            a_storageC.LockedItems.Add(a_item);
            return true;
        }

        [Restores(LH, "UnlockAll")]
        public static bool UnlockAll(ref StorageC a_storageC) {
            if (!Lockable(ref a_storageC)) return false;
            if (a_storageC.LockedItems == null || a_storageC.LockedItems.Count == 0) return false;
            a_storageC.LockedItems.Clear();
            return true;
        }

        [Restores(LH, "Unlock")]
        public static bool Unlock(ref StorageC a_storageC, ItemActorType a_index) {
            if (!Lockable(ref a_storageC) || a_storageC.LockedItems == null) return false;
            return a_storageC.LockedItems.Remove(a_index);
        }

        // a_isLocked is the state aimed for; the result says whether the list changed.
        [Restores(LH, "ToggleLock")]
        public static bool ToggleLock(ref StorageC a_storageC, ItemActorType a_type, out bool a_isLocked) {
            a_isLocked = false;
            if (a_storageC.LockedItems != null && a_storageC.LockedItems.Contains(a_type))
                return Unlock(ref a_storageC, a_type);
            a_isLocked = true;
            return TryLock(ref a_storageC, a_type);
        }

        [Restores(LH, "IsLocked")]
        public static bool IsLocked(int a_storageId, ItemActorType a_type) {
            if (a_type == null) return false;
            if (!StorageC.Components.TryGet(a_storageId, out StorageC storage)) return false;
            if (storage.LockedItems == null) return false;
            return storage.LockedItems.Contains(a_type);
        }

        // ---- StorageLockVisualContainer: the row of item icons shown on a locked storage's visual ----

        [Restores(LV, ".ctor")]
        public static void Container_Ctor(StorageLockVisualContainer self) => self.m_storageLock = new StorageLockVisualContainer.StorageLock();

        [Restores(LV, "OnSetBindsInternal")]
        public static void Container_OnSetBindsInternal(StorageLockVisualContainer self, bool a_isFreshlyCreated) =>
            self.m_storageLock.SetBinds(self.m_actorId, self.m_iconContainer, self.m_iconPrefab, self.m_width);

        [Restores(LV, "OnClearBindsInternal")]
        public static void Container_OnClearBindsInternal(StorageLockVisualContainer self) => self.m_storageLock.ClearBinds();

        // ---- MultiStorageLockVisualContainer: one lock row per storage child of the bound actor ----

        const string ML = "Core.Actors.Modules.Interaction.MultiStorageLockVisualContainer";

        // Native body is only the base constructor call.
        [Restores(ML, ".ctor")]
        public static void Multi_Ctor(MultiStorageLockVisualContainer self) { }

        // The n-th child with a storage gets the n-th icon container, moved to that storage module's local offset.
        [Restores(ML, "OnSetBindsInternal")]
        public static void Multi_OnSetBindsInternal(MultiStorageLockVisualContainer self, bool a_isFreshlyCreated) {
            if (self.m_storageLocks == null) {
                self.m_storageLocks = new List<StorageLockVisualContainer.StorageLock>();
                for (int i = 0; i < self.m_iconContainers.Length; i++)
                    self.m_storageLocks.Add(new StorageLockVisualContainer.StorageLock());
            }
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(self.m_actorId, out Actor actor)) return;
            int index = 0;
            foreach (int child in Actor.__f_m_children(actor)) {
                if (index >= self.m_storageLocks.Count) break;
                if (!StorageC.Components.TryGet(child, out StorageC storage)) continue;
                Transform container = self.m_iconContainers[index];
                self.m_storageLocks[index].SetBinds(storage.ActorId, container, self.m_iconPrefab, self.m_width);
                container.localPosition = storage.Source.LocalOffset;
                index++;
            }
        }

        [Restores(ML, "OnClearBindsInternal")]
        public static void Multi_OnClearBindsInternal(MultiStorageLockVisualContainer self) {
            if (self.m_storageLocks == null) return;
            foreach (StorageLockVisualContainer.StorageLock storageLock in self.m_storageLocks) storageLock.ClearBinds();
        }

        [Restores(SL, ".ctor")]
        public static void Lock_Ctor(StorageLockVisualContainer.StorageLock self) =>
            StorageLockVisualContainer.StorageLock.__f_m_items(self) = new List<StorageLockVisualContainer.ItemIconPair>();

        [Restores(SL, "SetBinds")]
        public static void Lock_SetBinds(StorageLockVisualContainer.StorageLock self, int a_actorId, Transform a_container,
            IconDisplay a_iconPrefab, float a_width) {
            StorageLockVisualContainer.StorageLock.__f_m_iconContainer(self) = a_container;
            StorageLockVisualContainer.StorageLock.__f_m_iconPrefab(self) = a_iconPrefab;
            StorageLockVisualContainer.StorageLock.__f_m_width(self) = a_width;
            if (!StorageC.Components.TryGetInChildren(a_actorId, out StorageC _, out int storageId)) return;
            StorageLockVisualContainer.StorageLock.__f_m_storageId(self) = storageId;
            ComponentManager.Instance.Events.AddEventListener<StorageC>(storageId, self.EVENT_OnStorageUpdated);
            self.BuildIcons();
        }

        [Restores(SL, "ClearBinds")]
        public static void Lock_ClearBinds(StorageLockVisualContainer.StorageLock self) {
            IconDisplay prefab = StorageLockVisualContainer.StorageLock.__f_m_iconPrefab(self);
            List<StorageLockVisualContainer.ItemIconPair> items = StorageLockVisualContainer.StorageLock.__f_m_items(self);
            if (prefab) {
                PrefabPool<IconDisplay> pool = SingletonManager<PoolManager>.Instance.GetPoolForPrefab(prefab);
                foreach (StorageLockVisualContainer.ItemIconPair pair in items) pool.Return(pair.Icon);
            }
            items.Clear();
            ref int storageId = ref StorageLockVisualContainer.StorageLock.__f_m_storageId(self);
            if (storageId <= 0) return;
            ComponentManager.Instance.Events.RemoveEventListener<StorageC>(storageId, self.EVENT_OnStorageUpdated);
            storageId = 0;
        }

        [Restores(SL, "EVENT_OnStorageUpdated")]
        public static void Lock_EVENT_OnStorageUpdated(StorageLockVisualContainer.StorageLock self, int a_actorId) => self.BuildIcons();

        // Returns the icons of items no longer locked, adds icons for new locks and, when anything changed,
        // spreads the icons along x in steps of width / lock slots.
        [Restores(SL, "BuildIcons")]
        public static void Lock_BuildIcons(StorageLockVisualContainer.StorageLock self) {
            StorageC storage = StorageC.Components.Get(StorageLockVisualContainer.StorageLock.__f_m_storageId(self));
            if (!Lockable(ref storage)) return;
            List<ItemActorType> locked = storage.LockedItems;
            if (locked == null) return;
            PrefabPool<IconDisplay> pool =
                SingletonManager<PoolManager>.Instance.GetPoolForPrefab(StorageLockVisualContainer.StorageLock.__f_m_iconPrefab(self));
            List<StorageLockVisualContainer.ItemIconPair> items = StorageLockVisualContainer.StorageLock.__f_m_items(self);
            bool changed = false;
            for (int i = items.Count - 1; i >= 0; i--) {
                if (locked.Contains(items[i].Item)) continue;
                pool.Return(items[i].Icon);
                items.RemoveAt(i);
                changed = true;
            }
            foreach (ItemActorType type in locked) changed |= self.TryCreateIcon(type);
            if (!changed) return;
            float x = 0f;
            float step = StorageLockVisualContainer.StorageLock.__f_m_width(self) / (float)StorageModule.__f_m_numLockSlots(storage.Source);
            foreach (StorageLockVisualContainer.ItemIconPair pair in items) {
                pair.Icon.transform.localPosition = new Vector3(x, 0f, 0f);
                x += step;
            }
        }

        [Restores(SL, "TryCreateIcon")]
        public static bool Lock_TryCreateIcon(StorageLockVisualContainer.StorageLock self, ItemActorType a_type) {
            List<StorageLockVisualContainer.ItemIconPair> items = StorageLockVisualContainer.StorageLock.__f_m_items(self);
            for (int i = 0; i < items.Count; i++)
                if (items[i].Item == a_type) return false;
            IconDisplay icon = SingletonManager<PoolManager>.Instance
                .GetPoolForPrefab(StorageLockVisualContainer.StorageLock.__f_m_iconPrefab(self))
                .Get(StorageLockVisualContainer.StorageLock.__f_m_iconContainer(self));
            icon.Set(IconModule.GetIcon(a_type));
            items.Add(new StorageLockVisualContainer.ItemIconPair { Item = a_type, Icon = icon });
            return true;
        }
    }
}
