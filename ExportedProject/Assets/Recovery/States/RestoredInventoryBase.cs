using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Actions;
using Core.Actors.Categories;
using Core.Actors.Managed;
using Core.Actors.Modules;
using Core.Actors.Modules.Interaction;
using Core.Actors.Types;
using Core.Bags;
using Core.Commands;
using Core.Common;
using Core.Data;
using Core.GameLogic;
using Core.GameLogic.Variables;
using Core.GameLogic.Variables.Types;
using Core.Items;
using Core.Localization;
using Core.Managers;
using Core.NPC.Traits;
using Core.Recipes;
using Core.Serialization;
using Core.Story;
using Core.Types;
using Core.UI.Menus.Manage;
using Core.Utils;
using UnityEngine;
using UnityEngine.AddressableAssets;

namespace GGT.Recovery.States {
    // InventoryModuleBase<T> (the "managed slots" module behind makers / recipe benches / item inventories), its
    // Component and the DisplayItem shown in the manage menu. Translated from InventoryModuleBase`1*.txt.
    // Component layout: StorageInCache +0, StorageOutCache +4, Source +8, m_slots +16, Orders +24, ActorId +32.
    // Source vtable: IsSet 17, PopulateDisplayItems 18, OnItemSwappedInternal 19, IsInput 20, IsOutput 21,
    // GetDominantDesire 22, GetInputs 23, GetOutputs 24, GetItemOutputs 25, GetAllowedItems 26, GetInputStorage 27,
    // GetOutputStorage 28, GetHeaderLabel 29, GetEquippedSubLabel 30.
    public static class RestoredInventoryBase {
        const string IB = "Core.Actors.Modules.InventoryModuleBase`1";
        const string IC = "Core.Actors.Modules.InventoryModuleBase`1/Component";
        const string DI = "Core.Actors.Modules.InventoryModuleBase`1/DisplayItem";

        // UnityEngine.Object == (native inlines CompareBaseObjects on the slot values).
        static bool UEquals(UnityEngine.Object a_lhs, UnityEngine.Object a_rhs) => a_lhs == a_rhs;
        static bool UAlive(UnityEngine.Object a_value) => a_value != null;

        // ================= InventoryModuleBase<T> =================

        [Restores(IB, "HasManagedItem")]
        public static bool HasManagedItem<T>(InventoryModuleBase<T> self, InventoryModuleBase<T>.Component a_component, T a_value)
                where T : ScriptableObjectWithGUID, IInventoryItem {
            foreach (var slot in InventoryModuleBase<T>.Component.__f_m_slots(ref a_component)) {
                if (UEquals(slot.Value, a_value)) return true;
            }
            return false;
        }

        // Throw out of the input storage whatever the new slot item no longer accepts, then tell the subclass.
        [Restores(IB, "OnItemSwapped")]
        public static void OnItemSwapped<T>(InventoryModuleBase<T> self, InventoryModuleBase<T>.Component a_component, int a_agentId, int a_guid,
                T a_oldValue, T a_newValue) where T : ScriptableObjectWithGUID, IInventoryItem {
            Actor storage = self.GetInputStorage(a_component.ActorId);
            a_component.DumpInvalidStorage(a_component, storage);
            self.OnItemSwappedInternal(a_component, a_agentId, a_guid, a_oldValue, a_newValue);
        }

        // Empty natively (single ret).
        [Restores(IB, "OnItemSwappedInternal")]
        public static void OnItemSwappedInternal<T>(InventoryModuleBase<T> self, InventoryModuleBase<T>.Component a_component, int a_agentId,
                int a_guid, T a_oldValue, T a_newValue) where T : ScriptableObjectWithGUID, IInventoryItem { }

        [Restores(IB, "GetEquippedSubLabel")]
        public static LocalizedString GetEquippedSubLabel<T>(InventoryModuleBase<T> self, T a_slot)
                where T : ScriptableObjectWithGUID, IInventoryItem => LocalizedString.Empty;

        // After a load: add the slots the module gained since the save was written.
        [Restores(IB, "OnPostLoadInternal")]
        public static void OnPostLoadInternal<T>(InventoryModuleBase<T> self, Actor a_actor) where T : ScriptableObjectWithGUID, IInventoryItem {
            if (!InventoryModuleBase<T>.Components.TryGet(Actor.__f_m_id(a_actor), out var component))
                throw new Exception(string.Format("{0} is missing {1} component that it should have.  Shame", a_actor.Id,
                    typeof(InventoryModuleBase<T>.Component)));
            if (component.ValidateSlots(self)) component.Commit(true);
        }

