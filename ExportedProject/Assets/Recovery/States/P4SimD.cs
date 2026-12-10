using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.GridEmit;
using Core.Actors.Modules;
using Core.Actors.Modules.FluxOperations;
using Core.Audio;
using Core.Calendar;
using Core.Common.Data;
using Core.Data;
using Core.Events;
using Core.Feelings;
using Core.GameLogic;
using Core.Grids;
using Core.Level;
using Core.Managers;
using Core.Managers.Common;
using Core.Networking;
using Core.Networking.Messages;
using Core.Player;
using Core.Rumble;
using Core.Sim;
using Core.Sim.Systems;
using UnityEngine;
using LevelPosition = Core.Actors.Modules.PositionModule.Component.LevelPosition;

namespace GGT.Recovery.States {
    // Core.Sim.Systems.VehicleSystem: running people over (Ghidra pseudocode + disassembly of 0x180c6e190 and 0x180c6ef80).
    public static class P4SimD {
        const string VS = "Core.Sim.Systems.VehicleSystem";

        // Host side (or offline): every valid actor inside the vehicle's HitShape is knocked over. Targets hit by a
        // remote driver are parked in m_waitForHitOnHostToBegin and announced to that driver first.
        [Restores(VS, "UpdateHitsOnHost")]
        public static void UpdateHitsOnHost(VehicleSystem self, ref VehicleModule.Component a_vehicleC) {
            if (!NetworkState.IsOnlineCoopHost && NetworkState.IsOnlineCoop) return;
            if (!PositionModule.Component.Components.TryGet(a_vehicleC.ActorId, out PositionModule.Component vehiclePosC)) return;
            self.ProcessDeferredHit();
            GridEmitShapeSO hitShape = a_vehicleC.Source.HitShape;
            if (hitShape == null) return;
            if (!a_vehicleC.IsDriving) return;
            if (!MoveableModule.Component.Components.TryGet(a_vehicleC.ActorId, out MoveableModule.Component moveC)) return;
            Vector3 velocity = moveC.Velocity;
            if (2f > velocity.y * velocity.y + velocity.x * velocity.x + velocity.z * velocity.z) return;

            VehicleSystem.__f_s_gridCellCache().Clear();
            VehicleSystem.__f_s_gridCellActorCache().Clear();
            int vehicleId = a_vehicleC.ActorId;
            bool driverIsRemote = PlayerManager.Instance.IsRemotePlayer(a_vehicleC.DriverActorId);
            RotationModule.Component vehicleRotC = RotationModule.Component.Components.Get(a_vehicleC.ActorId);
            GridEmitSystem.GetAffectedCells(vehicleId, true, hitShape, out Vector3 origin, out GridManager.Grid _,
                ref VehicleSystem.__f_s_gridCellCache(), ref VehicleSystem.__f_s_gridCellActorCache(), true);

            LevelPosition vehiclePos = PositionModule.Component.__f_m_levelPosition(ref vehiclePosC);
            int vehicleLevel = (int)LevelPosition.__f_m_level(ref vehiclePos);
            foreach (int targetId in VehicleSystem.__f_s_gridCellActorCache()) {
                if (VehicleSystem.__f_m_waitForHitOnHostToBegin(self).ContainsKey(targetId)) continue;
                if (!VehicleSystem.IsValidHitTarget(a_vehicleC.ActorId, targetId, true)) continue;

                bool targetHasRotation = RotationModule.Component.Components.TryGet(targetId, out RotationModule.Component targetRotC);
                Vector3 targetPos = VehicleSystem.GetLatestSnapshotPosition(targetId);
                float strength = 0f;
                if (!targetHasRotation) {
                    hitShape.Sample(vehicleRotC.Heading, new Vector2(targetPos.x, targetPos.z), new Vector2(origin.x, origin.z), out strength);
                } else {
                    Vector3 heading = vehicleRotC.Heading;
                    Vector3 targetHeading = targetRotC.Heading;
                    if (hitShape.m_mustBeFacingSource
                        && Vector2.Angle(new Vector2(targetHeading.x, targetHeading.z), new Vector2(origin.x - targetPos.x, origin.z - targetPos.z)) > hitShape.m_facingAngle)
                        continue;
                    hitShape.Sample(heading, new Vector2(targetPos.x, targetPos.z), new Vector2(origin.x, origin.z), out strength);
                }
                if (0f >= strength) continue;

                Vector3 vehicleWorld = vehiclePos.WorldPosition;
                Vector3 direction = Vector3.Normalize(new Vector3(origin.x - vehicleWorld.x, origin.y - vehicleWorld.y, origin.z - vehicleWorld.z));
                GridManager.Grid grid = GridManager.Instance.m_indexToGrid[vehicleLevel];
                if (grid == null) continue;
                if (!PositionModule.Component.Components.TryGet(targetId, out PositionModule.Component targetPosC)) continue;
                if (!grid.TryGetBestHitPos(PositionModule.Component.__f_m_levelPosition(ref targetPosC), out LevelPosition hitPos, new Vector2(direction.x, direction.z))) continue;

                if (!driverIsRemote) {
                    self.HitActor(a_vehicleC.ActorId, targetId, hitPos);
                    continue;
                }

                int driverId = a_vehicleC.DriverActorId;
                ServerManager.ConnectionInfo connection = ServerManager.Instance.GetConnectionInfo(driverId);
                VehicleSystem.HitInfo info = default;
                info.HitPos = hitPos;
                info.SourceDriverId = driverId;
                info.SourceId = vehicleId;
                info.TargetId = targetId;
                info.RemoteTime = connection.RemoteTime;
                VehicleSystem.__f_m_waitForHitOnHostToBegin(self).Add(targetId, info);

                NetworkMessage_VehicleHit message = new NetworkMessage_VehicleHit();
                message.HitPos = hitPos.WorldPosition;
                message.TargetId = targetId;
                message.SourceId = vehicleId;
                INetworkMessage.Send(driverId, (NetworkMessage.MessageType)0x4f, message, true); // VEHICLE_HIT_BEGIN
            }
        }

