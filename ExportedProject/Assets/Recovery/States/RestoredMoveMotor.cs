using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Actions;
using Core.Actors.Modules;
using Core.Actors.Schedules;
using Core.Grids;
using Core.Grids.Pathing;
using Core.Level;
using Core.Managers.Common;
using Core.Serialization;
using Core.Sim.Systems;
using UnityEngine;
using LevelPosition = Core.Actors.Modules.PositionModule.Component.LevelPosition;
using MC = Core.Actors.Modules.MoveableModule.Component;
using PosC = Core.Actors.Modules.PositionModule.Component;
using RotC = Core.Actors.Modules.RotationModule.Component;

namespace GGT.Recovery.States {
    // The per-actor motor, translated from native code: MoveableModule.Component (EvaluateMotor = velocity and facing
    // for the NORMAL / DRIFT motors and the LOOKAT turn, MoveHeading / MoveHeadingCollide / MoveDestination = the
    // position step, the world / path-filter clamps, speed and acceleration multipliers, the Set* / Clear* state
    // setters) and the MoveableModule class methods that were still placeholders.
    // MoveSystem calls these per actor (EvaluateMotorForActor / ApplyMovementToPosition); positions are grid-space.
    public static class RestoredMoveMotor {
        const string M = "Core.Actors.Modules.MoveableModule";
        const string C = "Core.Actors.Modules.MoveableModule/Component";
        const string SMI = "Core.Actors.Modules.MoveableModule/Component/SpeedMultiplierInfo";

        // MoveableModule.Component.CommonActorRadius
        const float ActorRadius = 0.3f;

        // ================= helpers (inlined accessors in native) =================
        // PositionModule.Component.Position.WorldPosition
        static Vector3 WorldPos(ref PosC a_posC) {
            ref var lp = ref PosC.__f_m_levelPosition(ref a_posC);
            return LevelPosition.__f_m_localOffsetRotation(ref lp) == 0
                ? LevelPosition.__bf_RawWorldPosition(ref lp)
                : LevelPosition.__bf_RotatedWorldPosition(ref lp);
        }

        static LevelData.Level LevelOf(ref PosC a_posC) => LevelPosition.__f_m_level(ref PosC.__f_m_levelPosition(ref a_posC));

        // GridManager.Instance.m_indexToGrid[level] (PositionModule.Component.GetGridRef)
        static GridManager.Grid GridOf(ref PosC a_posC) => GridManager.Instance.m_indexToGrid[LevelOf(ref a_posC).LevelIndex];

        // BaseExtensions.QuaternionToVector3
        static Vector3 Facing(Quaternion a_rotation) => a_rotation * Vector3.forward;

        // GridRay(Vector3 worldStartPos, Vector3 worldEndPos), inlined in native
        static GridRay MakeRay(float a_startX, float a_startZ, float a_endX, float a_endZ) {
            float dx = a_endX - a_startX;
            float dz = a_endZ - a_startZ;
            float length = dx * dx + dz * dz;
            Vector2 dir;
            if (length > 0f) {
                length = Mathf.Sqrt(length);
                dir = new Vector2(dx / length, dz / length);
            } else {
                dir = Vector2.zero;
            }
            GridRay ray = default;
            ray.origin = new Vector2(a_startX, a_startZ);
            ray.dir = dir;
            ray.length = length;
            return ray;
        }

        // ================= MoveableModule =================
        // Players (ids 1..4) and vehicles driven by a player use the player motor type.
        [Restores(M, "GetMotorType")]
        public static MoveableModule.EMotorType MoveableModule_GetMotorType(MoveableModule self, int a_actorId) {
            if (a_actorId >= 1 && a_actorId <= 4) return self.m_motorTypePlayer;
            if (VehicleModule.Component.Components.TryGet(a_actorId, out var vehicle)) {
                int driver = vehicle.DriverActorId;
                if (driver >= 1 && driver <= 4) return self.m_motorTypePlayer;
            }
            return MoveableModule.__f_m_motorType(self);
        }

        // approx: native has MoveSystem.OnMoveableDestroyed (drops the actor's LOD object) inlined; the method is called.
        [Restores(M, "OnDestroyedInternal")]
        public static void MoveableModule_OnDestroyedInternal(MoveableModule self, Actor a_actor) =>
            MoveSystem.Instance.OnMoveableDestroyed(Actor.__f_m_id(a_actor));

        [Restores(M, "GetEffectiveMaximumVelocity")]
        public static float MoveableModule_GetEffectiveMaximumVelocity(MoveableModule self) =>
            Mathf.Min(self.MaxVelocity, self.Acceleration / self.DecaySpeed);

        // ================= MoveableModule.Component: state accessors =================
        [Restores(C, "ToString")]
        public static string Component_ToString(ref MC self) => "MoveableComponent";

