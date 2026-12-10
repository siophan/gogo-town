using System;
using System.Collections.Generic;
using System.IO;
using Core.Serialization;

namespace GGT.Recovery.States {
    public static class RestoredSerializationCollectionsCodex {
        const string S = "Core.Serialization.Serializer";
        const string E = "Core.Serialization.SerializationExtensions";
        const string M = "Core.Serialization.SerializationManager";
        // The recovered binary's SerializationVersion..cctor writes 0x67 into LatestMasterVersion.
        // Its metadata-only readonly static field is still zero; use the proven compiled value here.
        // This does not claim restoration of SerializationVersion's beta whitelist or magic signature.
        const int NativeLatestVersion = 103;
        [Restores("Core.Serialization.SerializerNetworkWrite", ".ctor")]
        public static void NetworkWriter(SerializerNetworkWrite self) {
            // The preserved base constructor invokes restored SerializerWrite..ctor exactly once.
            self.IsNetworking = true;
            self.Version = NativeLatestVersion;
        }
        [Restores("Core.Serialization.SerializerNetworkRead", ".ctor")]
        public static void NetworkReader(SerializerNetworkRead self) {
            RestoredSerializationPrimitivesCodex.ReaderConstruct(self);
            self.IsNetworking = true;
            self.Version = NativeLatestVersion;
        }
        [Restores("Core.Serialization.SerializerNetworkRead", ".ctor")]
        public static void NetworkReader(SerializerNetworkRead self, byte[] a_bytes) {
            RestoredSerializationPrimitivesCodex.ReaderConstruct(self, new MemoryStream(a_bytes, true));
            self.IsNetworking = true;
            self.Version = NativeLatestVersion;
        }
        [Restores("Core.Serialization.SerializerNetworkRead", ".ctor")]
        public static void NetworkReader(SerializerNetworkRead self, byte[] a_bytes, int a_length) {
            RestoredSerializationPrimitivesCodex.ReaderConstruct(self, new MemoryStream(a_bytes, 0, a_length, true, false));
            self.IsNetworking = true;
            self.Version = NativeLatestVersion;
        }

        // Serializer.txt ReadDictionary 0x18137D2E0 and AddDictionary(ActionRefT) 0x1813672D0:
        // encoded count, -1=null, allocate with count capacity, retain first duplicate and log exception.
        // The original diagnostic text is not recovered; its key/value, exception severity and control flow are retained.
        static void Insert<K,V>(Dictionary<K,V> values, K key, V value) {
            if (!values.ContainsKey(key)) values.Add(key, value);
            else UnityEngine.Debug.LogException(new Exception(string.Format("Duplicate serialized dictionary key {0}; value {1}", key, value)));
        }
        [Restores(S, "ReadDictionary")]
        public static Dictionary<K,V> ReadDictionary<K,V>(Serializer self, Func<KeyValuePair<K,V>> readValue) {
            int count = self.ReadEncodedInt();
            if (count == -1) return null;
            var values = new Dictionary<K,V>(count);
            for (int i = 0; i < count; i++) { var pair = readValue(); Insert(values, pair.Key, pair.Value); }
            return values;
        }
        [Restores(S, "WriteDictionary")]
        public static void WriteDictionary<K,V>(Serializer self, Dictionary<K,V> value, Action<KeyValuePair<K,V>> writeValue) {
            self.WriteEncodedInt(value == null ? -1 : value.Count);
            if (value != null) foreach (var pair in value) writeValue(pair);
        }
        [Restores(S, "AddDictionary")]
        public static void AddDictionary<K,V>(Serializer self, int addedVersion, ref Dictionary<K,V> value, Dictionary<K,V> defaultValue, Serializer.ActionRefT<K,V> serializeT) {
            if (!self.IsReading) {
                self.WriteEncodedInt(value == null ? -1 : value.Count);
                if (value != null) foreach (var pair in value) { var key = pair.Key; var item = pair.Value; serializeT(ref key, ref item, self); }
                return;
            }
            if (self.Version < addedVersion) { value = defaultValue; return; }
            int count = self.ReadEncodedInt();
            if (count == -1) { value = null; return; }
            value = new Dictionary<K,V>(count);
            for (int i=0; i<count; i++) { K key = default; V item = default; serializeT(ref key, ref item, self); Insert(value, key, item); }
        }
        [Restores(S, "AddDictionary")]
        public static void AddDictionary<K,V>(Serializer self, int addedVersion, ref Dictionary<K,V> value, Dictionary<K,V> defaultValue, Func<Serializer,KeyValuePair<K,V>> readValueT, Action<KeyValuePair<K,V>,Serializer> writeValueT) {
            if (!self.IsReading) self.WriteDictionary(value, pair => writeValueT(pair, self));
            else value = self.Version < addedVersion ? defaultValue : self.ReadDictionary(() => readValueT(self));
        }

