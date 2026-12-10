using Core.Actors;
using Core.Actors.Actions;
using Core.Actors.InputActions;
using Core.Networking;
using Core.Networking.Messages;
using Core.Serialization;
using UnityEngine;

namespace GGT.Recovery.States
{
    // Core.Networking.Messages.* that keep a reusable s_writer (instance or static).
    public static class P7NetMsgB
    {
        // ---------------- ActionRequest ----------------
        [Restores("Core.Networking.Messages.NetworkMessage_ActionRequest", ".cctor")]
        public static void ActionRequest_Cctor()
        {
            NetworkMessage_ActionRequest.__f_s_writer() = new SerializerNetworkWrite();
        }

        [Restores("Core.Networking.Messages.NetworkMessage_ActionRequest", "Serialize")]
        public static byte[] ActionRequest_Serialize(NetworkMessage_ActionRequest self)
        {
            var w = NetworkMessage_ActionRequest.__f_s_writer();
            w.MemoryStream.SetLength(0L);
            w.MemoryStream.Position = 0L;
            int v = self.PlayerId;
            var bw = w.BinaryWriter;
            // inlined BinaryExtensions.WriteEncodedInt
            if (v >= -1 && v < 254)
            {
                bw.Write((byte)(v + 1));
            }
            else
            {
                bw.Write((byte)255);
                bw.Write(v);
            }
            self.ActionPath.Serialize(ref NetworkMessage_ActionRequest.__f_s_writer());
            bw.Flush();
            return NetworkMessage_ActionRequest.__f_s_writer().MemoryStream.ToArray();
        }

        [Restores("Core.Networking.Messages.NetworkMessage_ActionRequest", "DeserializeMessage")]
        public static void ActionRequest_Deserialize(NetworkMessage_ActionRequest self, byte[] a_bytes)
        {
            var r = new SerializerNetworkRead(a_bytes);
            var br = r.BinaryReader;
            // inlined BinaryExtensions.ReadEncodedInt
            int v = br.ReadByte() - 1;
            if (v == 254)
                v = br.ReadInt32();
            self.PlayerId = v;
            RuntimeActionPath.Deserialize(ref r, ref self.ActionPath);
        }

        [Restores("Core.Networking.Messages.NetworkMessage_ActionRequest", "Validate")]
        public static bool ActionRequest_Validate(NetworkMessage_ActionRequest self)
        {
            return self.PlayerId >= 1 && self.PlayerId <= 4;
        }

        [Restores("Core.Networking.Messages.NetworkMessage_ActionRequest", "Populate")]
        public static void ActionRequest_Populate(NetworkMessage_ActionRequest self, int a_playerKey, RuntimeActionPath a_path)
        {
            self.PlayerId = a_playerKey;
            self.ActionPath = a_path;
        }

        // ---------------- InputAction ----------------
        [Restores("Core.Networking.Messages.NetworkMessage_InputAction", ".cctor")]
        public static void InputAction_Cctor()
        {
            NetworkMessage_InputAction.__f_s_writer() = new SerializerNetworkWrite();
        }

        [Restores("Core.Networking.Messages.NetworkMessage_InputAction", "Serialize")]
        public static byte[] InputAction_Serialize(NetworkMessage_InputAction self)
        {
            var w = NetworkMessage_InputAction.__f_s_writer();
            w.MemoryStream.SetLength(0L);
            w.MemoryStream.Position = 0L;
            var bw = NetworkMessage_InputAction.__f_s_writer().BinaryWriter;
            bw.Write(self.ActorId);
            BinaryExtensions.WriteGuid(bw, self.InputGuid);
            bw.Flush();
            return NetworkMessage_InputAction.__f_s_writer().MemoryStream.ToArray();
        }

        [Restores("Core.Networking.Messages.NetworkMessage_InputAction", "DeserializeMessage")]
        public static void InputAction_Deserialize(NetworkMessage_InputAction self, byte[] a_bytes)
        {
            var r = new SerializerNetworkRead(a_bytes);
            var br = r.BinaryReader;
            self.ActorId = br.ReadInt32();
            self.InputGuid = BinaryExtensions.ReadGuid(br);
        }

        // ---------------- InputTool ----------------
        [Restores("Core.Networking.Messages.NetworkMessage_InputTool", ".ctor")]
        public static void InputTool_Ctor(NetworkMessage_InputTool self)
        {
            NetworkMessage_InputTool.__f_s_writer(self) = new SerializerNetworkWrite();
        }

        [Restores("Core.Networking.Messages.NetworkMessage_InputTool", "Serialize")]
        public static byte[] InputTool_Serialize(NetworkMessage_InputTool self)
        {
            var w = NetworkMessage_InputTool.__f_s_writer(self);
            w.MemoryStream.SetLength(0L);
            w.MemoryStream.Position = 0L;
            var bw = NetworkMessage_InputTool.__f_s_writer(self).BinaryWriter;
            bw.Write(self.ActorId);
            bw.Write(self.Hold);
            NetworkMessage_InputTool.__f_s_writer(self).BinaryWriter.Flush();
            return NetworkMessage_InputTool.__f_s_writer(self).MemoryStream.ToArray();
        }

