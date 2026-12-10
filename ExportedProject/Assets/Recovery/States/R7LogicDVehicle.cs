using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Components;
using Core.Actors.Modules;
using Core.GameData;
using Core.GameLogic;
using Core.GameLogic.Logic.Elements;
using Core.Grids;
using Core.Level;
using Core.Managers;
using Core.Managers.Common;
using Core.Serialization;
using Core.Sim.Systems;
using UnityEngine;
using V_ExecState = Core.GameLogic.Logic.Elements.LogicElementBase.ExecutionState;
using V_DriverC = Core.Actors.Modules.VehicleDriverModule.Component;
using V_VehicleC = Core.Actors.Modules.VehicleModule.Component;
using V_TrickState = Core.GameLogic.Logic.Elements.LogicElement_Vehicle_PerformTrick.LogicStateData;

namespace GGT.Recovery.States {
    // Vehicle logic elements (ISIL LogicElement_Vehicle_Attach / _Detach / _PerformTrick.txt): getting into a vehicle
    // as driver or passenger, getting out of it, and the trick action while driving.
    //
    // approx (whole file): where native reads a component collection through a module-level static getter
    // (VehicleModule.Components, FluxModule.Components, PositionModule.Components, FootprintModule.Components) the
    // component's own static `Components` field is used: the getters return that same object. The element bodies read
    // are the LogicComponent instantiations (Owner +44, Agent +48).
    public static class R7LogicDVehicle {
        const string VA = "Core.GameLogic.Logic.Elements.LogicElement_Vehicle_Attach";
        const string VD = "Core.GameLogic.Logic.Elements.LogicElement_Vehicle_Detach";
        const string VT = "Core.GameLogic.Logic.Elements.LogicElement_Vehicle_PerformTrick";
        const string VTSD = VT + "/LogicStateData";

        // ================================================================ LogicElement_Vehicle_Attach

        [Restores(VA, ".ctor")]
        public static void Attach_Ctor(LogicElement_Vehicle_Attach self) { }

        // The agent is not already in a vehicle and the target vehicle (not in limbo) takes it as driver or, when the
        // seat is taken / reserved by someone else, as passenger.
        [Restores(VA, "CanAttach")]
        public static bool CanAttach(int a_agentId, int a_targetId) {
            if (!V_DriverC.Components.TryGet(a_agentId, out V_DriverC driver)) return false;
            if (V_DriverC.__f_m_isDriving(ref driver)) return false;
            if (V_DriverC.__f_m_isPassenger(ref driver)) return false;
            if (VehicleSystem.TryGetVehicle(a_targetId, out V_VehicleC vehicle) == -1) return false;
            if (LimboComponent.Components.Has(a_targetId)) return false;
            if (LogicElement_Vehicle_Attach.IsPassenger(ref vehicle, a_agentId)) return vehicle.CanAttachPassenger(a_agentId);
            return vehicle.CanAttachDriver(a_agentId);
        }

        [Restores(VA, "CanExecute")]
        public static bool Attach_CanExecute<T>(LogicElement_Vehicle_Attach self, T a_owner) where T : ILogicOwner =>
            LogicElement_Vehicle_Attach.CanAttach(a_owner.Agent, a_owner.Owner);

        [Restores(VA, "IsPassenger")]
        public static bool IsPassenger(ref V_VehicleC a_vehicle, int a_driverId) {
            if (a_vehicle.IsDriving) return true;
            if (a_vehicle.ReservedById > 0 && a_vehicle.ReservedById != a_driverId) return true;
            return !a_vehicle.CanAttachDriver(a_driverId);
        }

        [Restores(VA, "CanTerminateInternal")]
        public static bool Attach_CanTerminateInternal<T>(LogicElement_Vehicle_Attach self, T a_owner, V_ExecState a_state) where T : ILogicOwner => true;

        // Whatever the state, a still existing agent leaves the vehicle again.
        [Restores(VA, "ExecuteOnTerminate")]
        public static void Attach_ExecuteOnTerminate<T>(LogicElement_Vehicle_Attach self, T a_owner, V_ExecState a_state) where T : ILogicOwner {
            if (!SingletonManager<ActorManager>.Instance.HasActor(a_owner.Agent, true)) return;
            VehicleSystem.DetachDriver(a_owner.Agent, false, false, true);
        }

        // Native looks the vehicle up twice: the id from the first lookup, the component of the second.
        [Restores(VA, "Attach")]
        public static bool Attach(int a_agentId, int a_targetId) {
            if (!LogicElement_Vehicle_Attach.CanAttach(a_agentId, a_targetId)) return false;
            int vehicleId = VehicleSystem.TryGetVehicle(a_targetId, out V_VehicleC _);
            VehicleSystem.TryGetVehicle(a_targetId, out V_VehicleC vehicle);
            bool isPassenger;
            // inlined IsPassenger
            if (vehicle.IsDriving) isPassenger = true;
            else if (vehicle.ReservedById > 0 && vehicle.ReservedById != a_agentId) isPassenger = true;
            else isPassenger = !vehicle.CanAttachDriver(a_agentId);
            VehicleSystem.AttachDriver(vehicleId, a_agentId, isPassenger);
            return true;
        }

        [Restores(VA, "Execute")]
        public static bool Attach_Execute<T>(LogicElement_Vehicle_Attach self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            a_success = LogicElement_Vehicle_Attach.Attach(a_owner.Agent, a_owner.Owner);
            return true;
        }

