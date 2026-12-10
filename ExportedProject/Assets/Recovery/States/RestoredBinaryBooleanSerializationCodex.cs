using System.IO;

namespace GGT.Recovery.States
{
    public static class RestoredBinaryBooleanSerializationCodex
    {
        private const string BinaryExtensionsType = "Core.Serialization.BinaryExtensions";

        [Restores(BinaryExtensionsType, "ReadBools")]
        public static void Read(BinaryReader reader, ref bool a, ref bool b)
        {
            byte bits = reader.ReadByte();
            a = (bits & 1) != 0;
            b = (bits & 2) != 0;
        }

        [Restores(BinaryExtensionsType, "ReadBools")]
        public static void Read(BinaryReader reader, ref bool a, ref bool b, ref bool c)
        {
            byte bits = reader.ReadByte();
            a = (bits & 1) != 0;
            b = (bits & 2) != 0;
            c = (bits & 4) != 0;
        }

        [Restores(BinaryExtensionsType, "ReadBools")]
        public static void Read(BinaryReader reader, ref bool a, ref bool b, ref bool c, ref bool d)
        {
            byte bits = reader.ReadByte();
            a = (bits & 1) != 0;
            b = (bits & 2) != 0;
            c = (bits & 4) != 0;
            d = (bits & 8) != 0;
        }

        [Restores(BinaryExtensionsType, "WriteBools")]
        public static void Write(BinaryWriter writer, bool a, bool b)
        {
            byte bits = (byte)((a ? 1 : 0) | (b ? 2 : 0));
            writer.Write(bits);
        }

        [Restores(BinaryExtensionsType, "WriteBools")]
        public static void Write(BinaryWriter writer, bool a, bool b, bool c)
        {
            byte bits = (byte)((a ? 1 : 0) | (b ? 2 : 0) | (c ? 4 : 0));
            writer.Write(bits);
        }

        [Restores(BinaryExtensionsType, "WriteBools")]
        public static void Write(BinaryWriter writer, bool a, bool b, bool c, bool d)
        {
            byte bits = (byte)((a ? 1 : 0) | (b ? 2 : 0) | (c ? 4 : 0) | (d ? 8 : 0));
            writer.Write(bits);
        }
    }
}
