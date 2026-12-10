using System;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Types;
using Core.Maintenance;
using Core.Networking.Messages;
using Core.Serialization;

namespace GGT.Recovery.States
{
    // Simple Core.Networking.Messages.* / NetworkMessage_* Serialize / DeserializeMessage pairs.
    public static class P7NetMsgA
    {
        // ---------------- AnimEvent_Bind ----------------
        [Restores("Core.Networking.Messages.NetworkMessage_AnimEvent_Bind", "Serialize")]
        public static byte[] AnimBind_Serialize(NetworkMessage_AnimEvent_Bind self)
        {
            var w = new SerializerNetworkWrite();
            w.BinaryWriter.Write(self.ActorId);
            BinaryExtensions.WriteSO(w.BinaryWriter, self.Event);
            // inlined BinaryExtensions.WriteBools
            w.BinaryWriter.Write((byte)((self.CustomFadeValue ? 1 : 0) | (self.PushState ? 2 : 0)));
            w.BinaryWriter.Flush();
            return w.MemoryStream.ToArray();
        }

        [Restores("Core.Networking.Messages.NetworkMessage_AnimEvent_Bind", "DeserializeMessage")]
        public static void AnimBind_Deserialize(NetworkMessage_AnimEvent_Bind self, byte[] a_bytes)
        {
            var r = new SerializerNetworkRead(a_bytes);
            self.ActorId = r.BinaryReader.ReadInt32();
            self.Event = BinaryExtensions.ReadSO<ActorEventSO>(r.BinaryReader);
            // inlined BinaryExtensions.ReadBools
            byte bits = r.BinaryReader.ReadByte();
            self.CustomFadeValue = (bits & 1) != 0;
            self.PushState = (bits & 2) != 0;
        }

        // ---------------- AnimEvent_BindAtTime ----------------
        [Restores("Core.Networking.Messages.NetworkMessage_AnimEvent_BindAtTime", "Serialize")]
        public static byte[] AnimBindAtTime_Serialize(NetworkMessage_AnimEvent_BindAtTime self)
        {
            var w = new SerializerNetworkWrite();
            w.BinaryWriter.Write(self.ActorId);
            BinaryExtensions.WriteSO(w.BinaryWriter, self.Event);
            w.BinaryWriter.Write(self.FadeOut);
            w.BinaryWriter.Write(self.Time);
            w.BinaryWriter.Flush();
            return w.MemoryStream.ToArray();
        }

        [Restores("Core.Networking.Messages.NetworkMessage_AnimEvent_BindAtTime", "DeserializeMessage")]
        public static void AnimBindAtTime_Deserialize(NetworkMessage_AnimEvent_BindAtTime self, byte[] a_bytes)
        {
            var r = new SerializerNetworkRead(a_bytes);
            self.ActorId = r.BinaryReader.ReadInt32();
            self.Event = BinaryExtensions.ReadSO<ActorEventSO>(r.BinaryReader);
            self.FadeOut = r.BinaryReader.ReadBoolean();
            self.Time = r.BinaryReader.ReadSingle();
        }

        // ---------------- AnimEvent_ClearAll ----------------
        [Restores("Core.Networking.Messages.NetworkMessage_AnimEvent_ClearAll", "Serialize")]
        public static byte[] AnimClearAll_Serialize(NetworkMessage_AnimEvent_ClearAll self)
        {
            var w = new SerializerNetworkWrite();
            w.BinaryWriter.Write(self.ActorId);
            // inlined BinaryExtensions.WriteBools
            w.BinaryWriter.Write((byte)((self.CustomFadeValueOverride ? 1 : 0) | (self.CustomFadeValue ? 2 : 0)));
            w.BinaryWriter.Flush();
            return w.MemoryStream.ToArray();
        }

        [Restores("Core.Networking.Messages.NetworkMessage_AnimEvent_ClearAll", "DeserializeMessage")]
        public static void AnimClearAll_Deserialize(NetworkMessage_AnimEvent_ClearAll self, byte[] a_bytes)
        {
            var r = new SerializerNetworkRead(a_bytes);
            self.ActorId = r.BinaryReader.ReadInt32();
            // inlined BinaryExtensions.ReadBools
            byte bits = r.BinaryReader.ReadByte();
            self.CustomFadeValueOverride = (bits & 1) != 0;
            self.CustomFadeValue = (bits & 2) != 0;
        }

        // ---------------- AnimEvent_EndAction ----------------
        [Restores("Core.Networking.Messages.NetworkMessage_AnimEvent_EndAction", "Serialize")]
        public static byte[] AnimEndAction_Serialize(NetworkMessage_AnimEvent_EndAction self)
        {
            var w = new SerializerNetworkWrite();
            w.BinaryWriter.Write(self.ActorId);
            BinaryExtensions.WriteSO(w.BinaryWriter, self.Event);
            // inlined BinaryExtensions.WriteBools
            w.BinaryWriter.Write((byte)((self.CustomFadeValueOverride ? 1 : 0) | (self.CustomFadeValue ? 2 : 0)));
            w.BinaryWriter.Flush();
            return w.MemoryStream.ToArray();
        }

