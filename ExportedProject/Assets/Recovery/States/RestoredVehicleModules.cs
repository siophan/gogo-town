using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Common;
using Core.GameLogic;
using Core.Managers;
using Core.Player;
using Core.Serialization;
using Core.Sim.Systems;
using UnityEngine;
using GarageC = Core.Actors.Modules.GarageModule.Component;
using DriverC = Core.Actors.Modules.VehicleDriverModule.Component;
using VehicleC = Core.Actors.Modules.VehicleModule.Component;
using PosC = Core.Actors.Modules.PositionModule.Component;
using LevelPosition = Core.Actors.Modules.PositionModule.Component.LevelPosition;

namespace GGT.Recovery.States {
    // GarageModule.Component, VehicleDriverModule.Component, VehicleModule.Component (+PassengerInfo). Translated from
    // native code.
    public static class RestoredVehicleModules {
        const string GC = "Core.Actors.Modules.GarageModule/Component";
        const string DC = "Core.Actors.Modules.VehicleDriverModule/Component";
        const string VMC = "Core.Actors.Modules.VehicleModule/Component";
        const string PI = "Core.Actors.Modules.VehicleModule/PassengerInfo";

        // =====================================================================================
        // GarageModule.Component
        // =====================================================================================

        [Restores(GC, "SerializeChild")]
        public static void Garage_SerializeChild(ref GarageC self, Serializer a_serializer) {
            a_serializer.AddInt(14, ref self.VehicleActorId, 0);
            a_serializer.AddEnum(14, ref self.GarageState, GarageModule.GarageState.NONE);
            a_serializer.AddFloat(14, ref self.DoorOpenPercentage, 0f);
            a_serializer.AddInt(14, ref self.ReservedVehicleActorId, 0);
        }

        [Restores(GC, "SetDefaultValues")]
        public static void Garage_SetDefaultValues(ref GarageC self) { }

        // The parking spot inside the garage, in the garage's cell space (cell centre on x).
        [Restores(GC, "GetVehicleLocalPosition")]
        public static Vector2 Garage_GetVehicleLocalPosition(ref GarageC self) {
            return GarageModule.__f_VehicleLocalPosition(self.Source) + new Vector2(0.5f, 0f);
        }

        // The local parking spot rotated with the garage's footprint around the cell centre, added to the garage position.
        [Restores(GC, "GetVehicleWorldPosition")]
        public static Vector3 Garage_GetVehicleWorldPosition(ref GarageC self) {
            FootprintModule.Component footprintC = FootprintModule.Component.Components.Get(self.ActorId);
            PosC posC = PosC.Components.Get(self.ActorId);
            Vector2 local = GarageModule.__f_VehicleLocalPosition(self.Source) + new Vector2(0.5f, 0f);
            float sin = Mathf.Sin(footprintC.LocalRotation * Mathf.Deg2Rad);
            float cos = Mathf.Cos(footprintC.LocalRotation * Mathf.Deg2Rad);
            float dx = local.x - 0.5f;
            float dy = local.y - 0.5f;
            float rx = dx * cos + dy * sin + 0.5f;
            float ry = -dx * sin + dy * cos + 0.5f;
            LevelPosition levelPos = PosC.__f_m_levelPosition(ref posC);
            Vector3 world = levelPos.WorldPosition;
            return new Vector3(world.x + rx, world.y + 0f, world.z + ry);
        }

        // Vehicles park facing out of the garage: footprint rotation minus 180 degrees around up.
        [Restores(GC, "GetHeading")]
        public static Quaternion Garage_GetHeading(ref GarageC self) {
            FootprintModule.Component footprintC = FootprintModule.Component.Components.Get(self.ActorId);
            return Quaternion.AngleAxis(footprintC.LocalRotation - 180, Vector3.up);
        }

        // Deleting a garage also deletes the vehicle reserved for it, after taking its driver out and clearing the
        // reserving driver's reservation.
        [Restores(GC, "OnDeleted")]
        public static void Garage_OnDeleted(ref GarageC self) {
            if (self.ReservedVehicleActorId <= 0) return;
            if (!VehicleC.Components.TryGet(self.ReservedVehicleActorId, out VehicleC vehicleC)) return;
            if (vehicleC.DriverActorId != 0) VehicleSystem.DetachDriver(vehicleC.DriverActorId, false, false, true);
            if (vehicleC.ReservedById > 0 && DriverC.Components.TryGet(vehicleC.ReservedById, out DriverC driverC)) {
                driverC.ReservedVehicleId = 0;
                driverC.Commit(true);
            }
            SingletonManager<ActorManager>.Instance.DeleteActor(self.ReservedVehicleActorId);
        }

        [Restores(GC, "CanOpen")]
        public static bool Garage_CanOpen(ref GarageC self) {
            GarageModule.GarageState state = self.GarageState;
            return state == GarageModule.GarageState.NONE || (uint)(state - GarageModule.GarageState.CLOSING_START) <= 2u;
        }

