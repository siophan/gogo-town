using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Actions;
using Core.Actors.Components;
using Core.Actors.Modules;
using Core.Audio;
using Core.Grids;
using Core.Managers;
using Core.Networking;
using Core.Serialization;
using Core.Sim.Systems;
using Core.Visuals;
using UnityEngine;
using LevelPosition = Core.Actors.Modules.PositionModule.Component.LevelPosition;
using PIC = Core.Actors.Modules.PersonalItemModule.Component;
using EType = Core.Actors.Modules.PersonalItemModule.EPersonalItemType;

namespace GGT.Recovery.States
{
    // Native: PersonalItemModule.txt, PersonalItemModule_NestedType_Component.txt.
    // Players can pocket their held tool or driven vehicle (sent to limbo) and take it back out later.
    public static class R8ModBPersonal
    {
        const string PM = "Core.Actors.Modules.PersonalItemModule";
        const string PC = "Core.Actors.Modules.PersonalItemModule/Component";

        [Restores(PM, "ClearAll")]
        public static void ClearAll(int a_actorId)
        {
            if (!PIC.Components.TryGet(a_actorId, out PIC component)) return;
            component.StoredToolId = -1;
            component.StoredVehicleId = -1;
            component.Commit(true);
        }

        // Forget a destroyed tool on whichever pocket held it.
        [Restores(PM, "OnDestroyTool")]
        public static void OnDestroyTool(int a_toolId)
        {
            using (ThreadSafeListPool<int>.Get(out List<int> actors))
            {
                PIC.Components.GetActors(actors);
                foreach (int actorId in actors)
                {
                    PIC component = PIC.Components.Get(actorId);
                    if (component.StoredToolId != a_toolId) continue;
                    component.StoredToolId = 0;
                    component.Commit(true);
                    return;
                }
            }
        }

        [Restores(PM, "OnBootPlayer")]
        public static void OnBootPlayer(int a_playerId)
        {
            if (!PIC.Components.TryGet(a_playerId, out PIC component)) return;
            int storedVehicle = component.StoredVehicleId;
            if (component.StoredToolId > 0) PersonalItemModule.WithdrawItem(a_playerId, EType.Tool, false);
            if (storedVehicle > 0) PersonalItemModule.WithdrawItem(a_playerId, EType.Vehicle, false);
        }

        // The held tool first (when no tool is stored yet), else the driven vehicle (when no vehicle is stored yet).
        [Restores(PM, "CanStoreActiveItem")]
        public static bool CanStoreActiveItem(ref PIC a_component, out int a_potentialStoredId, out EType a_type)
        {
            a_potentialStoredId = -1;
            a_type = EType.Tool;
            if (a_component.StoredToolId > 0 && a_component.StoredVehicleId > 0) return false;
            if (a_component.StoredToolId <= 0
                && ToolInteractorModule.Component.Components.TryGet(a_component.ActorId, out ToolInteractorModule.Component interactor)
                && interactor.ToolActorId > 0)
            {
                a_type = EType.Tool;
                a_potentialStoredId = interactor.ToolActorId;
                return true;
            }
            if (a_component.StoredVehicleId > 0) return false;
            if (!VehicleDriverModule.Component.Components.TryGet(a_component.ActorId, out VehicleDriverModule.Component driver)) return false;
            if (!PersonalItemModule.CanStoreVehicle(ref driver)) return false;
            a_type = EType.Vehicle;
            a_potentialStoredId = driver.VehicleActorId;
            return true;
        }

        // Only vehicles of type 1 without passengers can be pocketed.
        [Restores(PM, "CanStoreVehicle")]
        public static bool CanStoreVehicle(int a_vehicleActorId)
        {
            if (!VehicleModule.Component.Components.TryGet(a_vehicleActorId, out VehicleModule.Component vehicle)) return false;
            if (VehicleModule.__f_m_vehicleType(vehicle.Source) != (VehicleModule.EVehicleType)1) return false;
            return vehicle.PassengersActorInfo.Count <= 0;
        }

