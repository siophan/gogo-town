using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Types;
using Core.Common;
using Core.GameData.Data;
using Core.Items;
using Core.Managers;
using Core.Managers.Common;
using UnityEngine;

namespace GGT.Recovery.States {
    // Native evidence: Recovery/native-analysis/IsilDump/DWC.Core/Core/Items/ItemStorage`1*.txt,
    // ActorItemStorage.txt and Core/GameData/Data/GameData_Inventory`1_NestedType_Entry.txt.
    // Pure inventory/container operations; persistence, sorting, UI and interaction remain separate.
    public static class RestoredInventoryCodex {
        const string S = "Core.Items.ItemStorage`1";
        const string I = "Core.Items.ItemStorage`1/Item";
        const string A = "Core.Items.ActorItemStorage";
        const string E = "Core.GameData.Data.GameData_Inventory`1/Entry";

        // Entry: native 0x182760C00..0x182760D40. Only NonSerializedCapacity == -1 is infinite.
        // Serialized changes continue while infinite; arithmetic deliberately does not clamp at zero.
        [Restores(E, "get_Count")]
        public static int EntryCount<T>(ref GameData_Inventory<T>.Entry self) where T : ScriptableObjectWithGUID =>
            self.NonSerializedCapacity == -1 ? -1 : unchecked(self.SerializedQuantity + self.NonSerializedCapacity);
        [Restores(E, "get_IsInfinite")]
        public static bool EntryIsInfinite<T>(ref GameData_Inventory<T>.Entry self) where T : ScriptableObjectWithGUID => self.NonSerializedCapacity == -1;
        [Restores(E, "SetInfinite")]
        public static void EntrySetInfinite<T>(ref GameData_Inventory<T>.Entry self) where T : ScriptableObjectWithGUID => self.NonSerializedCapacity = -1;
        [Restores(E, "AddNonSerialized")]
        public static void EntryAddNonSerialized<T>(ref GameData_Inventory<T>.Entry self, int a_amount) where T : ScriptableObjectWithGUID {
            if (self.NonSerializedCapacity != -1) self.NonSerializedCapacity = unchecked(self.NonSerializedCapacity + a_amount);
        }
        [Restores(E, "Add")]
        public static void EntryAdd<T>(ref GameData_Inventory<T>.Entry self, bool a_serialized, int a_amount) where T : ScriptableObjectWithGUID {
            if (a_serialized) self.SerializedQuantity = unchecked(self.SerializedQuantity + a_amount);
            else EntryAddNonSerialized(ref self, a_amount);
        }
        [Restores(E, "Remove")]
        public static void EntryRemove<T>(ref GameData_Inventory<T>.Entry self, bool a_serialized, int a_amount) where T : ScriptableObjectWithGUID {
            if (a_serialized) self.SerializedQuantity = unchecked(self.SerializedQuantity - a_amount);
            else if (self.NonSerializedCapacity != -1) self.NonSerializedCapacity = unchecked(self.NonSerializedCapacity - a_amount);
        }

        // Native 0x181856CB0..0x181856D50. Backing-field Area/Centre accessors already have real IL.
        [Restores(S, "get_Items")]
        public static List<ItemStorage<T>.Item> Items<T>(ItemStorage<T> self) => ItemStorage<T>.__f_m_items(self);
        [Restores(S, "get_AvailableStorage")]
        public static int Available<T>(ItemStorage<T> self) => AtMax(self) ? 0 : ItemStorage<T>.__f_m_availableStorage(self);
        [Restores(S, "set_AvailableStorage")]
        public static void SetAvailable<T>(ItemStorage<T> self, int value) => ItemStorage<T>.__f_m_availableStorage(self) = value;
        [Restores(S, "get_Count")]
        public static int Count<T>(ItemStorage<T> self) => Items(self)?.Count ?? 0;
        [Restores(S, "get_Size")]
        public static Vector3Int Size<T>(ItemStorage<T> self) => ItemStorage<T>.__f_m_size(self);
        [Restores(S, "get_IsAtMaxQuantity")]
        public static bool AtMax<T>(ItemStorage<T> self) => ItemStorage<T>.__f_m_maxQuantity(self) > 0 && Items(self).Count >= ItemStorage<T>.__f_m_maxQuantity(self);