        [Restores(IB, "ValidateModule")]
        public static bool ValidateModule<T>(InventoryModuleBase<T> self, out string a_reason) where T : ScriptableObjectWithGUID, IInventoryItem {
            var slots = InventoryModuleBase<T>.__f_m_slots(self);
            if (slots == null) {
                a_reason = "m_slots is null";
                return false;
            }
            ValidationHelper.ValidateGUIDS(slots.Length,
                a_index => InventoryModuleBase<T>.__f_m_slots(self)[a_index].GUID,
                (a_index, a_guid) => InventoryModuleBase<T>.__f_m_slots(self)[a_index].GUID = a_guid);
            a_reason = null;
            return self.__base_ValidateModule(ref a_reason);
        }

        // The two ValidateModule lambdas are instance methods of the module natively.
        [Restores(IB, "<ValidateModule>b__27_0")]
        public static int ValidateModule_GetGuid<T>(InventoryModuleBase<T> self, int a_index)
                where T : ScriptableObjectWithGUID, IInventoryItem => InventoryModuleBase<T>.__f_m_slots(self)[a_index].GUID;

        [Restores(IB, "<ValidateModule>b__27_1")]
        public static void ValidateModule_SetGuid<T>(InventoryModuleBase<T> self, int a_index, int a_guid)
                where T : ScriptableObjectWithGUID, IInventoryItem => InventoryModuleBase<T>.__f_m_slots(self)[a_index].GUID = a_guid;

        // ================= InventoryModuleBase<T>.Component =================

        [Restores(IC, "SerializeChild")]
        public static void Component_SerializeChild<T>(ref InventoryModuleBase<T>.Component self, Serializer a_serializer)
                where T : ScriptableObjectWithGUID, IInventoryItem {
            var serializer = a_serializer;
            // <>c__DisplayClass16_0.<SerializeChild>b__0: the slot item goes through the captured (outer) serializer.
            serializer.AddDictionary(14, ref InventoryModuleBase<T>.Component.__f_m_slots(ref self),
                serializer.IsReading ? new Dictionary<int, T>() : null,
                new Serializer.ActionRefT<int, T>((ref int a_key, ref T a_value, Serializer a_serializer1) => {
                    a_serializer1.AddInt(14, ref a_key, 0);
                    serializer.AddSO(14, ref a_value, null);
                }));
            // <>c.<SerializeChild>b__16_1
            serializer.AddDictionary(14, ref self.Orders,
                serializer.IsReading ? new Dictionary<int, RecipeOrder>() : null,
                new Serializer.ActionRefT<int, RecipeOrder>((ref int a_key, ref RecipeOrder a_value, Serializer a_serializer1) => {
                    a_serializer1.AddInt(14, ref a_key, 0);
                    a_serializer1.AddChildSerialize(14, ref a_value);
                }));
        }

        // Empty natively (single ret).
        [Restores(IC, "SetDefaultValues")]
        public static void Component_SetDefaultValues<T>(ref InventoryModuleBase<T>.Component self)
                where T : ScriptableObjectWithGUID, IInventoryItem { }

        // Adds the module slots this component does not know yet (the argument is unused natively: it reads Source).
        [Restores(IC, "ValidateSlots")]
        public static bool Component_ValidateSlots<T>(ref InventoryModuleBase<T>.Component self, InventoryModuleBase<T> a_slots)
                where T : ScriptableObjectWithGUID, IInventoryItem {
            bool changed = false;
            var moduleSlots = InventoryModuleBase<T>.__f_m_slots(self.Source);
            for (int i = 0; i < moduleSlots.Length; i++) {
                var slot = moduleSlots[i];
                var slots = InventoryModuleBase<T>.Component.__f_m_slots(ref self);
                if (slots.ContainsKey(slot.GUID)) continue;
                InventoryModuleBase<T>.Component.__f_m_slots(ref self).Add(slot.GUID, slot.DefaultValue);
                changed = true;
            }
            return changed;
        }

        [Restores(IC, "get_CanManage")]
        public static bool Component_CanManage<T>(ref InventoryModuleBase<T>.Component self) where T : ScriptableObjectWithGUID, IInventoryItem {
            if (!InventoryModuleBase<T>.__f_m_canBeModified(self.Source)) return false;
            return !StoryManager.Instance.IsFlagActive("MANAGE_LOCK_RECIPE");
        }

