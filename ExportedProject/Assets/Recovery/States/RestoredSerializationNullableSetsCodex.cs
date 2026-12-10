using System;
using System.Collections.Generic;
using Core.Serialization;

namespace GGT.Recovery.States
{
    public static class RestoredSerializationNullableSetsCodex
    {
        [Restores("Core.Serialization.Serializer", "ReadHashSetNullableElements")]
        public static HashSet<T> Read<T>(Serializer self, Func<T> readValue)
        {
            int count = self.ReadEncodedInt();
            if (count == -1)
                return null;
            var values = new HashSet<T>(count);
            for (int i = 0; i < count; i++)
            {
                T value = self.BinaryReader.ReadBoolean() ? readValue() : default;
                values.Add(value);
            }
            return values;
        }

        [Restores("Core.Serialization.Serializer", "WriteHashSetNullableElements")]
        public static void Write<T>(Serializer self, HashSet<T> values, Action<T> writeValue)
        {
            self.WriteEncodedInt(values == null ? -1 : values.Count);
            if (values == null)
                return;
            foreach (var value in values)
            {
                // The fully shared native body tests IsValueType before boxed null.
                bool present = typeof(T).IsValueType || (object)value != null;
                self.BinaryWriter.Write(present);
                if (present)
                    writeValue(value);
            }
        }
    }
}
