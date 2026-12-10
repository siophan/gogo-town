using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Cinematics;
using Core.Common;
using Core.Events;
using Core.Managers.Common;
using Core.States;
using Core.UI.Menus.RPS;
using Core.Visuals;
using Core.Zones;
using Core.Grids;
using Core.Managers;
using Core.Networking;
using Core.Networking.Messages;
using Core.Sim.Systems;
using Core.Tools.Extensions;
using UnityEngine;

namespace GGT.Recovery.States {
    // Core.Networking.ClientNetworking, second half (pass par7, area "netclientB"): replicated anim events, flux,
    // terrain and vehicle-hit message handlers. Translated from Ghidra pseudocode + ISIL + objdump of GameAssembly.dll.
    // Interpolator fields: +0x34 StartingRemoteTime, +0x38 RemoteTime. Grid virtual slot 5 = SetCellTerrainType.
    public static class P7NetClientBB {
        const string T = "Core.Networking.ClientNetworking";

        // 0x18095da60. Resets the client state, hooks the component replication callbacks and the client message
        // listeners, then enters GameState_Load_Multiplayer. The two delegates built through the shared stubs
        // 0x18002FA50 / 0x18002FB30 (no MethodInfo argument) are the only ClientNetworking methods matching
        // Action<int,int,SerializedComponentId,IActorComponent,IActorComponent> (OnUpdateComp) and
        // Action<int,SerializedComponentId,IActorComponent,IActorComponent> (OnNewComp).
        [Restores(T, "StartLoad")]
        public static void StartLoad(ClientNetworking self) {
            NetworkState.SetNetworkState(NetworkState.ENetworkState.Client);
            self.m_serverPacketId = -1;
            self.m_prevServerPacketId = -1;
            self.m_serverPacketRecvBitmap = 0;
            self.m_time = 0f;
            self.m_ackedClientPacketId = -1;
            self.m_disconnectTimeout = -1f;
            self.m_disconnectReason = NetworkMessage_Disconnect.DisconnectReason.NONE;
            self.m_startedAnimLoaded = false;
            self.m_startAnimTime = 0f;
            self.m_updateInitAnimStatesDone = false;
            self.m_startingRemoteTimeSet = false;
            self.m_initStatus = GameInitStatus.VERSION_REQUEST;
            self.m_initStatusId = 0;
            self.m_serverRequestedVersion = null;
            self.m_initElapsed = 0f;
            self.m_noDataElapsed = 0f;
            self.m_levelTerrainInitUpdates.Clear();
            ClientNetworking.m_interpolator.Clear();
            self.m_actionInputs.Clear();
            self.m_toolInputs.Clear();
            self.NetworkComps.OnUpdateComponent.AddListener(self.OnUpdateComp);
            self.NetworkComps.OnActorDestroyed.AddListener(self.OnDestroyActor);
            self.NetworkComps.OnComponentRemoved.AddListener(self.OnComponentRemoved);
            self.NetworkComps.OnNewActor.AddListener(self.OnNewActor);
            self.NetworkComps.OnNewComponent.AddListener(self.OnNewComp);
            self.NetworkComps.OnPreInitNewActors.AddListener(self.OnPreInitNewActors);
            self.NetworkComps.OnPostInitNewActors.AddListener(self.OnPostInitNewActors);
            NetworkMessage.ListenOnClient<NetworkMessage_Disconnect>(NetworkMessage.MessageType.DISCONNECT, self.EVENT_OnDisconnect);
            NetworkMessage.ListenOnClient<NetworkMessage_Disconnect>(NetworkMessage.MessageType.DISCONNECT_ACK, self.EVENT_OnDisconnectAck);
            NetworkMessage.ListenOnClient<NetworkMessage_Disconnect>(NetworkMessage.MessageType.DISCONNECT_CONFIRM, self.EVENT_OnDisconnectConfirm);
            NetworkMessage.ListenOnClient<NetworkMessage_Disconnect>(NetworkMessage.MessageType.DISCONNECT_CONFIRM_ACK, self.EVENT_OnDisconnectConfirmAck);
            NetworkMessage.ListenOnClient<NetworkMessage_AnimEvent_Bind>(NetworkMessage.MessageType.ANIM_EVENT_BIND, self.EVENT_OnAnimEventBind);
            NetworkMessage.ListenOnClient<NetworkMessage_AnimEvent_BindAtTime>(NetworkMessage.MessageType.ANIM_EVENT_BIND_AT_TIME, self.EVENT_OnAnimEventBindAtTime);
            NetworkMessage.ListenOnClient<NetworkMessage_AnimEvent_EndAction>(NetworkMessage.MessageType.ANIM_EVENT_END, self.EVENT_OnAnimEventEnd);
            NetworkMessage.ListenOnClient<NetworkMessage_AnimEvent_ClearAll>(NetworkMessage.MessageType.ANIM_EVENT_CLEAR_ALL, self.EVENT_OnAnimEventClear);
            NetworkMessage.ListenOnClient<NetworkMessage_Flux>(NetworkMessage.MessageType.FLUX, self.EVENT_OnFlux);
            NetworkMessage.ListenOnClient<NetworkMessage_Terrain>(NetworkMessage.MessageType.CELL_TERRAIN_UPDATED, self.EVENT_OnTerrain);
            NetworkMessage.ListenOnClient<NetworkMessage_Cinematic>(NetworkMessage.MessageType.CINEMATIC,
                SingletonManager<CinematicManager>.Instance.Network_OnCinematic);
            NetworkMessage.ListenOnClient<NetworkMessage_CreatePlayer>(NetworkMessage.MessageType.CREATE_PLAYER_FAILED, self.EVENT_OnCreatePlayerFailed);
            NetworkMessage.ListenOnClient<NetworkMessage_SpawnPFX>(NetworkMessage.MessageType.SPAWN_PFX, PFXHelper.Network_OnTrigger);
            NetworkMessage.ListenOnClient<NetworkMessage_RPSBegin>(NetworkMessage.MessageType.RPS_BEGIN, NetworkMessage_RPSBegin.Network_OnTrigger);
            NetworkMessage.ListenOnClient<NetworkMessage_BeginSyncActorUpdate>(NetworkMessage.MessageType.BEGIN_SYNC_ACTOR_UPDATE, self.EVENT_OnBeginSyncActorUpdate);
            NetworkMessage.ListenOnClient<NetworkMessage_EndSyncActorUpdate>(NetworkMessage.MessageType.END_SYNC_ACTOR_UPDATE, self.EVENT_OnEndSyncActorUpdate);
            NetworkMessage.ListenOnClient<NetworkMessage_VehicleHit>(NetworkMessage.MessageType.VEHICLE_HIT_BEGIN, self.EVENT_OnVehicleHit);
            NetworkMessage.ListenOnClient<NetworkMessage_VehicleHitComplete_ServerAck>(NetworkMessage.MessageType.VEHICLE_HIT_COMPLETE_SERVER_ACK,
                self.EVENT_OnVehicleHitComplete);
            NetworkMessage.ListenOnClient<NetworkMessage_MaintenanceState>(NetworkMessage.MessageType.MAINTENANCE_STATE, self.EVENT_OnMaintenanceState);
            NetworkMessage.ListenOnClient<NetworkMessage_TeleportToInterpSnapshot>(NetworkMessage.MessageType.TELEPORT_TO_INTERP_SNAPSHOT,
                self.EVENT_OnTeleportToInterpSnapshot);
            // approx: native inlines NetworkCallback`4.AddListener (TryRegister + m_callback.AddListener); called here instead (restored elsewhere)
            GlobalEvents.OnZoneCellModified.AddListener(ZoneUtils.OnZoneCellModified_CLIENT);
            self.m_sendEverything = new StateHandler<bool>(false, self.ShouldSendEverything);
            SingletonManager<GameManager>.Instance.StateMachine.SetState<GameState_Load_Multiplayer>();
        }

