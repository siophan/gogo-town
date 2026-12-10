using Core.Serialization;

namespace GGT.Recovery.States
{
    public static class RestoredDisconnectMessageCodex
    {
        [Restores("NetworkMessage", "Clear")]
        public static void Clear(NetworkMessage self)
        {
            NetworkMessage.__f_m_pending(self).Clear();
            NetworkMessage.__f_m_inFlight(self).Clear();
        }

        [Restores("NetworkMessage_Disconnect", ".ctor")]
        public static void Initialize(NetworkMessage_Disconnect self)
        {
            NetworkMessage_Disconnect.__f_s_writer(self) = new SerializerNetworkWrite();
        }

        [Restores("NetworkMessage_Disconnect", "Serialize")]
        public static byte[] Serialize(NetworkMessage_Disconnect self)
        {
            var writer = NetworkMessage_Disconnect.__f_s_writer(self);
            writer.MemoryStream.SetLength(0);
            writer.MemoryStream.Position = 0;
            NetworkMessage_Disconnect.__f_s_writer(self).BinaryWriter.Write((byte)self.Reason);
            NetworkMessage_Disconnect.__f_s_writer(self).BinaryWriter.Flush();
            return NetworkMessage_Disconnect.__f_s_writer(self).MemoryStream.ToArray();
        }
    }
}