        [Restores("Core.Networking.Messages.NetworkMessage_InputTool", "DeserializeMessage")]
        public static void InputTool_Deserialize(NetworkMessage_InputTool self, byte[] a_bytes)
        {
            var r = new SerializerNetworkRead(a_bytes);
            var br = r.BinaryReader;
            self.ActorId = br.ReadInt32();
            self.Hold = br.ReadBoolean();
        }

        // ---------------- SetPlayerInputAction ----------------
        [Restores("Core.Networking.Messages.NetworkMessage_SetPlayerInputAction", ".ctor")]
        public static void SetPlayerInputAction_Ctor(NetworkMessage_SetPlayerInputAction self)
        {
            NetworkMessage_SetPlayerInputAction.__f_s_writer(self) = new SerializerNetworkWrite();
        }

        [Restores("Core.Networking.Messages.NetworkMessage_SetPlayerInputAction", "Serialize")]
        public static byte[] SetPlayerInputAction_Serialize(NetworkMessage_SetPlayerInputAction self)
        {
            var w = NetworkMessage_SetPlayerInputAction.__f_s_writer(self);
            w.MemoryStream.SetLength(0L);
            w.MemoryStream.Position = 0L;
            var bw = NetworkMessage_SetPlayerInputAction.__f_s_writer(self).BinaryWriter;
            bw.Write(self.ActorId);
            BinaryExtensions.WriteSO(bw, self.InputAction);
            bw.Flush();
            return NetworkMessage_SetPlayerInputAction.__f_s_writer(self).MemoryStream.ToArray();
        }

        [Restores("Core.Networking.Messages.NetworkMessage_SetPlayerInputAction", "DeserializeMessage")]
        public static void SetPlayerInputAction_Deserialize(NetworkMessage_SetPlayerInputAction self, byte[] a_bytes)
        {
            var r = new SerializerNetworkRead(a_bytes);
            var br = r.BinaryReader;
            self.ActorId = br.ReadInt32();
            self.InputAction = BinaryExtensions.ReadSO<PlayerInputAction>(br);
        }

        // ---------------- InputMovement ----------------
        [Restores("Core.Networking.Messages.NetworkMessage_InputMovement", ".ctor")]
        public static void InputMovement_Ctor(NetworkMessage_InputMovement self)
        {
            NetworkMessage_InputMovement.__f_s_writer(self) = new SerializerNetworkWrite();
        }

        [Restores("Core.Networking.Messages.NetworkMessage_InputMovement", "Serialize")]
        public static byte[] InputMovement_Serialize(NetworkMessage_InputMovement self)
        {
            var w = NetworkMessage_InputMovement.__f_s_writer(self);
            w.MemoryStream.SetLength(0L);
            w.MemoryStream.Position = 0L;
            var bw = NetworkMessage_InputMovement.__f_s_writer(self).BinaryWriter;
            bw.Write(self.ActorId);
            bw.Write(self.ParentId);
            self.Pos.Serialize(NetworkMessage_InputMovement.__f_s_writer(self));
            Quaternion rot = self.Rot;
            bw.Write(rot.x);
            bw.Write(rot.y);
            bw.Write(rot.z);
            bw.Write(rot.w);
            Vector3 vel = self.Vel;
            bw.Write(vel.x);
            bw.Write(vel.y);
            bw.Write(vel.z);
            Vector2 cam = self.CamPos;
            bw.Write(cam.x);
            bw.Write(cam.y);
            bw.Flush();
            return NetworkMessage_InputMovement.__f_s_writer(self).MemoryStream.ToArray();
        }

        [Restores("Core.Networking.Messages.NetworkMessage_InputMovement", "DeserializeMessage")]
        public static void InputMovement_Deserialize(NetworkMessage_InputMovement self, byte[] a_bytes)
        {
            var r = new SerializerNetworkRead(a_bytes);
            var br = r.BinaryReader;
            self.ActorId = br.ReadInt32();
            self.ParentId = br.ReadInt32();
            self.Pos.Serialize(r);
            float qx = br.ReadSingle();
            float qy = br.ReadSingle();
            float qz = br.ReadSingle();
            float qw = br.ReadSingle();
            self.Rot = new Quaternion(qx, qy, qz, qw);
            float vx = br.ReadSingle();
            float vy = br.ReadSingle();
            float vz = br.ReadSingle();
            self.Vel = new Vector3(vx, vy, vz);
            float cx = br.ReadSingle();
            float cy = br.ReadSingle();
            self.CamPos = new Vector2(cx, cy);
        }

        // ---------------- NewActor ----------------
        [Restores("Core.Networking.Messages.NetworkMessage_NewActor", ".ctor")]
        public static void NewActor_Ctor(NetworkMessage_NewActor self)
        {
            NetworkMessage_NewActor.__f_s_writer(self) = new SerializerNetworkWrite();
        }

