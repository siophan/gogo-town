using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Types;
using Core.Grids;
using Core.Level;
using Core.Managers;
using Core.Networking;
using Core.Player;
using Core.Serialization;
using Core.Sim.Systems;
using UnityEngine;

namespace GGT.Recovery.States
{
    // Core.Networking.ClientNetworking::SerializeComponent (pass par8, area sercomp), native 0x1809597f0.
    // Read from the full objdis disassembly, cross-checked with Ghidra pseudocode (notes in p8_sercomp/tmp/NOTES.md).
    // Interface slots: IChildSerializer 0 Serialize; IActorComponent 3 TryGet, 5 Add (thunk 0x180029960), 10 Commit.
    // MemoryStream vtable slot 44 = ToArray. Every Interpolator call passes a_offset = 0f.
    public static class P8SerComp
    {
        const string T = "Core.Networking.ClientNetworking";

        [Restores(T, "SerializeComponent")]
        public static void SerializeComponent(ClientNetworking self, int a_actorId, SerializedComponentId a_compId,
            IActorComponent a_prevComp, IActorComponent a_comp, bool a_allowPending, bool a_triggerNotify, bool a_isNew)
        {
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_actorId, out Actor actor))
                return;

            if (!a_isNew)
            {
                if (a_allowPending && self.m_syncActorUpdates.Contains(a_actorId))
                {
                    float serverTime = ClientNetworking.m_interpolator.RemoteTime - ClientNetworking.m_interpolator.StartingRemoteTime;
                    if (self.m_pendingEndSyncUpdate.Contains(a_actorId))
                        serverTime = 0f;
                    SerializerNetworkWrite writer = new SerializerNetworkWrite();
                    ((IChildSerializer)a_comp).Serialize(writer);
                    byte[] bytes = Serializer.__f_m_ms(writer).ToArray();
                    Dictionary<int, List<ClientNetworking.PendingSerializeComponent>> pendingUpdates = self.m_pendingSyncActorUpdate;
                    ClientNetworking.PendingSerializeComponent pending = new ClientNetworking.PendingSerializeComponent
                    {
                        CompId = a_compId,
                        Bytes = bytes,
                        ServerTime = serverTime,
                    };
                    // inlined DictionaryExtensions.CreateAndAdd<int, PendingSerializeComponent>
                    if (pendingUpdates.TryGetValue(a_actorId, out List<ClientNetworking.PendingSerializeComponent> list))
                    {
                        list.Add(pending);
                    }
                    else
                    {
                        list = new List<ClientNetworking.PendingSerializeComponent>();
                        list.Add(pending);
                        pendingUpdates[a_actorId] = list;
                    }
                    return;
                }
                if (a_compId == SerializedComponentId.Position && a_allowPending
                    && VehicleSystem.Instance.HasActiveHitInProgress(a_actorId))
                    return;
            }

