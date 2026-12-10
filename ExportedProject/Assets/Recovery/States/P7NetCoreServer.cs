using System.Collections.Generic;
using System.IO;
using System.Linq;
using Core.Actors;
using Core.Actors.InputActions;
using Core.Actors.Modules;
using Core.GameData;
using Core.Level;
using Core.Grids;
using Core.Input.Wrapper;
using Core.Level;
using Core.Managers;
using Core.Managers.Common;
using Core.Networking;
using Core.Networking.Messages;
using Core.Player;
using Core.Serialization;
using Core.Pooling;
using Core.Utils;
using Core.Tools.Extensions;
using Core.Sim.Systems.Agenda;

namespace GGT.Recovery.States {
    // par7 area "netcore": Core.Networking.ServerManager methods (these run in single-player too: staged merge).
    // Translated from Ghidra pseudocode + ISIL. BinaryWriter virtual slots: 7 Flush, 11 Write(byte), 12 Write(byte[]),
    // 19 Write(int), 20 Write(uint), 23 Write(float), 24 Write(string).
    public static class P7NetCoreServer {
        const string T = "Core.Networking.ServerManager";

        // Runs at boot (ServerManager.InitInternal). IComponentCollection interface slots: 1 set_SerializedComponentId,
        // 3 set_IsPlayerOnlyComp, 5 set_NetworkSendOnCommit. Needs NetworkingCore..cctor (P7NetCoreC).
        [Restores(T, "InitNetworkSerialisation")]
        public static void InitNetworkSerialisation(ServerManager self) {
            for (int i = 0; i < NetworkingCore.SerializedComponentCollections.Length; i++) {
                SerializedComponentId id = NetworkingCore.SerializedComponentIds[i];
                NetworkingCore.SerializedComponentCollections[i].SerializedComponentId = id;
                NetworkingCore.SerializedComponentCollections[i].IsPlayerOnlyComp = NetworkingCore.PlayerOnlyComps.Contains(id);
                NetworkingCore.SerializedComponentCollections[i].NetworkSendOnCommit = !NetworkingCore.DoNotSendOnCommit.Contains(id);
            }
        }

        // 0x180986b50
        [Restores(T, "SendTerrainInit")]
        public static void SendTerrainInit(SerializerNetworkWrite a_writer) {
            Dictionary<LevelData.Level, GridManager.Grid> grids = SingletonManager<GridManager>.Instance.m_grids;
            int count = grids.Count;
            a_writer.AddInt(a_writer.Version, ref count, 0);
            foreach (KeyValuePair<LevelData.Level, GridManager.Grid> kv in grids) {
                GridManager.Grid grid = kv.Value;
                LevelData.Level level = Grid2D.__f_m_level(grid); // approx: inlined Grid2D.get_Level
                level.Serialize(a_writer);
                a_writer.SerializeClass(grid);
            }
        }

        [Restores(T, "SerializePlayerInputAction")]
        public static void SerializePlayerInputAction(ServerManager self, ServerManager.ConnectionInfo a_connection, SerializerNetworkWrite a_writer) {
            foreach (int playerId in a_connection.PlayerIds) {
                if (playerId < 1) continue;
                if (!SingletonManager<PlayerManager>.Instance.m_players.TryGetValue(playerId, out PlayerWrapperBase _)) continue;
                self.m_playerInputActions.TryGetValue(playerId, out PlayerInputAction action);
                Serializer.__f_m_bw(a_writer).Write(playerId);
                Serializer.__f_m_bw(a_writer).WriteSO(action);
            }
            Serializer.__f_m_bw(a_writer).Write(0);
        }

        [Restores(T, "SendInitAnimData")]
        public static void SendInitAnimData(ServerManager self, ServerManager.ConnectionInfo a_connectionInfo) {
            if (a_connectionInfo.ServerPacketId >= 1) return;
            foreach (KeyValuePair<int, ActorEventModule.Component> kv in ActorEventModule.Component.Components.Actors) {
                int actorId = kv.Key;
                foreach (ActorEventSO.Instance instance in kv.Value.Events) {
                    ActorEventSO.InstanceData data = instance.Data;
                    if (data == null || data.IsComplete) continue;
                    var msg = new NetworkMessage_AnimEvent_BindAtTime();
                    msg.ActorId = actorId;
                    msg.Event = instance.eventRef;
                    msg.FadeOut = data.FadeOnComplete;
                    msg.Time = data.Time;
                    INetworkMessage.Send(NetworkMessage.MessageType.ANIM_EVENT_BIND_AT_TIME, msg, false);
                }
            }
        }