        [Restores(IC, "get_CanChangeAfterSet")]
        public static bool Component_CanChangeAfterSet<T>(ref InventoryModuleBase<T>.Component self)
                where T : ScriptableObjectWithGUID, IInventoryItem => true;

        [Restores(IC, "get_NumManagedSlots")]
        public static int Component_NumManagedSlots<T>(ref InventoryModuleBase<T>.Component self)
                where T : ScriptableObjectWithGUID, IInventoryItem => InventoryModuleBase<T>.__f_m_slots(self.Source).Length;

        [Restores(IC, "get_AllSlotGuids")]
        public static IEnumerable<int> Component_AllSlotGuids<T>(ref InventoryModuleBase<T>.Component self)
                where T : ScriptableObjectWithGUID, IInventoryItem => InventoryModuleBase<T>.Component.__f_m_slots(ref self).Keys;

        [Restores(IC, "IsSlotLocked")]
        public static bool Component_IsSlotLocked<T>(ref InventoryModuleBase<T>.Component self, int a_guid)
                where T : ScriptableObjectWithGUID, IInventoryItem => false;

        // Index (in the module's slot array) of the managed slot that holds a_item, or -1.
        [Restores(IC, "TryGetIndexForItem")]
        public static int Component_TryGetIndexForItem<T>(ref InventoryModuleBase<T>.Component self, T a_item)
                where T : ScriptableObjectWithGUID, IInventoryItem {
            foreach (var slot in InventoryModuleBase<T>.Component.__f_m_slots(ref self)) {
                if (!self.IsSlotManaged(slot.Key)) continue;
                if (!slot.Value.Equals(a_item)) continue;
                for (int i = 0; i < InventoryModuleBase<T>.__f_m_slots(self.Source).Length; i++) {
                    if (InventoryModuleBase<T>.__f_m_slots(self.Source)[i].GUID == slot.Key) return i;
                }
            }
            return -1;
        }

        [Restores(IC, "TryGetEquippedItem")]
        public static bool Component_TryGetEquippedItem<T>(ref InventoryModuleBase<T>.Component self, int a_guid, out IManageItem a_item)
                where T : ScriptableObjectWithGUID, IInventoryItem {
            a_item = null;
            if (InventoryModuleBase<T>.Component.__f_m_slots(ref self).TryGetValue(a_guid, out T value) && UAlive(value)) {
                a_item = new InventoryModuleBase<T>.DisplayItem(value, -1);
                return true;
            }
            return false;
        }

        // An "empty" entry and the current item first (only when the slot holds something), then the module's choices.
        [Restores(IC, "PopulateDisplayItems")]
        public static void Component_PopulateDisplayItems<T>(ref InventoryModuleBase<T>.Component self, int a_guid, ref List<IManageItem> a_results)
                where T : ScriptableObjectWithGUID, IInventoryItem {
            if (InventoryModuleBase<T>.Component.__f_m_slots(ref self).TryGetValue(a_guid, out T value) && UAlive(value)) {
                a_results.Add(new InventoryModuleBase<T>.DisplayItem(null, -1));
                a_results.Add(new InventoryModuleBase<T>.DisplayItem(value, -1));
            }
            self.Source.PopulateDisplayItems(self, ref a_results);
        }

        [Restores(IC, "IsEquipped")]
        public static bool Component_IsEquipped<T>(ref InventoryModuleBase<T>.Component self, int a_guid, IManageItem a_item)
                where T : ScriptableObjectWithGUID, IInventoryItem {
            if (a_item is InventoryModuleBase<T>.DisplayItem displayItem) {
                T value = displayItem.Value;
                return UEquals(InventoryModuleBase<T>.Component.__f_m_slots(ref self)[a_guid], value);
            }
            throw new Exception(string.Format("Invalid type, got {0}, expected {1}", a_item.GetType(), typeof(InventoryModuleBase<T>.DisplayItem)));
        }