        [Restores(C, "get_LookAtInput")]
        public static Vector3 Component_get_LookAtInput(ref MC self) => MC.__f_m_lookAtInput(ref self);

        [Restores(C, "get_MoveInput")]
        public static Vector3 Component_get_MoveInput(ref MC self) => MC.__f_m_moveInput(ref self);

        [Restores(C, "get_Jumping")]
        public static bool Component_get_Jumping(ref MC self) => MC.__f_m_jumping(ref self);

        [Restores(C, "set_Jumping")]
        public static void Component_set_Jumping(ref MC self, bool value) => MC.__f_m_jumping(ref self) = value;

        [Restores(C, "get_IsStationary")]
        public static bool Component_get_IsStationary(ref MC self) => self.m_moveType == MC.MoveType.STATIONARY;

        [Restores(C, "get_IsDrifting")]
        public static bool Component_get_IsDrifting(ref MC self) => MC.__f_m_drift(ref self);

        [Restores(C, "SetDrifting")]
        public static void Component_SetDrifting(ref MC self, bool a_drift) => MC.__f_m_drift(ref self) = a_drift;

        [Restores(C, "SetBraking")]
        public static void Component_SetBraking(ref MC self, bool a_braking) => MC.__f_m_braking(ref self) = a_braking;

        [Restores(C, "GetBraking")]
        public static bool Component_GetBraking(ref MC self) => MC.__f_m_braking(ref self);

        [Restores(C, "GetValue")]
        public static TValue Component_GetValue<TValue>(ref MC self, string a_command, TValue a_default) => a_default;

        // LOOKAT starts a turn (InProgress); every other type resets the look state.
        [Restores(C, "SetMoveType")]
        public static void Component_SetMoveType(ref MC self, MC.MoveType a_moveType) {
            self.m_moveType = a_moveType;
            self.LookState = a_moveType == MC.MoveType.LOOKAT ? MC.ELookState.InProgress : MC.ELookState.None;
        }

        [Restores(C, "SetDestination")]
        public static void Component_SetDestination(ref MC self, Vector3 a_destinationPosition) {
            MC.__f_m_moveInput(ref self) = a_destinationPosition;
            Component_SetMoveType(ref self, MC.MoveType.DESTINATION);
        }

        [Restores(C, "SetDestinationRoad")]
        public static void Component_SetDestinationRoad(ref MC self, Vector3 a_destinationPosition) {
            MC.__f_m_moveInput(ref self) = a_destinationPosition;
            Component_SetMoveType(ref self, MC.MoveType.DESTINATION_ROAD);
        }

        // False only when nothing changes: same heading, already HEADING_COLLIDABLE and look state None.
        [Restores(C, "SetHeadingCollidable")]
        public static bool Component_SetHeadingCollidable(ref MC self, Vector3 a_headingDirection) {
            if (MC.__f_m_moveInput(ref self) == a_headingDirection && self.m_moveType == MC.MoveType.HEADING_COLLIDABLE
                && self.LookState == MC.ELookState.None)
                return false;
            MC.__f_m_moveInput(ref self) = a_headingDirection;
            Component_SetMoveType(ref self, MC.MoveType.HEADING_COLLIDABLE);
            return true;
        }

        [Restores(C, "SetMoveInput")]
        public static void Component_SetMoveInput(ref MC self, Vector3 a_headingDirection) => MC.__f_m_moveInput(ref self) = a_headingDirection;

        [Restores(C, "SetHeading")]
        public static void Component_SetHeading(ref MC self, Vector3 a_headingDirection) {
            MC.__f_m_moveInput(ref self) = a_headingDirection;
            Component_SetMoveType(ref self, MC.MoveType.HEADING);
        }

        [Restores(C, "SetLookAt")]
        public static void Component_SetLookAt(ref MC self, Vector3 a_lookatPosition) {
            MC.__f_m_lookAtInput(ref self) = a_lookatPosition;
            Component_SetMoveType(ref self, MC.MoveType.LOOKAT);
        }

        [Restores(C, "ClearMovement")]
        public static void Component_ClearMovement(ref MC self) {
            Component_SetMoveType(ref self, MC.MoveType.STATIONARY);
            MC.__f_m_moveInput(ref self) = Vector3.zero;
            self.Velocity = Vector3.zero;
        }

