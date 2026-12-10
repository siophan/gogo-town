using System;
using System.Globalization;
using System.IO;
using Core.Achievements;
using Core.Serialization;

namespace GGT.Recovery.States
{
    public static class RestoredAchievementEnumSerializationCodex
    {
        [Restores("Core.Serialization.BinaryExtensions", "WriteEnum")]
        public static void WriteEnum<T>(BinaryWriter writer, T value) where T : Enum, IConvertible
        {
            int number = Convert.ToInt32(value, CultureInfo.CurrentCulture);
            uint compact = unchecked((uint)(number + 1));
            if (compact <= 254)
            {
                writer.Write((byte)compact);
                return;
            }

            writer.Write((byte)255);
            writer.Write(number);
        }

        [Restores("Core.Serialization.BinaryExtensions", "ReadEnum")]
        public static T ReadEnum<T>(BinaryReader reader) where T : Enum, IConvertible
        {
            int number = reader.ReadByte() - 1;
            if (number == 254)
            {
                number = reader.ReadInt32();
            }

            return (T)Enum.ToObject(typeof(T), number);
        }

        [Restores("AchievementStats/AchievementTypeSerializer", "Write")]
        public static void Write(AchievementStats.AchievementTypeSerializer self, SerializerNetworkWrite writer, AchievementStatUnlock.ECode value)
        {
            writer.BinaryWriter.WriteEnum(value);
        }

        [Restores("AchievementStats/AchievementTypeSerializer", "Read")]
        public static AchievementStatUnlock.ECode Read(AchievementStats.AchievementTypeSerializer self, SerializerNetworkRead reader)
        {
            return reader.BinaryReader.ReadEnum<AchievementStatUnlock.ECode>();
        }
    }
}
