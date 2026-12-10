using Core.Serialization;
using Core.Utils;

namespace GGT.Recovery.States
{
    public static class RestoredAudioNetworkReceiveCodex
    {
        [Restores("Core.Utils.NetworkCallback`3", "OnClientMsgInternal")]
        public static void Receive<T1, T2, T3>(NetworkCallback<T1, T2, T3> self, byte[] bytes)
        {
            if (NetworkCallback<T1, T2, T3>.__f_m_serializer(self) == null)
                return;
            var reader = new SerializerNetworkRead(bytes);
            var values = NetworkCallback<T1, T2, T3>.__f_m_serializer(self).Read(reader);
            NetworkCallback<T1, T2, T3>.__f_m_callback(self).Invoke(values.Item1, values.Item2, values.Item3);
        }
    }
}
