using System;
using System.Collections.Generic;
using System.IO;
using Core.Actors;
using Core.Actors.Modules;
using Core.Managers;
using Core.Networking;
using Core.Serialization;
using Core.Pooling;
using Core.Utils;
using UnityEngine;

namespace GGT.Recovery.States {
    // par7 area "netcore": NetworkComponents serialise / deserialise drivers (multiplayer only).
    // BinaryReader virtual slots: 10 ReadByte, 14 ReadUInt16, 15 ReadInt32; MemoryStream slot 13 get_Position.
    public static class P7NetCoreB {
        const string NC = "Core.Networking.NetworkComponents";

        [Restores(NC, "InitScratch")]
        public static void InitScratch(NetworkComponents self) {
            if (NetworkComponents.s_serializedComponentsScratch1 != null) return;
            NetworkComponents.s_serializedComponentsScratch1 = new IActorComponent[NetworkingCore.SerializedComponentsScratch.Length];
            NetworkComponents.s_serializedComponentsScratch2 = new IActorComponent[NetworkingCore.SerializedComponentsScratch.Length];
            for (int i = 0; i < NetworkingCore.SerializedComponentsScratch.Length; i++) {
                Type type = NetworkingCore.SerializedComponentsScratch[i].GetType();
                NetworkComponents.s_serializedComponentsScratch1[i] = (IActorComponent)Activator.CreateInstance(type);
                NetworkComponents.s_serializedComponentsScratch2[i] = (IActorComponent)Activator.CreateInstance(type);
            }
        }

        [Restores(NC, "DeserializeUpdates")]
        public static void DeserializeUpdates(NetworkComponents self, SerializerNetworkRead a_reader) {
            self.InitScratch();
            if (!self.DeserializeLevels(a_reader)) return;
            if (!self.DeserializeNewActors(a_reader)) return;
            if (!self.DeserializeUpdatedComponents(a_reader)) return;
            self.DeserializeRemovedComponents(a_reader); // approx: inlined DeserializeRemovedComponents (same statements, restored below)
        }

        [Restores(NC, "DeserializeRemovedComponents")]
        public static void DeserializeRemovedComponents(NetworkComponents self, SerializerNetworkRead a_reader) {
            BinaryReader br = Serializer.__f_m_br(a_reader);
            while (true) {
                int actorId = br.ReadInt32();
                if (actorId == 0) return;
                int count = br.ReadUInt16();
                bool hasActor = SingletonManager<ActorManager>.Instance.HasActor(actorId, true);
                for (int i = 0; i < count; i++) {
                    byte compId = br.ReadByte();
                    if (hasActor) self.OnComponentRemoved.Invoke(actorId, (SerializedComponentId)compId);
                }
            }
        }

        [Restores(NC, "DeserializeDestroyed")]
        public static void DeserializeDestroyed(NetworkComponents self, SerializerNetworkRead a_reader) {
            self.DeserializeDestroyedActors(a_reader); // approx: inlined DeserializeDestroyedActors (same statements, restored below)
        }

        [Restores(NC, "DeserializeDestroyedActors")]
        public static void DeserializeDestroyedActors(NetworkComponents self, SerializerNetworkRead a_reader) {
            BinaryReader br = Serializer.__f_m_br(a_reader);
            int count = br.ReadInt32();
            for (int i = 0; i < count; i++) {
                int actorId = br.ReadInt32();
                if (SingletonManager<ActorManager>.Instance.HasActor(actorId, true))
                    self.OnActorDestroyed.Invoke(actorId);
            }
        }

        // The two stream positions are read for the (stripped) NetworkProfileStats.AddBytesSent; native discards them.
        [Restores(NC, "SerializeUpdates")]
        public static void SerializeUpdates(NetworkComponents self, ServerManager.ConnectionInfo a_connectionInfo, SerializerNetworkWrite a_writer, List<PositionModule.Component> a_playerPositions) {
            long start = Serializer.__f_m_ms(a_writer).Position;
            self.SerializeLevels(a_connectionInfo, a_writer);
            self.SerializeNewActors(a_connectionInfo, a_writer);
            self.SerializeUpdatedComponents(a_connectionInfo, a_writer, a_playerPositions);
            self.SerializeRemovedComponents(a_connectionInfo, a_writer);
            long end = Serializer.__f_m_ms(a_writer).Position;
        }

