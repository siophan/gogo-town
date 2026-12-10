using System.IO;

namespace GGT.Recovery.States
{
    public static class RestoredBinaryIntegerSerializationCodex
    {
        private const string BinaryExtensionsType = "Core.Serialization.BinaryExtensions";

        [Restores(BinaryExtensionsType, "WriteInt")]
        public static void WriteInt(BinaryWriter writer, int value)
        {
            writer.Write(value);
        }

        [Restores(BinaryExtensionsType, "ReadInt")]
        public static int ReadInt(BinaryReader reader)
        {
            return reader.ReadInt32();
        }

        [Restores(BinaryExtensionsType, "WriteEncodedInt")]
        public static void WriteEncodedInt(BinaryWriter writer, int value)
        {
            uint compact = unchecked((uint)(value + 1));
            if (compact <= 254)
            {
                writer.Write((byte)compact);
                return;
            }

            writer.Write((byte)255);
            writer.Write(value);
        }

        [Restores(BinaryExtensionsType, "ReadEncodedInt")]
        public static int ReadEncodedInt(BinaryReader reader)
        {
            int value = reader.ReadByte() - 1;
            if (value == 254)
            {
                return reader.ReadInt32();
            }

            return value;
        }
    }
}