        // 0x18095faa0
        [Restores(T, "OnLoaded")]
        public static void OnLoaded(ClientNetworking self) => self.UpdateInitAnimStates();

        // 0x18095fab0: once, shifts the time of every running actor event by the time spent loading.
        [Restores(T, "UpdateInitAnimStates")]
        public static void UpdateInitAnimStates(ClientNetworking self) {
            if (self.m_updateInitAnimStatesDone) return;
            if (self.m_startedAnimLoaded) {
                float delta = Time.unscaledTime - self.m_startAnimTime;
                foreach (ActorEventModule.Component comp in ActorEventModule.Component.Components.Actors.Values) {
                    foreach (ActorEventSO.Instance instance in comp.Events)
                        instance.Data.Time = delta + instance.Data.Time;
                }
            }
            self.m_updateInitAnimStatesDone = true;
        }

        // 0x18095fe90
        [Restores(T, "EVENT_OnAnimEventBindAtTime")]
        public static void EVENT_OnAnimEventBindAtTime(ClientNetworking self, NetworkMessage_AnimEvent_BindAtTime a_animEventBindAtTime) {
            if (!ActorEventModule.Component.Components.TryGet(a_animEventBindAtTime.ActorId, out ActorEventModule.Component comp)) return;
            if (!self.m_startedAnimLoaded) {
                self.m_startedAnimLoaded = true;
                self.m_startAnimTime = Time.unscaledTime;
            }
            comp.BindActionAtTime(a_animEventBindAtTime.Event, a_animEventBindAtTime.FadeOut, a_animEventBindAtTime.Time);
            comp.Commit(true);
        }

