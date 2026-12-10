using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Components;
using Core.Actors.Modules;
using Core.Calendar;
using Core.Managers;
using Core.Networking;
using Core.Networking.Chat;
using Core.Pooling;
using Core.Serialization;
using Core.Tools.Extensions;
using Core.UI.Visuals.Notifications;
using Core.Utils;
using UnityEngine;

namespace GGT.Recovery.States {
    // par7 area "netcore": NetworkLatency, the small bookkeeping methods and constructors of NetworkComponents,
    // ChatNotification / UIV_ChatNotificationItem, NetworkProfileStats. Translated from Ghidra pseudocode + ISIL/objdump.
    public static class P7NetCoreA {
        const string NL = "Core.Networking.NetworkLatency";
        const string NC = "Core.Networking.NetworkComponents";

        // ---------------- NetworkLatency ----------------

        [Restores(NL, "get_LatencyMS")]
        public static int NL_get_LatencyMS(NetworkLatency self) {
            return Mathf.RoundToInt(NetworkLatency.__f_m_latency(self));
        }

        [Restores(NL, "get_LatencyAverageMS")]
        public static int NL_get_LatencyAverageMS(NetworkLatency self) {
            return Mathf.RoundToInt(NetworkLatency.__f_m_smoothedLatency(self));
        }

        [Restores(NL, "OnPacketSent")]
        public static void NL_OnPacketSent(NetworkLatency self, int a_packetId) {
            NetworkLatency.__f_m_sentTimes(self)[a_packetId] = Time.realtimeSinceStartup;
        }

        // 0x184807E28 = 0.1f, 0x184808530 = 1000f
        [Restores(NL, "OnPacketAcked")]
        public static void NL_OnPacketAcked(NetworkLatency self, int a_ackPacketId) {
            float now = Time.realtimeSinceStartup;
            Dictionary<int, float> sent = NetworkLatency.__f_m_sentTimes(self);
            int best = -1;
            foreach (KeyValuePair<int, float> kv in sent) {
                if (kv.Key <= a_ackPacketId && best < kv.Key) best = kv.Key;
            }
            if (best == -1) return;
            if (!NetworkLatency.__f_m_sentTimes(self).Remove(best, out float sentAt)) return;
            using (ThreadSafeListPool<int>.Get(out List<int> older)) {
                foreach (KeyValuePair<int, float> kv in NetworkLatency.__f_m_sentTimes(self)) {
                    if (kv.Key <= a_ackPacketId) older.Add(kv.Key);
                }
                foreach (int id in older) NetworkLatency.__f_m_sentTimes(self).Remove(id);
                float latency = (now - sentAt) * 1000f;
                if (latency < 0f) return;
                NetworkLatency.__f_m_latency(self) = latency;
                float smoothed = NetworkLatency.__f_m_smoothedLatency(self);
                if (0f < smoothed) latency = (latency - smoothed) * 0.1f + smoothed;
                NetworkLatency.__f_m_smoothedLatency(self) = latency;
                NetworkLatency.__f_m_lastAckAt(self) = now;
            }
        }

        [Restores(NL, "Update")]
        public static void NL_Update(NetworkLatency self) {
            float now = Time.realtimeSinceStartup;
            float lastAck = NetworkLatency.__f_m_lastAckAt(self);
            if (lastAck <= 0f) return;
            float since = now - lastAck;
            if (since <= NetworkLatency.__f_s_inflateDelaySec()) return;
            float latency = NetworkLatency.__f_m_latency(self);
            if (latency < 0f) latency = 0f;
            float inflated = (since - NetworkLatency.__f_s_inflateDelaySec()) * 1000f + latency;
            NetworkLatency.__f_m_latency(self) = inflated;
            float smoothed = NetworkLatency.__f_m_smoothedLatency(self);
            if (smoothed < inflated) smoothed = inflated;
            NetworkLatency.__f_m_smoothedLatency(self) = smoothed;
        }

        [Restores(NL, ".ctor")]
        public static void NL_ctor(NetworkLatency self) {
            NetworkLatency.__f_m_sentTimes(self) = new Dictionary<int, float>();
            NetworkLatency.__f_m_lastAckAt(self) = -1f;
        }

        [Restores(NL, ".cctor")]
        public static void NL_cctor() {
            NetworkLatency.__f_s_inflateDelaySec() = 1f;
        }