        [Restores(GC, "Open")]
        public static void Garage_Open(ref GarageC self) {
            GarageModule.GarageState state = self.GarageState;
            if (state == GarageModule.GarageState.NONE || (uint)(state - GarageModule.GarageState.CLOSING_START) <= 2u)
                self.GarageState = GarageModule.GarageState.OPENING_START;
        }

        // =====================================================================================
        // VehicleDriverModule.Component
        // =====================================================================================

        [Restores(DC, "SerializeChild")]
        public static void Driver_SerializeChild(ref DriverC self, Serializer a_serializer) {
            a_serializer.AddInt(14, ref self.VehicleActorId, -1);
            a_serializer.AddBool(14, ref DriverC.__f_m_isDriving(ref self), false);
            a_serializer.AddInt(14, ref self.ReservedVehicleId, 0);
            a_serializer.AddBool(14, ref DriverC.__f_m_isPassenger(ref self), false);
            a_serializer.AddFloat(100, ref self.DistanceTravelled, 0f);
        }

        [Restores(DC, "SetDefaultValues")]
        public static void Driver_SetDefaultValues(ref DriverC self) { }

        // The driver's own on-drive logic, or the passenger logic whose attach tag matches the seat.
        [Restores(DC, "GetOnDriveLogic")]
        public static VariableGroupSO Driver_GetOnDriveLogic(ref DriverC self, int a_driverId, ref VehicleC a_vehicleC, Tag a_attachTag) {
            VehicleDriverModule source = self.Source;
            if (a_vehicleC.DriverActorId == a_driverId) return source.OnDriveLogic;
            VehicleDriverModule.PassengerLogicInfo[] infos = source.PassengerLogic;
            for (int i = 0; i < infos.Length; i++) {
                VehicleDriverModule.PassengerLogicInfo info = infos[i];
                if (info.AttachTag == a_attachTag) return info.OnEnterLogic;
            }
            return null;
        }

        [Restores(DC, "GetOnExitLogic")]
        public static VariableGroupSO Driver_GetOnExitLogic(ref DriverC self, int a_driverId, ref VehicleC a_vehicleC, Tag a_attachTag) {
            VehicleDriverModule source = self.Source;
            if (a_vehicleC.DriverActorId == a_driverId) return source.OnExitCarLogic;
            VehicleDriverModule.PassengerLogicInfo[] infos = source.PassengerLogic;
            for (int i = 0; i < infos.Length; i++) {
                VehicleDriverModule.PassengerLogicInfo info = infos[i];
                if (info.AttachTag == a_attachTag) return info.OnExitLogic;
            }
            return null;
        }

        [Restores(DC, "AttachToVehicle")]
        public static void Driver_AttachToVehicle(ref DriverC self, int vehicleId, bool a_passenger) {
            self.VehicleActorId = vehicleId;
            DriverC.__f_m_isDriving(ref self) = !a_passenger;
            DriverC.__f_m_isPassenger(ref self) = a_passenger;
        }

        // Native clears only the driving flag and the vehicle id (the passenger flag stays).
        [Restores(DC, "DetachFromVehicle")]
        public static void Driver_DetachFromVehicle(ref DriverC self, int vehicleId) {
            DriverC.__f_m_isDriving(ref self) = false;
            self.VehicleActorId = 0;
        }

        // =====================================================================================
        // VehicleModule.Component
        // =====================================================================================

        [Restores(VMC, "SetDefaultValues")]
        public static void Vehicle_SetDefaultValues(ref VehicleC self) { }

        [Restores(VMC, "get_HasPassenger")]
        public static bool Vehicle_get_HasPassenger(ref VehicleC self) {
            return self.PassengersActorInfo.Count > 0;
        }

        // Starts a trick: new trick salt, cooldown, optional jump flag and optional velocity reset.
        [Restores(VMC, "BeginTrick")]
        public static void Vehicle_BeginTrick(int a_actorId, float a_countdown, bool a_isJumping, bool a_removeVelocity) {
            if (!VehicleC.Components.TryGet(a_actorId, out VehicleC vehicleC)) return;
            vehicleC.TrickSalt++;
            vehicleC.TrickCooldownTimer = a_countdown;
            vehicleC.Commit(true);
            if (a_isJumping) VehicleC.SetJumping(a_actorId, true);
            if (a_removeVelocity) {
                // RemoveVelocity, inlined natively
                if (MoveableModule.Component.Components.TryGet(a_actorId, out MoveableModule.Component moveC)) {
                    moveC.Velocity = Vector3.zero;
                    moveC.Commit(true);
                }
            }
        }

        [Restores(VMC, "EndTrick")]
        public static void Vehicle_EndTrick(int a_actorId) {
            if (!VehicleC.Components.TryGet(a_actorId, out VehicleC _)) return;
            VehicleC.SetJumping(a_actorId, false);
        }