        // The target is thrown to a_hitPos and falls over (jump flux, emote, fall animations, action map); the driver
        // gets rumble + sound. The host then runs the VehicleHit logic group, the feeling and the achievement.
        [Restores(VS, "HitActor")]
        public static void HitActor(VehicleSystem self, int a_sourceActorId, int a_targetId, LevelPosition a_hitPos) {
            if (!ActorEventModule.Component.Components.TryGet(a_targetId, out ActorEventModule.Component eventC)) return;
            FluxOp_Jump.Create(a_targetId);
            PositionModule.Component.SetPosition(a_targetId, a_hitPos, true, false, false);

            GlobalVars_Logic logic = GlobalVariableManager.Get<GlobalVars_Logic>();
            logic.VehicleHitEmote.TriggerEmoteLocal(a_targetId, 2f, -1f);
            eventC.BindNewAction(a_targetId, logic.FallAnim, false);
            eventC.EnqueueNewAction(a_targetId, logic.FallExitAnim);
            eventC.Commit(true);

            if (ActionMapModule.Component.Components.TryGet(a_targetId, out ActionMapModule.Component mapC)) {
                mapC.PushMap(logic.VehicleHitTargetActionMap, -1, true);
                mapC.Commit(true);
            }

            int hitterId = a_sourceActorId;
            if (VehicleModule.Component.Components.TryGet(a_sourceActorId, out VehicleModule.Component vehicleC)) hitterId = vehicleC.DriverActorId;

            if (hitterId >= 1 && hitterId <= 4) {
                RumbleCollection.RumbleOpData rumble = DataSourceValue<RumbleCollection.RumbleOpData>.GetOrElse(logic.VehicleHitRumbleOp, null);
                if (rumble != null) RumbleController.AddPulse(hitterId, ref rumble);
                PositionModule.Component hitterPosC = PositionModule.Component.Components.Get(hitterId);
                LevelPosition hitterPos = PositionModule.Component.__f_m_levelPosition(ref hitterPosC);
                if (GridManager.Instance.IsActiveLevel(LevelPosition.__f_m_level(ref hitterPos))) {
                    SoundData sound = logic.VehicleHitSound;
                    AudioManager audio = AudioManager.Instance;
                    Vector3 worldPos = hitterPosC.UnityWorldPosition;
                    audio.TriggerSoundPositional(worldPos, sound, true, false);
                }
            }

            if (!NetworkState.IsOnlineCoopHost) {
                VehicleSystem.__f_m_activeClientSideHits(self)[a_targetId] = hitterId;
            } else {
                bool driverIsLocal = false;
                if (VehicleModule.Component.Components.TryGet(a_sourceActorId, out VehicleModule.Component sourceVehicleC))
                    driverIsLocal = PlayerManager.Instance.IsLocalPlayer(sourceVehicleC.DriverActorId);
                if (PlayerManager.Instance.IsRemotePlayer(a_targetId)) ServerManager.Instance.AddTempServerAuthoritativeActor(a_targetId);
                if (driverIsLocal) {
                    NetworkMessage_BeginSyncActorUpdate message = new NetworkMessage_BeginSyncActorUpdate();
                    message.TargetId = a_targetId;
                    message.GameTime = SimThreadSafeVars.UnscaledTime;
                    NetworkMessage.SendMessage((NetworkMessage.MessageType)0x6d, ((INetworkMessage)message).Serialize(), true); // BEGIN_SYNC_ACTOR_UPDATE
                }
            }

            if (!NetworkState.IsHostMachine) return;
            if (hitterId >= 1 && hitterId <= 4)
                Singleton<AchievementStats>.Instance.AddValue(hitterId, logic.VehicleHitAchievement, a_sourceActorId, 1);
            LogicSystem.TerminateAll(a_targetId, true, false);
            LogicSystem.Execute(0, a_sourceActorId, a_targetId, logic.VehicleHit.VariableGroup);
            Core.Utils.Callback<int> onHit = GlobalEvents.OnHitByVehicle;
            if (onHit != null) onHit.Invoke(a_targetId);
            CalendarTime now = TimeManager.LocalTimeTicker.__f_m_calendarTime(self.Data.LocalTime);
            FeelingsModule.Component.AddFeeling(a_targetId, a_sourceActorId, now, logic.HitByVehicleFeeling);
            HoldModule.Component.TerminateHold(a_targetId, false);
        }
    }
}