        // ================= multipliers =================
        // Base multiplier + the additive boost of every schedule the actor is on + every registered multiplier.
        // approx: native has ActorSchedule.Component.UniqueSchedules (refresh when null, then the set) inlined; the
        // property is called.
        [Restores(C, "get_MoveSpeedMultiplier")]
        public static float Component_get_MoveSpeedMultiplier(ref MC self) {
            float multiplier = self.Source.BaseSpeedMultiplier;
            if (ActorSchedule.Component.Components.TryGet(self.ActorId, out var schedule) && schedule.UniqueSchedules != null) {
                foreach (ActorSchedule unique in schedule.UniqueSchedules) multiplier += unique.AdditiveSpeedBoost;
            }
            var list = MC.__f_m_moveSpeedMultipliers(ref self);
            if (list != null) {
                foreach (var info in list) multiplier += info.Multiplier;
            }
            return multiplier;
        }

        [Restores(C, "get_AccelerationMultiplier")]
        public static float Component_get_AccelerationMultiplier(ref MC self) {
            float multiplier = 1f;
            var list = MC.__f_m_accelerationSpeedMultipliers(ref self);
            if (list != null) {
                foreach (var info in list) multiplier += info.Multiplier;
            }
            return multiplier;
        }

        // approx: native has MoveSystem.GetNextSpeedMultiplierHandleIndex / GetNextAccelerationMultiplierHandleIndex
        // (pre-increment of the InstData counter) inlined in the two Add methods; the methods are called.
        [Restores(C, "AddSpeedMultiplier")]
        public static int Component_AddSpeedMultiplier(ref MC self, float a_multiplier) {
            int handle = MoveSystem.Instance.GetNextSpeedMultiplierHandleIndex();
            ref var list = ref MC.__f_m_moveSpeedMultipliers(ref self);
            if (list == null) list = new List<MC.SpeedMultiplierInfo>();
            list.Add(new MC.SpeedMultiplierInfo { Handle = handle, Multiplier = a_multiplier });
            return handle;
        }

        [Restores(C, "RemoveSpeedMultiplier")]
        public static void Component_RemoveSpeedMultiplier(ref MC self, int a_handle) =>
            RemoveMultiplier(MC.__f_m_moveSpeedMultipliers(ref self), a_handle);

        [Restores(C, "AddAccelerationMultiplier")]
        public static int Component_AddAccelerationMultiplier(ref MC self, float a_multiplier) {
            int handle = MoveSystem.Instance.GetNextAccelerationMultiplierHandleIndex();
            ref var list = ref MC.__f_m_accelerationSpeedMultipliers(ref self);
            if (list == null) list = new List<MC.SpeedMultiplierInfo>();
            list.Add(new MC.SpeedMultiplierInfo { Handle = handle, Multiplier = a_multiplier });
            return handle;
        }

        [Restores(C, "RemoveAccelerationMultiplier")]
        public static void Component_RemoveAccelerationMultiplier(ref MC self, int a_handle) =>
            RemoveMultiplier(MC.__f_m_accelerationSpeedMultipliers(ref self), a_handle);

        // First entry with the handle.
        // approx: native calls Unity.Collections ListExtensions.RemoveAtSwapBack(list, i); the same two steps are written out.
        static void RemoveMultiplier(List<MC.SpeedMultiplierInfo> a_list, int a_handle) {
            if (a_list == null) return;
            for (int i = 0; i < a_list.Count; i++) {
                if (a_list[i].Handle != a_handle) continue;
                int last = a_list.Count - 1;
                a_list[i] = a_list[last];
                a_list.RemoveAt(last);
                return;
            }
        }

        // ================= action map gate =================
        // No ActionMapModule component: free to move. Otherwise the active map must exist and not disable movement.
        [Restores(C, "get_ActiveActionMapAllowsMovement")]
        public static bool Component_get_ActiveActionMapAllowsMovement(ref MC self) {
            if (!ActionMapModule.Component.Components.TryGet(self.ActorId, out var actionMaps)) return true;
            ActionMap map = ActionMapModule.Component.__f_m_activeActionMapInfo(ref actionMaps).Map;
            if (map == null) return false;
            return !map.DisableMoveComponent;
        }

        // ================= EvaluateMotor =================
        // Updates Velocity (and the actor's facing) from the current move type; true when something changed.
        [Restores(C, "EvaluateMotor")]
        public static bool Component_EvaluateMotor(ref MC self, float a_deltaTime, int a_id) {
            if (self.m_moveType == MC.MoveType.STATIONARY) return false;
            Vector3 startVelocity = self.Velocity;
            if (self.m_moveType == MC.MoveType.LOOKAT) return EvaluateLookAt(ref self, a_deltaTime, a_id);
            if (MoveableModule_GetMotorType(self.Source, self.ActorId) == MoveableModule.EMotorType.DRIFT)
                return EvaluateDrift(ref self, a_deltaTime, a_id, startVelocity);
            return EvaluateNormal(ref self, a_deltaTime, a_id, startVelocity);
        }

