using System;
using System.Collections.Generic;
using System.IO;
using Core.Actors;
using Core.Actors.Modules;
using Core.Debugging;
using Core.Networking;
using Core.Serialization;
using UnityEngine;

namespace GGT.Recovery.States {
    // par7 area "netcore2": Core.Networking.ServerManager receive path (multiplayer server; the type itself runs in single-player too).
    // BinaryReader virtual slots: 9 ReadBoolean, 10 ReadByte, 15 ReadInt32, 16 ReadUInt32, 19 ReadSingle, 22 ReadString.
    // IConnection interface slots: 8 set_HasReceivedFirstPacket, 12 Receive.
    public static class P7NetCore2Server {
        const string T = "Core.Networking.ServerManager";

        [Restores(T, "OnReceivedData")]
        public static void OnReceivedData(ServerManager self, IConnection a_connection, byte[] a_dataPacket, int a_packetLength) {
            ServerManager.ConnectionInfo conn = self.GetConnectionInfo(a_connection);
            if (conn != null) conn.NoDataElapsed = 0f;
            if (!a_connection.Receive(a_dataPacket, a_packetLength, out byte[] data, out int length)) return;
            using (new ScopedBufferPoolRelease(data)) {
                if (conn == null) {
                    Log.Error(LogFilters.Network, (object)"Error - received data from invalid connection?", null);
                    return;
                }
                if (self.m_sharedReaderMainBuffer == null || self.m_sharedReaderMainBuffer.Length < length) {
                    self.m_sharedReaderMainBuffer = new byte[length];
                    self.m_sharedReaderMain = new SerializerNetworkRead(self.m_sharedReaderMainBuffer, self.m_sharedReaderMainBuffer.Length);
                } else {
                    Serializer.__f_m_ms(self.m_sharedReaderMain).Position = 0;
                }
                Buffer.BlockCopy(data, 0, self.m_sharedReaderMainBuffer, 0, length);
                BinaryReader br = Serializer.__f_m_br(self.m_sharedReaderMain);
                int packetId = br.ReadInt32();
                if (packetId == NetworkingCore.GameProtocolInitId) {
                    if (conn.GameInitStatus == GameInitStatus.READY) return;
                    br = Serializer.__f_m_br(self.m_sharedReaderMain);
                    int statusId = br.ReadInt32();
                    if (statusId <= conn.ClientInitStatusId) return;
                    byte status = br.ReadByte();
                    if (status == (byte)GameInitStatus.VERSION_REQUEST) {
                        string version = br.ReadString();
                        conn.GameInitStatus = version == NetworkState.NetworkingVersion
                            ? GameInitStatus.READY : GameInitStatus.VERSION_RESPONSE_FAIL;
                    } else if (status == (byte)GameInitStatus.VERSION_RESPONSE_FAIL_ACK
                               && conn.GameInitStatus == GameInitStatus.VERSION_RESPONSE_FAIL) {
                        conn.FailedVersionCheck = true;
                        conn.GameInitStatus = GameInitStatus.VERSION_RESPONSE_FAIL_ACK;
                    }
                    return;
                }
                if (packetId <= conn.ClientPacketId) return;
                int ackId = br.ReadInt32();
                uint ackBitmap = br.ReadUInt32();
                if (ackId > conn.ServerPacketId) return;
                int diff = packetId - conn.ClientPacketId;
                conn.ClientPacketRecvBitmap = (conn.ClientPacketId < 0 || diff >= 32)
                    ? 0u : (conn.ClientPacketRecvBitmap << diff) | (1u << ((diff - 1) & 31));
                conn.ClientPacketId = packetId;
                conn.PreUpdateMessages.OnPacketAcked(ackId, ackBitmap);
                conn.Messages.OnPacketAcked(ackId, ackBitmap);
                if (ackId > conn.AckedServerPacketId) {
                    conn.AckedServerPacketId = ackId;
                    conn.AckedServerPacketBitmap = ackBitmap;
                    conn.Connection.HasReceivedFirstPacket = true;
                    conn.Latency.OnPacketAcked(ackId);
                } else if (ackId == conn.AckedServerPacketId) {
                    conn.AckedServerPacketBitmap |= ackBitmap;
                }
                conn.SendEverything = br.ReadBoolean();
                self.ReceiveInterpTime(conn, self.m_sharedReaderMain);
                self.ReceiveMessages(conn, self.m_sharedReaderMain);
                self.ReadMovementInput(self.m_sharedReaderMain);
            }
        }

