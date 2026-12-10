using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules.Interaction;
using Core.Actors.Modules.Inventories;
using Core.Actors.Types;
using Core.GameEvents;
using Core.GameEvents.Collections;
using Core.Input.Wrapper;
using Core.Localization;
using Core.Managers;
using Core.Player;
using Core.Recipes;
using Core.Serialization;
using Core.Todo;
using Core.Todo.Elements;
using Core.Todo.Tasks;
using Core.Tools.Extensions;
using Core.Utils;

namespace GGT.Recovery.States {
    // The concrete runtime todo tasks: RuntimeTodoTask_StoreItem, _GetRecipeItem, _CollectItem and
    // _CraftItem, translated from native code (Recovery/isil-annotated/RuntimeTodoTask_*.txt).
    // Constructors redo the RuntimeTodoTask constructor work (see RestoredTodoTasks.BaseCtor4).
    public static class RestoredTodoTasksItems {
        const string S = "Core.Todo.Tasks.RuntimeTodoTask_StoreItem";
        const string Q = "Core.Todo.Tasks.RuntimeTodoTask_GetRecipeItem";
        const string C = "Core.Todo.Tasks.RuntimeTodoTask_CollectItem";
        const string K = "Core.Todo.Tasks.RuntimeTodoTask_CraftItem";

        static ActorManager Actors => SingletonManager<ActorManager>.Instance;

        // Quantity of a_item a construction site (the list owner) asks for; a_default when the owner
        // is not a construction site or does not need the item.
        static int ConstructionTotal(RuntimeTodoTask self, ItemActorType a_item, int a_default) {
            if (ConstructionActorType.Component.Components.TryGet(self.Owner, out ConstructionActorType.Component constructionC)) {
                Recipe.Ingredient[] cost = constructionC.ConstructionCost;
                for (int i = 0; i < cost.Length; i++) {
                    Recipe.Ingredient ingredient = cost[i];
                    if (ingredient.Item == a_item) return ingredient.Quantity;
                }
            }
            return a_default;
        }

        // Past the "collect resources" stage a construction site no longer needs its item tasks.
        static bool ConstructionPastCollect(RuntimeTodoTask self) {
            return TodoElement_Generated_ConstructBuilding.IsConstruction(self, out ConstructionActorType.Component constructionC)
                && constructionC.State > ConstructionActorType.Component.EState.CollectResources;
        }

        static void ConstructionStateChanged(RuntimeTodoTask self) {
            TodoList.Instance source = RuntimeTodoTask.__f_m_source(self);
            if (ConstructionActorType.Component.Components.TryGet(source.Owner, out ConstructionActorType.Component constructionC)
                && constructionC.State != ConstructionActorType.Component.EState.CollectResources) {
                self.TriggerTaskUpdate();
            }
        }

        static void AddConstructionListener(RuntimeTodoTask self, ComponentManagerEvents.ComponentEvents.Delegate a_callback) {
            if (!TodoElement_Generated_ConstructBuilding.IsConstruction(self, out ConstructionActorType.Component _)) return;
            ComponentManagerEvents events = Actors.m_components.Events;
            events.AddEventListener<ConstructionActorType.Component>(RuntimeTodoTask.__f_m_source(self).Owner, a_callback);
        }

        static void RemoveConstructionListener(RuntimeTodoTask self, ComponentManagerEvents.ComponentEvents.Delegate a_callback) {
            if (!TodoElement_Generated_ConstructBuilding.IsConstruction(self, out ConstructionActorType.Component _)) return;
            ComponentManagerEvents events = Actors.m_components.Events;
            events.RemoveEventListener<ConstructionActorType.Component>(RuntimeTodoTask.__f_m_source(self).Owner, a_callback);
        }

