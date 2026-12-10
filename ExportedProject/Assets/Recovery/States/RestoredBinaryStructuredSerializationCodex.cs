using System;
using System.IO;
using UnityEngine;

namespace GGT.Recovery.States
{
    public static class RestoredBinaryStructuredSerializationCodex
    {
        private const string BinaryExtensionsType = "Core.Serialization.BinaryExtensions";

        [Restores(BinaryExtensionsType, "WriteVec2")]
        public static void WriteVector2(BinaryWriter writer, Vector2 value)
        {
            writer.Write(value.x);
            writer.Write(value.y);
        }

        [Restores(BinaryExtensionsType, "ReadVec2")]
        public static Vector2 ReadVector2(BinaryReader reader)
        {
            float x = reader.ReadSingle();
            float y = reader.ReadSingle();
            return new Vector2(x, y);
        }

        [Restores(BinaryExtensionsType, "WriteVec3")]
        public static void WriteVector3(BinaryWriter writer, Vector3 value)
        {
            writer.Write(value.x);
            writer.Write(value.y);
            writer.Write(value.z);
        }

        [Restores(BinaryExtensionsType, "ReadVec3")]
        public static Vector3 ReadVector3(BinaryReader reader)
        {
            float x = reader.ReadSingle();
            float y = reader.ReadSingle();
            float z = reader.ReadSingle();
            return new Vector3(x, y, z);
        }

        [Restores(BinaryExtensionsType, "WriteQuat")]
        public static void WriteQuaternion(BinaryWriter writer, Quaternion value)
        {
            writer.Write(value.x);
            writer.Write(value.y);
            writer.Write(value.z);
            writer.Write(value.w);
        }

        [Restores(BinaryExtensionsType, "ReadQuat")]
        public static Quaternion ReadQuaternion(BinaryReader reader)
        {
            float x = reader.ReadSingle();
            float y = reader.ReadSingle();
            float z = reader.ReadSingle();
            float w = reader.ReadSingle();
            return new Quaternion(x, y, z, w);
        }

        [Restores(BinaryExtensionsType, "WriteGuid")]
        public static void WriteGuid(BinaryWriter writer, Guid value)
        {
            Span<byte> bytes = stackalloc byte[16];
            value.TryWriteBytes(bytes);
            ulong first = BitConverter.ToUInt64(bytes);
            ulong second = BitConverter.ToUInt64(bytes.Slice(8));
            writer.Write(first);
            writer.Write(second);
        }

        [Restores(BinaryExtensionsType, "ReadGuid")]
        public static Guid ReadGuid(BinaryReader reader)
        {
            ulong first = reader.ReadUInt64();
            ulong second = reader.ReadUInt64();
            Span<byte> bytes = stackalloc byte[16];
            BitConverter.TryWriteBytes(bytes, first);
            BitConverter.TryWriteBytes(bytes.Slice(8), second);
            return new Guid(bytes);
        }
    }
}
