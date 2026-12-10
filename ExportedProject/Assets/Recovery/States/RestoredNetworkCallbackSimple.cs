using System;
using Core.Utils;

namespace GGT.Recovery.States {
    // Core.Utils.NetworkCallback (no arguments) and NetworkCallback`1: constructor and listener lifecycle, same
    // shape as the restored `2/`3/`4 variants (ISIL NetworkCallback.txt, NetworkCallback`1.txt). Invoke,
    // InvokeNetwork and OnClientMsgInternal remain separate gaps.
    public static class RestoredNetworkCallbackSimple {
        const string Plain = "Core.Utils.NetworkCallback";
        const string One = "Core.Utils.NetworkCallback`1";

        [Restores(Plain, ".ctor")]
        public static void PlainCtor(NetworkCallback self, NetworkMessage.MessageType a_msg) {
            NetworkCallback.__f_m_callback(self) = new Callback();
            NetworkCallbackBase.__f_m_msg(self) = a_msg;
        }

        [Restores(Plain, "AddListener")]
        public static void PlainAdd(NetworkCallback self, Action a_listener) {
            self.TryRegister();
            NetworkCallback.__f_m_callback(self).AddListener(a_listener);
        }

        [Restores(Plain, "RemoveListener")]
        public static void PlainRemove(NetworkCallback self, Action a_listener) =>
            NetworkCallback.__f_m_callback(self).RemoveListener(a_listener);

        // The NetworkSerializer`1 constructor is inlined natively (a single field store).
        [Restores(One, ".ctor")]
        public static void OneCtor<T1>(NetworkCallback<T1> self, NetworkMessage.MessageType a_msg, INetworkSerializer<T1> a_s1, bool a_isBroadcast) {
            NetworkCallback<T1>.__f_m_callback(self) = new Callback<T1>();
            NetworkCallbackBase.__f_m_msg(self) = a_msg;
            var serializer = new NetworkSerializer<T1>(a_s1);
            NetworkSerializer<T1>.__f_m_serializer1(serializer) = a_s1;
            NetworkCallback<T1>.__f_m_serializer(self) = serializer;
            self.IsBroadcastMessage = a_isBroadcast;
        }

        [Restores(One, "AddListener")]
        public static void OneAdd<T1>(NetworkCallback<T1> self, Action<T1> a_listener) {
            self.TryRegister();
            NetworkCallback<T1>.__f_m_callback(self).AddListener(a_listener);
        }

        [Restores(One, "RemoveListener")]
        public static void OneRemove<T1>(NetworkCallback<T1> self, Action<T1> a_listener) =>
            NetworkCallback<T1>.__f_m_callback(self).RemoveListener(a_listener);
    }
}