        // Shared body of CollectItem.SetItem / CraftItem.SetItem: remember every a_item already in
        // the given storage and in the storages of the active players.
        static void CollectExisting(ItemActorType a_item, StorageModule.Component a_storageC, List<int> a_collected) {
            foreach (int itemId in a_storageC.StoredItems.Values) {
                if (Actors.GetActorType(itemId) == a_item) a_collected.AddUnique(itemId);
            }
            foreach (int playerActorId in SingletonManager<PlayerManager>.Instance.ActiveActorIds) {
                if (!StorageModule.Component.Components.TryGet(playerActorId, out StorageModule.Component playerStorageC)) continue;
                foreach (int itemId in playerStorageC.StoredItems.Values) {
                    if (Actors.GetActorType(itemId) == a_item) a_collected.AddUnique(itemId);
                }
            }
        }

        // ---------------------------------------------------------------- RuntimeTodoTask_StoreItem

        [Restores(S, "SerializeDynamicElements")]
        public static void Store_SerializeDynamicElements(RuntimeTodoTask_StoreItem self, Serializer a_serializer) {
            a_serializer.AddSO<ItemActorType>(14, ref self.Item, null);
        }

        [Restores(S, "get_AgentOnly")]
        public static bool Store_get_AgentOnly(RuntimeTodoTask_StoreItem self) => false;

        [Restores(S, ".ctor")]
        public static void Store_ctor(RuntimeTodoTask_StoreItem self) { }

        [Restores(S, ".ctor")]
        public static void Store_ctor5(RuntimeTodoTask_StoreItem self, ItemActorType a_item, RuntimeTodoTask_Group a_group,
            LocalizedString a_storeString, TodoList.Instance a_parent, TodoElementBase a_sourceElement) {
            RestoredTodoTasks.BaseCtor4(self, a_group, a_storeString, a_parent, a_sourceElement);
            self.Item = a_item;
        }

        [Restores(S, "get_IsComplete")]
        public static bool Store_get_IsComplete(RuntimeTodoTask_StoreItem self) {
            if (ConstructionPastCollect(self)) return true;
            int current = self.GetCurrent();
            return current >= self.GetTotal();
        }

        [Restores(S, "GetText")]
        public static LocalizedString Store_GetText(RuntimeTodoTask_StoreItem self) {
            self.Title.ClearParameters();
            self.Title.AddParameter("0", self.GetCurrent().ToString());
            self.Title.AddParameter("1", self.GetTotal().ToString());
            self.Title.AddParameter("2", self.Item.DisplayNameWithIcon);
            return self.Title;
        }

        // Construction site: the storage among the owner's children. Otherwise the input storage of
        // the owner's item inventory (-1 when the owner has none).
        [Restores(S, "GetCurrent")]
        public static int Store_GetCurrent(RuntimeTodoTask_StoreItem self) {
            if (ConstructionActorType.Component.Components.TryGet(self.Owner, out ConstructionActorType.Component _)
                && StorageModule.Component.Components.TryGetInChildren(self.Owner, out StorageModule.Component _, out int storageId)) {
                return self.GetCurrent(storageId);
            }
            if (!InventoryModuleHelper.TryGetItemInventory(self.Owner, out var _)) return -1;
            return self.GetCurrent(InventoryModuleHelper.GetInputStorage(self.Owner));
        }

        [Restores(S, "GetCurrent")]
        public static int Store_GetCurrentIn(RuntimeTodoTask_StoreItem self, int a_storageId) {
            if (a_storageId <= 0) return 0;
            StorageModule.Component storageC = StorageModule.Component.Components.Get(a_storageId);
            return storageC.StoredItems.GetQuantity(self.Item);
        }

        [Restores(S, "GetTotal")]
        public static int Store_GetTotal(RuntimeTodoTask_StoreItem self) {
            return ConstructionTotal(self, self.Item, 1);
        }