        [Restores(NC, "SerializeDestroyed")]
        public static void SerializeDestroyed(NetworkComponents self, ServerManager.ConnectionInfo a_connectionInfo, SerializerNetworkWrite a_writer) {
            long start = Serializer.__f_m_ms(a_writer).Position;
            self.SerializeDestroyedActors(a_writer, a_connectionInfo);
            long end = Serializer.__f_m_ms(a_writer).Position;
        }

        // MemoryStream slots: 12 get_Length, 14 set_Position, 33 SetLength, 41 GetBuffer; BinaryWriter 7 Flush, 11 Write(byte),
        // 19 Write(int).
        [Restores(NC, "SerializeLevels")]
        public static void SerializeLevels(NetworkComponents self, ServerManager.ConnectionInfo a_connectionInfo, SerializerNetworkWrite a_writer) {
            Dictionary<Core.Level.LevelData.Level, Core.Grids.GridManager.Grid> grids = SingletonManager<Core.Grids.GridManager>.Instance.m_grids;
            BinaryWriter bw = Serializer.__f_m_bw(a_writer);
            bw.Write((byte)grids.Count);
            foreach (KeyValuePair<Core.Level.LevelData.Level, Core.Grids.GridManager.Grid> kv in grids) {
                SerializerNetworkWrite shared = NetworkComponents.__f_m_sharedWriter(self);
                Serializer.__f_m_ms(shared).SetLength(0);
                Serializer.__f_m_ms(shared).Position = 0;
                Core.Level.LevelData.Level level = kv.Key;
                level.Serialize(NetworkComponents.__f_m_sharedWriter(self));
                Serializer.__f_m_bw(NetworkComponents.__f_m_sharedWriter(self)).Flush();
                byte[] buffer = Serializer.__f_m_ms(NetworkComponents.__f_m_sharedWriter(self)).GetBuffer();
                int length = (int)Serializer.__f_m_ms(NetworkComponents.__f_m_sharedWriter(self)).Length;
                if (length + 1 > 254) {
                    bw.Write((byte)255);
                    bw.Write(length);
                } else {
                    bw.Write((byte)(length + 1));
                }
                for (int i = 0; i < length; i++) bw.Write(buffer[i]);
            }
        }

        [Restores(NC, "SerializeRemovedComponents")]
        public static void SerializeRemovedComponents(NetworkComponents self, ServerManager.ConnectionInfo a_connectionInfo, SerializerNetworkWrite a_writer) {
            foreach (List<KeyValuePair<int, SerializedComponentId>> list in NetworkComponents.__f_m_removedComponents(self).Values) {
                for (int i = 0; i < list.Count; i++) {
                    if (list[i].Key <= NetworkComponents.__f_m_ackPacketId(self)) {
                        list.RemoveAt(i);
                        i--;
                    }
                }
            }
            if (a_connectionInfo.ConnectionState == ConnectionState.CONNECTED) {
                foreach (KeyValuePair<int, List<KeyValuePair<int, SerializedComponentId>>> kv in NetworkComponents.__f_m_removedComponents(self)) {
                    List<KeyValuePair<int, SerializedComponentId>> list = kv.Value;
                    if (list.Count == 0) continue;
                    Serializer.__f_m_bw(a_writer).Write(kv.Key);
                    Serializer.__f_m_bw(a_writer).Write((ushort)list.Count);
                    foreach (KeyValuePair<int, SerializedComponentId> entry in list)
                        Serializer.__f_m_bw(a_writer).Write((byte)entry.Value);
                }
            }
            Serializer.__f_m_bw(a_writer).Write(0);
        }