        // 0x180960030
        [Restores(T, "EVENT_OnAnimEventBind")]
        public static void EVENT_OnAnimEventBind(ClientNetworking self, NetworkMessage_AnimEvent_Bind a_animEventBind) {
            self.UpdateInitAnimStates();
            if (VehicleSystem.Instance.HasActiveHitInProgress(a_animEventBind.ActorId)) return;
            if (!ActorEventModule.Component.Components.TryGet(a_animEventBind.ActorId, out ActorEventModule.Component comp)) return;
            int actorId = a_animEventBind.ActorId;
            if (!self.m_syncActorUpdates.Contains(actorId)) {
                comp.BindNewAction(a_animEventBind.Event, a_animEventBind.CustomFadeValue, a_animEventBind.PushState);
                comp.Commit(true);
                return;
            }
            Interpolator interp = ClientNetworking.m_interpolator;
            float serverTime = interp.RemoteTime - interp.StartingRemoteTime;
            if (self.m_pendingEndSyncUpdate.Contains(actorId)) serverTime = 0f;
            // approx: inlined DictionaryExtensions.CreateAndAdd (restored elsewhere; same statements)
            self.m_pendingSyncActorAnim.CreateAndAdd(actorId, new ClientNetworking.PendingAnimUpdate {
                Event = a_animEventBind.Event,
                CustomFadeValue = a_animEventBind.CustomFadeValue,
                PushState = a_animEventBind.PushState,
                ServerTime = serverTime
            });
        }

        // 0x180960470
        [Restores(T, "EVENT_OnAnimEventEnd")]
        public static void EVENT_OnAnimEventEnd(ClientNetworking self, NetworkMessage_AnimEvent_EndAction a_animEventEnd) {
            self.UpdateInitAnimStates();
            if (VehicleSystem.Instance.HasActiveHitInProgress(a_animEventEnd.ActorId)) return;
            if (!ActorEventModule.Component.Components.TryGet(a_animEventEnd.ActorId, out ActorEventModule.Component comp)) return;
            comp.EndAction(a_animEventEnd.Event, a_animEventEnd.CustomFadeValueOverride, a_animEventEnd.CustomFadeValue);
            comp.Commit(true);
        }

        // 0x1809605b0
        [Restores(T, "EVENT_OnAnimEventClear")]
        public static void EVENT_OnAnimEventClear(ClientNetworking self, NetworkMessage_AnimEvent_ClearAll a_animEventClearAll) {
            self.UpdateInitAnimStates();
            if (VehicleSystem.Instance.HasActiveHitInProgress(a_animEventClearAll.ActorId)) return;
            if (!ActorEventModule.Component.Components.TryGet(a_animEventClearAll.ActorId, out ActorEventModule.Component comp)) return;
            comp.ClearAll(a_animEventClearAll.ActorId, a_animEventClearAll.CustomFadeValueOverride, a_animEventClearAll.CustomFadeValue);
            comp.Commit(true);
        }