        [Restores(S, "RegisterEventsInternal")]
        public static void Store_RegisterEventsInternal(RuntimeTodoTask_StoreItem self) {
            SingletonManager<GameEventManager>.Instance.AddEventListener<GameEventCollection_ActorAction, GameEvent_ActorAction>(
                "TRANSFER_ITEM", new GameEventManager.EventGroup<GameEvent_ActorAction>.Delegate(self.OnTransferItem));
            AddConstructionListener(self, new ComponentManagerEvents.ComponentEvents.Delegate(self.EVENT_OnConstructionStateChange));
        }

        [Restores(S, "DeregisterEventsInternal")]
        public static void Store_DeregisterEventsInternal(RuntimeTodoTask_StoreItem self) {
            SingletonManager<GameEventManager>.Instance.RemoveEventListener<GameEventCollection_ActorAction, GameEvent_ActorAction>(
                "TRANSFER_ITEM", new GameEventManager.EventGroup<GameEvent_ActorAction>.Delegate(self.OnTransferItem));
            RemoveConstructionListener(self, new ComponentManagerEvents.ComponentEvents.Delegate(self.EVENT_OnConstructionStateChange));
        }

        [Restores(S, "EVENT_OnConstructionStateChange")]
        public static void Store_EVENT_OnConstructionStateChange(RuntimeTodoTask_StoreItem self, int a_actorId) {
            ConstructionStateChanged(self);
        }

        [Restores(S, "OnTransferItem")]
        public static void Store_OnTransferItem(RuntimeTodoTask_StoreItem self, UID a_eventId, GameEvent_ActorAction a_data) {
            ActorManager actors = Actors;
            ActorType type = actors.GetActorType(a_data.TargetActor.Id);
            if (type == self.Item) self.TriggerTaskUpdate();
        }

        // ---------------------------------------------------------------- RuntimeTodoTask_GetRecipeItem

        [Restores(Q, "SerializeDynamicElements")]
        public static void Recipe_SerializeDynamicElements(RuntimeTodoTask_GetRecipeItem self, Serializer a_serializer) {
            a_serializer.AddSO<ItemActorType>(14, ref self.Item, null);
            a_serializer.AddSO<Recipe>(14, ref self.Recipe, null);
            a_serializer.AddInt(99, ref self.TargetQuantity, 0);
        }

        [Restores(Q, "get_IsComplete")]
        public static bool Recipe_get_IsComplete(RuntimeTodoTask_GetRecipeItem self) {
            int current = self.GetCurrent();
            return current >= self.GetTotal();
        }

        [Restores(Q, ".ctor")]
        public static void Recipe_ctor(RuntimeTodoTask_GetRecipeItem self) { }

        [Restores(Q, ".ctor")]
        public static void Recipe_ctor7(RuntimeTodoTask_GetRecipeItem self, ItemActorType a_item, Recipe a_recipe,
            RuntimeTodoTask_Group a_group, LocalizedString a_title, int a_quantity, TodoList.Instance a_sourceList,
            TodoElementBase a_sourceElement) {
            RestoredTodoTasks.BaseCtor4(self, a_group, a_title, a_sourceList, a_sourceElement);
            self.Item = a_item;
            self.Recipe = a_recipe;
            self.TargetQuantity = a_quantity;
        }

        [Restores(Q, "GetText")]
        public static LocalizedString Recipe_GetText(RuntimeTodoTask_GetRecipeItem self) {
            self.Title.ClearParameters();
            self.Title.AddParameter("0", self.GetCurrent().ToString());
            self.Title.AddParameter("1", self.GetTotal().ToString());
            self.Title.AddParameter("2", self.Item.DisplayNameWithIcon);
            return self.Title;
        }

        // Recipe input quantity of the item times the number of crafts; -1 when the recipe does not use it.
        [Restores(Q, "GetTotal")]
        public static int Recipe_GetTotal(RuntimeTodoTask_GetRecipeItem self) {
            Recipe.Ingredient[] inputs = self.Recipe.m_inputs;
            for (int i = 0; i < inputs.Length; i++) {
                Recipe.Ingredient ingredient = inputs[i];
                if (ingredient.Item == self.Item) return ingredient.Quantity * self.TargetQuantity;
            }
            return -1;
        }