            if (a_compId == SerializedComponentId.Position)
            {
                PositionModule.Component prevPos = (PositionModule.Component)a_prevComp;
                PositionModule.Component pos = (PositionModule.Component)a_comp;
                LevelData.Level prevLevel = PositionModule.Component.LevelPosition.__f_m_level(ref PositionModule.Component.__f_m_levelPosition(ref prevPos));
                LevelData.Level curLevel = PositionModule.Component.LevelPosition.__f_m_level(ref PositionModule.Component.__f_m_levelPosition(ref pos));
                LevelData.Level limbo = SingletonManager<GridManager>.Instance.Limbo;
                bool limboChange;
                if (!VehicleModule.Component.Components.Has(a_actorId) || prevLevel.LevelIndex == curLevel.LevelIndex)
                    limboChange = false;
                else if (prevLevel.LevelIndex == limbo.LevelIndex)
                    limboChange = true;
                else
                    limboChange = curLevel.LevelIndex == limbo.LevelIndex;
                bool isLocal = self.IsLocalPlayerOrLocalPlayerVehicle(a_actorId);
                if (VehicleModule.Component.Components.TryGet(a_actorId, out VehicleModule.Component vehicle))
                {
                    foreach (int passengerId in vehicle.PassengersActorInfo.Keys)
                        ClientNetworking.m_interpolator.SetInterpPositionTarget(passengerId, PositionModule.Component.__f_m_levelPosition(ref pos), 0f);
                }
                if (actor.IsInterpActor)
                {
                    bool reset;
                    if (!a_isNew && (Actor.__f_m_parentId(actor) <= 0 || (a_actorId >= 1 && a_actorId <= 4)))
                        reset = prevLevel.LevelIndex <= 0;
                    else
                        reset = true;
                    if (isLocal || limboChange || reset)
                        ClientNetworking.m_interpolator.Clear(a_actorId);
                    ClientNetworking.m_interpolator.SetInterpPositionTarget(a_actorId, PositionModule.Component.__f_m_levelPosition(ref pos), 0f);
                }
                if ((!actor.IsInterpActor || isLocal || a_isNew || limboChange) && prevLevel.LevelIndex > 0)
                {
                    bool setPosition;
                    if (a_actorId >= 1 && a_actorId <= 4)
                    {
                        setPosition = true;
                    }
                    else if (Actor.__f_m_parentId(actor) > 0)
                    {
                        setPosition = false;
                    }
                    else
                    {
                        GridManager.Grid grid = SingletonManager<GridManager>.Instance.m_indexToGrid[prevLevel.LevelIndex];
                        setPosition = grid != null && grid.Actors.Contains(a_actorId);
                    }
                    if (setPosition)
                    {
                        bool isProp = Actor.__f_m_actorType(actor) is PropActorType;
                        ref PositionModule.Component.LevelPosition lp = ref PositionModule.Component.__f_m_levelPosition(ref pos);
                        // inlined LevelPosition.WorldPosition
                        Vector3 world = PositionModule.Component.LevelPosition.__f_m_localOffsetRotation(ref lp) == 0
                            ? PositionModule.Component.LevelPosition.__bf_RawWorldPosition(ref lp)
                            : PositionModule.Component.LevelPosition.__bf_RotatedWorldPosition(ref lp);
                        PositionModule.Component.SetPosition(a_actorId,
                            new PositionModule.Component.LevelPosition(world, curLevel), // approx: inlined LevelPosition(Vector3, Level) ctor (restored, same fields)
                            true, false, isProp);
                        return;
                    }
                }
            }

            IActorComponent scratch = NetworkingCore.SerializedComponentsScratch[(int)a_compId];
            if (!scratch.TryGet(a_actorId))
                a_comp.Add(a_actorId, false);
            else
                a_comp.Commit(a_triggerNotify);

            if (a_compId == SerializedComponentId.Rotation)
            {
                RotationModule.Component rot = (RotationModule.Component)a_comp;
                bool isLocal = self.IsLocalPlayerOrLocalPlayerVehicle(a_actorId);
                rot.UpdateChildren();
                rot.Commit(a_triggerNotify);
                if (VehicleModule.Component.Components.TryGet(a_actorId, out VehicleModule.Component vehicle))
                {
                    foreach (int passengerId in vehicle.PassengersActorInfo.Keys)
                        ClientNetworking.m_interpolator.SetInterpRotationTarget(passengerId, rot.WorldRotation, 0f);
                }
                if (!actor.IsInterpActor)
                    return;
                if (!isLocal)
                    ClientNetworking.m_interpolator.SetInterpRotationTarget(a_actorId, rot.WorldRotation, 0f);
                else
                    ClientNetworking.m_interpolator.ClearRotation(a_actorId);
            }
            else if (a_compId == SerializedComponentId.Movement)
            {
                MoveableModule.Component move = (MoveableModule.Component)a_comp;
                bool isLocal = self.IsLocalPlayerOrLocalPlayerVehicle(a_actorId);
                if (!actor.IsInterpActor)
                    return;
                if (!isLocal)
                    ClientNetworking.m_interpolator.SetInterpVelocityTarget(a_actorId, move.Velocity, 0f);
                else
                    ClientNetworking.m_interpolator.ClearVelocity(a_actorId);
            }
            else if (a_compId == SerializedComponentId.NpcDef)
            {
                NPCDefinitionModule.Component npc = (NPCDefinitionModule.Component)a_comp;
                npc.ProcessPendingDefinitions();
                npc.Commit(a_triggerNotify);
            }
            else if (a_compId == SerializedComponentId.Vehicle)
            {
                if (VehicleModule.Component.Components.TryGet(a_actorId, out VehicleModule.Component vehicle)
                    && vehicle.IsDriving
                    && SingletonManager<PlayerManager>.Instance.IsLocalPlayer(vehicle.DriverActorId)
                    && MoveableModule.Component.Components.TryGet(vehicle.DriverActorId, out MoveableModule.Component driverMove)
                    && !(driverMove.Velocity.sqrMagnitude < 1E-10f))
                {
                    driverMove.Velocity = Vector3.zero;
                    driverMove.Commit(true);
                }
            }
        }
    }
}