        // CanStoreVehicle(int) inlined natively.
        [Restores(PM, "CanStoreVehicle")]
        public static bool CanStoreVehicle(ref VehicleDriverModule.Component a_driverC)
        {
            if (a_driverC.VehicleActorId <= 0) return false;
            if (!VehicleDriverModule.Component.__f_m_isDriving(ref a_driverC)) return false;
            return PersonalItemModule.CanStoreVehicle(a_driverC.VehicleActorId);
        }

        [Restores(PM, "CanStoreActiveItem")]
        public static bool CanStoreActiveItem(ref PIC a_component, EType a_type, bool a_allowReplace, out int a_potentialStoredId,
            out int a_currentStoredId)
        {
            a_potentialStoredId = -1;
            a_currentStoredId = -1;
            switch (a_type)
            {
                case EType.Tool:
                    if (!a_allowReplace && a_component.StoredToolId > 0) return false;
                    if (!ToolInteractorModule.Component.Components.TryGet(a_component.ActorId, out ToolInteractorModule.Component interactor))
                        return false;
                    if (interactor.ToolActorId <= 0) return false;
                    a_potentialStoredId = interactor.ToolActorId;
                    a_currentStoredId = a_component.StoredToolId;
                    return true;
                case EType.Vehicle:
                    if (!a_allowReplace && a_component.StoredVehicleId > 0) return false;
                    if (!VehicleDriverModule.Component.Components.TryGet(a_component.ActorId, out VehicleDriverModule.Component driver))
                        return false;
                    if (!PersonalItemModule.CanStoreVehicle(ref driver)) return false;
                    a_currentStoredId = a_component.StoredVehicleId;
                    a_potentialStoredId = driver.VehicleActorId;
                    return true;
                default:
                    throw new ArgumentOutOfRangeException("a_type", a_type, null);
            }
        }

        // CanStoreActiveItem(ref, out, out) inlined natively.
        [Restores(PM, "StoreActiveItem")]
        public static void StoreActiveItem(int a_actorId)
        {
            if (!PIC.Components.TryGet(a_actorId, out PIC component)) return;
            if (!PersonalItemModule.CanStoreActiveItem(ref component, out int potentialId, out EType type)) return;
            bool stored = type == EType.Tool
                ? PersonalItemModule.StoreTool(ref component, potentialId)
                : PersonalItemModule.StoreVehicle(ref component, potentialId);
            if (stored) component.Commit(true);
        }

        // Replaces whatever is stored in that pocket (the old item comes back out first).
        [Restores(PM, "StoreItem")]
        public static void StoreItem(int a_actorId, EType a_type)
        {
            if (!PIC.Components.TryGet(a_actorId, out PIC component)) return;
            if (!PersonalItemModule.CanStoreActiveItem(ref component, a_type, true, out int potentialId, out int currentId)) return;
            if (currentId > 0) PersonalItemModule.WithdrawItem(a_actorId, a_type, false);
            bool stored;
            if (a_type == EType.Tool) stored = PersonalItemModule.StoreTool(ref component, potentialId);
            else if (a_type == EType.Vehicle) stored = PersonalItemModule.StoreVehicle(ref component, potentialId);
            else throw new ArgumentOutOfRangeException();
            if (stored) component.Commit(true);
        }

        // Only from the idle action map.
        [Restores(PM, "CanWithdrawItem")]
        public static bool CanWithdrawItem(int a_actorId, EType a_type)
        {
            if (!PIC.Components.TryGet(a_actorId, out PIC component)) return false;
            if (!ActionMapModule.Component.Components.TryGet(a_actorId, out ActionMapModule.Component actionMapC)) return false;
            ActionMap map = ActionMapModule.Component.__f_m_activeActionMapInfo(ref actionMapC).Map;
            if (!map) return false;
            if (!map.IsIdleMap) return false;
            if (a_type == EType.Tool) return component.StoredToolId > 0;
            if (a_type == EType.Vehicle) return component.StoredVehicleId > 0;
            return false;
        }

        [Restores(PM, "WithdrawItem")]
        public static void WithdrawItem(int a_actorId, EType a_type, bool a_autoEquip)
        {
            if (!PIC.Components.TryGet(a_actorId, out PIC component)) return;
            bool withdrawn;
            if (a_type == EType.Tool) withdrawn = PersonalItemModule.WithdrawTool(ref component, a_autoEquip);
            else if (a_type == EType.Vehicle) withdrawn = PersonalItemModule.WithdrawVehicle(ref component, a_autoEquip);
            else throw new ArgumentOutOfRangeException("a_type", a_type, null);
            if (withdrawn) component.Commit(true);
        }