        // 0x1809606f0
        [Restores(T, "EVENT_OnFlux")]
        public static void EVENT_OnFlux(ClientNetworking self, NetworkMessage_Flux a_flux) {
            int targetId = a_flux.TargetId;
            if (VehicleSystem.Instance.HasActiveHitInProgress(targetId)) return;
            if (a_flux.FluxOperator == null) return;
            if (targetId < 1) return;
            if (!SingletonManager<ActorManager>.Instance.HasActor(targetId, true)) return;
            if (!self.m_syncActorUpdates.Contains(targetId)) {
                FluxSystem.DoFlux(a_flux.FluxOperator, targetId, false, false);
                return;
            }
            Interpolator interp = ClientNetworking.m_interpolator;
            float serverTime = interp.RemoteTime - interp.StartingRemoteTime;
            if (self.m_pendingEndSyncUpdate.Contains(targetId)) serverTime = 0f;
            // approx: inlined DictionaryExtensions.CreateAndAdd (restored elsewhere; same statements)
            self.m_pendingSyncActorFlux.CreateAndAdd(targetId, new ClientNetworking.PendingFluxUpdate {
                FluxOperator = a_flux.FluxOperator,
                ServerTime = serverTime
            });
        }

        // 0x180960ad0
        [Restores(T, "EVENT_OnTerrain")]
        public static void EVENT_OnTerrain(ClientNetworking self, NetworkMessage_Terrain a_terrain) {
            GridManager.Grid grid = SingletonManager<GridManager>.Instance.m_indexToGrid[a_terrain.Level.LevelIndex];
            if (grid == null) return;
            grid.SetCellTerrainType(a_terrain.TerrainType, a_terrain.CellIndex, true, true);
        }

        // 0x18095f590
        [Restores(T, "EVENT_OnVehicleHit")]
        public static void EVENT_OnVehicleHit(ClientNetworking self, NetworkMessage_VehicleHit a_vehicleHit) {
            int targetId = a_vehicleHit.TargetId;
            if (!PositionModule.Component.Components.TryGet(targetId, out PositionModule.Component pos)) return;
            ClientNetworking.m_interpolator.Clear(targetId);
            // approx: inlined LevelPosition..ctor(Vector3, Level) (restored; same statements)
            PositionModule.Component.LevelPosition hitPos = new PositionModule.Component.LevelPosition(a_vehicleHit.HitPos,
                PositionModule.Component.LevelPosition.__f_m_level(ref PositionModule.Component.__f_m_levelPosition(ref pos)));
            VehicleSystem.Instance.HitActor(a_vehicleHit.SourceId, targetId, hitPos);
        }

        // 0x18095f360. The hit bookkeeping of VehicleSystem and the level validity check (LevelIndex > 0) are inlined.
        [Restores(T, "EVENT_OnVehicleHitComplete")]
        public static void EVENT_OnVehicleHitComplete(ClientNetworking self, NetworkMessage_VehicleHitComplete_ServerAck a_vehicleHit) {
            int targetId = a_vehicleHit.TargetId;
            VehicleSystem vs = VehicleSystem.Instance;
            VehicleSystem.__f_m_activeClientSideHits(vs).Remove(targetId);
            VehicleSystem.__f_m_activeClientSideHitsWaitingForServerAck(vs).Remove(targetId);
            if (!SingletonManager<ActorManager>.Instance.HasActor(a_vehicleHit.TargetId, true)) return;
            PositionModule.Component.LevelPosition target = a_vehicleHit.TargetPos;
            if (PositionModule.Component.LevelPosition.__f_m_level(ref target).LevelIndex <= 0) return;
            PositionModule.Component.SetPosition(a_vehicleHit.TargetId, a_vehicleHit.TargetPos, true, false, false);
        }
    }
}