        // ---------------- NetworkComponents (small) ----------------

        [Restores(NC, "SetPacketInfo")]
        public static void NC_SetPacketInfo(NetworkComponents self, int a_packetId, int a_ackPacketId, uint a_ackBitmap) {
            NetworkComponents.__f_m_packetId(self) = a_packetId;
            NetworkComponents.__f_m_ackPacketId(self) = a_ackPacketId;
            NetworkComponents.__f_m_ackBitmap(self) = a_ackBitmap;
        }

        [Restores(NC, "IsPacketDefinitelyAcked")]
        public static bool NC_IsPacketDefinitelyAcked(NetworkComponents self, int a_packetId) {
            int ack = NetworkComponents.__f_m_ackPacketId(self);
            if (a_packetId > ack) return false;
            if (a_packetId == ack) return true;
            int diff = ack - a_packetId;
            if (diff > 32) return false;
            return (NetworkComponents.__f_m_ackBitmap(self) & (1u << (diff - 1))) != 0;
        }

        [Restores(NC, "AddDestroyedActor")]
        public static void NC_AddDestroyedActor(NetworkComponents self, int a_actorId) {
            if (NetworkComponents.__f_m_destroyedActors(self).ContainsKey(a_actorId)) return;
            NetworkComponents.__f_m_destroyedActors(self)[a_actorId] = new NetworkComponents.DestroyedActorInfo {
                PacketId = NetworkComponents.__f_m_packetId(self),
                SentAtSec = 0f,
            };
        }

        [Restores(NC, "AddRemovedComponent")]
        public static void NC_AddRemovedComponent(NetworkComponents self, int a_actorId, SerializedComponentId a_componentId) {
            NetworkComponents.__f_m_removedComponents(self).CreateAndAdd(a_actorId,
                new KeyValuePair<int, SerializedComponentId>(NetworkComponents.__f_m_packetId(self), a_componentId));
        }

        [Restores(NC, "TryGetValidActor")]
        public static bool NC_TryGetValidActor(NetworkComponents self, int a_actorId, out Actor a_actorOut) {
            a_actorOut = null;
            if (GhostingModule.Component.Components.Has(a_actorId)) return false;
            if (!ActorComponent.Components.Has(a_actorId)) return false;
            return SingletonManager<ActorManager>.Instance.TryGetActor(a_actorId, out a_actorOut);
        }

        [Restores(NC, "AddActor")]
        public static void NC_AddActor(NetworkComponents self, int a_actorId, bool a_isLocalPlayer, bool a_isInterp) {
            if (!self.TryGetValidActor(a_actorId, out Actor actor)) return;
            NetworkComponents.__f_m_newActors(self)[a_actorId] = new NetworkComponents.NewActorInfo {
                Actor = actor,
                PacketId = NetworkComponents.__f_m_packetId(self),
                SentAtSec = 0f,
                IsInterp = a_isInterp,
                IsLocalPlayer = a_isLocalPlayer,
                Components = new SortedSet<SerializedComponentId>(),
            };
        }

        [Restores(NC, "AddNewComponent")]
        public static void NC_AddNewComponent(NetworkComponents self, int a_actorId, SerializedComponentId a_compId) {
            if (!self.TryGetValidActor(a_actorId, out Actor _)) return;
            if (!NetworkComponents.__f_m_newActors(self).TryGetValue(a_actorId, out NetworkComponents.NewActorInfo info)) return;
            info.Components.Add(a_compId);
        }

        [Restores(NC, "AddUpdatedComponent")]
        public static void NC_AddUpdatedComponent(NetworkComponents self, int a_actorId, SerializedComponentId a_compId) {
            if (!NetworkComponents.__f_m_pending(self).TryGetValue(a_actorId, out NetworkComponents.PendingInfo pending)) {
                var updateComps = new Dictionary<SerializedComponentId, int>();
                var sentComps = new List<NetworkComponents.SentCompsInfo>();
                var queued = new Dictionary<SerializedComponentId, float>();
                pending = new NetworkComponents.PendingInfo {
                    UpdateComps = updateComps,
                    QueuedSendComps = queued,
                    SentComps = sentComps,
                };
                NetworkComponents.__f_m_pending(self).Add(a_actorId, pending);
            }
            pending.UpdateComps[a_compId] = NetworkComponents.__f_m_packetId(self);
        }

