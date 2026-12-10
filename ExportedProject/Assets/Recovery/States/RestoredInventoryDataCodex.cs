using System.Collections.Generic;
using Core.Common;
using Core.GameData.Data;
using Core.Items;
using Core.Serialization;
using Core.Utils;

namespace GGT.Recovery.States {
    // GameData_Inventory`1.txt, Entry.txt and ItemStorage`1.txt in native-analysis/IsilDump/DWC.Core.
    // Inventory data only: no network discovery, actor workflow, UI or production behavior.
    public static class RestoredInventoryDataCodex {
        const string G = "Core.GameData.Data.GameData_Inventory`1";
        const string E = "Core.GameData.Data.GameData_Inventory`1/Entry";
        const string S = "Core.Items.ItemStorage`1";

        [Restores(G, ".ctor")]
        public static void Construct<T>(GameData_Inventory<T> self) where T : ScriptableObjectWithGUID {
            // 0x181754BD0: two independent collections and three callback containers.
            GameData_Inventory<T>.__f_m_blocked(self) = new HashSet<T>();
            GameData_Inventory<T>.__f_m_entries(self) = new Dictionary<UID, GameData_Inventory<T>.Entry>();
            self.OnDiscovered = new Callback<T>();
            self.OnAdded = new Callback<T, int>();
            self.OnRemoved = new Callback<T>();
        }
        [Restores(G, "get_Discovered")]
        public static int Discovered<T>(GameData_Inventory<T> self) where T : ScriptableObjectWithGUID =>
            GameData_Inventory<T>.__f_m_entries(self).Count;

        [Restores(G, "TryCreateEntry")]
        public static bool TryCreate<T>(GameData_Inventory<T> self, T a_object, out GameData_Inventory<T>.Entry a_entry) where T : ScriptableObjectWithGUID {
            // 0x181751B50: existing entry is returned unchanged even when the method returns false.
            var entries = GameData_Inventory<T>.__f_m_entries(self);
            if (entries.TryGetValue(a_object.GUID, out a_entry)) return false;
            a_entry = new GameData_Inventory<T>.Entry { ID = a_object.GUID };
            entries[a_object.GUID] = a_entry;
            return true;
        }
        [Restores(G, "SetSerializedValue")]
        public static void SetSerialized<T>(GameData_Inventory<T> self, T a_object, int a_quantity) where T : ScriptableObjectWithGUID {
            // 0x1817521C0 explicitly tests Unity object validity, unlike AddNonSerialized/TryCreateEntry.
            if (!a_object || GameData_Inventory<T>.__f_m_blocked(self).Contains(a_object)) return;
            self.TryCreateEntry(a_object, out var entry);
            entry.SerializedQuantity = a_quantity;
            GameData_Inventory<T>.__f_m_entries(self)[a_object.GUID] = entry;
        }
        [Restores(G, "AddNonSerialized")]
        public static void AddNonSerialized<T>(GameData_Inventory<T> self, T a_object, int a_amount) where T : ScriptableObjectWithGUID {
            if (GameData_Inventory<T>.__f_m_blocked(self).Contains(a_object)) return;
            self.TryCreateEntry(a_object, out var entry);
            entry.AddNonSerialized(a_amount);
            GameData_Inventory<T>.__f_m_entries(self)[a_object.GUID] = entry;
        }
        [Restores(G, "Remove")]
        public static void Remove<T>(GameData_Inventory<T> self, bool a_serialized, T a_object, int a_amount) where T : ScriptableObjectWithGUID {
            // 0x1817526B0: missing entry is a no-op; retained zero/negative entries still count as discovered.
            // The notification fires for an existing entry even when infinite nonserialized stock is unchanged.
            var entries = GameData_Inventory<T>.__f_m_entries(self);
            if (!entries.TryGetValue(a_object.GUID, out var entry)) return;
            entry.Remove(a_serialized, a_amount);
            entries[a_object.GUID] = entry;
            self.OnRemoved?.Invoke(a_object);
        }
        [Restores(G, "RemoveEntry")]
        public static void RemoveEntry<T>(GameData_Inventory<T> self, T a_object) where T : ScriptableObjectWithGUID =>
            GameData_Inventory<T>.__f_m_entries(self).Remove(a_object.GUID);
        [Restores(G, "AddBlockedEntry")]
        public static void AddBlocked<T>(GameData_Inventory<T> self, T a_item) where T : ScriptableObjectWithGUID =>
            GameData_Inventory<T>.__f_m_blocked(self).Add(a_item);
        [Restores(G, "IsBlockedEntry")]
        public static bool IsBlocked<T>(GameData_Inventory<T> self, T a_item) where T : ScriptableObjectWithGUID =>
            GameData_Inventory<T>.__f_m_blocked(self).Contains(a_item);
        [Restores(G, "HasAny")]
        public static bool HasAny<T>(GameData_Inventory<T> self, T a_object) where T : ScriptableObjectWithGUID {
            bool found = GameData_Inventory<T>.__f_m_entries(self).TryGetValue(a_object.GUID, out var entry);
            return (found && entry.IsInfinite) || entry.Count > 0;
        }
        [Restores(G, "IsDiscovered")]
        public static bool IsDiscovered<T>(GameData_Inventory<T> self, T a_object) where T : ScriptableObjectWithGUID => self.IsDiscovered(a_object.GUID);
        [Restores(G, "IsDiscovered")]
        public static bool IsDiscovered<T>(GameData_Inventory<T> self, UID a_guid) where T : ScriptableObjectWithGUID =>
            GameData_Inventory<T>.__f_m_entries(self).TryGetValue(a_guid, out _);
        [Restores(G, "GetCount")]
        public static int GetCount<T>(GameData_Inventory<T> self, T a_object) where T : ScriptableObjectWithGUID => self.GetCount(a_object.GUID);
        [Restores(G, "GetCount")]
        public static int GetCount<T>(GameData_Inventory<T> self, UID a_guid) where T : ScriptableObjectWithGUID =>
            GameData_Inventory<T>.__f_m_entries(self).TryGetValue(a_guid, out var entry) ? entry.Count : 0;
        [Restores(G, "GetAvailable")]
        public static IEnumerable<UID> Available<T>(GameData_Inventory<T> self, bool a_hideIfZero) where T : ScriptableObjectWithGUID {
            // Original GetAvailable state machine: defer dictionary access until MoveNext;
            // hide ONLY exactly zero. Infinite (-1) and negative quantities remain in the enumeration.
            foreach (var pair in GameData_Inventory<T>.__f_m_entries(self))
                if (!a_hideIfZero || pair.Value.Count != 0) yield return pair.Key;
        }

