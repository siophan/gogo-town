using System;
using Core.Common;
using Core.Serialization;

namespace GGT.Recovery.States
{
    public static class RestoredColdAssetArraysCodex
    {
        private static class AssetCallbacks<T> where T : ScriptableObjectWithGUID
        {
            internal static readonly Func<Serializer, int, T> Read = (serializer, version) => serializer.ReadSO<T>(version, null);
            internal static readonly Action<T, int, Serializer> Write = (value, version, serializer) => serializer.WriteSO(version, value);
        }

        [Restores("Core.Serialization.SerializationExtensions", "AddArraySO")]
        public static void AddAssets<T>(Serializer serializer, int addedVersion, ref T[] value, T[] defaultValue) where T : ScriptableObjectWithGUID
        {
            serializer.AddArray(addedVersion, ref value, defaultValue, AssetCallbacks<T>.Read, AssetCallbacks<T>.Write);
        }

        [Restores("Core.Serialization.Serializer", "AddArray")]
        public static void AddVersionedArray<T>(Serializer serializer, int addedVersion, ref T[] value, T[] defaultValue,
            Func<Serializer, int, T> readValue, Action<T, int, Serializer> writeValue)
        {
            if (serializer.IsReading)
            {
                if (serializer.Version < addedVersion)
                {
                    value = defaultValue;
                    return;
                }
                int count = serializer.ReadEncodedInt();
                if (count == -1)
                {
                    value = null;
                    return;
                }
                value = new T[count];
                for (int index = 0; index < count; index++)
                {
                    value[index] = serializer.BinaryReader.ReadBoolean() ? readValue(serializer, addedVersion) : default;
                }
                return;
            }
            var writtenValues = value;
            if (writtenValues == null)
            {
                serializer.WriteEncodedInt(-1);
                return;
            }
            serializer.WriteEncodedInt(writtenValues.Length);
            foreach (T item in writtenValues)
            {
                bool present = typeof(T).IsValueType || (object)item != null;
                serializer.BinaryWriter.Write(present);
                if (present)
                {
                    writeValue(item, addedVersion, serializer);
                }
            }
        }
    }
}
