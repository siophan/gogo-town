using System.Collections.Generic;
using System.Linq;
using Core.Actors;
using Core.Actors.Components;
using Core.Actors.Modules;
using Core.Managers;
using Core.Networking;

namespace GGT.Recovery.States {
    // Core.Networking.ServerManager: component bookkeeping handed to NetworkComponents (pass 10, area "server").
    // Translated from the ISIL dump + objdump of GameAssembly.dll. IComponentCollection interface slots (order of
    // the ComponentCollection`1 vtable): 1 set_SerializedComponentId, 3 set_IsPlayerOnlyComp, 5 set_NetworkSendOnCommit.
    public static class R10ServerComponents {
        const string T = "Core.Networking.ServerManager";

        // NOT bound (follow-up, boot safety): ServerManager.InitInternal calls this at boot and NetworkingCore has no
        // restored static constructor, so its arrays are null and this would throw. Bind it to
        // ServerManager.InitNetworkSerialisation again once NetworkingCore..cctor is restored.
        public static void InitNetworkSerialisation_Unbound(ServerManager self) {
            IComponentCollection[] collections = NetworkingCore.SerializedComponentCollections;
            for (int i = 0; i < collections.Length; i++) {
                SerializedComponentId id = NetworkingCore.SerializedComponentIds[i];
                collections[i].SerializedComponentId = id;
                collections[i].IsPlayerOnlyComp = NetworkingCore.PlayerOnlyComps.Contains(id);
                collections[i].NetworkSendOnCommit = !NetworkingCore.DoNotSendOnCommit.Contains(id);
            }
        }

        // 0x180988fb0
        [Restores(T, "TryGetValidActor")]
        public static bool TryGetValidActor(ServerManager self, int a_actorId, out Actor a_actorOut) {
            a_actorOut = null;
            if (GhostingModule.Component.Components.Has(a_actorId)) return false;
            if (!ActorComponent.Components.Has(a_actorId)) return false;
            return SingletonManager<ActorManager>.Instance.TryGetActor(a_actorId, out a_actorOut);
        }

        // 0x1809886f0
        [Restores(T, "SendUpdateComponents")]
        public static void SendUpdateComponents(ServerManager self, ServerManager.ConnectionInfo a_connectionInfo) {
            if (!a_connectionInfo.InitialNewActorsSet) return;
            foreach (long key in a_connectionInfo.UpdatedComps) {
                int actorId = (int)(key >> 32);
                // Inlined TryGetValidActor.
                if (GhostingModule.Component.Components.Has(actorId)) continue;
                if (!ActorComponent.Components.Has(actorId)) continue;
                if (!SingletonManager<ActorManager>.Instance.TryGetActor(actorId, out Actor _)) continue;
                a_connectionInfo.NetworkComps.AddUpdatedComponent(actorId, (SerializedComponentId)(int)key);
            }
        }

        // 0x180988a40
        [Restores(T, "SendRemovedComponents")]
        public static void SendRemovedComponents(ServerManager self, ServerManager.ConnectionInfo a_connectionInfo) {
            foreach (KeyValuePair<int, List<SerializedComponentId>> kv in a_connectionInfo.RemovedComps) {
                foreach (SerializedComponentId comp in kv.Value)
                    a_connectionInfo.NetworkComps.AddRemovedComponent(kv.Key, comp);
            }
        }

        // 0x180988d70. The body of NetworkComponents.AddDestroyedActor is inlined natively (that method is still a
        // placeholder, so the statements are written out).
        [Restores(T, "SendDestroyedActors")]
        public static void SendDestroyedActors(ServerManager self, ServerManager.ConnectionInfo a_connectionInfo) {
            foreach (int actorId in a_connectionInfo.DestroyedActors) {
                NetworkComponents comps = a_connectionInfo.NetworkComps;
                Dictionary<int, NetworkComponents.DestroyedActorInfo> destroyed = NetworkComponents.__f_m_destroyedActors(comps);
                if (destroyed.ContainsKey(actorId)) continue;
                destroyed[actorId] = new NetworkComponents.DestroyedActorInfo {
                    PacketId = NetworkComponents.__f_m_packetId(comps),
                    SentAtSec = 0f,
                };
            }
        }
    }
}