        [Restores(E, "Serialize")]
        public static void EntrySerialize<T>(ref GameData_Inventory<T>.Entry self, Serializer a_serializer) where T : ScriptableObjectWithGUID =>
            a_serializer.SerializeStruct(ref self);
        [Restores(E, "SerializeChild")]
        public static void EntrySerializeChild<T>(ref GameData_Inventory<T>.Entry self, Serializer a_serializer) where T : ScriptableObjectWithGUID {
            // 0x182760E20: UID, old seen flag, serialized quantity only, all introduced at version 14.
            // NonSerializedCapacity is deliberately not part of the persisted payload.
            self.ID.AddSerialize(a_serializer, 14);
            a_serializer.AddBool(14, ref self.Seen_old, false);
            a_serializer.AddInt(14, ref self.SerializedQuantity, 0);
        }

        [Restores(S, "Clone")]
        public static void Clone<T>(ItemStorage<T> self, ItemStorage<T> a_clone, bool a_clear) {
            // 0x1818570A0..0x181857889: clone INTO destination, retaining its collection identity when allocated.
            var sourceItems = ItemStorage<T>.__f_m_items(self);
            var sourceTallies = ItemStorage<T>.__f_m_actorTypeTallies(self);
            var items = ItemStorage<T>.__f_m_items(a_clone);
            if (items != null) {
                items.Clear();
                var tallies = ItemStorage<T>.__f_m_actorTypeTallies(a_clone);
                tallies.Clear();
                if (!a_clear) {
                    foreach (var item in sourceItems) items.Add(item);
                    foreach (var pair in sourceTallies) tallies.Add(pair.Key, pair.Value);
                }
            } else if (a_clear) {
                ItemStorage<T>.__f_m_items(a_clone) = new List<ItemStorage<T>.Item>();
                ItemStorage<T>.__f_m_actorTypeTallies(a_clone) = new Dictionary<T, int>();
            } else {
                ItemStorage<T>.__f_m_items(a_clone) = new List<ItemStorage<T>.Item>(sourceItems);
                // Native calls DictionaryExtensions.Clone(source, destination) and discards its return.
                // It merges into an existing dictionary; a newly allocated fallback is not assigned back.
                var tallies = ItemStorage<T>.__f_m_actorTypeTallies(a_clone) ?? new Dictionary<T, int>();
                foreach (var pair in sourceTallies) tallies[pair.Key] = pair.Value;
            }
            ItemStorage<T>.__f_m_size(a_clone) = ItemStorage<T>.__f_m_size(self);
            ItemStorage<T>.__f_m_availableStorage(a_clone) = a_clear ? self.Area : self.AvailableStorage;
            ItemStorage<T>.__bf_Centre(a_clone) = self.Centre;
            ItemStorage<T>.__bf_Area(a_clone) = self.Area;
            ItemStorage<T>.__f_m_maxQuantity(a_clone) = ItemStorage<T>.__f_m_maxQuantity(self);
        }
    }
}
