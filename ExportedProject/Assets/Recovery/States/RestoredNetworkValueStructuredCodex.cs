using Core.Networking;
using Core.Serialization;
using Core.Utils;
using UnityEngine;

namespace GGT.Recovery.States
{
    public static class RestoredNetworkValueStructuredCodex
    {
        [Restores("Core.Networking.NetworkValue_Vec3", "Write")]
        public static void WriteVector(NetworkValue_Vec3 self, SerializerNetworkWrite writer, Vector3 value)
        {
            writer.BinaryWriter.WriteVec3(value);
        }

        [Restores("Core.Networking.NetworkValue_Vec3", "Read")]
        public static Vector3 ReadVector(NetworkValue_Vec3 self, SerializerNetworkRead reader)
        {
            return reader.BinaryReader.ReadVec3();
        }

        [Restores("Core.Networking.NetworkValue_UID", "Write")]
        public static void WriteUid(NetworkValue_UID self, SerializerNetworkWrite writer, UID value)
        {
            writer.BinaryWriter.WriteUID(value);
        }

        [Restores("Core.Networking.NetworkValue_UID", "Read")]
        public static UID ReadUid(NetworkValue_UID self, SerializerNetworkRead reader)
        {
            return reader.BinaryReader.ReadUID();
        }
    }
}