        // NORMAL motor (walking): velocity eases towards input * Acceleration / DecaySpeed, facing follows velocity.
        static bool EvaluateNormal(ref MC self, float a_deltaTime, int a_id, Vector3 a_startVelocity) {
            Vector3 moveInput = MC.__f_m_moveInput(ref self);
            Vector3 dir = new Vector3(moveInput.x, 0f, moveInput.z);
            PosC posC = PosC.Components.Get(a_id);
            if (self.m_moveType == MC.MoveType.DESTINATION || self.m_moveType == MC.MoveType.DESTINATION_ROAD) {
                Vector3 pos = WorldPos(ref posC);
                dir = new Vector3(moveInput.x - pos.x, 0f, moveInput.z - pos.z).normalized;
            }
            MoveableModule source = self.Source;
            Vector3 accel = dir * source.Acceleration;
            bool hasInput = accel.sqrMagnitude > Mathf.Epsilon;
            float dampen = source.BackfacingDampen;
            if (self.Velocity != Vector3.zero) {
                RotC rotC = RotC.Components.Get(a_id);
                Quaternion look = Quaternion.LookRotation(self.Velocity, Vector3.up);
                float turn = 1f - Mathf.Exp(-a_deltaTime * self.Source.HeadingRotationSpeed);
                rotC.Rotation = Quaternion.Lerp(rotC.Rotation, look, turn);
                rotC.UpdateChildren();
                RotC.Components.Commit(rotC, true);
                Vector3 velocityDir = self.Velocity.normalized;
                float dot = Vector3.Dot(Facing(rotC.Rotation), velocityDir);
                dampen = Mathf.Lerp(dampen, 1f, Mathf.Clamp01(dot * 0.5f + 0.5f));
            }
            dampen = Mathf.Clamp(dampen, 0.001f, 1f);
            Vector3 target = accel * dampen;
            target *= Component_get_AccelerationMultiplier(ref self) / self.Source.DecaySpeed;
            float decay = Mathf.Exp(-self.Source.DecaySpeed * a_deltaTime);
            self.Velocity = target + (self.Velocity - target) * decay;
            float maxSpeed = self.Speed * self.Source.MaxVelocity;
            self.Velocity = Vector3.ClampMagnitude(self.Velocity, Component_get_MoveSpeedMultiplier(ref self) * maxSpeed);
            if (!hasInput) {
                float stop = MoveableModule_GetEffectiveMaximumVelocity(self.Source) * 0.01f;
                if (stop * stop > self.Velocity.sqrMagnitude) self.Velocity = Vector3.zero;
            }
            return a_startVelocity != self.Velocity;
        }

        // DRIFT motor (vehicles): accelerate along the facing, steer by the input's side component, velocity is
        // pulled towards the facing by traction; drag grows with the steering angle and while braking.
        static bool EvaluateDrift(ref MC self, float a_deltaTime, int a_id, Vector3 a_startVelocity) {
            RotC rotC = RotC.Components.Get(a_id);
            Vector3 facing = Facing(rotC.Rotation);
            facing.y = 0f;
            facing = facing.normalized;
            Vector3 moveInput = MC.__f_m_moveInput(ref self);
            Vector3 input = new Vector3(moveInput.x, 0f, moveInput.z);
            float dot = Vector3.Dot(input.normalized, facing);
            if (dot < -0.99f) {
                // Input straight behind on a world axis: nudge it onto the diagonal so there is something to steer by.
                if (Mathf.Approximately(Mathf.Abs(input.x), 1f) && Mathf.Approximately(Mathf.Abs(input.z), 0f)) input.z = input.x;
                else if (Mathf.Approximately(Mathf.Abs(input.x), 0f) && Mathf.Approximately(Mathf.Abs(input.z), 1f)) input.x = input.z;
            }
            float inputMagnitude = input.magnitude;
            bool braking = MC.__f_m_braking(ref self);
            Vector3 accel;
            if (braking) {
                accel = Vector3.zero;
            } else {
                float moveSpeed = self.Source.MoveSpeed;
                accel = facing * (Component_get_AccelerationMultiplier(ref self) * (moveSpeed * inputMagnitude));
            }
            float steer = Mathf.Atan(-input.z * facing.x + input.x * facing.z);
            float speed = (self.Velocity + accel * a_deltaTime).magnitude;
            float angle = speed * steer * self.Source.SteerAngle * a_deltaTime;
            rotC.Rotation = rotC.Rotation * Quaternion.AngleAxis(angle, Vector3.up);
            rotC.UpdateChildren();
            RotC.Components.Commit(rotC, true);

            MoveableModule source = self.Source;
            float drag = braking ? (Mathf.Clamp01((dot + 1f) * 0.5f) + 1f) * source.BrakeDrag : source.Drag;
            Vector3 newFacing = Facing(rotC.Rotation);
            newFacing.y = 0f;
            newFacing = newFacing.normalized;
            float absSteer = Mathf.Abs(steer);
            bool lostTraction;
            if (braking) lostTraction = true;
            else if (!MC.__f_m_drift(ref self) && !source.AutoDrift) lostTraction = false;
            else lostTraction = absSteer > source.LoseTractionAngleRadians;
            bool tractionChanged = self.LostTraction != lostTraction;
            self.LostTraction = lostTraction;

            float traction = lostTraction ? source.BrakeTraction : 1f - Mathf.Exp(-source.Traction * a_deltaTime);
            Vector3 velocityDir = self.Velocity.normalized;
            traction = Mathf.Clamp01(traction);
            float velocityMagnitude = self.Velocity.magnitude;
            self.Velocity = (velocityDir + (newFacing - velocityDir) * traction) * velocityMagnitude;

            source = self.Source;
            drag += Mathf.Pow(Mathf.Clamp01(absSteer / source.LoseTractionAngleRadians) * source.LostTractionDrag, 3f);
            if (drag > Mathf.Epsilon) {
                Vector3 target = accel / drag;
                float decay = Mathf.Exp(-drag * a_deltaTime);
                self.Velocity = target + (self.Velocity - target) * decay;
            } else {
                self.Velocity = self.Velocity + accel * a_deltaTime;
            }
            float maxSpeed = self.Speed * self.Source.MaxVelocity;
            self.Velocity = Vector3.ClampMagnitude(self.Velocity, Component_get_MoveSpeedMultiplier(ref self) * maxSpeed);
            if (Mathf.Epsilon >= accel.sqrMagnitude) {
                float stop = MoveableModule_GetEffectiveMaximumVelocity(self.Source) * 0.01f;
                if (stop * stop > self.Velocity.sqrMagnitude) self.Velocity = Vector3.zero;
            }
            return a_startVelocity != self.Velocity || tractionChanged;
        }