        [Restores("Core.Networking.Messages.NetworkMessage_AnimEvent_EndAction", "DeserializeMessage")]
        public static void AnimEndAction_Deserialize(NetworkMessage_AnimEvent_EndAction self, byte[] a_bytes)
        {
            var r = new SerializerNetworkRead(a_bytes);
            self.ActorId = r.BinaryReader.ReadInt32();
            self.Event = BinaryExtensions.ReadSO<ActorEventSO>(r.BinaryReader);
            // inlined BinaryExtensions.ReadBools
            byte bits = r.BinaryReader.ReadByte();
            self.CustomFadeValueOverride = (bits & 1) != 0;
            self.CustomFadeValue = (bits & 2) != 0;
        }

        // ---------------- BeginSyncActorUpdate ----------------
        [Restores("Core.Networking.Messages.NetworkMessage_BeginSyncActorUpdate", "Serialize")]
        public static byte[] BeginSync_Serialize(NetworkMessage_BeginSyncActorUpdate self)
        {
            var w = new SerializerNetworkWrite();
            w.BinaryWriter.Write(self.TargetId);
            w.BinaryWriter.Write(self.GameTime);
            w.BinaryWriter.Flush();
            return w.MemoryStream.ToArray();
        }

        [Restores("Core.Networking.Messages.NetworkMessage_BeginSyncActorUpdate", "DeserializeMessage")]
        public static void BeginSync_Deserialize(NetworkMessage_BeginSyncActorUpdate self, byte[] a_bytes)
        {
            var r = new SerializerNetworkRead(a_bytes);
            self.TargetId = r.BinaryReader.ReadInt32();
            self.GameTime = r.BinaryReader.ReadSingle();
        }

        // ---------------- CreatePlayer ----------------
        [Restores("Core.Networking.Messages.NetworkMessage_CreatePlayer", "Serialize")]
        public static byte[] CreatePlayer_Serialize(NetworkMessage_CreatePlayer self)
        {
            var w = new SerializerNetworkWrite();
            self.Identity.Serialize(w);
            w.BinaryWriter.Flush();
            return w.MemoryStream.ToArray();
        }

        [Restores("Core.Networking.Messages.NetworkMessage_CreatePlayer", "DeserializeMessage")]
        public static void CreatePlayer_Deserialize(NetworkMessage_CreatePlayer self, byte[] a_bytes)
        {
            var r = new SerializerNetworkRead(a_bytes);
            self.Identity.Serialize(r);
        }

        // ---------------- LeaderboardUpdate ----------------
        [Restores("Core.Networking.Messages.NetworkMessage_LeaderboardUpdate", "Serialize")]
        public static byte[] Leaderboard_Serialize(NetworkMessage_LeaderboardUpdate self)
        {
            var w = new SerializerNetworkWrite();
            w.BinaryWriter.Write(self.ScoreInBracket);
            w.BinaryWriter.Write(self.CurrentBracket);
            w.BinaryWriter.Flush();
            return w.MemoryStream.ToArray();
        }

        [Restores("Core.Networking.Messages.NetworkMessage_LeaderboardUpdate", "DeserializeMessage")]
        public static void Leaderboard_Deserialize(NetworkMessage_LeaderboardUpdate self, byte[] a_bytes)
        {
            var r = new SerializerNetworkRead(a_bytes);
            self.ScoreInBracket = r.BinaryReader.ReadInt32();
            self.CurrentBracket = r.BinaryReader.ReadInt32();
        }

        // ---------------- MaintenanceState ----------------
        [Restores("Core.Networking.Messages.NetworkMessage_MaintenanceState", "Serialize")]
        public static byte[] Maintenance_Serialize(NetworkMessage_MaintenanceState self)
        {
            var w = new SerializerNetworkWrite();
            self.Level.Serialize(w);
            w.BinaryWriter.Write(self.CellIndex);
            w.BinaryWriter.Write((byte)self.State);
            w.BinaryWriter.Write(self.ActorId);
            w.BinaryWriter.Flush();
            return w.MemoryStream.ToArray();
        }

        [Restores("Core.Networking.Messages.NetworkMessage_MaintenanceState", "DeserializeMessage")]
        public static void Maintenance_Deserialize(NetworkMessage_MaintenanceState self, byte[] a_bytes)
        {
            var r = new SerializerNetworkRead(a_bytes);
            self.Level = default;
            self.Level.Serialize(r);
            self.CellIndex = r.BinaryReader.ReadInt32();
            self.State = (MaintenanceState)r.BinaryReader.ReadByte();
            self.ActorId = r.BinaryReader.ReadInt32();
        }

        // ---------------- PlayerSourceIntMessage ----------------
        [Restores("Core.Networking.Messages.PlayerSourceIntMessage", "Serialize")]
        public static byte[] PlayerSourceInt_Serialize(PlayerSourceIntMessage self)
        {
            var w = new SerializerNetworkWrite();
            w.BinaryWriter.Write(self.SourcePlayerId);
            w.BinaryWriter.Write(self.Value);
            w.BinaryWriter.Flush();
            return w.MemoryStream.ToArray();
        }