        // Shared object native bodies (Manager 0x181352EB0, extensions 0x18133B810/0x18133DB40)
        // preserve null presence and invoke SetDefaultValues on pre-version reads. Value-type-only
        // samples can optimize those branches away; do not extrapolate their constant presence byte.
        [Restores(M, "AddChildSerialize")]
        public static void AddChild<T>(Serializer serializer, int addedVersion, ref T childSerializer, Func<T> getNew) where T : IChildSerializer {
            if (!serializer.IsReading) {
                bool present = typeof(T).IsValueType || (object)childSerializer != null;
                serializer.BinaryWriter.Write(present);
                if (present) childSerializer.Serialize(serializer);
                return;
            }
            if (serializer.Version < addedVersion) {
                if (!typeof(T).IsValueType && (object)childSerializer == null) childSerializer = getNew();
                childSerializer.SetDefaultValues();
                return;
            }
            if (!serializer.BinaryReader.ReadBoolean()) { childSerializer = default; return; }
            if (EqualityComparer<T>.Default.Equals(childSerializer, default)) childSerializer = getNew();
            childSerializer.Serialize(serializer);
        }
        [Restores(M, "AddChildSerialize")]
        public static void AddChild<T>(Serializer serializer, int addedVersion, ref T childSerializer) where T : IChildSerializer, new() =>
            AddChild(serializer, addedVersion, ref childSerializer, () => new T());
        [Restores(E, "AddChildSerialize")]
        public static void AddChildExtension<T>(Serializer a_serializer, int a_addedVersion, ref T a_childSerializer, Func<T> a_getNew) where T : IChildSerializer {
            if (!a_serializer.IsNetworking) { AddChild(a_serializer, a_addedVersion, ref a_childSerializer, a_getNew); return; }
            if (a_serializer.IsReading) {
                if (a_serializer.Version < a_addedVersion) {
                    if (!typeof(T).IsValueType && (object)a_childSerializer == null) a_childSerializer = a_getNew();
                    a_childSerializer.SetDefaultValues();
                    return;
                }
                if (EqualityComparer<T>.Default.Equals(a_childSerializer, default)) a_childSerializer = a_getNew();
            }
            a_childSerializer.Serialize(a_serializer);
        }
        [Restores(E, "AddChildSerialize")]
        public static void AddChildExtension<T>(Serializer a_serializer, int a_addedVersion, ref T a_childSerializer) where T : IChildSerializer, new() {
            if (!a_serializer.IsNetworking) { AddChild(a_serializer, a_addedVersion, ref a_childSerializer); return; }
            if (a_serializer.IsReading) {
                if (!typeof(T).IsValueType && (object)a_childSerializer == null) a_childSerializer = new T();
                if (a_serializer.Version < a_addedVersion) { a_childSerializer.SetDefaultValues(); return; }
            }
            a_childSerializer.Serialize(a_serializer);
        }
    }
}