        [Restores(PM, "StoreTool")]
        public static bool StoreTool(ref PIC a_component, int a_potentialId)
        {
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_potentialId, out Actor tool)) return false;
            SoundData sound = a_component.Source.m_soundStore;
            if (sound && PositionModule.Component.Components.TryGet(a_component.ActorId, out PositionModule.Component position))
                SingletonManager<AudioManager>.Instance.TriggerSoundPositional(position.UnityWorldPosition, a_component.Source.m_soundStore, true, false);
            if (a_component.Source.m_fxStore != null)
                PFXHelper.TriggerAtActorPosition(a_component.Source.m_fxStore, a_component.ActorId, Vector3.zero, null);
            ToolInteractorModule.Component.DropTool(a_component.ActorId, false);
            LimboComponent.SendToLimbo(Actor.__f_m_id(tool), false);
            a_component.StoredToolId = a_potentialId;
            return true;
        }

        [Restores(PM, "ClearStoredTool")]
        public static bool ClearStoredTool(int a_actorId, out int a_storedId)
        {
            a_storedId = -1;
            if (!PIC.Components.TryGet(a_actorId, out PIC component)) return false;
            a_storedId = component.StoredToolId;
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_storedId, out Actor _)) return false;
            component.StoredToolId = 0;
            component.Commit(true);
            return true;
        }

        // The tool comes back at the player's position; with a_autoEquip it goes straight into the hands and its map is pushed.
        [Restores(PM, "WithdrawTool")]
        public static bool WithdrawTool(ref PIC a_component, bool a_autoEquip)
        {
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_component.StoredToolId, out Actor tool)) return false;
            PositionModule.Component position = PositionModule.Component.Components.Get(a_component.ActorId);
            LimboComponent.ReturnFromLimbo(Actor.__f_m_id(tool), PositionModule.Component.__f_m_levelPosition(ref position), false);

            SoundData sound = a_component.Source.m_soundRetrieve;
            if (sound && PositionModule.Component.Components.TryGet(Actor.__f_m_id(tool), out PositionModule.Component toolPosition))
                SingletonManager<AudioManager>.Instance.TriggerSoundPositional(toolPosition.UnityWorldPosition, a_component.Source.m_soundRetrieve, true, false);

            if (a_component.Source.m_fxRetrieve != null)
            {
                ref LevelPosition levelPosition = ref PositionModule.Component.__f_m_levelPosition(ref position);
                GridManager.Grid grid = SingletonManager<GridManager>.Instance.m_indexToGrid[LevelPosition.__f_m_level(ref levelPosition).LevelIndex];
                if (grid != null)
                    PFXHelper.TriggerAtGridPosition(a_component.Source.m_fxRetrieve, grid, levelPosition.WorldPosition, true);
            }

            if (a_autoEquip)
            {
                ToolInteractorModule.Component interactor = ToolInteractorModule.Component.Components.Get(a_component.ActorId);
                interactor.PickUpTool(a_component.StoredToolId);
                interactor.Commit(true);
                PersonalItemModule.PushMapFromProvider(a_component.ActorId, a_component.StoredToolId); // inlined natively
            }
            a_component.StoredToolId = 0;
            return true;
        }

        [Restores(PM, "PushMapFromProvider")]
        public static void PushMapFromProvider(int a_agent, int a_provider)
        {
            if (!ActionMapModule.Component.Components.TryGet(a_agent, out ActionMapModule.Component actionMapC)) return;
            if (!ActionMapProviderModule.Component.Components.TryGet(a_provider, out ActionMapProviderModule.Component provider)) return;
            actionMapC.PushMap(provider.Source.ActionMap, a_provider, true);
            actionMapC.Commit(true);
        }

        [Restores(PM, "StoreVehicle")]
        public static bool StoreVehicle(ref PIC a_component, int a_potentialId)
        {
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_potentialId, out Actor vehicleActor)) return false;
            if (!VehicleModule.Component.Components.TryGet(Actor.__f_m_id(vehicleActor), out VehicleModule.Component _)) return false;
            VehicleSystem.RemoveMovement(a_potentialId, true);
            VehicleSystem.DetachDriver(a_component.ActorId, false, false, false);
            SoundData sound = a_component.Source.m_soundStore;
            if (sound && PositionModule.Component.Components.TryGet(a_potentialId, out PositionModule.Component position))
                SingletonManager<AudioManager>.Instance.TriggerSoundPositional(position.UnityWorldPosition, a_component.Source.m_soundStore, true, false);
            if (a_component.Source.m_fxStore != null)
                PFXHelper.TriggerAtActorPosition(a_component.Source.m_fxStore, a_potentialId, Vector3.zero, null);
            LimboComponent.SendToLimbo(a_potentialId, false);
            a_component.StoredVehicleId = a_potentialId;
            return true;
        }

        // The vehicle comes back at the player's position (nearest spot on the same pathing island unless it is driven off
        // at once); with a_autoEquip it takes the player's rotation and the player becomes its driver.
        [Restores(PM, "WithdrawVehicle")]
        public static bool WithdrawVehicle(ref PIC a_component, bool a_autoEquip)
        {
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_component.StoredVehicleId, out Actor vehicleActor)) return false;
            if (!VehicleModule.Component.Components.TryGet(Actor.__f_m_id(vehicleActor), out VehicleModule.Component vehicle)) return false;
            PositionModule.Component position = PositionModule.Component.Components.Get(a_component.ActorId);
            LevelPosition levelPosition = PositionModule.Component.__f_m_levelPosition(ref position);
            if (!a_autoEquip)
            {
                GridManager.Grid grid = SingletonManager<GridManager>.Instance.m_indexToGrid[LevelPosition.__f_m_level(ref levelPosition).LevelIndex];
                if (grid != null)
                {
                    grid.GetNearestPosWithSamePathingIsland(levelPosition, out LevelPosition nearest, default(Vector3), -1, 5);
                    levelPosition.Set(nearest.WorldPosition);
                }
            }
            LimboComponent.ReturnFromLimbo(Actor.__f_m_id(vehicleActor), levelPosition, false);

            SoundData sound = a_component.Source.m_soundRetrieve;
            if (sound && PositionModule.Component.Components.TryGet(a_component.ActorId, out PositionModule.Component agentPosition))
                SingletonManager<AudioManager>.Instance.TriggerSoundPositional(agentPosition.UnityWorldPosition, a_component.Source.m_soundRetrieve, true, false);

            if (a_component.Source.m_fxRetrieve != null)
            {
                GridManager.Grid grid = SingletonManager<GridManager>.Instance.m_indexToGrid[LevelPosition.__f_m_level(ref levelPosition).LevelIndex];
                if (grid != null)
                    PFXHelper.TriggerAtGridPosition(a_component.Source.m_fxRetrieve, grid, levelPosition.WorldPosition, true);
            }

            if (a_autoEquip)
            {
                RotationModule.Component rotation = RotationModule.Component.Components.Get(a_component.ActorId);
                RotationModule.Component.SetRotation(Actor.__f_m_id(vehicleActor), rotation.Rotation);
                VehicleSystem.AttachDriver(Actor.__f_m_id(vehicleActor), a_component.ActorId);
            }
            if (NetworkState.IsOnlineCoopHost
                && PositionModule.Component.Components.TryGet(vehicle.ActorId, out PositionModule.Component vehiclePosition))
            {
                SingletonManager<ServerManager>.Instance.SendTeleportToInterpSnapshot(vehicle.ActorId,
                    PositionModule.Component.__f_m_levelPosition(ref vehiclePosition));
            }
            a_component.StoredVehicleId = 0;
            return true;
        }

        // ================================================================ Component

        [Restores(PC, "SerializeChild")]
        public static void Component_SerializeChild(ref PIC self, Serializer a_serializer)
        {
            a_serializer.AddInt(47, ref self.StoredToolId, 0);
            a_serializer.AddInt(47, ref self.StoredVehicleId, 0);
        }

        [Restores(PC, "SetDefaultValues")]
        public static void Component_SetDefaultValues(ref PIC self) { }
    }
}