        // LOOKAT: turn on the spot towards m_lookAtInput; within one degree the move ends (STATIONARY, Complete).
        static bool EvaluateLookAt(ref MC self, float a_deltaTime, int a_id) {
            bool changed = false;
            PosC posC = PosC.Components.Get(a_id);
            RotC rotC = RotC.Components.Get(a_id);
            if (self.LookState == MC.ELookState.None) {
                self.LookState = MC.ELookState.InProgress;
                changed = true;
            }
            Vector3 lookAt = MC.__f_m_lookAtInput(ref self);
            Vector3 pos = WorldPos(ref posC);
            float dx = lookAt.x - pos.x;
            float dz = lookAt.z - pos.z;
            Quaternion target = rotC.Rotation;
            if (dx * dx + 0f + dz * dz > 0.001f) {
                target = Quaternion.LookRotation(new Vector3(dx, 0f, dz), Vector3.up);
                float turn = 1f - Mathf.Exp(-a_deltaTime * self.Source.HeadingRotationSpeed);
                rotC.Rotation = Quaternion.Lerp(rotC.Rotation, target, turn);
                rotC.UpdateChildren();
                RotC.Components.Commit(rotC, true);
            }
            if (Quaternion.Angle(rotC.Rotation, target) < 1f) {
                if (!(self.LookState == MC.ELookState.Complete && self.m_moveType == MC.MoveType.STATIONARY)) {
                    self.LookState = MC.ELookState.Complete;
                    changed = true;
                    self.m_moveType = MC.MoveType.STATIONARY;
                }
            }
            if (!(self.Velocity == Vector3.zero)) {
                changed = true;
                self.Velocity = Vector3.zero;
            }
            return changed;
        }

        // ================= position step =================
        [Restores(C, "MoveHeading")]
        public static bool Component_MoveHeading(ref MC self, Vector3 a_originPos, float a_deltaTime, out Vector3 a_outPos, ref PosC a_posC) {
            a_outPos = a_originPos;
            if (Component_get_ActiveActionMapAllowsMovement(ref self)) {
                a_outPos = a_outPos + self.Velocity * a_deltaTime;
                Component_ClampToWorldBounds(ref self, ref a_outPos, ref a_posC);
            }
            return true;
        }

        [Restores(C, "ClampToActorInsetWorldBounds")]
        public static void Component_ClampToActorInsetWorldBounds(ref MC self, ref Vector3 a_pos, ref PosC a_posC) =>
            ClampToGrid(ref a_pos, ref a_posC, ActorRadius);

        [Restores(C, "ClampToWorldBounds")]
        public static void Component_ClampToWorldBounds(ref MC self, ref Vector3 a_pos, ref PosC a_posC) =>
            ClampToGrid(ref a_pos, ref a_posC, 0.01f);

