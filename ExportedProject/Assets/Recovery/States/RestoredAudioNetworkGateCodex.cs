using Core.Networking;
using Core.Serialization;
using Core.Utils;

namespace GGT.Recovery.States
{
    public static class RestoredAudioNetworkGateCodex
    {
        [Restores("Core.Utils.NetworkCallbackBase", "CanInvokeNetwork")]
        public static bool CanInvokeNetwork(NetworkCallbackBase self)
        {
            if (NetworkState.CurrentState == NetworkState.ENetworkState.Host)
                return true;
            if (NetworkState.CurrentState == NetworkState.ENetworkState.Client && self.IsBroadcastMessage)
                return true;
            if (NetworkState.CurrentState == NetworkState.ENetworkState.Client)
            {
                Core.Debugging.Log.Error(string.Format(
                    "#NetworkCallback# Invoking {0} from the client, this is a no-no",
                    NetworkCallbackBase.__f_m_msg(self)), null);
            }
            return false;
        }

        [Restores("Core.Utils.NetworkSerializer`3", "Write")]
        public static void Write<T1, T2, T3>(NetworkSerializer<T1, T2, T3> self,
            SerializerNetworkWrite writer, T1 first, T2 second, T3 third)
        {
            NetworkSerializer<T1, T2, T3>.__f_m_serializer1(self)?.Write(writer, first);
            NetworkSerializer<T1, T2, T3>.__f_m_serializer2(self)?.Write(writer, second);
            NetworkSerializer<T1, T2, T3>.__f_m_serializer3(self)?.Write(writer, third);
        }

        [Restores("Core.Utils.NetworkSerializer`3", "Read")]
        public static (T1, T2, T3) Read<T1, T2, T3>(NetworkSerializer<T1, T2, T3> self,
            SerializerNetworkRead reader)
        {
            var first = NetworkSerializer<T1, T2, T3>.__f_m_serializer1(self).Read(reader);
            var second = NetworkSerializer<T1, T2, T3>.__f_m_serializer2(self).Read(reader);
            var third = NetworkSerializer<T1, T2, T3>.__f_m_serializer3(self).Read(reader);
            return (first, second, third);
        }
    }
}
