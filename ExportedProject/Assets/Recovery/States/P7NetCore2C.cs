using System;
using System.Collections.Generic;
using System.IO;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Types;
using Core.Managers;
using Core.Networking;
using Core.Player;
using Core.Pooling;
using Core.Serialization;
using Core.Utils;
using UnityEngine;
using LevelPosition = Core.Actors.Modules.PositionModule.Component.LevelPosition;

namespace GGT.Recovery.States {
    // par7 area "netcore2": NetworkComponents.SerializeUpdatedComponents (multiplayer server only).
    // Read from Ghidra + ISIL. BinaryWriter virtual slots: 7 Flush, 11 Write(byte), 19 Write(int), 20 Write(uint);
    // MemoryStream 12 get_Length, 13 get_Position, 14 set_Position, 41 GetBuffer. IActorComponent slot 3 = TryGet,
    // IComponentCollection slot 2 = get_IsPlayerOnlyComp. 0x184807E28 = 0.1f, 0x184808530 = 1000f.
    public static class P7NetCore2C {
        const string NC = "Core.Networking.NetworkComponents";

        [Restores(NC, "SerializeUpdatedComponents")]
        public static void SerializeUpdatedComponents(NetworkComponents self, ServerManager.ConnectionInfo a_connectionInfo, SerializerNetworkWrite a_writer,
            List<PositionModule.Component> a_playerPositions) {
            using (NetworkComponents.__f_s_serializeUpdatedComponents().Auto())
            using (ThreadSafeListPool<int>.Get(out List<int> removeActors)) {
                BinaryWriter bw = Serializer.__f_m_bw(a_writer);
                float now = NetworkMessage.NowSec;
                float resendAfter = Mathf.Max(0.1f, (float)a_connectionInfo.Latency.LatencyAverageMS * 2f / 1000f); // approx: inlined NetworkLatency.get_LatencyAverageMS
                foreach (KeyValuePair<int, NetworkComponents.PendingInfo> kv in NetworkComponents.__f_m_pending(self)) {
                    if (a_connectionInfo.ConnectionState != ConnectionState.CONNECTED) break;
                    int actorId = kv.Key;
                    Dictionary<SerializedComponentId, int> updateComps = kv.Value.UpdateComps;
                    Dictionary<SerializedComponentId, float> queuedSendComps = kv.Value.QueuedSendComps;
                    List<NetworkComponents.SentCompsInfo> sentComps = kv.Value.SentComps;
                    if (updateComps.Count == 0) continue;

                    NetworkComponents.NetworkLODState ackedLod = NetworkComponents.NetworkLODState.NONE;
                    LevelPosition ackedPos = default;
                    for (int i = 0; i < sentComps.Count; i++) {
                        NetworkComponents.SentCompsInfo sent = sentComps[i];
                        // native copies the entry before the "not acked yet" break, so the entry that stops the loop is used too
                        ackedPos = sent.Pos;
                        ackedLod = sent.LodState;
                        int ackPacketId = NetworkComponents.__f_m_ackPacketId(self);
                        if (sent.PacketId > ackPacketId) break;
                        if (sent.PacketId != ackPacketId) {
                            int diff = ackPacketId - sent.PacketId;
                            if (diff > 32) continue;
                            if ((NetworkComponents.__f_m_ackBitmap(self) & (1u << (diff - 1))) == 0) continue;
                        }
                        if (sentComps.Count > 1) {
                            sentComps.RemoveAt(i);
                            i--;
                        }
                        if (updateComps.TryGetValue(sent.CompId, out int pendingPacketId) && pendingPacketId <= sent.PacketId)
                            updateComps.Remove(sent.CompId);
                    }

                    if (!SingletonManager<ActorManager>.Instance.HasActor(actorId, true)) {
                        removeActors.Add(actorId);
                        continue;
                    }
                    NetworkComponents.NetworkLODState lod = self.GetNetworkLODState(actorId, a_playerPositions, a_connectionInfo, ackedLod, ackedPos);
                    ActorType rootType = SingletonManager<ActorManager>.Instance.GetActorType(Actor.GetRootActor(actorId));
                    ActorType type = SingletonManager<ActorManager>.Instance.GetActorType(actorId);
                    using (ThreadSafeListPool<SerializedComponentId>.Get(out List<SerializedComponentId> doneComps)) {
                        int parentId = Actor.GetParentActor(actorId);
                        int written = 0;
                        long lastCompPos = -1;
                        SerializedComponentId lastCompId = SerializedComponentId.Construction;
                        PositionModule.Component position = PositionModule.Component.Components.Get(actorId);
                        foreach (SerializedComponentId compId in updateComps.Keys) {
                            bool isMoveComp = compId == SerializedComponentId.Position || compId == SerializedComponentId.Movement
                                || compId == SerializedComponentId.Rotation;
                            if (isMoveComp) {
                                if (HoldModule.Component.Components.Has(actorId)) {
                                    doneComps.Add(compId);
                                    continue;
                                }
                                int authorityId = actorId;
                                if (VehicleModule.Component.Components.TryGet(actorId, out VehicleModule.Component vehicle)) {
                                    int driverId = vehicle.DriverActorId;
                                    if (driverId > 0 && SingletonManager<PlayerManager>.Instance.IsRemotePlayer(driverId)) authorityId = driverId;
                                }
                                if (!a_connectionInfo.ServerAuthoritativeActors.ContainsKey(authorityId)
                                    && a_connectionInfo.ClientAuthoritativeActors.Contains(authorityId)) continue;
                                if (!(rootType is AgentActorType) && !(rootType is VehicleActorType) && !(rootType is ItemActorType)
                                    && !(type is ItemActorType) && !(type is ModuleActorType))
                                    lod = NetworkComponents.NetworkLODState.LOD_0;
                            }
                            if (actorId < 1 || actorId > 4) {
                                if (NetworkingCore.SerializedComponentCollections[(int)compId].IsPlayerOnlyComp) {
                                    doneComps.Add(compId);
                                    continue;
                                }
                            }
                            IActorComponent comp = NetworkingCore.SerializedComponentsScratch[(int)compId];
                            if (!comp.TryGet(actorId)) {
                                doneComps.Add(compId);
                                continue;
                            }
                            int pendingPacket = updateComps[compId];
                            int j = sentComps.Count - 1;
                            for (; j >= 0; j--) {
                                if (sentComps[j].CompId == compId) break;
                            }
                            if (j >= 0) {
                                NetworkComponents.SentCompsInfo last = sentComps[j];
                                if (last.PacketId >= 0 && pendingPacket <= last.PacketId && resendAfter > now - last.SentAtSec) continue;
                            }
                            if (lod > NetworkComponents.NetworkLODState.LOD_0 && !NetworkComponents.__f_s_LODComponents().Contains(compId))
                                lod = NetworkComponents.NetworkLODState.LOD_0;
                            if (ackedLod == NetworkComponents.NetworkLODState.NONE || lod != ackedLod || lod == NetworkComponents.NetworkLODState.LOD_0) {
                                queuedSendComps.Remove(compId);
                            } else {
                                if (!queuedSendComps.TryGetValue(compId, out float sendAt)) {
                                    float delay = Rando.global.NextFloat(NetworkComponents.__f_s_LOD_SendIntervalsMin()[(int)lod],
                                        NetworkComponents.__f_s_LOD_SendIntervalsMax()[(int)lod]); // approx: inlined Rando.NextFloat(float, float) (restored)
                                    queuedSendComps[compId] = Time.time + delay;
                                    continue;
                                }
                                if (sendAt > Time.time) continue;
                                queuedSendComps.Remove(compId);
                            }
                            SerializerNetworkWrite shared = NetworkComponents.__f_m_sharedWriter(self);
                            shared.Reset();
                            comp.Serialize(NetworkComponents.__f_m_sharedWriter(self));
                            Serializer.__f_m_bw(NetworkComponents.__f_m_sharedWriter(self)).Flush();
                            byte[] buffer = Serializer.__f_m_ms(NetworkComponents.__f_m_sharedWriter(self)).GetBuffer();
                            int length = (int)Serializer.__f_m_ms(NetworkComponents.__f_m_sharedWriter(self)).Length;
                            if (isMoveComp && !VehicleModule.Component.Components.Has(actorId) && (actorId < 1 || actorId > 4)) {
                                PacketCacheManager cache = NetworkComponents.__f_m_packetCache(self);
                                bool matching = cache.HasMatchingPacket(actorId, compId, a_connectionInfo.AckedServerPacketId, buffer, length);
                                NetworkComponents.__f_m_packetCache(self).AddToCache(actorId, compId, buffer, length, a_connectionInfo.ServerPacketId);
                                if (matching) {
                                    doneComps.Add(compId);
                                    continue;
                                }
                            }
                            if (written++ == 0) {
                                if (parentId == actorId) {
                                    bw.Write((uint)actorId);
                                } else {
                                    bw.Write((uint)actorId | 0x80000000u);
                                    bw.Write(parentId);
                                }
                            }
                            lastCompPos = Serializer.__f_m_ms(a_writer).Position;
                            lastCompId = compId;
                            bw.Write((byte)compId);
                            if ((uint)(length + 1) <= 254u) {
                                bw.Write((byte)(length + 1));
                            } else {
                                bw.Write((byte)255);
                                bw.Write(length);
                            }
                            for (int i = 0; i < length; i++) bw.Write(buffer[i]);
                            sentComps.Add(new NetworkComponents.SentCompsInfo {
                                PacketId = NetworkComponents.__f_m_packetId(self),
                                CompId = compId,
                                Pos = PositionModule.Component.__f_m_levelPosition(ref position),
                                LodState = lod,
                                SentAtSec = now,
                            });
                        }
                        if (written > 0) {
                            long current = Serializer.__f_m_ms(a_writer).Position;
                            Serializer.__f_m_ms(a_writer).Position = lastCompPos;
                            bw.Write((byte)((int)lastCompId | 0x80));
                            Serializer.__f_m_ms(a_writer).Position = current;
                        }
                        foreach (SerializedComponentId compId in doneComps) {
                            updateComps.Remove(compId);
                            queuedSendComps.Remove(compId);
                        }
                    }
                }
                bw.Write(0u);
                foreach (int actorId in removeActors) NetworkComponents.__f_m_pending(self).Remove(actorId);
            }
        }
    }
}