        [Restores(Q, "GetCurrent")]
        public static int Recipe_GetCurrent(RuntimeTodoTask_GetRecipeItem self) {
            int storageId = InventoryModuleHelper.GetInputStorage(self.Owner);
            StorageModule.Component storageC = StorageModule.Component.Components.Get(storageId);
            return storageC.StoredItems.GetQuantity(self.Item);
        }

        [Restores(Q, "RegisterEventsInternal")]
        public static void Recipe_RegisterEventsInternal(RuntimeTodoTask_GetRecipeItem self) {
            SingletonManager<GameEventManager>.Instance.AddEventListener<GameEventCollection_ActorAction, GameEvent_ActorAction>(
                "TRANSFER_ITEM", new GameEventManager.EventGroup<GameEvent_ActorAction>.Delegate(self.OnTransferItem));
        }

        [Restores(Q, "DeregisterEventsInternal")]
        public static void Recipe_DeregisterEventsInternal(RuntimeTodoTask_GetRecipeItem self) {
            SingletonManager<GameEventManager>.Instance.RemoveEventListener<GameEventCollection_ActorAction, GameEvent_ActorAction>(
                "TRANSFER_ITEM", new GameEventManager.EventGroup<GameEvent_ActorAction>.Delegate(self.OnTransferItem));
        }

        // Only transfers into the owner's input storage count.
        [Restores(Q, "OnTransferItem")]
        public static void Recipe_OnTransferItem(RuntimeTodoTask_GetRecipeItem self, UID a_eventId, GameEvent_ActorAction a_data) {
            int storageId = InventoryModuleHelper.GetInputStorage(self.Owner);
            if (a_data.LocationActor.Id != storageId) return;
            ActorType type = Actors.GetActorType(a_data.TargetActor.Id);
            if (type == self.Item) self.TriggerTaskUpdate();
        }

        // ---------------------------------------------------------------- RuntimeTodoTask_CollectItem

        [Restores(C, "SerializeDynamicElements")]
        public static void Collect_SerializeDynamicElements(RuntimeTodoTask_CollectItem self, Serializer a_serializer) {
            List<int> defaultValue = new List<int>();
            a_serializer.AddListInt(14, ref RuntimeTodoTask_CollectItem.__f_m_collectedActors(self), defaultValue);
            a_serializer.AddSO<ItemActorType>(14, ref self.Item, null);
        }

        [Restores(C, ".ctor")]
        public static void Collect_ctor(RuntimeTodoTask_CollectItem self) {
            RuntimeTodoTask_CollectItem.__f_m_collectedActors(self) = new List<int>();
        }

        [Restores(C, ".ctor")]
        public static void Collect_ctor6(RuntimeTodoTask_CollectItem self, ItemActorType a_item, StorageModule.Component a_storageC,
            RuntimeTodoTask_Group a_group, LocalizedString a_title, TodoList.Instance a_parent, TodoElementBase a_source) {
            RuntimeTodoTask_CollectItem.__f_m_collectedActors(self) = new List<int>();
            RestoredTodoTasks.BaseCtor4(self, a_group, a_title, a_parent, a_source);
            self.SetItem(a_item, a_storageC);
        }

        [Restores(C, "get_IsComplete")]
        public static bool Collect_get_IsComplete(RuntimeTodoTask_CollectItem self) {
            if (ConstructionPastCollect(self)) return true;
            int quantity = RuntimeTodoTask_CollectItem.__f_m_collectedActors(self).Count;
            return quantity >= self.GetTotal();
        }

        [Restores(C, "get_Quantity")]
        public static int Collect_get_Quantity(RuntimeTodoTask_CollectItem self) {
            return RuntimeTodoTask_CollectItem.__f_m_collectedActors(self).Count;
        }

