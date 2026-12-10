using System;
using System.Collections.Generic;
using System.IO;
using Core.Actors;
using Core.Actors.Modules;
using Core.Managers;
using Core.Networking;
using Core.Pooling;
using Core.Serialization;
using Core.Utils;
using UnityEngine;

namespace GGT.Recovery.States {
    // par7 area "netcore2": NetworkComponents client-side deserialisers (multiplayer only).
    // BinaryReader virtual slots: 9 ReadBoolean, 10 ReadByte, 15 ReadInt32, 16 ReadUInt32; MemoryStream 12 get_Length,
    // 13 get_Position, 14 set_Position. IActorComponent slot 3 = TryGet(int); IChildSerializer slot 0 = Serialize(Serializer).
    public static class P7NetCore2B {
        const string NC = "Core.Networking.NetworkComponents";

        [Restores(NC, "DeserializeUpdatedComponents")]
        public static bool DeserializeUpdatedComponents(NetworkComponents self, SerializerNetworkRead a_reader) {
            BinaryReader br = Serializer.__f_m_br(a_reader);
            while (true) {
                uint header = br.ReadUInt32();
                if (header == 0) return true;
                int actorId;
                int sourceId;
                if ((header & 0x80000000u) == 0) {
                    actorId = (int)header;
                    sourceId = 0;
                } else {
                    actorId = (int)(header & 0x7fffffffu);
                    sourceId = br.ReadInt32();
                }
                bool more = true;
                while (more) {
                    byte b = br.ReadByte();
                    more = (b & 0x80) == 0;
                    int compId = b & 0x7f;
                    int length = br.ReadByte() - 1;
                    if (length == 254) length = br.ReadInt32();
                    long start = Serializer.__f_m_ms(a_reader).Position;
                    if (length < 0 || start + length > Serializer.__f_m_ms(a_reader).Length) {
                        Debug.LogException(new Exception(string.Format("Comp:{0} on actor {1} declares invalid length {2} (bytes remaining {3}) - aborting",
                            (SerializedComponentId)compId, actorId, length, Serializer.__f_m_ms(a_reader).Length - start)));
                        return false;
                    }
                    IActorComponent prevComp = NetworkComponents.s_serializedComponentsScratch1[compId];
                    prevComp.TryGet(actorId);
                    IActorComponent comp = NetworkComponents.s_serializedComponentsScratch2[compId];
                    comp.TryGet(actorId);
                    bool valid = true;
                    try {
                        comp.Serialize(a_reader);
                    } catch (Exception e) {
                        valid = false;
                        Debug.LogException(new Exception(string.Format("Networked component {0} on actor {1} threw while deserializing",
                            (SerializedComponentId)compId, actorId), e));
                    }
                    long read = Serializer.__f_m_ms(a_reader).Position - start;
                    if (read != length && valid) {
                        Debug.LogException(new Exception(string.Format("Networked component {0} on actor {1} read {2} bytes but {3} were written - dropping this component update",
                            (SerializedComponentId)compId, actorId, read, length)));
                        valid = false;
                    }
                    Serializer.__f_m_ms(a_reader).Position = start + length;
                    if (valid) self.OnUpdateComponent.Invoke(actorId, sourceId, (SerializedComponentId)compId, prevComp, comp);
                }
            }
        }

