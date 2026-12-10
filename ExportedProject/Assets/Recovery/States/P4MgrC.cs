using System;
using System.Collections.Generic;
using Core.Managers;
using Core.Managers.Common;
using Core.Serialization;
using Core.States;
using Core.Utils;

namespace GGT.Recovery.States {
    // Pass par4, area "mgr": RuntimeManager leftovers (constructors, game exit, network (de)serialisation of the
    // serialisable manager modules). Translated from native code (Recovery/isil-annotated/RuntimeManager.txt + Ghidra).
    public static class P4MgrC {
        [Restores("Core.Managers.Common.RuntimeManager", ".cctor")]
        public static void Runtime_cctor() {
            RuntimeManager.s_townNameDefault = "Go-Go Town!";
        }

        [Restores("Core.Managers.Common.RuntimeManager", ".ctor")]
        public static void Runtime_ctor(RuntimeManager self) {
            self.OnRuntimeStateReady = new Callback();
            self.OnDeserializeComplete = new Callback();
        }

        // Unless a quit is pending the "continue after tutorial" flag is dropped; state and town name go back to defaults.
        [Restores("Core.Managers.Common.RuntimeManager", "OnGameExitInternal")]
        public static void Runtime_OnGameExitInternal(RuntimeManager self) {
            if (SingletonManager<GameManager>.Instance.m_quitPhase == GameManager.EQuitPhase.None)
                GameState_Run_In.__bf_ContinueToGameAfterTutorial() = false;
            RuntimeManager.__bf_RuntimeState(self) = RuntimeManager.ERuntimeState.None;
            self.m_townName = "Go-Go Town!";
        }

        // Every manager id (in GetManagerIds order) must resolve to a module; the network-serialisable ones read
        // their state from the packet.
        [Restores("Core.Managers.Common.RuntimeManager", "ReadNetworkSerialize")]
        public static void Runtime_ReadNetworkSerialize(RuntimeManager self, byte[] a_bytes) {
            ISerializableModule module = null;
            SerializerNetworkRead reader = new SerializerNetworkRead(a_bytes);
            List<UID> ids = self.GetManagerIds();
            for (int i = 0; i < ids.Count; i++) {
                if (!self.TryGetModule(ids[i], out module))
                    throw new SystemException(string.Format("Unable to find module with guid: {0}", ids[i]));
                if (module is INetworkSerializableModule networkModule) networkModule.NetworkSerialize(reader);
            }
        }

        [Restores("Core.Managers.Common.RuntimeManager", "WriteNetworkSerialize")]
        public static byte[] Runtime_WriteNetworkSerialize(RuntimeManager self) {
            ISerializableModule module = null;
            SerializerNetworkWrite writer = new SerializerNetworkWrite();
            List<UID> ids = self.GetManagerIds();
            for (int i = 0; i < ids.Count; i++) {
                if (!self.TryGetModule(ids[i], out module))
                    throw new SystemException(string.Format("Unable to find module with guid: {0}", ids[i]));
                if (module is INetworkSerializableModule networkModule) networkModule.NetworkSerialize(writer);
            }
            Serializer.__f_m_bw(writer).Flush();
            return Serializer.__f_m_ms(writer).ToArray();
        }
    }
}