        static void ClampToGrid(ref Vector3 a_pos, ref PosC a_posC, float a_inset) {
            GridManager.Grid grid = GridOf(ref a_posC);
            a_pos.x = Mathf.Clamp(a_pos.x, a_inset, grid.Width - a_inset);
            a_pos.z = Mathf.Clamp(a_pos.z, a_inset, grid.Height - a_inset);
        }

        // Step towards the destination in m_moveInput. Arriving inside this step snaps to the destination and hands
        // the unused time back through a_deltaTime (false = time left for the next path step).
        [Restores(C, "MoveDestination")]
        public static bool Component_MoveDestination(ref MC self, ref PosC a_positionComponent, Vector3 a_originPos, float a_ogDistance,
            float a_ogDeltaTime, ref float a_deltaTime, out Vector3 a_outPos) {
            a_outPos = a_originPos;
            if (!Component_get_ActiveActionMapAllowsMovement(ref self)) return true;
            Vector3 step = self.Velocity * a_deltaTime;
            a_outPos = a_outPos + step;
            Vector3 destination = MC.__f_m_moveInput(ref self);
            if (self.m_moveType == MC.MoveType.DESTINATION_ROAD) {
                // Road driving stays inside the rectangle spanned by the cell it left and the cell it heads for.
                GridManager.Grid grid = GridOf(ref a_positionComponent);
                PathNode from = GridManager.Instance.GetPathNodeFromWorldPosition(grid, a_originPos);
                PathNode to = GridManager.Instance.GetPathNodeFromWorldPosition(grid, destination);
                PathNode now = GridManager.Instance.GetPathNodeFromWorldPosition(grid, a_outPos);
                if (!ReferenceEquals(now, to) && !ReferenceEquals(now, from)) {
                    float minX = Mathf.Min(from.GridCoord.x, to.GridCoord.x) + 0.001f;
                    float maxX = Mathf.Max(from.GridCoord.x, to.GridCoord.x) + 0.999f;
                    float minZ = Mathf.Min(from.GridCoord.y, to.GridCoord.y) + 0.001f;
                    float maxZ = Mathf.Max(from.GridCoord.y, to.GridCoord.y) + 0.999f;
                    a_outPos.x = Mathf.Clamp(a_outPos.x, minX, maxX);
                    a_outPos.z = Mathf.Clamp(a_outPos.z, minZ, maxZ);
                }
            }
            float dx = a_originPos.x - destination.x;
            float dz = a_originPos.z - destination.z;
            float distanceSqr = dz * dz + dx * dx;
            float stepSqr = step.z * step.z + step.x * step.x;
            if (!(stepSqr > distanceSqr)) {
                Component_ClampToWorldBounds(ref self, ref a_outPos, ref a_positionComponent);
                return true;
            }
            a_outPos.x = destination.x;
            a_outPos.z = destination.z;
            Component_ClampToWorldBounds(ref self, ref a_outPos, ref a_positionComponent);
            if (0f >= distanceSqr) return true;
            a_deltaTime = a_deltaTime - Mathf.Sqrt(distanceSqr) / a_ogDistance * a_ogDeltaTime;
            return Mathf.Epsilon >= a_deltaTime;
        }

