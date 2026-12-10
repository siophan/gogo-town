using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Actions;
using Core.Actors.Components;
using Core.Actors.Modules;
using Core.Actors.Vehicles;
using Core.Audio;
using Core.Grids;
using Core.Grids.Pathing;
using Core.Input.Wrapper;
using Core.Managers;
using Core.Networking;
using Core.Player;
using Core.Sim.Systems;
using UnityEngine;
using DrivingInstance = Core.Player.PlayerInputAction_Driving.PlayerInputAction_Driving_Instance;
using LevelPosition = Core.Actors.Modules.PositionModule.Component.LevelPosition;

namespace GGT.Recovery.States {
    // VehicleDockUtils (vehicles parked at dock props) and the driving input action's extra key prompts.
    // Translated from objdump of GameAssembly.dll (VehicleDockUtils 0x180d58dd0 .. 0x180d5b850,
    // <GetExtraActions>d__9::MoveNext 0x18090e1c0).
    public static class RestoredToolInteractVehicles {
        const string VDU = "Core.Actors.Vehicles.VehicleDockUtils";

        // 0x180d58dd0. a_agentId is not read. A dock accepts a vehicle when the vehicle kind is allowed and the
        // vehicle currently recorded on the dock (if any) no longer stands on the dock's cell.
        [Restores(VDU, "CanDockVehicle")]
        public static bool CanDockVehicle(int a_agentId, int a_dockId, int a_vehicleId) {
            VehicleDockModule.Component dock = default;
            VehicleModule.Component vehicle = default;
            MoveableModule.Component moveable = default;
            if (!VehicleDockModule.Component.Components.TryGet(a_dockId, out dock)) return false;
            if (!VehicleModule.Components.TryGet(a_vehicleId, out vehicle)) return false;
            if (!MoveableModule.Components.TryGet(a_vehicleId, out moveable)) return false;

            VehicleModule.EVehicleType vehicleType = VehicleModule.__f_m_vehicleType(vehicle.Source);
            bool roadOnly;
            if (vehicleType == VehicleModule.EVehicleType.ROAD_ONLY) {
                roadOnly = true;
            } else {
                roadOnly = moveable.Source.RestrictToType == PathFilter.ROAD_FLAGS;
                if (vehicleType == VehicleModule.EVehicleType.DRIVE_ANYWHERE) {
                    if (!(dock.Source.AllowDriveAnywhereVehicleSmall && vehicle.Source.Size == VehicleModule.VehicleSize.SMALL)) {
                        if (!dock.Source.AllowDriveAnywhereVehicleLarge) return false;
                        if (vehicle.Source.Size != VehicleModule.VehicleSize.LARGE) return false;
                    }
                }
            }
            if (!dock.Source.AllowRoadOnlyVehicles && roadOnly) return false;

            // VehicleIsInFootprint(dock.ActorId, dock.DockedActorId) inlined.
            int dockedId = dock.DockedActorId;
            if (dockedId <= 0) return true;
            int dockActorId = dock.ActorId;
            GridCell cell = default;
            if (dockedId > 0 && dockActorId > 0
                && SingletonManager<GridManager>.Instance.TryGetCellForActor(dockedId, out cell)
                && cell.Actors.Contains(dockActorId)) return false;
            return true;
        }

        // 0x180d591a0.
        [Restores(VDU, "VehicleIsInFootprint")]
        public static bool VehicleIsInFootprint(int a_dockId, int a_vehicleId) {
            GridCell cell = default;
            if (a_vehicleId <= 0 || a_dockId <= 0) return false;
            if (!SingletonManager<GridManager>.Instance.TryGetCellForActor(a_vehicleId, out cell)) return false;
            return cell.Actors.Contains(a_dockId);
        }

        // 0x180d592a0.
        [Restores(VDU, "CellHasVehicle")]
        public static bool CellHasVehicle(GridCell a_cell, int a_vehicleId) {
            foreach (int actorId in a_cell.Actors) {
                if (VehicleModule.Component.Components.Has(actorId) && actorId == a_vehicleId) return true;
            }
            return false;
        }

        // 0x180d594a0.
        [Restores(VDU, "DockVehicle")]
        public static void DockVehicle(int a_agentId, int a_dockId, int a_vehicleId) {
            if (!VehicleDockUtils.CanDockVehicle(a_agentId, a_dockId, a_vehicleId)) return;
            VehicleDockModule.Component dock = VehicleDockModule.Components.Get(a_dockId);
            dock.DockedActorId = a_vehicleId;
            dock.Commit(true);
            VehicleDockUtils.PositionDockedVehicle(a_dockId, false);
        }

        // 0x180d59580.
        [Restores(VDU, "ClearDockedVehicle")]
        public static void ClearDockedVehicle(int a_dockId) {
            VehicleDockModule.Component dock = default;
            if (!VehicleDockModule.Component.Components.TryGet(a_dockId, out dock)) return;
            dock.DockedActorId = -1;
            dock.Commit(true);
        }