        // Native inlines Source.OnItemSwapped (input storage lookup, DumpInvalidStorage, OnItemSwappedInternal).
        [Restores(IC, "EquipItem")]
        public static void Component_EquipItem<T>(ref InventoryModuleBase<T>.Component self, int a_guid, int a_agentId, T a_item)
                where T : ScriptableObjectWithGUID, IInventoryItem {
            T oldValue = InventoryModuleBase<T>.Component.__f_m_slots(ref self)[a_guid];
            if (UEquals(oldValue, a_item)) return;
            InventoryModuleBase<T>.Component.__f_m_slots(ref self)[a_guid] = a_item;
            self.Source.OnItemSwapped(self, a_agentId, a_guid, oldValue, a_item);
        }

        [Restores(IC, "GetEquippedLabel")]
        public static LocalizedString Component_GetEquippedLabel<T>(ref InventoryModuleBase<T>.Component self, int a_guid)
                where T : ScriptableObjectWithGUID, IInventoryItem {
            if (!self.IsSlotManaged(a_guid)) return LocalizedString.Empty;
            return InventoryModuleBase<T>.Component.__f_m_slots(ref self)[a_guid].DisplayName;
        }

        [Restores(IC, "GetEquippedSubLabel")]
        public static LocalizedString Component_GetEquippedSubLabel<T>(ref InventoryModuleBase<T>.Component self, int a_guid)
                where T : ScriptableObjectWithGUID, IInventoryItem {
            if (!self.IsSlotManaged(a_guid)) return LocalizedString.Empty;
            var source = self.Source;
            return source.GetEquippedSubLabel(InventoryModuleBase<T>.Component.__f_m_slots(ref self)[a_guid]);
        }

        [Restores(IC, "GetSlotHeaderLabel")]
        public static LocalizedString Component_GetSlotHeaderLabel<T>(ref InventoryModuleBase<T>.Component self, int a_guid)
                where T : ScriptableObjectWithGUID, IInventoryItem => self.Source.GetHeaderLabel(a_guid);

        [Restores(IC, "get_ManagedSlots")]
        public static Dictionary<int, T> Component_GetManagedSlots<T>(ref InventoryModuleBase<T>.Component self)
                where T : ScriptableObjectWithGUID, IInventoryItem => InventoryModuleBase<T>.Component.__f_m_slots(ref self);

        [Restores(IC, "set_ManagedSlots")]
        public static void Component_SetManagedSlots<T>(ref InventoryModuleBase<T>.Component self, Dictionary<int, T> value)
                where T : ScriptableObjectWithGUID, IInventoryItem => InventoryModuleBase<T>.Component.__f_m_slots(ref self) = value;

        [Restores(IC, "AddOrder")]
        public static void Component_AddOrder<T>(ref InventoryModuleBase<T>.Component self, int a_agentId, IntRange a_costRange)
                where T : ScriptableObjectWithGUID, IInventoryItem => self.Orders.Add(a_agentId, new RecipeOrder(a_agentId, a_costRange));

        [Restores(IC, "IsInput")]
        public static bool Component_IsInput<T>(ref InventoryModuleBase<T>.Component self, ItemActorType a_item)
                where T : ScriptableObjectWithGUID, IInventoryItem {
            foreach (var slot in InventoryModuleBase<T>.Component.__f_m_slots(ref self)) {
                if (!self.IsSlotManaged(slot.Key)) continue;
                if (self.Source.IsInput(slot.Value, a_item)) return true;
            }
            return false;
        }

        [Restores(IC, "IsOutput")]
        public static bool Component_IsOutput<T>(ref InventoryModuleBase<T>.Component self, ItemActorType a_item)
                where T : ScriptableObjectWithGUID, IInventoryItem {
            foreach (var slot in InventoryModuleBase<T>.Component.__f_m_slots(ref self)) {
                if (!self.IsSlotManaged(slot.Key)) continue;
                if (self.Source.IsOutput(slot.Value, a_item)) return true;
            }
            return false;
        }

        // Caches the input storage actor id in the component (0 while the storage does not exist).
        [Restores(IC, "UpdateInputStorageActorId")]
        public static int Component_UpdateInputStorageActorId<T>(ref InventoryModuleBase<T>.Component self)
                where T : ScriptableObjectWithGUID, IInventoryItem {
            if (self.StorageInCache > 0) return self.StorageInCache;
            Actor storage = self.Source.GetInputStorage(self.ActorId);
            if (storage == null) return 0;
            self.StorageInCache = Actor.__f_m_id(storage);
            self.Commit(true);
            return Actor.__f_m_id(storage);
        }