        [Restores("Core.Networking.Messages.PlayerSourceIntMessage", "DeserializeMessage")]
        public static void PlayerSourceInt_Deserialize(PlayerSourceIntMessage self, byte[] a_bytes)
        {
            var r = new SerializerNetworkRead(a_bytes);
            self.SourcePlayerId = r.BinaryReader.ReadInt32();
            self.Value = r.BinaryReader.ReadInt32();
        }

        // ---------------- IntMessage ----------------
        [Restores("Core.Networking.Messages.IntMessage", "Serialize")]
        public static byte[] IntMessage_Serialize(IntMessage self)
        {
            return BitConverter.GetBytes(self.Value); // inlined by native
        }

        [Restores("Core.Networking.Messages.IntMessage", "DeserializeMessage")]
        public static void IntMessage_Deserialize(IntMessage self, byte[] a_bytes)
        {
            self.Value = BitConverter.ToInt32(a_bytes, 0); // inlined by native
        }

        // ---------------- VehicleHitComplete_ClientAck ----------------
        [Restores("Core.Networking.Messages.NetworkMessage_VehicleHitComplete_ClientAck", "Serialize")]
        public static byte[] ClientAck_Serialize(NetworkMessage_VehicleHitComplete_ClientAck self)
        {
            var w = new SerializerNetworkWrite();
            w.BinaryWriter.Write(self.TargetId);
            w.BinaryWriter.Write(self.SourceId);
            w.BinaryWriter.Flush();
            return w.MemoryStream.ToArray();
        }

        [Restores("Core.Networking.Messages.NetworkMessage_VehicleHitComplete_ClientAck", "DeserializeMessage")]
        public static void ClientAck_Deserialize(NetworkMessage_VehicleHitComplete_ClientAck self, byte[] a_bytes)
        {
            var r = new SerializerNetworkRead(a_bytes);
            self.TargetId = r.BinaryReader.ReadInt32();
            self.SourceId = r.BinaryReader.ReadInt32();
        }

        // ---------------- VehicleHitComplete_ServerAck ----------------
        [Restores("Core.Networking.Messages.NetworkMessage_VehicleHitComplete_ServerAck", "Serialize")]
        public static byte[] ServerAck_Serialize(NetworkMessage_VehicleHitComplete_ServerAck self)
        {
            var w = new SerializerNetworkWrite();
            self.TargetPos.Serialize(w);
            w.BinaryWriter.Write(self.TargetId);
            w.BinaryWriter.Flush();
            return w.MemoryStream.ToArray();
        }

        [Restores("Core.Networking.Messages.NetworkMessage_VehicleHitComplete_ServerAck", "DeserializeMessage")]
        public static void ServerAck_Deserialize(NetworkMessage_VehicleHitComplete_ServerAck self, byte[] a_bytes)
        {
            var r = new SerializerNetworkRead(a_bytes);
            self.TargetPos.Serialize(r);
            self.TargetId = r.BinaryReader.ReadInt32();
        }

        // ---------------- TeleportToInterpSnapshot (global namespace) ----------------
        [Restores("NetworkMessage_TeleportToInterpSnapshot", "Serialize")]
        public static byte[] Teleport_Serialize(NetworkMessage_TeleportToInterpSnapshot self)
        {
            var w = new SerializerNetworkWrite();
            w.BinaryWriter.Write(self.ActorId);
            self.Pos.Serialize(w);
            w.BinaryWriter.Flush();
            return w.MemoryStream.ToArray();
        }

        [Restores("NetworkMessage_TeleportToInterpSnapshot", "DeserializeMessage")]
        public static void Teleport_Deserialize(NetworkMessage_TeleportToInterpSnapshot self, byte[] a_bytes)
        {
            var r = new SerializerNetworkRead(a_bytes);
            self.ActorId = r.BinaryReader.ReadInt32();
            self.Pos.Serialize(r);
        }

        // ---------------- Disconnect (global namespace) ----------------
        [Restores("NetworkMessage_Disconnect", "DeserializeMessage")]
        public static void Disconnect_Deserialize(NetworkMessage_Disconnect self, byte[] a_bytes)
        {
            var r = new SerializerNetworkRead(a_bytes);
            self.Reason = (NetworkMessage_Disconnect.DisconnectReason)r.BinaryReader.ReadByte();
        }

        // ---------------- Empty ----------------
        [Restores("Core.Networking.Messages.NetworkMessage_Empty", "Serialize")]
        public static byte[] Empty_Serialize(NetworkMessage_Empty self)
        {
            return null;
        }

        [Restores("Core.Networking.Messages.NetworkMessage_Empty", "DeserializeMessage")]
        public static void Empty_Deserialize(NetworkMessage_Empty self, byte[] a_bytes)
        {
        }
    }
}