        // 0x180d59670.
        [Restores(VDU, "ClearVehicleFromAllDocks")]
        public static void ClearVehicleFromAllDocks(int a_vehicleId) {
            using (ThreadSafeListPool<int>.Get(out List<int> docks)) {
                VehicleDockModule.Component.Components.GetActors(docks);
                foreach (int dockId in docks) {
                    VehicleDockModule.Component dock = VehicleDockModule.Component.Components.Get(dockId);
                    if (dock.DockedActorId != a_vehicleId) continue;
                    dock.DockedActorId = -1;
                    dock.Commit(true);
                }
            }
        }

        // 0x180d59ac0. Puts a_driverId into the docked vehicle (evicting its current driver), re-parks the
        // vehicle on the dock with the teleport effect, and tells co-op clients about the jump.
        [Restores(VDU, "SummonDockedVehicle")]
        public static void SummonDockedVehicle(int a_dockId, int a_driverId) {
            VehicleDockModule.Component dock = default;
            VehicleModule.Component vehicle = default;
            PositionModule.Component position = default;
            if (!VehicleDockModule.Component.Components.TryGet(a_dockId, out dock)) return;
            if (dock.DockedActorId <= 0) return;
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(dock.DockedActorId, out Actor vehicleActor)) return;
            if (!VehicleModule.Components.TryGet(Actor.__f_m_id(vehicleActor), out vehicle)) return;
            if (LimboComponent.Components.Has(dock.DockedActorId)) return;
            if (vehicle.DriverActorId != 0) VehicleSystem.DetachDriver(vehicle.DriverActorId, false, false, true);
            VehicleSystem.AttachDriver(vehicle.ActorId, a_driverId);
            VehicleDockUtils.PositionDockedVehicle(a_dockId, true);
            if (!NetworkState.IsOnlineCoopHost) return;
            if (!PositionModule.Components.TryGet(vehicle.ActorId, out position)) return;
            SingletonManager<ServerManager>.Instance.SendTeleportToInterpSnapshot(vehicle.ActorId,
                PositionModule.Component.__f_m_levelPosition(ref position));
        }

        // 0x180d59f20. The docked vehicle id when that vehicle really stands on one of the dock's footprint
        // cells, else -1.
        [Restores(VDU, "GetVehicleAtDock")]
        public static int GetVehicleAtDock(int a_dockId) {
            VehicleDockModule.Component dock = default;
            GridCell dockCell = default;
            FootprintModule.Component footprint = default;
            PositionModule.Component position = default;
            GridCell cell = default;
            if (!VehicleDockModule.Component.Components.TryGet(a_dockId, out dock)) return -1;
            int vehicleId = dock.DockedActorId;
            if (vehicleId <= 0) return -1;
            if (!VehicleModule.Components.Has(vehicleId)) return -1;
            if (!SingletonManager<GridManager>.Instance.TryGetCellForActor(a_dockId, out dockCell)) return -1;
            if (!FootprintModule.Components.TryGet(a_dockId, out footprint)) return -1;
            if (!PositionModule.Components.TryGet(a_dockId, out position)) return -1;
            GridManager.Grid grid = SingletonManager<GridManager>.Instance.m_indexToGrid[
                LevelPosition.__f_m_level(ref PositionModule.Component.__f_m_levelPosition(ref position)).LevelIndex];
            foreach (Vector2Int offset in footprint.Footprint) {
                Vector2Int coordinates = dockCell.Coordinates + offset;
                if (!grid.TryGetCellAtCoord(coordinates, out cell)) continue;
                if (VehicleDockUtils.CellHasVehicle(cell, vehicleId)) return vehicleId;
            }
            return -1;
        }