        // Heading step with grid collision: ray cast along the step (slide along the first hit, stop at a second),
        // then up to four circle-restitution passes, then the path-filter and world clamps.
        [Restores(C, "MoveHeadingCollide")]
        public static bool Component_MoveHeadingCollide(ref MC self, ref PosC a_positionComponent, float a_deltaTime, out Vector3 a_outPos) {
            Vector3 origin = WorldPos(ref a_positionComponent);
            if (!Component_get_ActiveActionMapAllowsMovement(ref self)) {
                a_outPos = origin;
                return true;
            }
            Component_MoveHeading(ref self, origin, a_deltaTime, out a_outPos, ref a_positionComponent);
            if (!(self.Velocity.sqrMagnitude > float.Epsilon)) return true;

            PathFilter restrict = self.Source.RestrictToType;
            Component_ClampToPathFilterCells(a_positionComponent, ref a_outPos, restrict, origin);
            Vector3 prePos = origin;
            LevelData.Level level = LevelOf(ref a_positionComponent);
            GridRay ray = MakeRay(origin.x, origin.z, a_outPos.x, a_outPos.z);
            if (GridManager.Instance.CollideCastPoint(self.ActorId, level, ray, out GridRayHitInfo hit)) {
                float radius = Mathf.Min(ray.length, ActorRadius);
                Vector3 pushed = new Vector3(hit.gridHitPos.x + hit.hitNormal.x * radius, 0f, hit.gridHitPos.y + hit.hitNormal.y * radius);
                Vector3 moveDir = new Vector3(a_outPos.x - pushed.x, 0f, a_outPos.z - pushed.z);
                Component_ProjectMoveDir2D(ref self, ref moveDir, new Vector3(hit.hitNormal.x, 0f, hit.hitNormal.y));
                a_outPos = pushed + moveDir;
                prePos = pushed;
                ray = MakeRay(pushed.x, pushed.z, a_outPos.x, a_outPos.z);
                if (GridManager.Instance.CollideCastPoint(self.ActorId, level, ray, out hit)) {
                    radius = Mathf.Min(ray.length, ActorRadius);
                    a_outPos = new Vector3(hit.gridHitPos.x + hit.hitNormal.x * radius, 0f, hit.gridHitPos.y + hit.hitNormal.y * radius);
                }
            }

            int iterations = 4;
            Vector3 previous = a_outPos;
            var circle = new GridColliderShape_2DCircle();
            circle.radius = ActorRadius;
            circle.pos = Vector2.zero;
            using (ThreadSafeListPool<GridManager.ResponseInfo>.Get(out List<GridManager.ResponseInfo> hits)) {
                while (iterations > 0) {
                    circle.pos = new Vector2(a_outPos.x, a_outPos.z);
                    hits.Clear();
                    if (!GridManager.Instance.GetRestitution(self.ActorId, level, circle, out Vector2 restitution, hits)) break;
                    a_outPos.x += restitution.x;
                    a_outPos.z += restitution.y;
                    a_outPos = previous + (a_outPos - previous) * 0.9f;
                    previous = a_outPos;
                    iterations--;
                }
                Component_ClampToPathFilterCells(a_positionComponent, ref a_outPos, restrict, prePos);
                Component_ClampToActorInsetWorldBounds(ref self, ref a_outPos, ref a_positionComponent);
            }
            return true;
        }

        // Keeps a restricted mover (e.g. road only) out of cells its filter does not allow: when the step enters a
        // disallowed cell, each axis whose own move is blocked is clamped back into the cell it came from.
        [Restores(C, "ClampToPathFilterCells")]
        public static void Component_ClampToPathFilterCells(PosC a_positionComponent, ref Vector3 a_outPos, PathFilter a_restrictType, Vector3 a_prePos) {
            if (a_restrictType == PathFilter.NONE) return;
            GridManager.Grid grid = GridOf(ref a_positionComponent);
            PathNode preNode = GridManager.Instance.GetPathNodeFromWorldPosition(grid, a_prePos);
            PathNode outNode = GridManager.Instance.GetPathNodeFromWorldPosition(grid, a_outPos);
            if (ReferenceEquals(outNode, preNode) || preNode == null || outNode == null) return;
            if ((outNode.AllowedPathingAgents & a_restrictType) != 0) return;
            float dx = a_outPos.x - a_prePos.x;
            float dz = a_outPos.z - a_prePos.z;
            PathNode nodeX = GridManager.Instance.GetPathNodeFromWorldPosition(grid, a_prePos + new Vector3(dx, 0f, 0f));
            if (nodeX == null || (nodeX.AllowedPathingAgents & a_restrictType) == 0)
                a_outPos.x = Mathf.Clamp(a_outPos.x, preNode.GridCoord.x + 0.001f, preNode.GridCoord.x + 0.999f);
            PathNode nodeZ = GridManager.Instance.GetPathNodeFromWorldPosition(grid, a_prePos + new Vector3(0f, 0f, dz));
            if (nodeZ == null || (nodeZ.AllowedPathingAgents & a_restrictType) == 0)
                a_outPos.z = Mathf.Clamp(a_outPos.z, preNode.GridCoord.y + 0.001f, preNode.GridCoord.y + 0.999f);
        }

        // Flattens the move direction onto the ground plane (keeping its length), then removes the part going into
        // the surface.
        [Restores(C, "ProjectMoveDir2D")]
        public static void Component_ProjectMoveDir2D(ref MC self, ref Vector3 a_moveDir, Vector3 a_hitNormal) {
            Vector3 tangent = Component_GetDirectionTangentToSurface(ref self, a_moveDir, Vector3.up);
            a_moveDir = tangent * a_moveDir.magnitude;
            a_moveDir = Vector3.ProjectOnPlane(a_moveDir, a_hitNormal);
        }

        [Restores(C, "GetDirectionTangentToSurface")]
        public static Vector3 Component_GetDirectionTangentToSurface(ref MC self, Vector3 a_dir, Vector3 a_normal) =>
            Vector3.Cross(a_normal, Vector3.Cross(a_dir, Vector3.up)).normalized;