        [Restores(IC, "UpdateOutputStorageActorId")]
        public static int Component_UpdateOutputStorageActorId<T>(ref InventoryModuleBase<T>.Component self)
                where T : ScriptableObjectWithGUID, IInventoryItem {
            if (self.StorageOutCache > 0) return self.StorageOutCache;
            Actor storage = self.Source.GetOutputStorage(self.ActorId);
            if (storage == null) return 0;
            self.StorageOutCache = Actor.__f_m_id(storage);
            self.Commit(true);
            return Actor.__f_m_id(storage);
        }

        // True unless the input storage refuses the item because of its item restrictions (a full storage still counts).
        [Restores(IC, "IsValidInput")]
        public static bool Component_IsValidInput<T>(ref InventoryModuleBase<T>.Component self, ItemActorType a_itemActorType)
                where T : ScriptableObjectWithGUID, IInventoryItem {
            Actor storage = self.GetInputStorage();
            if (!StorageModule.Component.Components.TryGet(Actor.__f_m_id(storage), out var storageC)) return false;
            if (storageC.CanAdd(a_itemActorType, out var reason, false)) return true;
            return reason != StorageModule.Component.EAddStatus.RestrictedItems;
        }

        [Restores(IC, "GetAllowedItems")]
        public static bool Component_GetAllowedItems<T>(ref InventoryModuleBase<T>.Component self, InventoryModuleBase<T>.Component a_component,
                StorageModule.EStorageType a_sourceStorageType, ref List<ItemActorType> a_items, out bool a_allowAnything)
                where T : ScriptableObjectWithGUID, IInventoryItem {
            self.Source.GetAllowedItems(a_component, a_sourceStorageType, a_items, out a_allowAnything);
            return a_items.Count > 0;
        }

        [Restores(IC, "GetOutputs")]
        public static bool Component_GetOutputs<T>(ref InventoryModuleBase<T>.Component self, ref List<ActorType> a_items, bool a_unique)
                where T : ScriptableObjectWithGUID, IInventoryItem {
            self.Source.GetOutputs(self, ref a_items, a_unique);
            return a_items.Count > 0;
        }

        // Drops every stored item the inventory's inputs no longer allow (newest first).
        [Restores(IC, "DumpInvalidStorage")]
        public static void Component_DumpInvalidStorage<T>(ref InventoryModuleBase<T>.Component self, InventoryModuleBase<T>.Component a_component,
                Actor a_storageActor) where T : ScriptableObjectWithGUID, IInventoryItem {
            var storageC = StorageModule.Component.Components.Get(Actor.__f_m_id(a_storageActor));
            ActorItemStorage stored = storageC.StoredItems;
            if (stored.Count == 0) return;
            var allowed = new List<ItemActorType>();
            a_component.Source.GetAllowedItems(a_component, StorageModule.EStorageType.Inventory_Input, allowed, out bool allowAnything);
            if (allowAnything) return;
            for (int i = stored.Count - 1; i >= 0; i--) {
                int itemId = stored.Get(i);
                var itemType = SingletonManager<ActorManager>.Instance.GetActorType(itemId) as ItemActorType;
                if (allowed.Contains(itemType)) continue;
                StorageModule.Component.DropItem(Actor.__f_m_id(a_storageActor), itemId, true);
            }
        }

        // ================= InventoryModuleBase<T>.DisplayItem =================

        [Restores(DI, ".ctor")]
        public static void DisplayItem_Ctor<T>(ref InventoryModuleBase<T>.DisplayItem self, T a_value, int a_quantity)
                where T : ScriptableObjectWithGUID, IInventoryItem {
            InventoryModuleBase<T>.DisplayItem.__bf_Value(ref self) = a_value;
            InventoryModuleBase<T>.DisplayItem.__bf_Quantity(ref self) = a_quantity;
        }

        [Restores(DI, "get_DisplayName")]
        public static LocalizedString DisplayItem_DisplayName<T>(ref InventoryModuleBase<T>.DisplayItem self)
                where T : ScriptableObjectWithGUID, IInventoryItem {
            T value = InventoryModuleBase<T>.DisplayItem.__bf_Value(ref self);
            return UAlive(value) ? InventoryModuleBase<T>.DisplayItem.__bf_Value(ref self).DisplayName : LocalizedString.Empty;
        }

        [Restores(DI, "get_Icon")]
        public static AssetReferenceSprite DisplayItem_Icon<T>(ref InventoryModuleBase<T>.DisplayItem self)
                where T : ScriptableObjectWithGUID, IInventoryItem {
            T value = InventoryModuleBase<T>.DisplayItem.__bf_Value(ref self);
            return UAlive(value) ? InventoryModuleBase<T>.DisplayItem.__bf_Value(ref self).Icon : null;
        }

