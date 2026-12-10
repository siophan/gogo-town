using System;
using System.Collections.Generic;
using Core.Serialization;

namespace GGT.Recovery.States {
    // Serializer.txt plus shared-reference native variants 0x181364A60 (entry),
    // 0x18138A840 (list writer), 0x181381E10 (child reader), 0x181380310 (nullable list reader).
    // A nonnull child list element carries TWO presence bytes: list, then AddChildSerialize.
    public static class RestoredSerializationChildListsCodex {
        const string S = "Core.Serialization.Serializer";
        [Restores(S, "AddChildList")]
        public static void AddChildList<T>(Serializer self, int addedVersion, ref List<T> value, List<T> defaultValue) where T : IChildSerializer, new() {
            // Native shared static is intentionally not restored on exit, even for nested lists.
            Serializer.__f_s_addedVersion() = addedVersion;
            if (!self.IsReading) self.WriteListNullableElements_ChildList<T>(value);
            else value = self.Version < addedVersion ? defaultValue : self.ReadListNullableElements<T>(self.ReadListNullableElements_ChildList<T>);
        }
        [Restores(S, "WriteListNullableElements_ChildList")]
        public static void WriteChild<T>(Serializer self, T value) where T : IChildSerializer, new() =>
            SerializationManager.AddChildSerialize(self, Serializer.__f_s_addedVersion(), ref value);
        [Restores(S, "ReadListNullableElements_ChildList")]
        public static T ReadChild<T>(Serializer self) where T : IChildSerializer, new() {
            T value = new T();
            SerializationManager.AddChildSerialize(self, Serializer.__f_s_addedVersion(), ref value);
            return value;
        }
        [Restores(S, "WriteListNullableElements_ChildList")]
        public static void WriteChildren<T>(Serializer self, List<T> value) where T : IChildSerializer, new() {
            if (value == null) { self.WriteEncodedInt(-1); return; }
            int count = value.Count;
            self.WriteEncodedInt(count);
            for (int i = 0; i < count; ++i) {
                T item = value[i];
                bool exists = typeof(T).IsValueType || (object)item != null;
                self.BinaryWriter.Write(exists);
                if (exists) self.WriteListNullableElements_ChildList<T>(item);
            }
        }
        [Restores(S, "ReadListNullableElements")]
        public static List<T> ReadNullableElements<T>(Serializer self, Func<T> readValue) {
            int count = self.ReadEncodedInt();
            if (count == -1) return null;
            var result = new List<T>(count);
            for (int i = 0; i < count; ++i)
                result.Add(self.BinaryReader.ReadBoolean() ? readValue() : default);
            return result;
        }
    }
}
