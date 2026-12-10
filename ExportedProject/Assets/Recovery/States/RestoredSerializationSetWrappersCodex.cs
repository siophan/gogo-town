using System;
using System.Collections.Generic;
using Core.Serialization;

namespace GGT.Recovery.States
{
    public static class RestoredSerializationSetWrappersCodex
    {
        [Restores("Core.Serialization.Serializer", "AddHashSet")]
        public static void Add<T>(Serializer self, int addedVersion, ref HashSet<T> value,
            HashSet<T> defaultValue, Func<Serializer, T> readValue, Action<T, Serializer> writeValue)
        {
            if (self.IsReading)
            {
                self.AddHashSetRead(addedVersion, ref value, defaultValue, readValue, writeValue);
                return;
            }
            self.WriteHashSetNullable(value, writeValue,
                (item, write, serializer) => write(item, serializer));
        }

        [Restores("Core.Serialization.Serializer", "AddHashSetRead")]
        public static void AddRead<T>(Serializer self, int addedVersion, ref HashSet<T> value,
            HashSet<T> defaultValue, Func<Serializer, T> readValue, Action<T, Serializer> writeValue)
        {
            if (!self.IsReading)
            {
                self.WriteHashSetNullableElements(value, item => writeValue(item, self));
                return;
            }
            // Native AddCollectionInternal keeps the old ref if collection reading throws.
            value = self.Version < addedVersion
                ? defaultValue
                : self.ReadHashSetNullableElements(() => readValue(self));
        }

        [Restores("Core.Serialization.Serializer", "AddChildHashSet")]
        public static void AddChildren<T>(Serializer self, int addedVersion, ref HashSet<T> value,
            HashSet<T> defaultValue, Func<T> getNew) where T : IChildSerializer
        {
            if (self.IsReading)
            {
                self.AddChildHashSetRead(addedVersion, ref value, defaultValue, getNew);
                return;
            }
            self.WriteHashSetNullable(value, addedVersion,
                (item, version, serializer) => SerializationManager.AddChildSerialize(serializer, version, ref item, null));
        }

        [Restores("Core.Serialization.Serializer", "AddChildHashSetRead")]
        public static void AddChildrenRead<T>(Serializer self, int addedVersion, ref HashSet<T> value,
            HashSet<T> defaultValue, Func<T> getNew) where T : IChildSerializer
        {
            if (!self.IsReading)
            {
                self.WriteHashSetNullableElements(value,
                    item => SerializationManager.AddChildSerialize(self, addedVersion, ref item, getNew));
                return;
            }
            if (self.Version < addedVersion)
            {
                value = defaultValue;
                return;
            }
            value = self.ReadHashSetNullableElements(() =>
            {
                // Original display-class callback invokes the factory before the inner presence byte.
                T item = getNew();
                SerializationManager.AddChildSerialize(self, addedVersion, ref item, getNew);
                return item;
            });
        }
    }
}