        [Restores(DI, "get_IsEmpty")]
        public static bool DisplayItem_IsEmpty<T>(ref InventoryModuleBase<T>.DisplayItem self)
                where T : ScriptableObjectWithGUID, IInventoryItem => !UAlive(InventoryModuleBase<T>.DisplayItem.__bf_Value(ref self));

        // Sends the equip command of the inventory kind (recipe / item).
        [Restores(DI, "EquipItem")]
        public static void DisplayItem_EquipItem<T>(ref InventoryModuleBase<T>.DisplayItem self, int a_target, int a_slotId, int a_agentId)
                where T : ScriptableObjectWithGUID, IInventoryItem {
            if (typeof(T) == typeof(Recipe)) {
                CMD_EquipManagedItem_Recipe.Run(a_target, a_slotId, a_agentId, (object)InventoryModuleBase<T>.DisplayItem.__bf_Value(ref self) as Recipe);
            } else if (typeof(T) == typeof(ItemActorType)) {
                CMD_EquipManagedItem_Item.Run(a_target, a_slotId, a_agentId, (object)InventoryModuleBase<T>.DisplayItem.__bf_Value(ref self) as ItemActorType);
            } else {
                Debug.LogException(new Exception(string.Format("Unknown Inventory Type: {0}", typeof(T))));
            }
        }
    }

    // ManagedOutputModule.Component, ItemActorType and its subclasses, VariableItemActorType.
    public static class RestoredInventoryBaseItems {
        const string MOC = "Core.Actors.Managed.ManagedOutputModule/Component";
        const string IAT = "Core.Actors.Types.ItemActorType";
        const string CAT = "Core.Actors.Types.ClothingItemActorType";
        const string GAT = "Core.Actors.Types.GarbageItemActorType";
        const string INJ = "Core.Actors.Modules.IActionsModuleInjector.";

        // ================= ManagedOutputModule.Component =================

        // Inlined SerializationExtensions.AddChildSerialize<OutputSO.OutputData>(serializer, 15, ref Data).
        [Restores(MOC, "SerializeChild")]
        public static void ManagedOutput_SerializeChild(ref ManagedOutputModule.Component self, Serializer a_serializer) =>
            a_serializer.AddChildSerialize(15, ref self.Data);

        // "Off" when the output data disables at zero and the current output value is zero.
        [Restores(MOC, "get_IsDisabled")]
        public static bool ManagedOutput_IsDisabled(ref ManagedOutputModule.Component self) {
            OutputSO output = self.Source.OutputData;
            if (!output.DisableAtZero) return false;
            return output.GetValue(self.ActorId, ref self.Data) == 0;
        }

        [Restores(MOC, "GetValue")]
        public static TValue ManagedOutput_GetValue<TValue>(ref ManagedOutputModule.Component self, string a_command, TValue a_default) => a_default;

        // ================= ItemActorType =================

        [Restores(IAT, ".ctor")]
        public static void ItemActorType_Ctor(ItemActorType self) {
            self.ItemTags = new List<Core.Items.ItemTag>();
            self.PurchaseCost = 5;
            ItemActorType.__bf_ShouldInjectActions(self) = true;
            // ActorType field initialisers (the placeholder base constructor does not run them).
            self.m_showInCollections = true;
            self.m_radiositySingleHeight = -1f;
            self.VisPriority = (ActorType.VisiblityPriority)1;
        }

        // Items leave garbage only once the story flag is on; then the per-item opt-out decides.
        [Restores(IAT, "get_DontGenerateGarbage")]
        public static bool ItemActorType_DontGenerateGarbage(ItemActorType self) {
            var story = StoryManager.Instance;
            var flags = GlobalVars_Flags.Instance;
            if (story.IsFlagActive(flags.GenerateGarbageFlag)) return self.GenerateNoGarbage;
            return true;
        }

        [Restores(IAT, "get_Pivot")]
        public static Vector2 ItemActorType_Pivot(ItemActorType self) => Vector2.zero;

        [Restores(IAT, INJ + "ShouldInjectActions")]
        public static bool ItemActorType_InjectorShouldInjectActions(ItemActorType self, Actor a_actor) => self.ShouldInjectActions;