        [Restores(C, "GetText")]
        public static LocalizedString Collect_GetText(RuntimeTodoTask_CollectItem self) {
            self.Title.ClearParameters();
            self.Title.AddParameter("0", RuntimeTodoTask_CollectItem.__f_m_collectedActors(self).Count.ToString());
            self.Title.AddParameter("1", self.GetTotal().ToString());
            self.Title.AddParameter("2", self.Item.DisplayNameWithIcon.GetTranslation(ELocalPlayerId.None));
            return self.Title;
        }

        [Restores(C, "RegisterEventsInternal")]
        public static void Collect_RegisterEventsInternal(RuntimeTodoTask_CollectItem self) {
            SingletonManager<GameEventManager>.Instance.AddEventListener<GameEventCollection_ActorAction, GameEvent_ActorAction>(
                "ADD_ITEM", new GameEventManager.EventGroup<GameEvent_ActorAction>.Delegate(self.OnTransferItem));
            AddConstructionListener(self, new ComponentManagerEvents.ComponentEvents.Delegate(self.EVENT_OnConstructionStateChange));
        }

        [Restores(C, "DeregisterEventsInternal")]
        public static void Collect_DeregisterEventsInternal(RuntimeTodoTask_CollectItem self) {
            SingletonManager<GameEventManager>.Instance.RemoveEventListener<GameEventCollection_ActorAction, GameEvent_ActorAction>(
                "ADD_ITEM", new GameEventManager.EventGroup<GameEvent_ActorAction>.Delegate(self.OnTransferItem));
            RemoveConstructionListener(self, new ComponentManagerEvents.ComponentEvents.Delegate(self.EVENT_OnConstructionStateChange));
        }

        [Restores(C, "EVENT_OnConstructionStateChange")]
        public static void Collect_EVENT_OnConstructionStateChange(RuntimeTodoTask_CollectItem self, int a_actorId) {
            ConstructionStateChanged(self);
        }

        // A player (actor ids 1..4) picked up an item of the wanted type that was not counted yet.
        [Restores(C, "OnTransferItem")]
        public static void Collect_OnTransferItem(RuntimeTodoTask_CollectItem self, UID a_eventId, GameEvent_ActorAction a_data) {
            int sourceId = a_data.SourceActor.Id;
            if (sourceId < 1 || sourceId > 4) return;
            if (RuntimeTodoTask_CollectItem.__f_m_collectedActors(self).Contains(a_data.TargetActor.Id)) return;
            ActorType type = Actors.GetActorType(a_data.TargetActor.Id);
            if (!(type == self.Item)) return;
            RuntimeTodoTask_CollectItem.__f_m_collectedActors(self).Add(a_data.TargetActor.Id);
            self.TriggerTaskUpdate();
        }

        [Restores(C, "GetTotal")]
        public static int Collect_GetTotal(RuntimeTodoTask_CollectItem self) {
            return ConstructionTotal(self, self.Item, -1);
        }

        [Restores(C, "SetItem")]
        public static void Collect_SetItem(RuntimeTodoTask_CollectItem self, ItemActorType a_ingredientItem, StorageModule.Component a_storageC) {
            self.Item = a_ingredientItem;
            CollectExisting(self.Item, a_storageC, RuntimeTodoTask_CollectItem.__f_m_collectedActors(self));
        }

        // ---------------------------------------------------------------- RuntimeTodoTask_CraftItem

        [Restores(K, "SerializeDynamicElements")]
        public static void Craft_SerializeDynamicElements(RuntimeTodoTask_CraftItem self, Serializer a_serializer) {
            List<int> defaultValue = new List<int>();
            a_serializer.AddListInt(14, ref RuntimeTodoTask_CraftItem.__f_m_collectedActors(self), defaultValue);
            a_serializer.AddSO<ItemActorType>(14, ref self.Item, null);
        }

