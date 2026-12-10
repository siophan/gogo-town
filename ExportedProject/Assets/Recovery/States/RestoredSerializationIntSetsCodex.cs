using System;
using System.Collections.Generic;
using Core.Serialization;

namespace GGT.Recovery.States
{
    public static class RestoredSerializationIntSetsCodex
    {
        [Restores("Core.Serialization.Serializer", "AddHashSet")]
        public static void AddIntegers(Serializer self, int addedVersion,
            ref HashSet<int> value, HashSet<int> defaultValue)
        {
            if (!self.IsReading)
            {
                self.WriteHashSet(value, self.WriteEncodedInt);
                return;
            }

            var read = self.ReadEncodedInt;
            var write = self.WriteEncodedInt;
            // Native AddCollectionInternal's read gate assigns only after a full read.
            value = self.Version < addedVersion ? defaultValue : self.ReadHashSet(read);
        }

        [Restores("Core.Serialization.Serializer", "ReadHashSet")]
        public static HashSet<T> ReadSet<T>(Serializer self, Func<T> readValue)
        {
            int count = self.ReadEncodedInt();
            if (count == -1)
                return null;
            var value = new HashSet<T>(count);
            for (int i = 0; i < count; i++)
                value.Add(readValue());
            return value;
        }

        [Restores("Core.Serialization.Serializer", "WriteHashSet")]
        public static void WriteSet<T>(Serializer self, HashSet<T> value, Action<T> writeValue)
        {
            self.WriteEncodedInt(value == null ? -1 : value.Count);
            if (value == null)
                return;
            foreach (var item in value)
                writeValue(item);
        }
    }
}