        [Restores(NC, ".ctor")]
        public static void NC_ctor(NetworkComponents self) {
            NetworkComponents.__f_m_pending(self) = new Dictionary<int, NetworkComponents.PendingInfo>();
            NetworkComponents.__f_m_destroyedActors(self) = new Dictionary<int, NetworkComponents.DestroyedActorInfo>();
            NetworkComponents.__f_m_removedComponents(self) = new Dictionary<int, List<KeyValuePair<int, SerializedComponentId>>>();
            NetworkComponents.__f_m_newActors(self) = new Dictionary<int, NetworkComponents.NewActorInfo>();
            self.OnUpdateComponent = new Callback<int, int, SerializedComponentId, IActorComponent, IActorComponent>();
            self.OnActorDestroyed = new Callback<int>();
            self.OnComponentRemoved = new Callback<int, SerializedComponentId>();
            self.OnNewActor = new Callback<Actor, bool, bool>();
            self.OnNewComponent = new Callback<int, SerializedComponentId, IActorComponent, IActorComponent>();
            self.OnPreInitNewActors = new Callback();
            self.OnPostInitNewActors = new Callback();
            NetworkComponents.__f_m_sharedWriter(self) = new SerializerNetworkWrite();
            NetworkComponents.__f_m_packetCache(self) = new PacketCacheManager(256, 8192); // approx: inlined PacketCacheManager..ctor(256, 0x2000)
        }

        // Float arrays from <PrivateImplementationDetails> (read from global-metadata.dat): 228F82C4.. (3 floats),
        // 704D4BAA.. and F828B8BA.. (4 floats each).
        [Restores(NC, ".cctor")]
        public static void NC_cctor() {
            NetworkComponents.__f_s_LOD_Distances() = new float[] { 400f, 1225f, 3025f };
            NetworkComponents.__f_s_LOD_SendIntervalsMin() = new float[] { 0f, 0.2f, 0.5f, 4f };
            NetworkComponents.__f_s_LOD_SendIntervalsMax() = new float[] { 0f, 0.3f, 1f, 8f };
            NetworkComponents.__f_s_LODComponents() = new HashSet<SerializedComponentId> {
                SerializedComponentId.Position,
                SerializedComponentId.Rotation,
                SerializedComponentId.Visual,
                SerializedComponentId.Storage,
                SerializedComponentId.Movement,
                SerializedComponentId.Vehicle,
                SerializedComponentId.VehicleDriver,
                SerializedComponentId.ActionMap,
                SerializedComponentId.Planter,
                SerializedComponentId.RecipeInventory,
                SerializedComponentId.Tool,
                SerializedComponentId.PersonalItem,
                SerializedComponentId.Forage,
                SerializedComponentId.Stat,
                SerializedComponentId.VisualTransformAttach,
                SerializedComponentId.ActorState,
                SerializedComponentId.Fishing,
                SerializedComponentId.Construction,
                SerializedComponentId.ToolInteractor,
                SerializedComponentId.ToolStation,
                SerializedComponentId.ImportDroneModule,
                SerializedComponentId.HoldModule,
                SerializedComponentId.RecipeProgressComponent,
            };
            NetworkComponents.__f_s_serializeUpdatedComponents() = new Unity.Profiling.ProfilerMarker("SerializeUpdatedComponents");
        }

        // ---------------- Chat notifications ----------------

        // 0x1848081E0 = 3f, 0x184808480 = 140f, 0x1848082C8 = 7f, 0x184808318 = 10f
        [Restores("Core.Networking.Chat.ChatNotification", ".ctor")]
        public static void ChatNotification_ctor(ChatNotification self, NotificationStyleSO a_style, ChatHistory.Entry a_message) {
            self.Message = a_message;
            float time = Mathf.Clamp(a_message.Message.Length / 140f * 7f + 3f, 3f, 10f);
            self.Style = a_style;
            self.CustomDisplayTime = Mathf.RoundToInt(time);
            self.DebugText = "";
            self.OverrideSoundData = null;
            self.TriggerTime = SingletonManager<CalendarManager>.Instance.m_time.MinuteCount;
        }

        const string CNI = "Core.Networking.Chat.UIV_ChatNotificationItem";