        [Restores(VMC, "SetJumping")]
        public static void Vehicle_SetJumping(int a_actorId, bool a_isJumping) {
            if (!MoveableModule.Component.Components.TryGet(a_actorId, out MoveableModule.Component moveC)) return;
            MoveableModule.Component.__f_m_jumping(ref moveC) = a_isJumping;
            moveC.Commit(true);
        }

        [Restores(VMC, "RemoveVelocity")]
        public static void Vehicle_RemoveVelocity(int a_actorId) {
            if (!MoveableModule.Component.Components.TryGet(a_actorId, out MoveableModule.Component moveC)) return;
            moveC.Velocity = Vector3.zero;
            moveC.Commit(true);
        }

        [Restores(VMC, "HasRemotePlayerAttached")]
        public static bool Vehicle_HasRemotePlayerAttached(ref VehicleC self) {
            int driverId = self.DriverActorId;
            if (driverId > 0 && SingletonManager<PlayerManager>.Instance.IsRemotePlayer(driverId)) return true;
            foreach (int passengerId in self.PassengersActorInfo.Keys)
                if (SingletonManager<PlayerManager>.Instance.IsRemotePlayer(passengerId)) return true;
            return false;
        }

        [Restores(VMC, "HasLocalPassengersAttached")]
        public static bool Vehicle_HasLocalPassengersAttached(ref VehicleC self) {
            foreach (int passengerId in self.PassengersActorInfo.Keys)
                if (SingletonManager<PlayerManager>.Instance.IsLocalPlayer(passengerId)) return true;
            return false;
        }

        // No passenger while parked in a garage; a free seat and the passenger permission group are required.
        [Restores(VMC, "CanAttachPassenger")]
        public static bool Vehicle_CanAttachPassenger(ref VehicleC self, int a_actorId) {
            if (self.GarageId > 0) return false;
            if (self.PassengersActorInfo.ContainsKey(a_actorId)) return false;
            if (self.PassengersActorInfo.Count >= self.Source.Passengers.Length) return false;
            if (VehicleModule.__f_m_allowedToPassenger(self.Source) == null) return false;
            return VehicleModule.__f_m_allowedToPassenger(self.Source).CheckPermissions(a_actorId);
        }

        // Picks a free seat: the first unused seat by default, or the unused seat with a position hint (rotated with the
        // vehicle) pointing most towards the passenger.
        [Restores(VMC, "AttachPassenger")]
        public static void Vehicle_AttachPassenger(ref VehicleC self, int a_passengerActorId) {
            if (self.PassengersActorInfo.ContainsKey(a_passengerActorId)) return;
            if (!PosC.Components.TryGet(a_passengerActorId, out PosC passengerPosC)) return;
            if (!PosC.Components.TryGet(self.ActorId, out PosC vehiclePosC)) return;
            if (!RotationModule.Component.Components.TryGet(self.ActorId, out RotationModule.Component rotC)) return;
            LevelPosition vehiclePos = PosC.__f_m_levelPosition(ref vehiclePosC);
            LevelPosition passengerPos = PosC.__f_m_levelPosition(ref passengerPosC);
            Vector3 dir = Vector3.Normalize(passengerPos.WorldPosition - vehiclePos.WorldPosition);

            float best = float.MinValue;
            VehicleModule.PassengerInfo chosen = default;
            bool found = false;
            VehicleModule.PassengerInfo[] seats = self.Source.Passengers;
            for (int i = 0; i < seats.Length; i++) {
                VehicleModule.PassengerInfo seat = seats[i];
                bool taken = false;
                foreach (VehicleModule.PassengerInfo used in self.PassengersActorInfo.Values)
                    if (used.VehicleAttachTag == seat.VehicleAttachTag) taken = true;
                if (taken) continue;
                if (!found) {
                    found = true;
                    chosen = seat;
                }
                foreach (Vector2 hint in seat.PositionHints) {
                    Vector3 offset = rotC.Rotation * new Vector3(hint.x, 0f, hint.y);
                    float dot = Vector3.Dot(offset, dir);
                    if (best < dot) {
                        best = dot;
                        chosen = seat;
                    }
                }
            }
            if (!found) return;
            self.PassengersActorInfo.Add(a_passengerActorId, chosen);
        }

        [Restores(VMC, "DetachPassenger")]
        public static void Vehicle_DetachPassenger(ref VehicleC self, int a_passengerActorId) {
            self.PassengersActorInfo.Remove(a_passengerActorId);
        }

        // =====================================================================================
        // VehicleModule.PassengerInfo
        // =====================================================================================

        [Restores(PI, "Serialize")]
        public static void PassengerInfo_Serialize(ref VehicleModule.PassengerInfo self, Serializer a_serializer) {
            a_serializer.SerializeStruct(ref self);
        }

        [Restores(PI, "SerializeChild")]
        public static void PassengerInfo_SerializeChild(ref VehicleModule.PassengerInfo self, Serializer a_serializer) {
            a_serializer.AddSO(14, ref self.VehicleAttachTag, null);
        }
    }
}