        [Restores(T, "SendInitData")]
        public static void SendInitData(ServerManager self, ServerManager.ConnectionInfo a_connectionInfo, ref SerializerNetworkWrite a_writer) {
            if (a_connectionInfo.ServerPacketId > 0) return;
            GameModeData.Instance world = SingletonManager<GameDataManager>.Instance.m_worldInstanceData;
            WorldData worldData = GameModeData.Instance.__f_m_activeWorldData(world);
            LevelData levelData = GameModeData.Instance.__f_m_primaryLevelData(world);
            a_writer.AddSO(a_writer.Version, ref worldData, null);
            a_writer.AddSO(a_writer.Version, ref levelData, null);
            BinaryWriter bw = Serializer.__f_m_bw(a_writer);
            bw.Write(SingletonManager<RuntimeManager>.Instance.TownName); // inlined BinaryWriterExtensions.WriteString
            ServerManager.SendTerrainInit(a_writer);
            byte[] runtime = SingletonManager<RuntimeManager>.Instance.WriteNetworkSerialize();
            Serializer.__f_m_bw(a_writer).Write(runtime.Length);
            Serializer.__f_m_bw(a_writer).Write(runtime);
            IAgendaSystem.Get.WriteHostData(a_writer);
            SingletonManager<RuntimeDataManager>.Instance.GetOrCreateMPData(out ActorInfoRuntimeData info);
            SerializerNetworkWrite writer = a_writer;
            writer.AddDictionary(0, ref ActorInfoRuntimeData.__f_m_playerInteractionTargets(info), new Dictionary<int, int>(), SerializationExtensions.__f_s_serializeIntInt()); // inlined SerializationExtensions.AddIntIntDictionary
            writer.AddDictionary(0, ref ActorInfoRuntimeData.__f_m_playerBuildDrones(info), new Dictionary<int, int>(), SerializationExtensions.__f_s_serializeIntInt()); // inlined SerializationExtensions.AddIntIntDictionary
            writer.AddHashSet(0, ref ActorInfoRuntimeData.__f_m_disabledActions(info), new HashSet<int>());
        }

        // MemoryStream slot 13 get_Position: the positions are read for the stripped NetworkProfileStats, native discards them.
        // 0x184807E28 = 0.1f, 0x184808530 = 1000f
        [Restores(T, "SendGameState")]
        public static void SendGameState(ServerManager self, ServerManager.ConnectionInfo a_connectionInfo, SerializerNetworkWrite a_writer) {
            self.SendInitData(a_connectionInfo, ref a_writer);
            SingletonManager<Core.Calendar.CalendarManager>.Instance.Serialize(a_writer);
            a_connectionInfo.NetworkComps.SetPacketInfo(a_connectionInfo.ServerPacketId, a_connectionInfo.AckedServerPacketId,
                a_connectionInfo.AckedServerPacketBitmap); // approx: inlined NetworkComponents.SetPacketInfo (restored in P7NetCoreA)
            if (a_connectionInfo.ConnectionState != ConnectionState.CONNECTED)
                a_connectionInfo.PreUpdateMessages.Clear();
            float now = NetworkMessage.NowSec;
            float timeout = UnityEngine.Mathf.Max(0.1f, (float)a_connectionInfo.Latency.LatencyAverageMS * 2f / 1000f); // approx: inlined NetworkLatency.get_LatencyAverageMS
            a_connectionInfo.PreUpdateMessages.RequeueTimedOut(now, timeout);
            a_connectionInfo.Messages.RequeueTimedOut(now, timeout);
            a_connectionInfo.PreUpdateMessages.Serialize(a_writer, a_connectionInfo.ServerPacketId, now, null, null, false);
            self.SerializePlayerInputAction(a_connectionInfo, a_writer);
            self.SendNewActors(a_connectionInfo);
            self.SendUpdateComponents(a_connectionInfo);
            self.SendRemovedComponents(a_connectionInfo);
            self.SendDestroyedActors(a_connectionInfo);
            self.SendInitAnimData(a_connectionInfo);
            a_connectionInfo.InitialNewActorsSet = true;
            using (ThreadSafeListPool<PositionModule.Component>.Get(out List<PositionModule.Component> positions)) {
                foreach (int playerId in a_connectionInfo.PlayerIds) {
                    if (playerId <= 0) continue;
                    PositionModule.Component.Components.TryGet(playerId, out PositionModule.Component pos);
                    positions.Add(pos);
                }
                // approx: inlined NetworkComponents.SerializeUpdates (same statements, restored in P7NetCoreB)
                NetworkComponents comps = a_connectionInfo.NetworkComps;
                long start = Serializer.__f_m_ms(a_writer).Position;
                comps.SerializeLevels(a_connectionInfo, a_writer);
                comps.SerializeNewActors(a_connectionInfo, a_writer);
                comps.SerializeUpdatedComponents(a_connectionInfo, a_writer, positions);
                comps.SerializeRemovedComponents(a_connectionInfo, a_writer);
                long end = Serializer.__f_m_ms(a_writer).Position;
                a_connectionInfo.Messages.Serialize(a_writer, a_connectionInfo.ServerPacketId, now, a_connectionInfo.PlayerCameraPositions,
                    positions, a_connectionInfo.ConnectionState != ConnectionState.CONNECTED);
                // approx: inlined NetworkComponents.SerializeDestroyed (same statements, restored in P7NetCoreB)
                comps = a_connectionInfo.NetworkComps;
                start = Serializer.__f_m_ms(a_writer).Position;
                comps.SerializeDestroyedActors(a_writer, a_connectionInfo);
                end = Serializer.__f_m_ms(a_writer).Position;
            }
        }

