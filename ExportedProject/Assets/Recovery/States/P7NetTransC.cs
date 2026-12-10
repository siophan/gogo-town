using System;
using System.Collections.Generic;
using System.Threading;
using Core.Networking;
using Core.Networking.Platforms;

namespace GGT.Recovery.States
{
    // par7 nettrans: the parts of Core.Networking.UDPUnityNetwork that do not touch Unity.Networking.Transport
    // (field-like event accessors, .ctor, .cctor, GetAvailableLobbies). Everything that uses NetworkDriver /
    // NetworkConnection / NetworkEvent stays a placeholder: the GGT.Recovery compile does not reference
    // Unity.Networking.Transport.dll.
    public static class P7NetTransC
    {
        [Restores("Core.Networking.UDPUnityNetwork", ".ctor")]
        public static void UDP_ctor(UDPUnityNetwork self)
        {
            UDPUnityNetwork.__f_m_connections(self) = new List<UDPConnection>();
        }

        [Restores("Core.Networking.UDPUnityNetwork", ".cctor")]
        public static void UDP_cctor()
        {
            // approx: static readonly field is not assignable from the helper; set through reflection
            typeof(UDPUnityNetwork).GetField("DefaultPort", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)
                .SetValue(null, (ushort)52123);
        }

        [Restores("Core.Networking.UDPUnityNetwork", "GetAvailableLobbies")]
        public static void UDP_GetAvailableLobbies(UDPUnityNetwork self, Action<INetwork, List<ILobbyInfo>> a_callback)
        {
            a_callback?.Invoke(self, null);
        }

        // Field-like events: the compiler-generated Interlocked.CompareExchange add / remove loops.

        [Restores("Core.Networking.UDPUnityNetwork", "add_OnConnected")]
        public static void UDP_add_OnConnected(UDPUnityNetwork self, Func<IConnection, bool> value)
        {
            Func<IConnection, bool> current = UDPUnityNetwork.__f_OnConnected(self), previous;
            do
            {
                previous = current;
                Func<IConnection, bool> combined = (Func<IConnection, bool>)Delegate.Combine(previous, value);
                current = Interlocked.CompareExchange(ref UDPUnityNetwork.__f_OnConnected(self), combined, previous);
            } while (current != previous);
        }

        [Restores("Core.Networking.UDPUnityNetwork", "remove_OnConnected")]
        public static void UDP_remove_OnConnected(UDPUnityNetwork self, Func<IConnection, bool> value)
        {
            Func<IConnection, bool> current = UDPUnityNetwork.__f_OnConnected(self), previous;
            do
            {
                previous = current;
                Func<IConnection, bool> removed = (Func<IConnection, bool>)Delegate.Remove(previous, value);
                current = Interlocked.CompareExchange(ref UDPUnityNetwork.__f_OnConnected(self), removed, previous);
            } while (current != previous);
        }

        [Restores("Core.Networking.UDPUnityNetwork", "add_OnDisconnected")]
        public static void UDP_add_OnDisconnected(UDPUnityNetwork self, Action<IConnection> value)
        {
            Action<IConnection> current = UDPUnityNetwork.__f_OnDisconnected(self), previous;
            do
            {
                previous = current;
                Action<IConnection> combined = (Action<IConnection>)Delegate.Combine(previous, value);
                current = Interlocked.CompareExchange(ref UDPUnityNetwork.__f_OnDisconnected(self), combined, previous);
            } while (current != previous);
        }

        [Restores("Core.Networking.UDPUnityNetwork", "remove_OnDisconnected")]
        public static void UDP_remove_OnDisconnected(UDPUnityNetwork self, Action<IConnection> value)
        {
            Action<IConnection> current = UDPUnityNetwork.__f_OnDisconnected(self), previous;
            do
            {
                previous = current;
                Action<IConnection> removed = (Action<IConnection>)Delegate.Remove(previous, value);
                current = Interlocked.CompareExchange(ref UDPUnityNetwork.__f_OnDisconnected(self), removed, previous);
            } while (current != previous);
        }

        [Restores("Core.Networking.UDPUnityNetwork", "add_OnDataReceived")]
        public static void UDP_add_OnDataReceived(UDPUnityNetwork self, Action<IConnection, byte[], int> value)
        {
            Action<IConnection, byte[], int> current = UDPUnityNetwork.__f_OnDataReceived(self), previous;
            do
            {
                previous = current;
                Action<IConnection, byte[], int> combined = (Action<IConnection, byte[], int>)Delegate.Combine(previous, value);
                current = Interlocked.CompareExchange(ref UDPUnityNetwork.__f_OnDataReceived(self), combined, previous);
            } while (current != previous);
        }

        [Restores("Core.Networking.UDPUnityNetwork", "remove_OnDataReceived")]
        public static void UDP_remove_OnDataReceived(UDPUnityNetwork self, Action<IConnection, byte[], int> value)
        {
            Action<IConnection, byte[], int> current = UDPUnityNetwork.__f_OnDataReceived(self), previous;
            do
            {
                previous = current;
                Action<IConnection, byte[], int> removed = (Action<IConnection, byte[], int>)Delegate.Remove(previous, value);
                current = Interlocked.CompareExchange(ref UDPUnityNetwork.__f_OnDataReceived(self), removed, previous);
            } while (current != previous);
        }

        [Restores("Core.Networking.UDPUnityNetwork", "add_OnListenFailed")]
        public static void UDP_add_OnListenFailed(UDPUnityNetwork self, Action value)
        {
            Action current = UDPUnityNetwork.__f_OnListenFailed(self), previous;
            do
            {
                previous = current;
                Action combined = (Action)Delegate.Combine(previous, value);
                current = Interlocked.CompareExchange(ref UDPUnityNetwork.__f_OnListenFailed(self), combined, previous);
            } while (current != previous);
        }

        [Restores("Core.Networking.UDPUnityNetwork", "remove_OnListenFailed")]
        public static void UDP_remove_OnListenFailed(UDPUnityNetwork self, Action value)
        {
            Action current = UDPUnityNetwork.__f_OnListenFailed(self), previous;
            do
            {
                previous = current;
                Action removed = (Action)Delegate.Remove(previous, value);
                current = Interlocked.CompareExchange(ref UDPUnityNetwork.__f_OnListenFailed(self), removed, previous);
            } while (current != previous);
        }

        [Restores("Core.Networking.UDPUnityNetwork", "add_OnSessionLost")]
        public static void UDP_add_OnSessionLost(UDPUnityNetwork self, Action value)
        {
            Action current = UDPUnityNetwork.__f_OnSessionLost(self), previous;
            do
            {
                previous = current;
                Action combined = (Action)Delegate.Combine(previous, value);
                current = Interlocked.CompareExchange(ref UDPUnityNetwork.__f_OnSessionLost(self), combined, previous);
            } while (current != previous);
        }

        [Restores("Core.Networking.UDPUnityNetwork", "remove_OnSessionLost")]
        public static void UDP_remove_OnSessionLost(UDPUnityNetwork self, Action value)
        {
            Action current = UDPUnityNetwork.__f_OnSessionLost(self), previous;
            do
            {
                previous = current;
                Action removed = (Action)Delegate.Remove(previous, value);
                current = Interlocked.CompareExchange(ref UDPUnityNetwork.__f_OnSessionLost(self), removed, previous);
            } while (current != previous);
        }
    }
}
