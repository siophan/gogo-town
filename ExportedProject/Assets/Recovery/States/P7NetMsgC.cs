using System;
using System.IO;
using Core.Common;
using Core.Grids;
using Core.Level;
using Core.Managers;
using Core.Networking.Messages;
using Core.Serialization;
using Core.Utils;
using UnityEngine;
using UnityEngine.AddressableAssets;

namespace GGT.Recovery.States
{
    // More Core.Networking.Messages.* message bodies (encoded ints, vehicles, PFX, IntMessage-derived getters).
    public static class P7NetMsgC
    {
        // inlined BinaryExtensions.WriteEncodedInt (native writes it out at every call site)
        static void WriteEnc(BinaryWriter bw, int v)
        {
            if (v >= -1 && v < 254)
            {
                bw.Write((byte)(v + 1));
            }
            else
            {
                bw.Write((byte)255);
                bw.Write(v);
            }
        }

        // inlined BinaryExtensions.ReadEncodedInt
        static int ReadEnc(BinaryReader br)
        {
            int v = br.ReadByte() - 1;
            if (v == 254)
                v = br.ReadInt32();
            return v;
        }

        // ---------------- OpenMenu ----------------
        [Restores("Core.Networking.Messages.NetworkMessage_OpenMenu", "Serialize")]
        public static byte[] OpenMenu_Serialize(NetworkMessage_OpenMenu self)
        {
            var w = new SerializerNetworkWrite();
            WriteEnc(w.BinaryWriter, self.PlayerId);
            WriteEnc(w.BinaryWriter, self.MenuId);
            WriteEnc(w.BinaryWriter, self.BindId);
            w.BinaryWriter.Flush();
            return w.MemoryStream.ToArray();
        }

        [Restores("Core.Networking.Messages.NetworkMessage_OpenMenu", "DeserializeMessage")]
        public static void OpenMenu_Deserialize(NetworkMessage_OpenMenu self, byte[] a_bytes)
        {
            var r = new SerializerNetworkRead(a_bytes);
            self.PlayerId = ReadEnc(r.BinaryReader);
            self.MenuId = ReadEnc(r.BinaryReader);
            self.BindId = ReadEnc(r.BinaryReader);
        }

        // ---------------- VehicleHit ----------------
        [Restores("Core.Networking.Messages.NetworkMessage_VehicleHit", "Serialize")]
        public static byte[] VehicleHit_Serialize(NetworkMessage_VehicleHit self)
        {
            var w = new SerializerNetworkWrite();
            var bw = w.BinaryWriter;
            Vector3 p = self.HitPos;
            bw.Write(p.x);
            bw.Write(p.y);
            bw.Write(p.z);
            w.BinaryWriter.Write(self.SourceId);
            w.BinaryWriter.Write(self.TargetId);
            w.BinaryWriter.Flush();
            return w.MemoryStream.ToArray();
        }

        [Restores("Core.Networking.Messages.NetworkMessage_VehicleHit", "DeserializeMessage")]
        public static void VehicleHit_Deserialize(NetworkMessage_VehicleHit self, byte[] a_bytes)
        {
            var r = new SerializerNetworkRead(a_bytes);
            var br = r.BinaryReader;
            float x = br.ReadSingle();
            float y = br.ReadSingle();
            float z = br.ReadSingle();
            self.HitPos = new Vector3(x, y, z);
            self.SourceId = r.BinaryReader.ReadInt32();
            self.TargetId = r.BinaryReader.ReadInt32();
        }

        // ---------------- Vehicle_Attach ----------------
        [Restores("Core.Networking.Messages.NetworkMessage_Vehicle_Attach", "Serialize")]
        public static byte[] VehicleAttach_Serialize(NetworkMessage_Vehicle_Attach self)
        {
            var w = new SerializerNetworkWrite();
            var bw = w.BinaryWriter;
            WriteEnc(bw, self.PlayerId);
            WriteEnc(bw, self.VehicleId);
            w.BinaryWriter.Flush();
            return w.MemoryStream.ToArray();
        }

        [Restores("Core.Networking.Messages.NetworkMessage_Vehicle_Attach", "DeserializeMessage")]
        public static void VehicleAttach_Deserialize(NetworkMessage_Vehicle_Attach self, byte[] a_bytes)
        {
            var r = new SerializerNetworkRead(a_bytes);
            var br = r.BinaryReader;
            self.PlayerId = ReadEnc(br);
            self.VehicleId = ReadEnc(br);
        }

        // ---------------- Vehicle_DetachDriverRequest ----------------
        [Restores("Core.Networking.Messages.NetworkMessage_Vehicle_DetachDriverRequest", "Serialize")]
        public static byte[] VehicleDetach_Serialize(NetworkMessage_Vehicle_DetachDriverRequest self)
        {
            var w = new SerializerNetworkWrite();
            var bw = w.BinaryWriter;
            WriteEnc(bw, self.PlayerId);
            WriteEnc(bw, self.VehicleId);
            self.VehiclePos.Serialize(w);
            Quaternion q = self.VehicleRot;
            bw.Write(q.x);
            bw.Write(q.y);
            bw.Write(q.z);
            bw.Write(q.w);
            w.BinaryWriter.Flush();
            return w.MemoryStream.ToArray();
        }

