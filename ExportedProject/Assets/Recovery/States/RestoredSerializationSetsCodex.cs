using System;
using System.Collections.Generic;
using Core.Serialization;
using Core.Utils;
namespace GGT.Recovery.States {
    public static class RestoredSerializationSetsCodex {
        const string S = "Core.Serialization.Serializer";
        const string E = "Core.Serialization.SerializationExtensions";
        // Native SerializationExtensions.AddHashSet 0x1808D78D0; its UID delegates
        // are <>c.b__40_0/1: default UID + AddSerialize(version), and value.AddSerialize(version).
        [Restores(E, "AddHashSet")]
        public static void AddUIDHashSet(Serializer a_serializer, int a_addedVersion, ref HashSet<UID> a_list, HashSet<UID> a_defaultValue) =>
            a_serializer.AddHashSet(a_addedVersion, ref a_list, a_defaultValue, ReadUID, WriteUID);
        static UID ReadUID(Serializer serializer, int version) { UID value = default; value.AddSerialize(serializer, version); return value; }
        static void WriteUID(UID value, int version, Serializer serializer) => value.AddSerialize(serializer, version);
        // Native Serializer.AddHashSet(Func3,Action3), 0x181378470. Writing is not gated by
        // Version. Reading below addedVersion assigns the supplied default without consuming bytes.
        [Restores(S, "AddHashSet")]
        public static void AddHashSet<T>(Serializer self, int addedVersion, ref HashSet<T> value,
            HashSet<T> defaultValue, Func<Serializer,int,T> readValueT, Action<T,int,Serializer> writeValueT) {
            if (!self.IsReading) {
                self.WriteHashSetNullable(value, (addedVersion, writeValueT),
                    (item, context, serializer) => context.Item2(item, context.Item1, serializer));
                return;
            }
            if (self.Version < addedVersion) { value = defaultValue; return; }
            int count = self.ReadEncodedInt();
            if (count == -1) { value = null; return; }
            value = new HashSet<T>(count);
            for (int i = 0; i < count; i++)
                value.Add(self.BinaryReader.ReadBoolean() ? readValueT(self, addedVersion) : default);
        }
        // Shared object native 0x181385F20: Type.IsValueType OR CLR-nonnull controls presence;
        // 0x1813860D6 writes false and skips delegate; 0x1813860FD writes true and calls it.
        // UID specialization 0x1813861C0 always writes true. Networking retains these bytes.
        [Restores(S, "WriteHashSetNullable")]
        public static void WriteHashSetNullable<T,TCtx>(Serializer self, HashSet<T> a_value,
            TCtx a_ctx, Action<T,TCtx,Serializer> a_writeValue) {
            self.WriteEncodedInt(a_value == null ? -1 : a_value.Count);
            if (a_value == null) return;
            foreach (var item in a_value) {
                bool present = typeof(T).IsValueType || (object)item != null;
                self.BinaryWriter.Write(present);
                if (present) a_writeValue(item, a_ctx, self);
            }
        }
    }
}