        // ================= serialization =================
        // Network sync of non-player movers sends velocity only (plus traction / boost flags and multipliers for
        // vehicles); saves and player sync carry the whole motor state.
        // approx: native has AddVec3 / AddVec3Quantised (three AddInternalFloat / AddFloatQuantised calls), AddEnum and
        // RemoveInternal<float> inlined; the Serializer methods are called instead (same stream layout).
        [Restores(C, "SerializeChild")]
        public static void Component_SerializeChild(ref MC self, Serializer a_serializer) {
            int actorId = self.ActorId;
            if (a_serializer.IsNetworking && !(actorId >= 1 && actorId <= 4)) {
                a_serializer.AddVec3Quantised(14, ref self.Velocity, Vector3.zero);
                ActorType type = ActorManager.Instance.GetActorType(self.ActorId);
                if (type != null && type.HasModule(typeof(VehicleModule))) {
                    bool reading = Serializer.__f_m_isReading(a_serializer);
                    byte flags = 0;
                    if (!reading) {
                        if (self.LostTraction) flags = 1;
                        if (Component_get_MoveSpeedMultiplier(ref self) > 1.01f && self.Speed > 0f) flags |= 2;
                    }
                    a_serializer.AddByte(14, ref flags, 0);
                    if (Serializer.__f_m_isReading(a_serializer)) {
                        self.LostTraction = (flags & 1) != 0;
                        self.IsBoostMode = (flags & 2) != 0;
                    }
                    a_serializer.AddChildList(14, ref MC.__f_m_moveSpeedMultipliers(ref self), null);
                    a_serializer.AddChildList(14, ref MC.__f_m_accelerationSpeedMultipliers(ref self), null);
                }
                return;
            }
            a_serializer.RemoveFloat(14, 62);
            a_serializer.RemoveBool(14, 60);
            a_serializer.RemoveBool(14, 60);
            if (!a_serializer.IsNetworking) {
                a_serializer.AddVec3(14, ref MC.__f_m_moveInput(ref self), Vector3.zero);
                a_serializer.AddVec3(14, ref MC.__f_m_lookAtInput(ref self), Vector3.zero);
                a_serializer.AddVec3(14, ref self.Velocity, Vector3.zero);
            } else {
                a_serializer.AddVec3Quantised(14, ref MC.__f_m_moveInput(ref self), Vector3.zero);
                a_serializer.AddVec3Quantised(14, ref MC.__f_m_lookAtInput(ref self), Vector3.zero);
                a_serializer.AddVec3Quantised(14, ref self.Velocity, Vector3.zero);
            }
            a_serializer.AddEnum(14, ref self.m_moveType, MC.MoveType.STATIONARY);
            a_serializer.AddFloat(14, ref self.Speed, 0f);
            a_serializer.RemoveBool(14, 72);
            // A Vector3 removed in version 60 (three floats), then one more float.
            a_serializer.RemoveFloat(14, 60);
            a_serializer.RemoveFloat(14, 60);
            a_serializer.RemoveFloat(14, 60);
            a_serializer.RemoveFloat(14, 60);
            a_serializer.AddChildList(14, ref MC.__f_m_moveSpeedMultipliers(ref self), null);
            a_serializer.AddChildList(14, ref MC.__f_m_accelerationSpeedMultipliers(ref self), null);
            a_serializer.RemoveFloat(14, 100);
            a_serializer.AddFloat(14, ref self.DriftingTime, 0f);
            a_serializer.AddEnum(14, ref self.LookState, MC.ELookState.None);
        }

        // ---- SpeedMultiplierInfo ----
        [Restores(SMI, "Serialize")]
        public static void SpeedMultiplierInfo_Serialize(ref MC.SpeedMultiplierInfo self, Serializer a_serializer) =>
            a_serializer.SerializeStruct(ref self);

        [Restores(SMI, "SerializeChild")]
        public static void SpeedMultiplierInfo_SerializeChild(ref MC.SpeedMultiplierInfo self, Serializer a_serializer) {
            a_serializer.AddInt(14, ref self.Handle, 0);
            a_serializer.AddFloat(14, ref self.Multiplier, 0f);
        }

        // ================= leaf outside the area =================
        // The path node of the cell containing a grid-space position; null when off the grid.
        [Restores("Core.Grids.GridManager", "GetPathNodeFromWorldPosition")]
        public static PathNode GridManager_GetPathNodeFromWorldPosition(GridManager self, GridManager.Grid a_grid, Vector3 a_worldPosition) {
            if (a_grid == null) return null;
            float x = a_worldPosition.x;
            float z = a_worldPosition.z;
            int index = -1;
            if (x >= 0f && x < a_grid.Width && z >= 0f && z < a_grid.Height) index = (int)z * a_grid.Width + (int)x;
            PathNode[] nodes = PathGrid.__f_m_nodes(a_grid.PathGrid);
            if (index < 0 || index >= nodes.Length) return null;
            return nodes[index];
        }
    }
}