        [Restores("Core.Networking.Messages.NetworkMessage_NewActor", "Serialize")]
        public static byte[] NewActor_Serialize(NetworkMessage_NewActor self)
        {
            var w = NetworkMessage_NewActor.__f_s_writer(self);
            w.MemoryStream.SetLength(0L);
            w.MemoryStream.Position = 0L;
            NetworkMessage_NewActor.__f_s_writer(self).BinaryWriter.Write(self.IsLocalPlayer);
            NetworkMessage_NewActor.__f_s_writer(self).BinaryWriter.Write(self.IsInterp);
            self.Actor.Serialize(NetworkMessage_NewActor.__f_s_writer(self));
            NetworkMessage_NewActor.__f_s_writer(self).BinaryWriter.Flush();
            return NetworkMessage_NewActor.__f_s_writer(self).MemoryStream.ToArray();
        }

        [Restores("Core.Networking.Messages.NetworkMessage_NewActor", "DeserializeMessage")]
        public static void NewActor_Deserialize(NetworkMessage_NewActor self, byte[] a_bytes)
        {
            var r = new SerializerNetworkRead(a_bytes);
            self.IsLocalPlayer = r.BinaryReader.ReadBoolean();
            self.IsInterp = r.BinaryReader.ReadBoolean();
            self.Actor = new Actor();
            self.Actor.Serialize(r);
        }

        // ---------------- NewComp ----------------
        [Restores("Core.Networking.Messages.NetworkMessage_NewComp", ".ctor")]
        public static void NewComp_Ctor(NetworkMessage_NewComp self)
        {
            NetworkMessage_NewComp.__f_s_writer(self) = new SerializerNetworkWrite();
        }

        [Restores("Core.Networking.Messages.NetworkMessage_NewComp", "Serialize")]
        public static byte[] NewComp_Serialize(NetworkMessage_NewComp self)
        {
            var w = NetworkMessage_NewComp.__f_s_writer(self);
            w.MemoryStream.SetLength(0L);
            w.MemoryStream.Position = 0L;
            NetworkMessage_NewComp.__f_s_writer(self).BinaryWriter.Write(self.ActorId);
            NetworkMessage_NewComp.__f_s_writer(self).BinaryWriter.Write((byte)self.CompId);
            NetworkMessage_NewComp.__f_s_writer(self).BinaryWriter.Write((ushort)self.BytesCount);
            NetworkMessage_NewComp.__f_s_writer(self).BinaryWriter.Write(self.Bytes);
            NetworkMessage_NewComp.__f_s_writer(self).BinaryWriter.Flush();
            return NetworkMessage_NewComp.__f_s_writer(self).MemoryStream.ToArray();
        }

        [Restores("Core.Networking.Messages.NetworkMessage_NewComp", "DeserializeMessage")]
        public static void NewComp_Deserialize(NetworkMessage_NewComp self, byte[] a_bytes)
        {
            var r = new SerializerNetworkRead(a_bytes);
            self.ActorId = r.BinaryReader.ReadInt32();
            self.CompId = (SerializedComponentId)r.BinaryReader.ReadByte();
            int count = r.BinaryReader.ReadUInt16();
            self.BytesCount = count;
            self.Bytes = r.BinaryReader.ReadBytes(count);
        }

        // ---------------- UpdateComp ----------------
        [Restores("Core.Networking.Messages.NetworkMessage_UpdateComp", ".ctor")]
        public static void UpdateComp_Ctor(NetworkMessage_UpdateComp self)
        {
            NetworkMessage_UpdateComp.__f_s_writer(self) = new SerializerNetworkWrite();
        }

        [Restores("Core.Networking.Messages.NetworkMessage_UpdateComp", "Serialize")]
        public static byte[] UpdateComp_Serialize(NetworkMessage_UpdateComp self)
        {
            var w = NetworkMessage_UpdateComp.__f_s_writer(self);
            w.MemoryStream.SetLength(0L);
            w.MemoryStream.Position = 0L;
            var bw = NetworkMessage_UpdateComp.__f_s_writer(self).BinaryWriter;
            bw.Write(self.ActorId);
            bw.Write(self.ParentId);
            bw.Write((byte)self.CompId);
            bw.Write((ushort)self.BytesCount);
            // native writes the payload twice (whole array, then the first BytesCount bytes); reader reads BytesCount bytes once
            bw.Write(self.Bytes);
            bw.Write(self.Bytes, 0, self.BytesCount);
            bw.Flush();
            return NetworkMessage_UpdateComp.__f_s_writer(self).MemoryStream.ToArray();
        }

        [Restores("Core.Networking.Messages.NetworkMessage_UpdateComp", "DeserializeMessage")]
        public static void UpdateComp_Deserialize(NetworkMessage_UpdateComp self, byte[] a_bytes)
        {
            var r = new SerializerNetworkRead(a_bytes);
            self.ActorId = r.BinaryReader.ReadInt32();
            self.ParentId = r.BinaryReader.ReadInt32();
            self.CompId = (SerializedComponentId)r.BinaryReader.ReadByte();
            int count = r.BinaryReader.ReadUInt16();
            self.BytesCount = count;
            self.Bytes = r.BinaryReader.ReadBytes(count);
        }
    }
}
