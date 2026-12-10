using System;
using System.Collections.Generic;
using Core.Assets;
using Core.Common;
using Core.Managers;
using Core.Serialization;
using Core.Utils;

namespace GGT.Recovery.States {
    // Native evidence: Serializer.AddList(Func3/Action3), WriteListNullable<object,...>
    // 0x181387EC0 and SerializationExtensions.{AddList,AddSO,ReadSO,WriteSO}.
    public static class RestoredSerializationListsAssetsCodex {
        const string S = "Core.Serialization.Serializer";
        const string E = "Core.Serialization.SerializationExtensions";
        [Restores(S, "WriteListNullable")]
        public static void WriteNullable<T,TCtx>(Serializer self, List<T> a_value, TCtx a_ctx, Action<T,TCtx,Serializer> a_writeValue) {
            if (a_value == null) { self.WriteEncodedInt(-1); return; }
            int count = a_value.Count;
            self.WriteEncodedInt(count);
            for (int i = 0; i < count; i++) {
                T item = a_value[i];
                bool present = typeof(T).IsValueType || (object)item != null;
                self.BinaryWriter.Write(present);
                if (present) a_writeValue(item, a_ctx, self);
            }
        }
        [Restores(S, "AddList")]
        public static void AddList<T>(Serializer self, int addedVersion, ref List<T> value, List<T> defaultValue, Func<Serializer,int,T> readValueT, Action<T,int,Serializer> writeValueT) {
            if (!self.IsReading) { self.WriteListNullable(value, addedVersion, writeValueT); return; }
            if (self.Version < addedVersion) { value = defaultValue; return; }
            int count = self.ReadEncodedInt();
            if (count == -1) { value = null; return; }
            // Native assigns the new collection before decoding elements; partial reads stay visible.
            value = new List<T>(count);
            for (int i = 0; i < count; i++) value.Add(self.BinaryReader.ReadBoolean() ? readValueT(self, addedVersion) : default(T));
        }
        [Restores(E, "AddList")]
        public static void AddUIDList(Serializer a_serializer, int a_addedVersion, ref List<UID> a_list, List<UID> a_defaultValue) {
            a_serializer.AddList(a_addedVersion, ref a_list, a_defaultValue,
                (serializer, version) => { UID value = default; value.AddSerialize(serializer, version); return value; },
                (value, version, serializer) => value.AddSerialize(serializer, version));
        }

        [Restores(E, "AddSO")]
        public static void AddSO<T>(Serializer a_serializer, int a_addedVersion, ref T a_value, T a_defaultValue = null) where T : ScriptableObjectWithGUID {
            if (a_serializer.IsReading) a_value = SerializationExtensions.ReadSO(a_serializer, a_addedVersion, a_defaultValue);
            else SerializationExtensions.WriteSO(a_serializer, a_addedVersion, a_value);
        }
        [Restores(E, "ReadSO")]
        public static T ReadSO<T>(Serializer a_serializer, int a_addedVersion, T a_defaultValue = null) where T : ScriptableObjectWithGUID {
            if (a_serializer.IsNetworking)
                return SingletonManager<AssetManager>.Instance.GetSOByNetworkIndex(a_serializer.BinaryReader.ReadInt32(), a_defaultValue);
            UID uid = default;
            uid.AddSerialize(a_serializer, a_addedVersion);
            T found = AssetManager.GetAssetWithUID<T>(uid);
            if (found != null) a_defaultValue = found;
            if (uid.IsValid() && found == null)
                Core.Debugging.Log.Error(string.Format("Error, unable to deserialize uid {0} ({1} -- unity guid:{2}", uid, typeof(T), uid.ToStringSwapEndianness()), null);
            return a_defaultValue;
        }
        [Restores(E, "WriteSO")]
        public static void WriteSO<T>(Serializer a_serializer, int a_addedVersion, T a_value) where T : ScriptableObjectWithGUID {
            if (a_serializer.IsNetworking) {
                a_serializer.BinaryWriter.Write(SingletonManager<AssetManager>.Instance.GetNetworkIndexForSO(a_value));
                return;
            }
            UID uid = a_value != null ? a_value.GUID : default;
            uid.AddSerialize(a_serializer, a_addedVersion);
        }
        [Restores("Core.Assets.AssetManager", "GetSOByNetworkIndex")]
        public static T NetworkLookup<T>(AssetManager self, int a_index, T a_defaultValue) where T : ScriptableObjectWithGUID {
            if (a_index == -1 || !self.m_indexToSO.TryGetValue(a_index, out var found)) return a_defaultValue;
            if (found is T typed) return typed;
            // Native throws System.Exception for a present key with null or incompatible type.
            // Exact diagnostic string is not recovered; retain type and control flow.
            throw new Exception(string.Format("Attemping to cast {0} as {1}", found, typeof(T)));
        }
        [Restores("Core.Assets.AssetManager", "GetNetworkIndexForSO")]
        public static int NetworkIndex<T>(AssetManager self, T a_so) where T : ScriptableObjectWithGUID {
            if (a_so == null) return -1;
            if (self.m_soToIndex.TryGetValue(a_so, out int index)) return index;
            throw new Exception(string.Format("Unable to find index for {0}", a_so));
        }
    }
}