        // ================================================================ LogicElement_Vehicle_Detach

        [Restores(VD, ".ctor")]
        public static void Detach_Ctor(LogicElement_Vehicle_Detach self) { }

        // The driver (owner first, then agent) is in a vehicle, not mid-flux, and may get out where it stands: a vehicle
        // with a "do not exit on" terrain group blocks it on the primary level when the driver's footprint covers
        // one of those terrain types.
        [Restores(VD, "CanDetach")]
        public static bool CanDetach(int a_agentId, int a_ownerId) {
            if (!V_DriverC.Components.TryGet(a_ownerId, out V_DriverC driver)) {
                if (!V_DriverC.Components.TryGet(a_agentId, out driver)) return false;
            }
            if (!V_DriverC.__f_m_isDriving(ref driver) && !V_DriverC.__f_m_isPassenger(ref driver)) return false;
            if (!V_VehicleC.Components.TryGet(driver.VehicleActorId, out V_VehicleC vehicle)) return false;
            if (FluxModule.Component.Components.Has(driver.ActorId)) return false;
            TerrainTypeGroup group = vehicle.Source.DoNotAllowExitIfCellContainsTerrainGroup;
            if (group != null && group.Tiles.Length > 0
                && PositionModule.Component.Components.TryGet(driver.ActorId, out PositionModule.Component pos)
                && FootprintModule.Component.Components.TryGet(driver.ActorId, out FootprintModule.Component footprint)) {
                PositionModule.Component.LevelPosition levelPos = PositionModule.Component.__f_m_levelPosition(ref pos);
                LevelData primary = GameModeData.Instance.__f_m_primaryLevelData(SingletonManager<GameDataManager>.Instance.m_worldInstanceData);
                if (primary.LevelIndex == PositionModule.Component.LevelPosition.__f_m_level(ref levelPos).LevelIndex) {
                    GridManager grid = SingletonManager<GridManager>.Instance;
                    List<Vector2Int> cells = footprint.Footprint;
                    if (grid.HasTerrainTypesAtFootprint(levelPos, cells, group.Tiles)) return false;
                }
            }
            return true;
        }

        [Restores(VD, "CanExecute")]
        public static bool Detach_CanExecute<T>(LogicElement_Vehicle_Detach self, T a_owner) where T : ILogicOwner =>
            LogicElement_Vehicle_Detach.CanDetach(a_owner.Agent, a_owner.Owner);

        // Native looks the driver up agent first here (CanDetach: owner first).
        [Restores(VD, "Detach")]
        public static bool Detach(int a_agentId, int a_ownerId) {
            if (!LogicElement_Vehicle_Detach.CanDetach(a_agentId, a_ownerId)) return false;
            if (!V_DriverC.Components.TryGet(a_agentId, out V_DriverC driver)) V_DriverC.Components.TryGet(a_ownerId, out driver);
            VehicleSystem.DetachDriver(driver.ActorId, false, false, true);
            return true;
        }

        [Restores(VD, "Execute")]
        public static bool Detach_Execute<T>(LogicElement_Vehicle_Detach self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            a_success = LogicElement_Vehicle_Detach.Detach(a_owner.Agent, a_owner.Owner);
            return true;
        }

        // ================================================================ LogicElement_Vehicle_PerformTrick

        [Restores(VT, ".ctor")]
        public static void Trick_Ctor(LogicElement_Vehicle_PerformTrick self) { }

        // The agent drives the owner vehicle and its trick cooldown has run out.
        [Restores(VT, "CanExecute")]
        public static bool Trick_CanExecute<T>(LogicElement_Vehicle_PerformTrick self, T a_owner) where T : ILogicOwner {
            int agent = a_owner.Agent;
            if (!V_DriverC.Components.TryGet(agent, out V_DriverC driver)) return false;
            if (!V_DriverC.__f_m_isDriving(ref driver)) return false;
            if (driver.VehicleActorId != a_owner.Owner) return false;
            if (!V_VehicleC.Components.TryGet(driver.VehicleActorId, out V_VehicleC vehicle)) return false;
            if (vehicle.DriverActorId <= 0) return false;
            if (vehicle.DriverActorId != agent) return false;
            return 0f >= vehicle.TrickCooldownTimer;
        }

        [Restores(VT, "Execute")]
        public static bool Trick_Execute<T>(LogicElement_Vehicle_PerformTrick self, T a_owner, TimeManager.LocalTimeTicker a_time, out bool a_success)
            where T : ILogicOwner {
            int owner = a_owner.Owner;
            if (!V_VehicleC.Components.TryGet(owner, out V_VehicleC _)) {
                a_success = false;
                return true;
            }
            V_VehicleC.BeginTrick(owner, self.CooldownTimer, self.AppliesJump, self.RemoveVelocity);
            a_success = true;
            return true;
        }

        [Restores(VTSD, "Serialize")]
        public static void TrickState_Serialize(ref V_TrickState self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);

        [Restores(VTSD, "SerializeChild")]
        public static void TrickState_SerializeChild(ref V_TrickState self, Serializer a_serializer) =>
            a_serializer.AddBool(14, ref self.Started, false);

        [Restores(VTSD, "SetDefaultValues")]
        public static void TrickState_SetDefaultValues(ref V_TrickState self) { }
    }
}