        [Restores(NC, "DeserializeNewActors")]
        public static bool DeserializeNewActors(NetworkComponents self, SerializerNetworkRead a_reader) {
            using (ThreadSafeListPool<int>.Get(out List<int> actorIds)) {
                BinaryReader br = Serializer.__f_m_br(a_reader);
                int count = br.ReadInt32();
                for (int i = 0; i < count; i++) {
                    bool isLocalPlayer = br.ReadBoolean();
                    bool isInterp = br.ReadBoolean();
                    int length = br.ReadByte() - 1;
                    if (length == 254) length = br.ReadInt32();
                    long start = Serializer.__f_m_ms(a_reader).Position;
                    if (length < 0 || start + length > Serializer.__f_m_ms(a_reader).Length) {
                        Debug.LogException(new Exception(string.Format("New actor {0} declares invalid length {1} (bytes remaining {2}) - aborting",
                            i, length, Serializer.__f_m_ms(a_reader).Length - start)));
                        return false;
                    }
                    Actor actor = new Actor();
                    bool valid = true;
                    try {
                        actor.Serialize(a_reader);
                    } catch (Exception e) {
                        valid = false;
                        Debug.LogException(new Exception(string.Format("New actor {0} threw while deserializing", i), e));
                    }
                    long read = Serializer.__f_m_ms(a_reader).Position - start;
                    if (read != length && valid) {
                        Debug.LogException(new Exception(string.Format("New actor {0} read {1} bytes but {2} were written - dropping this actor",
                            i, read, length)));
                        valid = false;
                    }
                    Serializer.__f_m_ms(a_reader).Position = start + length;
                    actorIds.Add(valid ? Actor.__f_m_id(actor) : -1);
                    if (valid) self.OnNewActor.Invoke(actor, isLocalPlayer, isInterp);
                }
                self.OnPreInitNewActors.Invoke();
                for (int i = 0; i < count; i++) {
                    int compCount = br.ReadByte();
                    int actorId = actorIds[i];
                    for (int c = 0; c < compCount; c++) {
                        int compId = br.ReadByte();
                        int length = br.ReadByte() - 1;
                        if (length == 254) length = br.ReadInt32();
                        long start = Serializer.__f_m_ms(a_reader).Position;
                        if (length < 0 || start + length > Serializer.__f_m_ms(a_reader).Length) {
                            Debug.LogException(new Exception(string.Format("New-actor component {0} on actor {1} declares invalid length {2}; aborting packet parse",
                                (SerializedComponentId)compId, actorId, length)));
                            return false;
                        }
                        if (actorId < 0) {
                            Serializer.__f_m_ms(a_reader).Position = start + length;
                            continue;
                        }
                        IActorComponent prevComp = NetworkComponents.s_serializedComponentsScratch1[compId];
                        prevComp.TryGet(actorId);
                        IActorComponent comp = NetworkComponents.s_serializedComponentsScratch2[compId];
                        comp.TryGet(actorId);
                        bool valid = true;
                        try {
                            comp.Serialize(a_reader);
                        } catch (Exception e) {
                            valid = false;
                            Debug.LogException(new Exception(string.Format("New-actor component {0} on actor {1} threw while deserializing",
                                (SerializedComponentId)compId, actorId), e));
                        }
                        long read = Serializer.__f_m_ms(a_reader).Position - start;
                        if (read != length && valid) {
                            Debug.LogException(new Exception(string.Format("New-actor component {0} on actor {1} read {2} bytes but {3} were written; realigning and dropping this component",
                                (SerializedComponentId)compId, actorId, read, length)));
                            valid = false;
                        }
                        Serializer.__f_m_ms(a_reader).Position = start + length;
                        if (valid) self.OnNewComponent.Invoke(actorId, (SerializedComponentId)compId, prevComp, comp);
                    }
                }
                self.OnPostInitNewActors.Invoke();
                return true;
            }
        }
            // BinaryWriter virtual slots: 7 Flush, 10 Write(bool), 11 Write(byte), 19 Write(int); MemoryStream 12 get_Length,
        // 14 set_Position, 33 SetLength, 41 GetBuffer. 0x184807E28 = 0.1f, 0x184808530 = 1000f.
        [Restores(NC, "SerializeNewActors")]
        public static void SerializeNewActors(NetworkComponents self, ServerManager.ConnectionInfo a_connectionInfo, SerializerNetworkWrite a_writer) {
            BinaryWriter bw = Serializer.__f_m_bw(a_writer);
            Dictionary<int, NetworkComponents.NewActorInfo> newActors = NetworkComponents.__f_m_newActors(self);
            using (ThreadSafeListPool<int>.Get(out List<int> remove)) {
                foreach (KeyValuePair<int, NetworkComponents.NewActorInfo> kv in newActors) {
                    int actorId = kv.Key;
                    NetworkComponents.NewActorInfo info = kv.Value;
                    if (info.SentAtSec > 0f && self.IsPacketDefinitelyAcked(info.PacketId)) {
                        remove.Add(actorId);
                    } else if (!SingletonManager<ActorManager>.Instance.HasActor(actorId, true)) {
                        remove.Add(actorId);
                    }
                }
                foreach (int actorId in remove) newActors.Remove(actorId);
                if (a_connectionInfo.ConnectionState != ConnectionState.CONNECTED) {
                    Serializer.__f_m_bw(a_writer).Write(0);
                    return;
                }
                float now = NetworkMessage.NowSec;
                float resendAfter = Mathf.Max(0.1f, (float)a_connectionInfo.Latency.LatencyAverageMS * 2f / 1000f); // approx: inlined NetworkLatency.get_LatencyAverageMS
                using (ThreadSafeListPool<int>.Get(out List<int> toSend)) {
                    foreach (KeyValuePair<int, NetworkComponents.NewActorInfo> kv in newActors) {
                        float sentAt = kv.Value.SentAtSec;
                        if (sentAt <= 0f || resendAfter <= now - sentAt) toSend.Add(kv.Key);
                    }
                    bw.Write(toSend.Count);
                    SerializerNetworkWrite shared = NetworkComponents.__f_m_sharedWriter(self);
                    foreach (int actorId in toSend) {
                        NetworkComponents.NewActorInfo info = newActors[actorId];
                        bw.Write(info.IsLocalPlayer);
                        bw.Write(info.IsInterp);
                        shared = NetworkComponents.__f_m_sharedWriter(self);
                        Serializer.__f_m_ms(shared).SetLength(0);
                        Serializer.__f_m_ms(shared).Position = 0;
                        NetworkComponents.__f_m_sharedWriter(self).SerializeClass(info.Actor);
                        Serializer.__f_m_bw(NetworkComponents.__f_m_sharedWriter(self)).Flush();
                        byte[] buffer = Serializer.__f_m_ms(NetworkComponents.__f_m_sharedWriter(self)).GetBuffer();
                        int length = (int)Serializer.__f_m_ms(NetworkComponents.__f_m_sharedWriter(self)).Length;
                        if ((uint)(length + 1) < 255u) {
                            bw.Write((byte)(length + 1));
                        } else {
                            bw.Write((byte)255);
                            bw.Write(length);
                        }
                        for (int i = 0; i < length; i++) bw.Write(buffer[i]);
                    }
                    foreach (int actorId in toSend) {
                        NetworkComponents.NewActorInfo info = newActors[actorId];
                        SortedSet<SerializedComponentId> comps = info.Components;
                        bw.Write((byte)comps.Count);
                        foreach (SerializedComponentId compId in comps) {
                            bw.Write((byte)compId);
                            IActorComponent comp = NetworkingCore.SerializedComponentsScratch[(int)compId];
                            comp.TryGet(Actor.__f_m_id(info.Actor));
                            NetworkComponents.__f_m_sharedWriter(self).Reset();
                            comp.Serialize(NetworkComponents.__f_m_sharedWriter(self));
                            Serializer.__f_m_bw(NetworkComponents.__f_m_sharedWriter(self)).Flush();
                            byte[] buffer = Serializer.__f_m_ms(NetworkComponents.__f_m_sharedWriter(self)).GetBuffer();
                            int length = (int)Serializer.__f_m_ms(NetworkComponents.__f_m_sharedWriter(self)).Length;
                            bw.WriteEncodedInt(length);
                            for (int i = 0; i < length; i++) bw.Write(buffer[i]);
                        }
                    }
                    foreach (int actorId in toSend) {
                        NetworkComponents.NewActorInfo info = newActors[actorId];
                        info.PacketId = NetworkComponents.__f_m_packetId(self);
                        info.SentAtSec = now;
                        newActors[actorId] = info;
                    }
                }
            }
        }
    }
}
