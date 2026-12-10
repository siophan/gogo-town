using System;
using Core.Networking;
using Core.Serialization;

namespace GGT.Recovery.States
{
    public static class RestoredNetworkValueEnumCodex
    {
        [Restores("Core.Networking.NetworkValue_Enum`1", "Write")]
        public static void Write<T>(NetworkValue_Enum<T> self, SerializerNetworkWrite writer, T value) where T : Enum
        {
            writer.BinaryWriter.WriteEnum(value);
        }

        [Restores("Core.Networking.NetworkValue_Enum`1", "Read")]
        public static T Read<T>(NetworkValue_Enum<T> self, SerializerNetworkRead reader) where T : Enum
        {
            return reader.BinaryReader.ReadEnum<T>();
        }
    }
}