        // 0x184807D38 = 1e-10f (Vector2/Vector3 ==), 0x184807D3C = 1.0000000133e-10 (sqrMagnitude threshold).
        [Restores(T, "ReadMovementInput")]
        public static void ReadMovementInput(ServerManager self, SerializerRead a_reader) {
            BinaryReader br = Serializer.__f_m_br(a_reader);
            while (true) {
                int playerId = br.ReadInt32();
                if (playerId <= 0) return;
                int vehicleId = br.ReadInt32();
                float px = br.ReadSingle();
                float py = br.ReadSingle();
                float pz = br.ReadSingle();
                float rx = br.ReadSingle();
                float ry = br.ReadSingle();
                float rz = br.ReadSingle();
                float rw = br.ReadSingle();
                float vx = br.ReadSingle();
                float vy = br.ReadSingle();
                float vz = br.ReadSingle();
                float mx = br.ReadSingle();
                float my = br.ReadSingle();
                Vector2 moveInput = new Vector2(mx, my);
                if (moveInput != Vector2.zero) ServerManager.MoveValues[playerId] = moveInput;
                float cx = br.ReadSingle();
                float cy = br.ReadSingle();
                byte level = br.ReadByte();
                if (!VehicleDriverModule.Component.Components.TryGet(playerId, out VehicleDriverModule.Component driver)) continue;
                bool inVehicle = VehicleDriverModule.Component.__f_m_isDriving(ref driver) || VehicleDriverModule.Component.__f_m_isPassenger(ref driver);
                if ((vehicleId > 0) != inVehicle) continue;
                ServerManager.ConnectionInfo conn = self.GetConnectionInfo(playerId);
                if (conn == null) continue;
                if (conn.ServerAuthoritativeActors.ContainsKey(playerId)) continue;
                if (!conn.ClientAuthoritativeActors.Contains(playerId)) continue;
                conn.PlayerCameraPositions[playerId] = new Vector2(cx, cy);
                if (VehicleDriverModule.Component.__f_m_isPassenger(ref driver)) continue;
                if (ActionMapModule.Component.Components.TryGet(playerId, out ActionMapModule.Component actionMap)
                    && ActionMapModule.Component.__f_m_activeActionMapInfo(ref actionMap).Map == null) continue;
                conn.IsUpdatingFromClient = true;
                Vector3 position = new Vector3(px, py, pz);
                PositionModule.Component.LevelPosition levelPos = new PositionModule.Component.LevelPosition(position, (Core.Level.LevelData.Level)level); // approx: inlined LevelPosition(Vector3, Level) ctor (restored)
                Quaternion rotation = new Quaternion(rx, ry, rz, rw);
                Vector3 velocity = new Vector3(vx, vy, vz);
                if (vehicleId > 0) {
                    self.m_interpolator.SetInterpPositionTarget(vehicleId, levelPos, 0f);
                    self.m_interpolator.SetInterpRotationTarget(vehicleId, rotation, 0f);
                    self.m_interpolator.SetInterpVelocityTarget(vehicleId, velocity, 0f);
                    MoveableModule.Component vehicleMove = MoveableModule.Component.Components.Get(vehicleId);
                    if (vehicleMove.Velocity != velocity) {
                        vehicleMove.Velocity = velocity;
                        MoveableModule.Component.Components.Commit(vehicleMove, true);
                    }
                    if (VehicleModule.Component.Components.TryGet(vehicleId, out VehicleModule.Component vehicle)) {
                        int driverId = vehicle.DriverActorId;
                        if (driverId >= 1 && driverId <= 4) {
                            bool accelerate = moveInput.y * moveInput.y + moveInput.x * moveInput.x > 0f;
                            if (vehicle.Accelerate != accelerate) {
                                vehicle.Accelerate = accelerate;
                                if (accelerate) vehicle.IsEngineStarted = true;
                                vehicle.Commit(true);
                            }
                        }
                        if (!FluxModule.Component.Components.Has(driverId)) {
                            self.m_interpolator.SetInterpPositionTarget(driverId, levelPos, 0f);
                            self.m_interpolator.SetInterpRotationTarget(driverId, rotation, 0f);
                            self.m_interpolator.ClearVelocity(driverId);
                            if (MoveableModule.Component.Components.TryGet(driverId, out MoveableModule.Component driverMove)
                                && driverMove.Velocity.sqrMagnitude >= 1E-10f) {
                                driverMove.Velocity = Vector3.zero;
                                driverMove.Commit(true);
                            }
                        } else {
                            self.m_interpolator.Clear(driverId);
                        }
                        foreach (int passengerId in vehicle.PassengersActorInfo.Keys) {
                            // native tests the DRIVER's FluxModule here, not the passenger's
                            if (!FluxModule.Component.Components.Has(driverId)) {
                                self.m_interpolator.SetInterpPositionTarget(passengerId, levelPos, 0f);
                                self.m_interpolator.SetInterpRotationTarget(passengerId, rotation, 0f);
                                self.m_interpolator.ClearVelocity(passengerId);
                                if (MoveableModule.Component.Components.TryGet(passengerId, out MoveableModule.Component passengerMove)
                                    && passengerMove.Velocity.sqrMagnitude >= 1E-10f) {
                                    passengerMove.Velocity = Vector3.zero;
                                    passengerMove.Commit(true);
                                }
                            } else {
                                self.m_interpolator.Clear(passengerId);
                            }
                        }
                    }
                } else {
                    if (!FluxModule.Component.Components.Has(playerId)) {
                        self.m_interpolator.SetInterpPositionTarget(playerId, levelPos, 0f);
                        self.m_interpolator.SetInterpRotationTarget(playerId, rotation, 0f);
                        self.m_interpolator.SetInterpVelocityTarget(playerId, velocity, 0f);
                    } else {
                        self.m_interpolator.Clear(playerId);
                    }
                    MoveableModule.Component move = MoveableModule.Component.Components.Get(playerId);
                    if (move.Velocity != velocity) {
                        move.Velocity = velocity;
                        move.Commit(true);
                    }
                }
                conn.IsUpdatingFromClient = false;
            }
        }
    }
}
