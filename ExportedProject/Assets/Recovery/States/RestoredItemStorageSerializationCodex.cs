using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Items;
using Core.Managers;
using Core.Serialization;
using Core.Utils;
using UnityEngine;
namespace GGT.Recovery.States {
    public static class RestoredItemStorageSerializationCodex {
        const string S = "Core.Items.ItemStorage`1";
        const string E = "Core.Utils.StructEnumerable`2";
        const string R = "Core.Utils.StructEnumerator`2";
        const string Z = "Core.Serialization.Serializer";
        [Restores(E, ".ctor")]
        public static void EnumerableCtor<K,T>(ref StructEnumerable<K,T> self, List<T> mPool) where T : IStructEnumerable<K> =>
            StructEnumerable<K,T>.__f_m_pool(ref self) = mPool;
        [Restores(E, "GetEnumerator")]
        public static StructEnumerator<K,T> GetEnumerator<K,T>(ref StructEnumerable<K,T> self) where T : IStructEnumerable<K> =>
            new StructEnumerator<K,T>(StructEnumerable<K,T>.__f_m_pool(ref self));
        [Restores(R, ".ctor")]
        public static void EnumeratorCtor<K,T>(ref StructEnumerator<K,T> self, List<T> a_pool) where T : IStructEnumerable<K> {
            StructEnumerator<K,T>.__f_m_pool(ref self) = a_pool;
            StructEnumerator<K,T>.__f_m_index(ref self) = 0;
        }
        [Restores(R, "get_Current")]
        public static K Current<K,T>(ref StructEnumerator<K,T> self) where T : IStructEnumerable<K> {
            var pool = StructEnumerator<K,T>.__f_m_pool(ref self);
            int index = StructEnumerator<K,T>.__f_m_index(ref self);
            if (pool == null || index == 0) throw new InvalidOperationException();
            return pool[index - 1].GetValue();
        }
        [Restores(R, "MoveNext")]
        public static bool MoveNext<K,T>(ref StructEnumerator<K,T> self) where T : IStructEnumerable<K> {
            ref int index = ref StructEnumerator<K,T>.__f_m_index(ref self);
            index = unchecked(index + 1);
            var pool = StructEnumerator<K,T>.__f_m_pool(ref self);
            return pool != null && pool.Count >= index;
        }
        [Restores(R, "Reset")]
        public static void Reset<K,T>(ref StructEnumerator<K,T> self) where T : IStructEnumerable<K> => StructEnumerator<K,T>.__f_m_index(ref self) = 0;
        [Restores(S, "get_Values")]
        public static StructEnumerable<int,ItemStorage<T>.Item> Values<T>(ItemStorage<T> self) => new StructEnumerable<int,ItemStorage<T>.Item>(self.Items);
        [Restores(S, "Serialize")]
        public static void Serialize<T>(ItemStorage<T> self, Serializer a_serializer) => a_serializer.SerializeClass(self);
        [Restores(S, "SerializeChild")]
        public static void SerializeChild<T>(ItemStorage<T> self, Serializer a_serializer) {
            a_serializer.AddVec3Int(14, ref ItemStorage<T>.__f_m_size(self), default);
            a_serializer.AddList(14, ref ItemStorage<T>.__f_m_items(self),
                a_serializer.IsReading ? new List<ItemStorage<T>.Item>() : null, ReadItem<T>, WriteItem<T>);
            if (!a_serializer.IsReading) return;
            var tally = ItemStorage<T>.__f_m_actorTypeTallies(self);
            tally.Clear();
            foreach (var item in self.Items) {
                T key = self.GetQuantityKey(item.Value);
                if ((object)key != null) { tally.TryGetValue(key, out int count); tally[key] = unchecked(count + 1); }
            }
            for (int i = 0; i < self.Items.Count; i++) {
                var item = self.Items[i];
                var manager = SingletonManager<ActorManager>.Instance;
                if (manager) item.ActorType = manager.GetActorType(item.Value);
                if (item.ActorType) item.Name = item.ActorType.Name;
                self.Items[i] = item;
            }
            self.RefreshArea();
        }
        static ItemStorage<T>.Item ReadItem<T>(Serializer read) {
            ItemStorage<T>.Item item = default;
            read.AddInt(14, ref item.Value, 0);
            read.AddVec3Int(14, ref item.Size, default);
            read.RemoveVec3Int(14, 28);
            read.RemoveBool(14, 28);
            return item;
        }
        static void WriteItem<T>(ItemStorage<T>.Item item, Serializer write) {
            write.AddInt(14, ref item.Value, 0);
            write.AddVec3Int(14, ref item.Size, default);
        }
        [Restores(Z, "AddVec3Int")]
        public static void AddVec3Int(Serializer self, int addedVersion, ref Vector3Int value, Vector3Int defaultValue) {
            int x = value.x, y = value.y, z = value.z;
            self.AddInt(addedVersion, ref x, defaultValue.x);
            self.AddInt(addedVersion, ref y, defaultValue.y);
            self.AddInt(addedVersion, ref z, defaultValue.z);
            value = new Vector3Int(x, y, z);
        }
        [Restores(Z, "RemoveVec3Int")]
        public static void RemoveVec3Int(Serializer self, int addedVersion, int removedVersion) {
            self.RemoveInt(addedVersion, removedVersion);
            self.RemoveInt(addedVersion, removedVersion);
            self.RemoveInt(addedVersion, removedVersion);
        }
        [Restores(Z, "AddList")]
        public static void AddList<T>(Serializer self, int addedVersion, ref List<T> value, List<T> defaultValue,
            Func<Serializer,T> readValueT, Action<T,Serializer> writeValueT) {
            if (self.IsReading) self.AddListRead(addedVersion, ref value, defaultValue, readValueT, writeValueT);
            else self.WriteListNullable(value, writeValueT, (item, callback, serializer) => callback(item, serializer));
        }
        [Restores(Z, "AddListRead")]
        public static void AddListRead<T>(Serializer self, int addedVersion, ref List<T> value, List<T> defaultValue,
            Func<Serializer,T> readValueT, Action<T,Serializer> writeValueT) {
            if (!self.IsReading) self.WriteListNullable(value, writeValueT, (item, callback, serializer) => callback(item, serializer));
            else value = self.Version < addedVersion ? defaultValue : self.ReadListNullableElements(() => readValueT(self));
        }
    }
}
