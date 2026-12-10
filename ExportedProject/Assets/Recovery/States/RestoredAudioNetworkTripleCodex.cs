using Core.Utils;

namespace GGT.Recovery.States
{
    public static class RestoredAudioNetworkTripleCodex
    {
        [Restores("Core.Utils.NetworkSerializer`3", ".ctor")]
        public static void Serializer<T1, T2, T3>(NetworkSerializer<T1, T2, T3> self,
            INetworkSerializer<T1> serializer1, INetworkSerializer<T2> serializer2,
            INetworkSerializer<T3> serializer3)
        {
            NetworkSerializer<T1, T2, T3>.__f_m_serializer1(self) = serializer1;
            NetworkSerializer<T1, T2, T3>.__f_m_serializer2(self) = serializer2;
            NetworkSerializer<T1, T2, T3>.__f_m_serializer3(self) = serializer3;
        }

        [Restores("Core.Utils.NetworkCallback`3", ".ctor")]
        public static void Callback<T1, T2, T3>(NetworkCallback<T1, T2, T3> self,
            NetworkMessage.MessageType message, INetworkSerializer<T1> serializer1,
            INetworkSerializer<T2> serializer2, INetworkSerializer<T3> serializer3)
        {
            NetworkCallback<T1, T2, T3>.__f_m_callback(self) = new Callback<T1, T2, T3>();
            NetworkCallbackBase.__f_m_msg(self) = message;
            NetworkCallback<T1, T2, T3>.__f_m_serializer(self) =
                new NetworkSerializer<T1, T2, T3>(serializer1, serializer2, serializer3);
        }
    }
}
