using System;
using Core.Utils;

namespace GGT.Recovery.States
{
    public static class RestoredAudioTripleListenersCodex
    {
        [Restores("Core.Utils.NetworkCallback`3", "AddListener")]
        public static void Add<T1, T2, T3>(NetworkCallback<T1, T2, T3> self,
            Action<T1, T2, T3> listener)
        {
            self.TryRegister();
            NetworkCallback<T1, T2, T3>.__f_m_callback(self).AddListener(listener);
        }

        [Restores("Core.Utils.NetworkCallback`3", "RemoveListener")]
        public static void Remove<T1, T2, T3>(NetworkCallback<T1, T2, T3> self,
            Action<T1, T2, T3> listener)
        {
            NetworkCallback<T1, T2, T3>.__f_m_callback(self).RemoveListener(listener);
        }
    }
}