        [Restores(T, "CloneCompUpdateDataToConnection")]
        public static void CloneCompUpdateDataToConnection(ServerManager self, ServerManager.ConnectionInfo a_connectionInfo) {
            foreach (int actorId in self.NewActors) a_connectionInfo.NewActors.Add(actorId);
            foreach (int actorId in self.DestroyedActors) a_connectionInfo.DestroyedActors.Add(actorId);
            foreach (long key in self.UpdatedComps) a_connectionInfo.UpdatedComps.Add(key);
            foreach (long key in self.NewComps) a_connectionInfo.NewComps.Add(key);
            foreach (KeyValuePair<int, List<SerializedComponentId>> kv in self.RemovedComps) {
                foreach (SerializedComponentId comp in kv.Value)
                    a_connectionInfo.RemovedComps.CreateAndAdd(kv.Key, comp);
            }
        }

        // IActorComponent interface slot 3 = TryGet(int).
        [Restores(T, "SendNewActors")]
        public static void SendNewActors(ServerManager self, ServerManager.ConnectionInfo a_connectionInfo) {
            using (ThreadSafeHashSetPool<int>.Get(out HashSet<int> pooled)) {
                HashSet<int> newActors = a_connectionInfo.NewActors;
                HashSet<long> newComps = a_connectionInfo.NewComps;
                if (!a_connectionInfo.InitialNewActorsSet) {
                    self.m_newActorsScratch.Clear();
                    newActors = self.m_newActorsScratch;
                    PositionModule.Component.Components.GetActors(self.m_newActorsScratch);
                    self.m_newCompsScratch.Clear();
                    newComps = self.m_newCompsScratch;
                    foreach (int actorId in newActors) {
                        for (int i = 0; i < NetworkingCore.SerializedComponentsScratch.Length; i++) {
                            if (NetworkingCore.SerializedComponentsScratch[i].TryGet(actorId))
                                self.m_newCompsScratch.Add(((long)actorId << 32) | (uint)NetworkingCore.SerializedComponentIds[i]);
                        }
                    }
                }
                foreach (int actorId in newActors) {
                    if (SingletonManager<ActorManager>.Instance.GetActorType(actorId) is Core.Actors.Types.LogicActorType) continue;
                    bool isLocalPlayer = a_connectionInfo.PlayerIds.Contains(actorId);
                    bool isInterp = false;
                    if (MoveableModule.Component.Components.Has(actorId)
                        || Core.Actors.Modules.Spawning.SpawnerModule.Component.Components.Has(actorId)
                        || CollectableModule.Component.Components.Has(actorId))
                        isInterp = !a_connectionInfo.PlayerIds.Contains(actorId);
                    a_connectionInfo.NetworkComps.AddActor(actorId, isLocalPlayer, isInterp);
                }
                foreach (long key in newComps) {
                    int actorId = (int)(key >> 32);
                    if (SingletonManager<ActorManager>.Instance.GetActorType(actorId) is Core.Actors.Types.LogicActorType) continue;
                    a_connectionInfo.NetworkComps.AddNewComponent(actorId, (SerializedComponentId)(int)key);
                }
                self.m_newActorsScratch.Clear();
                self.m_newCompsScratch.Clear();
            }
        }
    }
}