        // Native constructors allocate independent item/tally containers, then RefreshArea.
        [Restores(S, ".ctor")]
        public static void StorageCtor<T>(ItemStorage<T> self) => StorageCtor(self, Vector3Int.zero, 0);
        [Restores(S, ".ctor")]
        public static void StorageCtor<T>(ItemStorage<T> self, Vector3Int a_size) => StorageCtor(self, a_size, 0);
        [Restores(S, ".ctor")]
        public static void StorageCtor<T>(ItemStorage<T> self, Vector3Int a_size, int a_maxQuantity) {
            ItemStorage<T>.__f_m_items(self) = new List<ItemStorage<T>.Item>();
            ItemStorage<T>.__f_m_actorTypeTallies(self) = new Dictionary<T, int>();
            ItemStorage<T>.__f_m_size(self) = a_size;
            ItemStorage<T>.__f_m_maxQuantity(self) = a_maxQuantity;
            RefreshArea(self);
        }
        [Restores(S, "GetQuantity")]
        public static int Quantity<T>(ItemStorage<T> self, T a_actorType) =>
            ItemStorage<T>.__f_m_actorTypeTallies(self).TryGetValue(a_actorType, out int count) ? count : 0;
        [Restores(S, "GetStoredTypes")]
        public static void StoredTypes<T>(ItemStorage<T> self, ref HashSet<T> a_types) {
            // Native tests != 0 (not > 0) and appends without clearing/allocating the caller's set.
            foreach (var entry in ItemStorage<T>.__f_m_actorTypeTallies(self)) if (entry.Value != 0) a_types.Add(entry.Key);
        }
        [Restores(S, "ChangeSize")]
        public static void ChangeSize<T>(ItemStorage<T> self, Vector3Int a_size) {
            ItemStorage<T>.__f_m_size(self) = a_size;
            RefreshArea(self);
        }
        // Native 0x181858140: zero dimensions are ignored for flat/linear storage, except (0,0,0)
        // which deliberately means unlimited area. Negative inputs retain the native arithmetic.
        [Restores(S, "RefreshArea")]
        public static void RefreshArea<T>(ItemStorage<T> self) {
            Vector3Int size = Size(self);
            int area = unchecked(size.x * size.y * size.z);
            if (area == 0 && (size.x != 0 || size.y != 0 || size.z != 0))
                area = unchecked(System.Math.Max(1, size.x) * System.Math.Max(1, size.y) * System.Math.Max(1, size.z));
            ItemStorage<T>.__bf_Area(self) = area;
            ItemStorage<T>.__bf_Centre(self) = new Vector3(size.x * 0.5f, size.y * 0.5f, size.z * 0.5f);
            Recalculate(self);
        }
        [Restores(S, "GetItemArea")]
        public static int ItemArea<T>(ItemStorage<T> self, Vector3Int a_size) {
            Vector3Int size = Size(self);
            return unchecked((size.x == 0 ? 1 : a_size.x) * (size.y == 0 ? 1 : a_size.y) * (size.z == 0 ? 1 : a_size.z));
        }
        [Restores(S, "Get")]
        public static int Get<T>(ItemStorage<T> self, int a_index) => Items(self)[a_index].Value;
        [Restores(S, "RecalculateAvailableStorage")]
        public static void Recalculate<T>(ItemStorage<T> self) {
            ItemStorage<T>.__f_m_availableStorage(self) = 0;
            int used = 0;
            foreach (var item in Items(self)) used = unchecked(used + ItemArea(self, item.Size));
            ItemStorage<T>.__f_m_availableStorage(self) = unchecked(ItemStorage<T>.__bf_Area(self) - used);
        }
        [Restores(S, "GetLazyEmptyFitCount")]
        public static int EmptyFit<T>(ItemStorage<T> self, Vector3Int a_size) {
            int area = ItemStorage<T>.__bf_Area(self);
            if (area == 0) return -1;
            int required = ItemArea(self, a_size);
            return required > area ? 0 : area / required;
        }
        [Restores(S, "GetCanFitCount")]
        public static int Fit<T>(ItemStorage<T> self, Vector3Int a_size) {
            if (ItemStorage<T>.__bf_Area(self) == 0) return -1;
            if (AtMax(self)) return 0;
            return Available(self) / ItemArea(self, a_size);
        }
        [Restores(S, "CanAdd")]
        public static bool CanAdd<T>(ItemStorage<T> self, Vector3Int a_size) {
            if (ItemStorage<T>.__bf_Area(self) == 0) return true;
            if (AtMax(self)) return false;
            return ItemArea(self, a_size) <= Available(self);
        }
        [Restores(S, "Clear")]
        public static void Clear<T>(ItemStorage<T> self) {
            Items(self).Clear();
            ItemStorage<T>.__f_m_actorTypeTallies(self).Clear();
            Recalculate(self);
        }
        [Restores(S, "Add")]
        public static void Add<T>(ItemStorage<T> self, Vector3Int a_size, int a_data) => TryAdd(self, a_size, a_data);
        // Native 0x1818586F0 checks quantity BEFORE unlimited-area; CanAdd does the reverse.
        // Duplicate actor ids are allowed; Remove below removes only the last match.
        [Restores(S, "TryAdd")]
        public static bool TryAdd<T>(ItemStorage<T> self, Vector3Int a_size, int a_data) {
            if (AtMax(self) || !CanAdd(self, a_size)) return false;
            ItemStorage<T>.Item item = default;
            ItemCtor(ref item, a_data, a_size);
            Items(self).Add(item);
            T key = self.GetQuantityKey(a_data);
            if ((object)key != null) {
                var tallies = ItemStorage<T>.__f_m_actorTypeTallies(self);
                tallies.TryGetValue(key, out int count);
                tallies[key] = unchecked(count + 1);
            }
            Recalculate(self);
            return true;
        }
        [Restores(S, "Remove")]
        public static void Remove<T>(ItemStorage<T> self, int a_data) {
            T key = self.GetQuantityKey(a_data);
            var items = Items(self);
            for (int index = items.Count - 1; index >= 0; index--) {
                if (items[index].Value != a_data) continue;
                items.RemoveAt(index);
                if ((object)key != null) {
                    // DictionaryExtensions.RemoveTally native 0x18111F770: missing is a no-op,
                    // zero/negative remainder removes the key, positive remainder is retained.
                    var tallies = ItemStorage<T>.__f_m_actorTypeTallies(self);
                    if (tallies.TryGetValue(key, out int count)) {
                        count = unchecked(count - 1);
                        if (count > 0) tallies[key] = count;
                        else tallies.Remove(key);
                    }
                }
                Recalculate(self);
                return;
            }
        }
        [Restores(S, "Contains")]
        public static bool Contains<T>(ItemStorage<T> self, int a_data) {
            foreach (var item in Items(self)) if (item.Value == a_data) return true;
            return false;
        }