        [Restores(CNI, "SetInternal")]
        public static void CNI_SetInternal(UIV_ChatNotificationItem self) {
            self.m_playerInfo.Bind(self.Notification.Message.Player);
            self.m_label.text = self.Notification.Message.Message;
            self.RefreshHeight();
        }

        [Restores(CNI, "RefreshHeight")]
        public static void CNI_RefreshHeight(UIV_ChatNotificationItem self) {
            float width = self.m_label.rectTransform.rect.width;
            Vector2 preferred = self.m_label.GetPreferredValues(width, int.MaxValue); // approx: inlined TMP_Text.GetPreferredValues(float, float)
            float padding = self.m_padding;
            Rect infoRect = self.m_playerInfo.RectTransform.rect;
            self.RectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, padding + preferred.y + infoRect.height); // approx: inlined RectTransform.SetSizeWithCurrentAnchors
        }

        [Restores(CNI, ".ctor")]
        public static void CNI_ctor(UIV_ChatNotificationItem self) {
            self.m_padding = 10f;
        }

        // ---- natively empty methods (native body is a bare return) ----
        [Restores("Core.Networking.NetworkManager", "InitInternal")]
        public static void NetworkManager_InitInternal(NetworkManager self) { }
        [Restores("Core.Networking.NetworkManager", "OnGameExitInternal")]
        public static void NetworkManager_OnGameExitInternal(NetworkManager self) { }
        [Restores("Core.Networking.NetworkProfileStats", "AddBytesSent")]
        public static void AddBytesSent(int a_actorId, SerializedComponentId a_compId, int a_numBytes) { }
        [Restores("Core.Networking.NetworkProfileRecorder", "Begin")]
        public static void Begin(NetworkProfileRecorder.Side a_side) { }
        [Restores("Core.Networking.NetworkProfileRecorder", "End")]
        public static void End() { }
        [Restores("Core.Networking.NetworkProfileRecorder", "RecordPacketSent")]
        public static void RecordPacketSent(int a_packetId, int a_uncompressedSize, int a_ackedPacketId, uint a_ackBitmap, int a_pendingCount, int a_inFlightCount) { }
        [Restores("Core.Networking.NetworkProfileRecorder", "RecordPacketReceived")]
        public static void RecordPacketReceived(int a_packetId, int a_uncompressedSize) { }
        [Restores("Core.Networking.NetworkProfileRecorder", "RecordMessageInPacket")]
        public static void RecordMessageInPacket(int a_packetId, byte a_type, int a_seq, int a_payloadSize, int a_playerId, float a_ageSec, bool a_isRetransmit) { }
        [Restores("Core.Networking.NetworkProfileRecorder", "RecordMessageReceived")]
        public static void RecordMessageReceived(byte a_type, int a_seq, int a_payloadSize, NetworkProfileRecorder.RecvDisposition a_disposition) { }
        [Restores("Core.Networking.NetworkProfileRecorder", "RecordNewActorInPacket")]
        public static void RecordNewActorInPacket(int a_packetId, int a_actorId, int a_payloadSize, bool a_isLocalPlayer, bool a_isInterp, string a_actorTypeName, int a_parentActorId, IReadOnlyCollection<SerializedComponentId> a_componentIds) { }
        [Restores("Core.Networking.NetworkProfileRecorder", "RecordComponentInPacket")]
        public static void RecordComponentInPacket(int a_packetId, int a_actorId, byte a_compId, int a_payloadSize, byte a_lodState) { }
        [Restores("Core.Networking.NetworkProfileRecorder", "RecordSectionBytes")]
        public static void RecordSectionBytes(int a_packetId, NetworkProfileRecorder.SectionId a_section, int a_bytes) { }
        [Restores("Core.Networking.NetworkProfileRecorder", "RecordTickAggregate")]
        public static void RecordTickAggregate(int a_packetId, int a_rttSmoothedMs, int a_rttRawMs, int a_pendingCount, int a_inFlightCount, int a_reorderBufferCount) { }
        [Restores("Core.Networking.NetworkProfileRecorder", "RecordContextSnapshot")]
        public static void RecordContextSnapshot(int a_actorCount, int a_playerCount, float a_frameTimeMs) { }
        [Restores("Core.Networking.NetworkProfileRecorder", "NoteRetransmit")]
        public static void NoteRetransmit(int a_count) { }
    }
}