        // 0x180d5a520. True when the vehicle is docked at the prop or at any of its (grand)children.
        [Restores(VDU, "IsDockedAt")]
        public static bool IsDockedAt(int a_vehicleActor, int a_propActor) {
            if (!VehicleModule.Component.Components.Has(a_vehicleActor)) return false;
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_propActor, out Actor prop)) return false;
            if (VehicleDockUtils.GetVehicleAtDock(a_propActor) == a_vehicleActor) return true;
            foreach (int childId in Actor.__f_m_children(prop)) {
                if (VehicleDockUtils.IsDockedAt(a_vehicleActor, childId)) return true;
            }
            return false;
        }

        // 0x180d5a840. Collects the ids of every dock in the actor tree that holds a vehicle.
        [Restores(VDU, "GetVehicleAtDockRecursive")]
        public static void GetVehicleAtDockRecursive(int a_actorId, ref HashSet<int> a_vehicleDockIds) {
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_actorId, out Actor actor)) return;
            if (VehicleDockUtils.GetVehicleAtDock(a_actorId) > 0) a_vehicleDockIds.Add(a_actorId);
            foreach (int childId in Actor.__f_m_children(actor)) {
                VehicleDockUtils.GetVehicleAtDockRecursive(childId, ref a_vehicleDockIds);
            }
        }

        // Shared by both teleport-effect blocks of PositionDockedVehicle (same code twice natively).
        static void PlayTeleportFX(ref VehicleDockModule.Component a_dock, int a_vehicleId) {
            PositionModule.Component vehiclePosition = default;
            if (!PositionModule.Components.TryGet(a_vehicleId, out vehiclePosition)) return;
            Vector3 worldPosition = vehiclePosition.UnityWorldPosition;
            if (a_dock.Source.m_teleportFXPrefab)
                GenericPooling.GetParticleObjectFromPool(a_dock.Source.m_teleportFXPrefab, worldPosition, Quaternion.identity, true, 1);
            if (a_dock.Source.m_teleportSound)
                SingletonManager<AudioManager>.Instance.PlaySoundPositional(worldPosition, a_dock.Source.m_teleportSound, true, false);
        }

        // 0x180d5ab30. Stops the docked vehicle and places it on the dock: ParkedOffset is rotated around the
        // cell centre (0.5, 0.5) by the dock's footprint rotation and added to the dock position; the vehicle
        // rotation is the dock rotation turned by ParkedRotation around Y. With a_applyTeleportFX the teleport
        // particle + sound play at the old and at the new vehicle position.
        [Restores(VDU, "PositionDockedVehicle")]
        public static void PositionDockedVehicle(int a_dockId, bool a_applyTeleportFX) {
            VehicleDockModule.Component dock = default;
            VehicleModule.Component vehicle = default;
            if (!VehicleDockModule.Component.Components.TryGet(a_dockId, out dock)) return;
            int vehicleId = dock.DockedActorId;
            if (!VehicleModule.Components.TryGet(vehicleId, out vehicle)) return;
            VehicleSystem.RemoveMovement(vehicleId, true);
            if (a_applyTeleportFX) PlayTeleportFX(ref dock, vehicleId);

            FootprintModule.Component footprint = FootprintModule.Components.Get(a_dockId);
            PositionModule.Component dockPosition = PositionModule.Components.Get(a_dockId);

            float offsetX = dock.Source.ParkedOffset.x - 0.5f;
            float offsetY = dock.Source.ParkedOffset.y - 0.5f;
            float angle = (float)(-footprint.LocalRotation) * 0.017453292f;
            float cos = Mathf.Cos(angle);
            float sin = Mathf.Sin(angle);
            float x = cos * offsetX - sin * offsetY + 0.5f;
            float z = cos * offsetY + sin * offsetX + 0.5f;

            ref LevelPosition dockLevelPosition = ref PositionModule.Component.__f_m_levelPosition(ref dockPosition);
            Vector3 dockWorld = LevelPosition.__f_m_localOffsetRotation(ref dockLevelPosition) == 0
                ? LevelPosition.__bf_RawWorldPosition(ref dockLevelPosition)
                : LevelPosition.__bf_RotatedWorldPosition(ref dockLevelPosition);
            Vector3 parked = new Vector3(dockWorld.x + x, dockWorld.y + 0f, dockWorld.z + z);
            // The (Vector3, Level) constructor is inlined natively: no local offsets, raw = rotated = position.
            LevelPosition target = new LevelPosition(parked, LevelPosition.__f_m_level(ref dockLevelPosition));
            PositionModule.Component.SetPosition(vehicleId, target, true, false, false);

            if (a_applyTeleportFX) PlayTeleportFX(ref dock, vehicleId);

            RotationModule.Component dockRotation = RotationModule.Components.Get(a_dockId);
            Quaternion turn = Quaternion.AngleAxis(dock.Source.ParkedRotation, Vector3.up);
            RotationModule.Component.SetRotation(vehicleId, dockRotation.Rotation * turn);
        }

        // ---------------- PlayerInputAction_Driving ----------------

        // Native .ctor only chains to ScriptableObject..ctor.
        [Restores("Core.Player.PlayerInputAction_Driving", ".ctor")]
        public static void Driving_Ctor(PlayerInputAction_Driving self) { }

        // Native returns the compiler-generated <GetExtraActions>d__9 (state -2, <>4__this = self); its MoveNext
        // (0x18090e1c0) is the body below. While the player drives a vehicle the brake prompt shows, preceded by
        // the drift prompt unless the vehicle drifts automatically.
        // approx: a C# iterator helper stands in for the native state machine type (same lazy sequence).
        [Restores("Core.Player.PlayerInputAction_Driving/PlayerInputAction_Driving_Instance", "GetExtraActions")]
        public static IEnumerable<ActionArchetype.Def> DrivingInstance_GetExtraActions(DrivingInstance self) {
            bool showBrake = false;
            VehicleDriverModule.Component driver = default;
            MoveableModule.Component moveable = default;
            if (VehicleDriverModule.Components.TryGet(PlayerWrapperBase.__bf_ActorId(self.WrapperLocal), out driver)
                && VehicleDriverModule.Component.__f_m_isDriving(ref driver)
                && MoveableModule.Components.TryGet(driver.VehicleActorId, out moveable)) {
                bool autoDrift = moveable.Source.AutoDrift;
                showBrake = true;
                if (!autoDrift) yield return self.VehicleSource.m_actionDrift;
            }
            if (showBrake) yield return self.VehicleSource.m_actionBrake;
        }
    }
}