        // A fresh ActionsModule holding the global pick-up action.
        [Restores(IAT, INJ + "InitialiseActionsComponent")]
        public static ActionsModule.Component ItemActorType_InitialiseActionsComponent(ItemActorType self) {
            if (!GlobalVariableManager.TryGet<GlobalVars_Logic>(out var logic))
                throw new Exception("Unable to find logic vars");
            var module = new ActionsModule();
            module.SetAction(logic.PickUpAction);
            return new ActionsModule.Component { Source = module };
        }

        // The export gave the item types an explicit (empty) copy of the interface default method; native has none,
        // so the default implementation applies (same forward as StorageModule in RestoredModulesCore).
        [Restores(IAT, INJ + "TryAddActionsComponent")]
        public static void ItemActorType_TryAddActionsComponent(ItemActorType self, Actor a_actor) =>
            RestoredModulesCore.TryAddActionsComponentImpl(self, a_actor);

        [Restores(CAT, INJ + "TryAddActionsComponent")]
        public static void ClothingItemActorType_TryAddActionsComponent(ClothingItemActorType self, Actor a_actor) =>
            RestoredModulesCore.TryAddActionsComponentImpl(self, a_actor);

        [Restores(GAT, INJ + "TryAddActionsComponent")]
        public static void GarbageItemActorType_TryAddActionsComponent(GarbageItemActorType self, Actor a_actor) =>
            RestoredModulesCore.TryAddActionsComponentImpl(self, a_actor);

        // The item's own (post) consume action, with the player override for agents 1..4; when the item has none, the
        // one of its item category (ActorCategoryCollection_Items.Data.GetConsumeAction, inlined natively).
        [Restores(IAT, "GetConsumeAction")]
        public static VariableGroupSO ItemActorType_GetConsumeAction(ItemActorType self, int a_agentId, bool a_isPost) {
            bool resolved = self.ItemCategory.TryResolve(out var category);
            bool isPlayer = a_agentId >= 1 && a_agentId <= 4;
            VariableGroupSO action;
            if (!a_isPost) {
                action = self.ConsumeAction;
                if (isPlayer && self.PlayerOverrideConsumeAction.Override)
                    action = OverrideValue<VariableGroupSO>.__f_m_value(ref self.PlayerOverrideConsumeAction);
                if (resolved && action == null) {
                    action = ActorCategoryCollection_Items.Data.__f_ConsumeAction(category);
                    if (isPlayer && ActorCategoryCollection_Items.Data.__f_PlayerOverrideConsumeAction(category).Override)
                        action = OverrideValue<VariableGroupSO>.__f_m_value(ref ActorCategoryCollection_Items.Data.__f_PlayerOverrideConsumeAction(category));
                }
            } else {
                action = self.PostConsumeAction;
                if (isPlayer && self.PlayerOverridePostConsumeAction.Override)
                    action = OverrideValue<VariableGroupSO>.__f_m_value(ref self.PlayerOverridePostConsumeAction);
                if (resolved && action == null) {
                    action = ActorCategoryCollection_Items.Data.__f_PostConsumeAction(category);
                    if (isPlayer && ActorCategoryCollection_Items.Data.__f_PlayerOverridePostConsumeAction(category).Override)
                        action = OverrideValue<VariableGroupSO>.__f_m_value(ref ActorCategoryCollection_Items.Data.__f_PlayerOverridePostConsumeAction(category));
                }
            }
            return action;
        }

        // Empty natively (single ret).
        [Restores(IAT, "LoadInternal")]
        public static void ItemActorType_LoadInternal(ItemActorType self, int a_actorId, Dictionary<Type, int> a_componentMap) { }

        // New item actor at the source actor's position (shifted by the source type's pivot) with the source's rotation.
        // The creation sequence is the inlined generic actor creation (same steps as ActorManager.CreateNewActor).
        [Restores(IAT, "CreateInstance")]
        public static Actor ItemActorType_CreateInstance(ItemActorType a_type, int a_sourceActor) {
            var positionC = PositionModule.Component.Components.Get(a_sourceActor);
            var rotationC = RotationModule.Component.Components.Get(a_sourceActor);
            var position = PositionModule.Component.__f_m_levelPosition(ref positionC);
            if (SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_sourceActor, out Actor source)) {
                Vector2 pivot = Actor.__f_m_actorType(source).Pivot;
                position.Set(position.Position + new Vector3(pivot.x, 0f, pivot.y));
            }