        // Native 0x181855AA0: resolve optional debug metadata only when ActorManager exists.
        [Restores(I, ".ctor")]
        public static void ItemCtor<T>(ref ItemStorage<T>.Item self, int a_value, Vector3Int a_size) {
            self.Value = a_value;
            self.Size = a_size;
            var manager = SingletonManager<ActorManager>.Instance;
            self.ActorType = manager ? manager.GetActorType(a_value) : null;
            self.Name = self.ActorType ? self.ActorType.m_threadSafeName : null;
        }
        [Restores(I, "GetValue")]
        public static int ItemValue<T>(ref ItemStorage<T>.Item self) => self.Value;
        [Restores(I, "ToString")]
        public static string ItemString<T>(ref ItemStorage<T>.Item self) => self.Value.ToString();

        // ActorItemStorage constructors (0x1809EC2E0..0x1809EC470) delegate to the matching
        // generic base constructor. Helpers also ensure correct overload state if stub base IL chose () .
        [Restores(A, ".ctor")]
        public static void ActorStorageCtor(ActorItemStorage self) => StorageCtor<ItemActorType>(self);
        [Restores(A, ".ctor")]
        public static void ActorStorageCtor(ActorItemStorage self, Vector3Int a_size) => StorageCtor<ItemActorType>(self, a_size);
        [Restores(A, ".ctor")]
        public static void ActorStorageCtor(ActorItemStorage self, Vector3Int a_size, int a_maxQuantity) => StorageCtor<ItemActorType>(self, a_size, a_maxQuantity);
        [Restores(A, "GetQuantityKey")]
        public static ItemActorType ActorQuantityKey(ActorItemStorage self, int a_actorId) {
            var manager = SingletonManager<ActorManager>.Instance;
            return manager ? manager.GetActorType(a_actorId) as ItemActorType : null;
        }
    }
}