        // 0x184807E28 = 0.1f, 0x184808530 = 1000f
        [Restores(NC, "SerializeDestroyedActors")]
        public static void SerializeDestroyedActors(NetworkComponents self, SerializerNetworkWrite a_writer, ServerManager.ConnectionInfo a_connectionInfo) {
            using (ThreadSafeListPool<int>.Get(out List<int> acked)) {
                foreach (KeyValuePair<int, NetworkComponents.DestroyedActorInfo> kv in NetworkComponents.__f_m_destroyedActors(self)) {
                    if (kv.Value.SentAtSec <= 0f) continue;
                    if (!self.IsPacketDefinitelyAcked(kv.Value.PacketId)) continue; // approx: inlined IsPacketDefinitelyAcked (same statements, restored in P7NetCoreA)
                    acked.Add(kv.Key);
                }
                foreach (int actorId in acked) NetworkComponents.__f_m_destroyedActors(self).Remove(actorId);
                if (a_connectionInfo.ConnectionState == ConnectionState.CONNECTED) {
                    float now = NetworkMessage.NowSec;
                    float resendAfter = Mathf.Max(0.1f, (float)a_connectionInfo.Latency.LatencyAverageMS * 2f / 1000f); // approx: inlined NetworkLatency.get_LatencyAverageMS
                    using (ThreadSafeListPool<int>.Get(out List<int> toSend)) {
                        foreach (KeyValuePair<int, NetworkComponents.DestroyedActorInfo> kv in NetworkComponents.__f_m_destroyedActors(self)) {
                            float sentAt = kv.Value.SentAtSec;
                            if (sentAt > 0f && resendAfter > now - sentAt) continue;
                            toSend.Add(kv.Key);
                        }
                        Serializer.__f_m_bw(a_writer).Write(toSend.Count);
                        foreach (int actorId in toSend) Serializer.__f_m_bw(a_writer).Write(actorId);
                        foreach (int actorId in toSend) {
                            NetworkComponents.__f_m_destroyedActors(self)[actorId] = new NetworkComponents.DestroyedActorInfo {
                                PacketId = NetworkComponents.__f_m_packetId(self),
                                SentAtSec = now,
                            };
                        }
                    }
                } else {
                    Serializer.__f_m_bw(a_writer).Write(0);
                }
            }
        }

        // BinaryReader slots 10 ReadByte, 15 ReadInt32; MemoryStream 12 get_Length, 13 get_Position, 14 set_Position.
        [Restores(NC, "DeserializeLevels")]
        public static bool DeserializeLevels(NetworkComponents self, SerializerNetworkRead a_reader) {
            BinaryReader br = Serializer.__f_m_br(a_reader);
            int count = br.ReadByte();
            for (int i = 0; i < count; i++) {
                int length = br.ReadByte() - 1;
                if (length == 254) length = br.ReadInt32();
                long start = Serializer.__f_m_ms(a_reader).Position;
                if (length < 0 || start + length > Serializer.__f_m_ms(a_reader).Length) {
                    Debug.LogException(new Exception(string.Format("Networked level {0} declares invalid length {1} (bytes remaining {2}) - aborting",
                        i, length, Serializer.__f_m_ms(a_reader).Length - start)));
                    return false;
                }
                Core.Level.LevelData.Level level = default;
                bool valid = true;
                try {
                    level.Serialize(a_reader);
                } catch (Exception e) {
                    valid = false;
                    Debug.LogException(new Exception(string.Format("Networked level {0} threw while deserializing", i), e));
                }
                long read = Serializer.__f_m_ms(a_reader).Position - start;
                if (read != length && valid) {
                    Debug.LogException(new Exception(string.Format("Networked level {0} read {1} bytes but {2} were written - dropping this level",
                        i, read, length)));
                    valid = false;
                }
                Serializer.__f_m_ms(a_reader).Position = start + length;
                if (!valid) continue;
                if (SingletonManager<Core.Grids.GridManager>.Instance.m_indexToGrid[level.LevelIndex] != null) continue;
                Core.Level.LevelData levelSO = SingletonManager<Core.Assets.AssetManager>.Instance.GetLevelSOByLevelIndex(level.LevelIndex);
                if (levelSO != null) {
                    SingletonManager<Core.Grids.GridManager>.Instance.CreateGrid(levelSO, -1, false, true);
                } else {
                    // approx: {0} argument reads a reused int temp; LevelIndex assumed
                    Core.Debugging.Log.Error(string.Format("Unable to resolve level: {0}, {1}", level.LevelIndex, level.GetGUIDSlow()));
                    Debug.LogException(new Exception("Unable to resolve level"));
                }
            }
            return true;
        }
    }
}
