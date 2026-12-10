using System;
using System.Collections.Generic;
using Core.Serialization;

namespace GGT.Recovery.States {
    // Native Serializer.AddChildList(Func<T>)/AddChildListRead and their __c__156/DisplayClass157.
    // RGCTX metadata resolves both callbacks to SerializationManager.AddChildSerialize.
    // Unlike the new()-constrained overload, factory paths capture addedVersion and do not write its static cache.
    public static class RestoredSerializationChildListFactoriesCodex {
        const string S = "Core.Serialization.Serializer";
        [Restores(S, "AddChildList")]
        public static void AddChildList<T>(Serializer self, int addedVersion, ref List<T> value, List<T> defaultValue, Func<T> getNew) where T : IChildSerializer {
            if (self.IsReading) self.AddChildListRead(addedVersion, ref value, defaultValue, getNew);
            else self.WriteListNullable(value, addedVersion, (item, version, serializer) =>
                SerializationManager.AddChildSerialize(serializer, version, ref item, null));
        }
        [Restores(S, "AddChildListRead")]
        public static void AddChildListRead<T>(Serializer self, int addedVersion, ref List<T> value, List<T> defaultValue, Func<T> getNew) where T : IChildSerializer {
            // Inlines the native AddCollectionInternal version branch; assignment happens only
            // after the entire returned list has decoded, so failure preserves the caller's prior list.
            if (!self.IsReading) {
                self.WriteListNullableElements(value, item => SerializationManager.AddChildSerialize(self, addedVersion, ref item, getNew));
            } else if (self.Version < addedVersion) value = defaultValue;
            else value = self.ReadListNullableElements(() => {
                T item = getNew();
                SerializationManager.AddChildSerialize(self, addedVersion, ref item, getNew);
                return item;
            });
        }
        [Restores(S, "WriteListNullableElements")]
        public static void WriteNullableElements<T>(Serializer self, List<T> value, Action<T> writeValue) {
            if (value == null) { self.WriteEncodedInt(-1); return; }
            int count = value.Count;
            self.WriteEncodedInt(count);
            for (int i = 0; i < count; ++i) {
                bool exists = typeof(T).IsValueType || (object)value[i] != null;
                self.BinaryWriter.Write(exists);
                if (exists) writeValue(value[i]);
            }
        }
    }
}