            var manager = SingletonManager<ActorManager>.Instance;
            string name = a_type.m_threadSafeName;
            int id = manager.GetNextFreeId();
            a_type.BeforeCreateInternal(position, false, 0);
            var actor = new Actor(name, id);
            manager.AddActor(actor);
            manager.RegisterActorType(a_type, actor);
            actor.Init(a_type, -1, null);
            PositionModule.Component.SetPosition(Actor.__f_m_id(actor), position, false, false, false);
            actor.OnCreated(true, true);
            Actor.__f_m_actorType(actor).InitChildren(actor, false, false, 0);
            manager.OnActorCreated?.Invoke(actor);
            RotationModule.Component.SetRotation(Actor.__f_m_id(actor), rotationC.Rotation);
            return actor;
        }

        [Restores(IAT, "FluxTransfer")]
        public static void ItemActorType_FluxTransfer(int a_target, int a_from, int a_to) => FluxOp_ItemLaunch.From(a_target, a_from, a_to, true);

        // Item priority traits first; clothing must be wearable; other items need a bag slot when their category says so.
        [Restores(IAT, "CanConsume")]
        public static bool ItemActorType_CanConsume(int a_agent, ItemActorType a_itemType) {
            if (!Trait_ItemPriority.CanAcceptItem(a_agent, a_itemType)) return false;
            if (a_itemType is ClothingItemActorType clothing) {
                if (!ClothingModule.Component.Components.TryGet(a_agent, out var clothingC)) return false;
                return clothingC.CanWear(clothing);
            }
            if (!a_itemType.ItemCategory.TryResolve(out var category)) return false;
            if (!category.RequiresBag) return true;
            return BagModule.Component.CanStore(a_agent, -1);
        }

        // ================= ClothingItemActorType / GarbageItemActorType =================

        // Only the base constructor call natively (ItemActorType_Ctor runs through the placeholder chain).
        [Restores(CAT, ".ctor")]
        public static void ClothingItemActorType_Ctor(ClothingItemActorType self) { }

        [Restores(CAT, "get_Pivot")]
        public static Vector2 ClothingItemActorType_Pivot(ClothingItemActorType self) => Vector2.zero;

        [Restores(CAT, "GiveSouvenir")]
        public static void ClothingItemActorType_GiveSouvenir(ClothingItemActorType self, int a_actor) => ClothingModule.Component.Wear(a_actor, self);

        [Restores(CAT, "CanGive")]
        public static bool ClothingItemActorType_CanGive(ClothingItemActorType self, int a_actor) {
            if (!ClothingModule.Component.Components.TryGet(a_actor, out var clothingC)) return false;
            return clothingC.CanWear(self);
        }

        [Restores(GAT, ".ctor")]
        public static void GarbageItemActorType_Ctor(GarbageItemActorType self) { }

        [Restores(GAT, "get_ShouldInjectActions")]
        public static bool GarbageItemActorType_ShouldInjectActions(GarbageItemActorType self) => false;

        [Restores(GAT, "get_Pivot")]
        public static Vector2 GarbageItemActorType_Pivot(GarbageItemActorType self) => Vector2.zero;

        // ================= VariableItemActorType =================

        [Restores("Core.GameLogic.Variables.Types.VariableItemActorType", "GetExposed")]
        public static ExposedVariable VariableItemActorType_GetExposed(VariableItemActorType self) {
            var exposed = new VariableItemActorType.Exposed();
            ExposedVariable.__f_m_guid(exposed) = Variable.__f_m_guid(self);
            ExposedVariable<ItemActorType>.__f_m_value(exposed) = Variable<ItemActorType>.__f_m_value(self);
            return exposed;
        }

        // Only the base (Variable) constructor call natively.
        [Restores("Core.GameLogic.Variables.Types.VariableItemActorType", ".ctor")]
        public static void VariableItemActorType_Ctor(VariableItemActorType self) { }

        // ================= GlobalVars_Flags (leaf outside the area, needed by DontGenerateGarbage) =================

        [Restores("Core.Actors.Actions.GlobalVars_Flags", "get_Instance")]
        public static GlobalVars_Flags GlobalVars_Flags_Instance() {
            if (GlobalVars_Flags.s_instance == null) GlobalVars_Flags.s_instance = GlobalVariableManager.Get<GlobalVars_Flags>();
            return GlobalVars_Flags.s_instance;
        }
    }
}