        [Restores(K, "get_IsComplete")]
        public static bool Craft_get_IsComplete(RuntimeTodoTask_CraftItem self) {
            if (ConstructionPastCollect(self)) return true;
            int quantity = RuntimeTodoTask_CraftItem.__f_m_collectedActors(self).Count;
            return quantity >= self.GetTotal();
        }

        [Restores(K, "get_Quantity")]
        public static int Craft_get_Quantity(RuntimeTodoTask_CraftItem self) {
            return RuntimeTodoTask_CraftItem.__f_m_collectedActors(self).Count;
        }

        [Restores(K, ".ctor")]
        public static void Craft_ctor(RuntimeTodoTask_CraftItem self) {
            RuntimeTodoTask_CraftItem.__f_m_collectedActors(self) = new List<int>();
        }

        [Restores(K, ".ctor")]
        public static void Craft_ctor6(RuntimeTodoTask_CraftItem self, ItemActorType a_item, StorageModule.Component a_storageC,
            RuntimeTodoTask_Group a_group, LocalizedString a_storeString, TodoList.Instance a_parent, TodoElementBase a_sourceElement) {
            RuntimeTodoTask_CraftItem.__f_m_collectedActors(self) = new List<int>();
            RestoredTodoTasks.BaseCtor4(self, a_group, a_storeString, a_parent, a_sourceElement);
            self.SetItem(a_item, a_storageC);
        }

        [Restores(K, "GetText")]
        public static LocalizedString Craft_GetText(RuntimeTodoTask_CraftItem self) {
            self.Title.ClearParameters();
            self.Title.AddParameter("0", RuntimeTodoTask_CraftItem.__f_m_collectedActors(self).Count.ToString());
            self.Title.AddParameter("1", self.GetTotal().ToString());
            self.Title.AddParameter("2", self.Item.DisplayNameWithIcon);
            return self.Title;
        }

        [Restores(K, "RegisterEventsInternal")]
        public static void Craft_RegisterEventsInternal(RuntimeTodoTask_CraftItem self) {
            Actors.OnActorCreated.AddListener(new Action<Actor>(self.OnActorCreated));
            AddConstructionListener(self, new ComponentManagerEvents.ComponentEvents.Delegate(self.EVENT_OnConstructionStateChange));
        }

        [Restores(K, "DeregisterEventsInternal")]
        public static void Craft_DeregisterEventsInternal(RuntimeTodoTask_CraftItem self) {
            Actors.OnActorCreated.RemoveListener(new Action<Actor>(self.OnActorCreated));
            RemoveConstructionListener(self, new ComponentManagerEvents.ComponentEvents.Delegate(self.EVENT_OnConstructionStateChange));
        }

        [Restores(K, "EVENT_OnConstructionStateChange")]
        public static void Craft_EVENT_OnConstructionStateChange(RuntimeTodoTask_CraftItem self, int a_actorId) {
            ConstructionStateChanged(self);
        }

        // Every newly created actor of the wanted type counts as one crafted item.
        [Restores(K, "OnActorCreated")]
        public static void Craft_OnActorCreated(RuntimeTodoTask_CraftItem self, Actor a_obj) {
            if (!(Actor.__f_m_actorType(a_obj) == self.Item)) return;
            RuntimeTodoTask_CraftItem.__f_m_collectedActors(self).Add(Actor.__f_m_id(a_obj));
            self.TriggerTaskUpdate();
        }

        [Restores(K, "GetTotal")]
        public static int Craft_GetTotal(RuntimeTodoTask_CraftItem self) {
            return ConstructionTotal(self, self.Item, -1);
        }

        [Restores(K, "SetItem")]
        public static void Craft_SetItem(RuntimeTodoTask_CraftItem self, ItemActorType a_ingredientItem, StorageModule.Component a_storageC) {
            self.Item = a_ingredientItem;
            CollectExisting(self.Item, a_storageC, RuntimeTodoTask_CraftItem.__f_m_collectedActors(self));
        }
    }
}