        [Restores("Core.Networking.Messages.NetworkMessage_Vehicle_DetachDriverRequest", "DeserializeMessage")]
        public static void VehicleDetach_Deserialize(NetworkMessage_Vehicle_DetachDriverRequest self, byte[] a_bytes)
        {
            var r = new SerializerNetworkRead(a_bytes);
            var br = r.BinaryReader;
            self.PlayerId = ReadEnc(br);
            self.VehicleId = ReadEnc(br);
            self.VehiclePos.Serialize(r);
            float x = br.ReadSingle();
            float y = br.ReadSingle();
            float z = br.ReadSingle();
            float wq = br.ReadSingle();
            self.VehicleRot = new Quaternion(x, y, z, wq);
        }

        // ---------------- SpawnPFX ----------------
        [Restores("Core.Networking.Messages.NetworkMessage_SpawnPFX", "Serialize")]
        public static byte[] SpawnPFX_Serialize(NetworkMessage_SpawnPFX self)
        {
            var w = new SerializerNetworkWrite();
            w.AddEnum(w.Version, ref self.Mode, NetworkMessage_SpawnPFX.EMode.Actor);
            SerializationExtensions.AddAssetReference(w, w.Version, ref self.Asset);
            int version = w.Version;
            w.AddInternalFloat(version, ref self.Position.x, Vector3.zero.x);
            w.AddInternalFloat(version, ref self.Position.y, Vector3.zero.y);
            w.AddInternalFloat(version, ref self.Position.z, Vector3.zero.z);
            if (self.Mode == NetworkMessage_SpawnPFX.EMode.Actor)
            {
                w.BinaryWriter.Write(self.TargetId);
                SerializationExtensions.AddSO(w, w.Version, ref self.BindTag, null);
            }
            else
            {
                if (self.Mode != NetworkMessage_SpawnPFX.EMode.Grid)
                    throw new ArgumentOutOfRangeException();
                NetworkMessage_SpawnPFX.__f_m_level(self) = self.Grid.Level;
                SerializationExtensions.AddChildSerialize(w, w.Version, ref NetworkMessage_SpawnPFX.__f_m_level(self));
            }
            w.BinaryWriter.Flush();
            return w.MemoryStream.ToArray();
        }

        [Restores("Core.Networking.Messages.NetworkMessage_SpawnPFX", "DeserializeMessage")]
        public static void SpawnPFX_Deserialize(NetworkMessage_SpawnPFX self, byte[] a_bytes)
        {
            var r = new SerializerNetworkRead(a_bytes);
            r.AddEnum(r.Version, ref self.Mode, NetworkMessage_SpawnPFX.EMode.Actor);
            SerializationExtensions.AddAssetReference(r, r.Version, ref self.Asset);
            int version = r.Version;
            r.AddInternalFloat(version, ref self.Position.x, Vector3.zero.x);
            r.AddInternalFloat(version, ref self.Position.y, Vector3.zero.y);
            r.AddInternalFloat(version, ref self.Position.z, Vector3.zero.z);
            if (self.Mode == NetworkMessage_SpawnPFX.EMode.Actor)
            {
                self.TargetId = r.BinaryReader.ReadInt32();
                SerializationExtensions.AddSO(r, r.Version, ref self.BindTag, null);
                return;
            }
            if (self.Mode != NetworkMessage_SpawnPFX.EMode.Grid)
                throw new ArgumentOutOfRangeException();
            SerializationExtensions.AddChildSerialize(r, r.Version, ref NetworkMessage_SpawnPFX.__f_m_level(self));
            SingletonManager<GridManager>.Instance.TryGetLevelGrid(NetworkMessage_SpawnPFX.__f_m_level(self), out self.Grid);
        }

        [Restores("Core.Networking.Messages.NetworkMessage_SpawnPFX", "ToString")]
        public static string SpawnPFX_ToString(NetworkMessage_SpawnPFX self)
        {
            return string.Format("Mode: {0} {1} @ ({2}|{3}){4}", self.Mode, self.Asset, self.TargetId, self.Grid, self.Position);
        }

        [Restores("Core.Networking.Messages.NetworkMessage_SpawnPFX", "Set")]
        public static void SpawnPFX_SetActor(NetworkMessage_SpawnPFX self, AssetReference a_asset, int a_targetId, Vector3 a_pos, Tag a_bindTag)
        {
            self.Mode = NetworkMessage_SpawnPFX.EMode.Actor;
            self.TargetId = a_targetId;
            self.Asset = a_asset;
            self.Position = a_pos;
            self.BindTag = a_bindTag;
        }

        [Restores("Core.Networking.Messages.NetworkMessage_SpawnPFX", "Set")]
        public static void SpawnPFX_SetGrid(NetworkMessage_SpawnPFX self, AssetReference a_asset, GridManager.Grid a_grid, Vector3 a_pos)
        {
            self.Mode = NetworkMessage_SpawnPFX.EMode.Grid;
            self.Asset = a_asset;
            self.Grid = a_grid;
            self.Position = a_pos;
        }

        // ---------------- IntMessage-derived getters ----------------
        [Restores("Core.Networking.Messages.NetworkMessage_DestroyActor", "get_ActorId")]
        public static int DestroyActor_get_ActorId(NetworkMessage_DestroyActor self)
        {
            return self.Value;
        }

        [Restores("Core.Networking.Messages.NetworkMessage_EndSyncActorUpdate", "get_TargetId")]
        public static int EndSync_get_TargetId(NetworkMessage_EndSyncActorUpdate self)
        {
            return self.Value;
        }
    }
}
