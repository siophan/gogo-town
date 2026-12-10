using System;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Modules.FluxOperations;
using Core.Actors.Treasure;
using Core.Actors.Types;
using Core.Audio;
using Core.Collectables;
using Core.Data;
using Core.GameLogic;
using Core.Managers;
using Core.Networking;
using Core.Serialization;
using Core.Sim.Systems;
using Core.Tools.Extensions;
using Core.Utils;
using Core.Visuals;
using Core.Visuals.Types;
using UnityEngine;
using FluxC = Core.Actors.Modules.FluxModule.Component;
using FluxVisData = Core.Visuals.FluxVisuals.FluxVisData;
using VisSync = Core.Visuals.FluxVisuals.FluxVisData.VisSyncRequestType;
using PosC = Core.Actors.Modules.PositionModule.Component;
using RotC = Core.Actors.Modules.RotationModule.Component;
using MoveC = Core.Actors.Modules.MoveableModule.Component;
using LevelPosition = Core.Actors.Modules.PositionModule.Component.LevelPosition;
using JumpParams = Core.Actors.Modules.FluxOperations.FluxOp_Jump.Params;
using ThrowParams = Core.Actors.Modules.FluxOperations.FluxOp_Throw.Params;
using CollectableParams = Core.Actors.Modules.FluxOperations.FluxOp_Collectable.Params;
using MultiParams = Core.Actors.Modules.FluxOperations.FluxOp_MultiPointJump.Params;

namespace GGT.Recovery.States {
    // FluxOp_Jump (an actor hops from where its visual is to where its sim position already is) and FluxOp_Throw (a
    // thrown item flies to a target actor, bonks it and drops to the ground, or flies straight to the ground).
    // Translated from FluxOp_Jump*.txt and FluxOp_Throw*.txt (positions and times read from the disassembly).
    public static class RestoredFluxOpsJumpThrow {
        const string FJ = "Core.Actors.Modules.FluxOperations.FluxOp_Jump";
        const string FJP = "Core.Actors.Modules.FluxOperations.FluxOp_Jump/Params";
        const string FT = "Core.Actors.Modules.FluxOperations.FluxOp_Throw";
        const string FTP = "Core.Actors.Modules.FluxOperations.FluxOp_Throw/Params";

        // ======================= FluxOp_Jump.Params =======================

        [Restores(FJP, "Serialize")]
        public static void JumpParams_Serialize(ref JumpParams self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);

        [Restores(FJP, "SerializeChild")]
        public static void JumpParams_SerializeChild(ref JumpParams self, Serializer a_serializer) {
            a_serializer.AddFloat(14, ref self.MoveSpeed, 0f);
            a_serializer.AddFloat(14, ref self.ArcHeightByDist, 0f);
            a_serializer.AddFloat(14, ref self.StartArcHeight, 0f);
        }

        // ======================= FluxOp_Jump =======================

        [Restores(FJ, "PrimeVisualData")]
        public static VisSync Jump_PrimeVisualData(FluxOp_Jump self, int a_actorId, ref FluxVisData a_fluxVisData) => VisSync.VISUAL_ACTOR_TRANSFORM;

        [Restores(FJ, ".ctor")]
        public static void Jump_Ctor(FluxOp_Jump self, float a_delay) {
            self.Init(a_delay);
            GlobalVariableManager.TryGet(out GlobalVars_Flux fluxVars);
            self.m_params = fluxVars.JumpParamDefaults;
        }

        [Restores(FJ, ".ctor")]
        public static void Jump_Ctor(FluxOp_Jump self, JumpParams a_params, float a_delay) {
            self.Init(a_delay);
            self.m_params = a_params;
        }

        [Restores(FJ, "SerializeChild")]
        public static void Jump_SerializeChild(FluxOp_Jump self, Serializer a_serializer) {
            a_serializer.AddFloat(14, ref self.m_lifeTime, 0f);
            a_serializer.AddChildSerialize(14, ref self.m_params);
        }

        // Unlike FluxSystem.DoFlux this neither removes a running flux first nor leaves movement enabled: the
        // component is created with DisableMovement set (Component.GetNew inlined natively).
        [Restores(FJ, "Create")]
        public static void Jump_Create(int a_actorId) {
            FluxC fluxC = FluxC.GetNew(true);
            fluxC.ActivateFluxOperator(new FluxOp_Jump(0f), a_actorId);
            FluxC.Components.Add(a_actorId, fluxC, true, false);
        }

        [Restores(FJ, "Create")]
        public static void Jump_Create(int a_actorId, JumpParams a_params, float a_delay) {
            FluxC fluxC = FluxC.GetNew(true);
            fluxC.ActivateFluxOperator(new FluxOp_Jump(a_params, a_delay), a_actorId);
            FluxC.Components.Add(a_actorId, fluxC, true, false);
        }

        // MoveSpeed is the duration of the jump in seconds.
        [Restores(FJ, "TickInternal")]
        public static bool Jump_TickInternal(FluxOp_Jump self, float a_timeDelta, int a_actorID) {
            self.m_lifeTime = a_timeDelta / self.m_params.MoveSpeed + self.m_lifeTime;
            return self.m_lifeTime >= 1f;
        }

        // The visual arcs from the pose it had when the flux started to the pose the sim has already given it.
        [Restores(FJ, "Evaluate")]
        public static void Jump_Evaluate(FluxOp_Jump self, int a_targetId, ref FluxVisData a_fluxVisData, Transform a_transform, ActorVisual a_actorVisual) {
            Vector3 destination = a_transform.position;
            Quaternion currentRotation = a_transform.rotation;
            float distance = (a_fluxVisData.m_startPos - destination).magnitude;
            float arcHeight = distance * self.m_params.ArcHeightByDist + self.m_params.StartArcHeight;
            float t = Mathf.Clamp01(self.m_lifeTime);
            Vector3 start = a_fluxVisData.m_startPos;
            Vector3 middle = (destination + start) * 0.5f;
            Vector3 control = Vector3.up * arcHeight + middle;
            Vector3 position = BaseExtensions.QuadraticLerp(start, control, destination, t);
            Quaternion rotation = Quaternion.Slerp(a_fluxVisData.m_startRot, currentRotation, t);
            a_transform.position = position;
            a_transform.rotation = rotation;
        }

        // Stops the agent, and unless it is already there (2.5 cm) moves its sim position and plays the jump.
        // a_rotation is a heading (LookRotation), not euler angles.
        [Restores(FJ, "JumpToPosition")]
        public static void Jump_JumpToPosition(int a_agentId, Vector3 a_position, Vector3 a_rotation, bool a_sampleY, bool a_ignoreY) {
            PosC posC = PosC.Components.Get(a_agentId);
            MoveC moveC = MoveC.Components.Get(a_agentId);
            bool alreadyThere = posC.GridWorldPosition.IsBasically(a_position, a_ignoreY, 0.025f);
            moveC.ClearMovement();
            MoveC.Components.Commit(moveC, true);
            if (!alreadyThere) {
                FluxOp_Jump.Create(a_agentId);
                PosC.SetPosition(a_agentId, new LevelPosition(a_position, posC.Level), true, a_sampleY, false);
            }
            RotC.SetRotation(a_agentId, Quaternion.LookRotation(a_rotation, Vector3.up));
        }

        // ======================= FluxOp_Throw.Params =======================

        [Restores(FTP, "Serialize")]
        public static void ThrowParams_Serialize(ref ThrowParams self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);

        [Restores(FTP, "SerializeChild")]
        public static void ThrowParams_SerializeChild(ref ThrowParams self, Serializer a_serializer) {
            a_serializer.AddFloat(65, ref self.Speed, 0f);
            a_serializer.AddFloat(65, ref self.ArcHeightByDist, 0f);
            a_serializer.AddFloat(65, ref self.StartArcHeight, 0f);
        }

        // ======================= FluxOp_Throw =======================

        [Restores(FT, "get_FluxVars")]
        public static GlobalVars_Flux Throw_get_FluxVars() {
            if (FluxOp_Throw.__f_m_fluxVars() == null) GlobalVariableManager.TryGet(out FluxOp_Throw.__f_m_fluxVars());
            return FluxOp_Throw.__f_m_fluxVars();
        }

        [Restores(FT, "SerializeChild")]
        public static void Throw_SerializeChild(FluxOp_Throw self, Serializer a_serializer) {
            a_serializer.AddFloat(14, ref self.m_lifeTime, 0f);
            a_serializer.AddChildSerialize(65, ref FluxOp_Throw.__f_m_params(self));
            a_serializer.AddInt(65, ref FluxOp_Throw.__f_m_sourceActor(self), 0);
            a_serializer.AddInt(65, ref FluxOp_Throw.__f_m_targetActor(self), 0);
            a_serializer.AddFloat(65, ref FluxOp_Throw.__f_m_duration(self), 0f);
            a_serializer.AddBool(65, ref FluxOp_Throw.__f_m_fromVisualSourceIfAvailable(self), false);
            a_serializer.AddVec3(65, ref FluxOp_Throw.__f_m_simStartPos(self), Vector3.zero);
            a_serializer.AddQuaternion(65, ref FluxOp_Throw.__f_m_simStartRot(self), Quaternion.identity);
        }

        [Restores(FT, "PrimeVisualData")]
        public static VisSync Throw_PrimeVisualData(FluxOp_Throw self, int a_actorId, ref FluxVisData a_fluxVisData) {
            if (FluxOp_Throw.__f_m_fromVisualSourceIfAvailable(self)) return VisSync.FLUX_PIVOT;
            a_fluxVisData.m_startScale = Vector3.one;
            a_fluxVisData.m_startPos = FluxOp_Throw.__f_m_simStartPos(self);
            a_fluxVisData.m_startRot = FluxOp_Throw.__f_m_simStartRot(self);
            return VisSync.NONE;
        }

        [Restores(FT, "TickInternal")]
        public static bool Throw_TickInternal(FluxOp_Throw self, float a_timeDelta, int a_actorID) {
            FluxOp_Throw.__f_m_currentTime(self) = a_timeDelta + FluxOp_Throw.__f_m_currentTime(self);
            self.m_lifeTime = FluxOp_Throw.__f_m_currentTime(self) / FluxOp_Throw.__f_m_duration(self);
            return self.m_lifeTime >= 1f;
        }

        // Landing sound at the visual (AudioManager.PlaySoundPositional(Transform, SoundData) inlined natively).
        [Restores(FT, "OnEnd")]
        public static void Throw_OnEnd(FluxOp_Throw self, int a_actorId) {
            if (!FluxVisuals.GetFluxVisualTargetTransform(a_actorId, self.IsRootTransformOperation, out Transform transform, out ActorVisual actorVisual)) return;
            SoundData audio = FluxOp_Throw.FluxVars.GetThrowAudio(a_actorId, SoundData_Item.ItemSoundType.HIT_SURFACE);
            SingletonManager<AudioManager>.Instance.PlaySoundPositional(transform, audio, true, false);
        }

        // Agents and players that can be interrupted and are not in a vehicle. a_supportsCustomHits: the target's type
        // is tagged SupportsCustomItemHits (the thrown item may then run its own PostHitAction on it).
        [Restores(FT, "IsBonkableTarget")]
        public static bool Throw_IsBonkableTarget(int a_targetId, out bool a_supportsCustomHits) {
            a_supportsCustomHits = false;
            if (a_targetId <= 0) return false;
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_targetId, out Actor actor)) return false;
            ActorType actorType = Actor.__f_m_actorType(actor);
            if (!(actorType is AgentActorType) && !(actorType is PlayerActorType)) return false;
            EActorTag[] tags = actorType.m_tags;
            bool supportsCustomHits = false;
            for (int i = 0; i < tags.Length; i++) {
                if (tags[i] != EActorTag.SupportsCustomItemHits) continue;
                supportsCustomHits = true;
                break;
            }
            a_supportsCustomHits = supportsCustomHits;
            if (!LogicSystem.CanInterrupt(a_targetId)) return false;
            if (VehicleDriverModule.Component.Components.TryGet(a_targetId, out VehicleDriverModule.Component driverC)) {
                if (VehicleDriverModule.Component.__f_m_isDriving(ref driverC)) return false;
                if (VehicleDriverModule.Component.__f_m_isPassenger(ref driverC)) return false;
            }
            return true;
        }

        // With a target: phase Throw arcs from the start pose to the target's hit position (the arc height comes from
        // the horizontal distance); within half a unit of it the item bonks the target and phase Fall arcs from there
        // down to the item's sim position. Without a target it arcs straight to the sim position.
        [Restores(FT, "Evaluate")]
        public static void Throw_Evaluate(FluxOp_Throw self, int a_targetId, ref FluxVisData a_fluxVisData, Transform a_transform, ActorVisual a_actorVisual) {
            (Vector3 destination, Vector3 ground) = self.GetDestination(a_transform);
            float t = Mathf.Clamp01(self.m_lifeTime);
            ref ThrowParams throwParams = ref FluxOp_Throw.__f_m_params(self);
            Vector3 position;
            if (FluxOp_Throw.__f_m_targetActor(self) > 0) {
                switch (FluxOp_Throw.__f_m_phase(self)) {
                    case FluxOp_Throw.EPhase.Throw: {
                        Vector3 start = a_fluxVisData.m_startPos;
                        float distance = new Vector2(start.x - destination.x, start.z - destination.z).magnitude;
                        start = a_fluxVisData.m_startPos;
                        Vector3 middle = (destination + start) * 0.5f;
                        float arcHeight = distance * throwParams.ArcHeightByDist + throwParams.StartArcHeight;
                        Vector3 control = Vector3.up * arcHeight + middle;
                        position = BaseExtensions.QuadraticLerp(start, control, destination, t);
                        if ((position - destination).magnitude <= 0.5f) {
                            FluxOp_Throw.__f_m_currentTime(self) = 0f;
                            self.m_lifeTime = 0f;
                            FluxOp_Throw.__f_m_hitPos(self) = position;
                            FluxOp_Throw.__f_m_duration(self) = position.y / 5f;
                            self.TryHit(a_targetId);
                            FluxOp_Throw.__f_m_phase(self) = FluxOp_Throw.EPhase.Fall;
                        }
                        break;
                    }
                    case FluxOp_Throw.EPhase.Fall: {
                        Vector3 hitPos = FluxOp_Throw.__f_m_hitPos(self);
                        Vector3 middle = (ground + hitPos) * 0.5f;
                        Vector3 control = Vector3.up * FluxOp_Throw.__f_m_hitPos(self).y + middle;
                        position = BaseExtensions.QuadraticLerp(hitPos, control, ground, t);
                        break;
                    }
                    default:
                        throw new ArgumentOutOfRangeException();
                }
            } else {
                Vector3 start = a_fluxVisData.m_startPos;
                float distance = new Vector2(start.x - ground.x, start.z - ground.z).magnitude;
                start = a_fluxVisData.m_startPos;
                Vector3 middle = (ground + start) * 0.5f;
                float arcHeight = distance * throwParams.ArcHeightByDist + throwParams.StartArcHeight;
                Vector3 control = Vector3.up * arcHeight + middle;
                position = BaseExtensions.QuadraticLerp(start, control, ground, t);
            }
            a_transform.position = position;
        }

        // (where the item flies to, where its sim position puts the visual): the first is the target's hit position
        // when there is one, else the same as the second.
        [Restores(FT, "GetDestination")]
        public static (Vector3, Vector3) Throw_GetDestination(FluxOp_Throw self, Transform a_transform) {
            Vector3 destination = a_transform.position;
            if (self.TryGetHitPosition(out Vector3 hitPosition)) destination = hitPosition;
            return (destination, a_transform.position);
        }

        // A human's head bone, a critter's facial features, else the root of the target's visual.
        [Restores(FT, "TryGetHitPosition")]
        public static bool Throw_TryGetHitPosition(FluxOp_Throw self, out Vector3 a_hitPosition) {
            a_hitPosition = Vector3.zero;
            if (FluxOp_Throw.__f_m_targetActor(self) <= 0) return false;
            if (!ActorVisuals.TryGetVisual(FluxOp_Throw.__f_m_targetActor(self), out ActorVisual visual)) return false;
            if (visual is ActorVisualHuman human) {
                a_hitPosition = human.headBoneT.position;
                return true;
            }
            if (visual is ActorVisualCritter critter && critter.m_facialFeatures != null) {
                a_hitPosition = critter.m_facialFeatures.transform.position;
                return true;
            }
            a_hitPosition = visual.transform.position;
            return true;
        }

        // Host only. The bonked target drops what it is doing and runs the item's PostHitAction (when the target
        // supports custom hits and the item has one) or the global ItemHit logic, then the hit sound plays on it.
        [Restores(FT, "TryHit")]
        public static void Throw_TryHit(FluxOp_Throw self, int a_fluxActor) {
            if (!FluxOp_Throw.IsBonkableTarget(FluxOp_Throw.__f_m_targetActor(self), out bool supportsCustomHits)) return;
            if (!NetworkState.IsHostMachine) return;
            GlobalVariableManager.TryGet(out GlobalVars_Logic logicVars);
            LogicSystem.TerminateAll(FluxOp_Throw.__f_m_targetActor(self), true, true);
            int owner, agent;
            LogicGroup.VariableGroup group;
            if (supportsCustomHits
                && SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_fluxActor, out Actor actor)
                && Actor.__f_m_actorType(actor) is ItemActorType itemType
                && itemType.PostHitAction != null) {
                agent = FluxOp_Throw.__f_m_targetActor(self);
                group = itemType.PostHitAction.VariableGroup;
                owner = a_fluxActor;
            } else {
                owner = FluxOp_Throw.__f_m_sourceActor(self);
                agent = FluxOp_Throw.__f_m_targetActor(self);
                group = logicVars.ItemHit;
            }
            LogicSystem.Execute(0, owner, agent, group);
            SoundData audio = FluxOp_Throw.FluxVars.GetHitAudio(a_fluxActor, FluxOp_Throw.__f_m_targetActor(self));
            SingletonManager<AudioManager>.Instance.TriggerSoundActor(FluxOp_Throw.__f_m_targetActor(self), Vector3.zero, audio);
        }

        [Restores(FT, ".ctor")]
        public static void Throw_Ctor(FluxOp_Throw self) {
            GlobalVariableManager.TryGet(out GlobalVars_Flux fluxVars);
            FluxOp_Throw.__f_m_params(self) = fluxVars.ThrowParamDefaults;
        }

        // The flight lasts distance / Speed seconds.
        [Restores(FT, "ToActor")]
        public static void Throw_ToActor(int a_actorId, int a_sourceActor, int a_targetActor, float a_distance) {
            FluxOp_Throw op = FluxOp_Throw.GetOp(a_actorId, true);
            if (op == null) return;
            FluxOp_Throw.__f_m_sourceActor(op) = a_sourceActor;
            FluxOp_Throw.__f_m_targetActor(op) = a_targetActor;
            FluxOp_Throw.__f_m_duration(op) = a_distance / FluxOp_Throw.__f_m_params(op).Speed;
            FluxSystem.DoFlux(op, a_actorId, false, false);
        }

        [Restores(FT, "ToGround")]
        public static void Throw_ToGround(int a_actorId, int a_sourceActor, float a_distance) {
            FluxOp_Throw op = FluxOp_Throw.GetOp(a_actorId, true);
            if (op == null) return;
            FluxOp_Throw.__f_m_sourceActor(op) = a_sourceActor;
            FluxOp_Throw.__f_m_targetActor(op) = -1;
            FluxOp_Throw.__f_m_duration(op) = a_distance / FluxOp_Throw.__f_m_params(op).Speed;
            FluxSystem.DoFlux(op, a_actorId, false, false);
        }

        [Restores(FT, "GetOp")]
        public static FluxOp_Throw Throw_GetOp(int a_actorId, bool a_fromVisualSourceIfAvailable) {
            if (!PosC.Components.TryGet(a_actorId, out PosC posC)) return null;
            if (!RotationModule.Components.TryGet(a_actorId, out RotC rotC)) return null;
            FluxOp_Throw op = new FluxOp_Throw();
            FluxOp_Throw.__f_m_simStartPos(op) = posC.UnityWorldPosition;
            FluxOp_Throw.__f_m_simStartRot(op) = rotC.WorldRotation;
            FluxOp_Throw.__f_m_fromVisualSourceIfAvailable(op) = a_fromVisualSourceIfAvailable;
            return op;
        }
    }

    // FluxOp_Collectable (a collectable flies into the player that picked it up) and FluxOp_MultiPointJump (a chain
    // of hops through points given relative to an anchor, ending at the actor's sim position).
    // Translated from FluxOp_Collectable*.txt and FluxOp_MultiPointJump*.txt.
    public static class RestoredFluxOpsCollectableMulti {
        const string FCO = "Core.Actors.Modules.FluxOperations.FluxOp_Collectable";
        const string FCOP = "Core.Actors.Modules.FluxOperations.FluxOp_Collectable/Params";
        const string FM = "Core.Actors.Modules.FluxOperations.FluxOp_MultiPointJump";
        const string FMP = "Core.Actors.Modules.FluxOperations.FluxOp_MultiPointJump/Params";

        // ======================= FluxOp_Collectable.Params =======================

        [Restores(FCOP, "Serialize")]
        public static void CollectableParams_Serialize(ref CollectableParams self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);

        [Restores(FCOP, "SerializeChild")]
        public static void CollectableParams_SerializeChild(ref CollectableParams self, Serializer a_serializer) {
            a_serializer.AddFloat(85, ref self.MoveSpeed, 0f);
        }

        // ======================= FluxOp_Collectable =======================

        [Restores(FCO, "get_FluxVars")]
        public static GlobalVars_Flux Collectable_get_FluxVars() {
            if (FluxOp_Collectable.__f_m_fluxVars() == null) GlobalVariableManager.TryGet(out FluxOp_Collectable.__f_m_fluxVars());
            return FluxOp_Collectable.__f_m_fluxVars();
        }

        // The flux starts where the collectable is; its sim position jumps to the player's at once, so the visual
        // homes in on the player. Native inlines get_FluxVars.
        [Restores(FCO, "From")]
        public static void Collectable_From(int a_collectableActorId, int a_player) {
            FluxOp_Collectable op = new FluxOp_Collectable();
            op.CollectableActor = a_collectableActorId;
            op.TargetPlayer = a_player;
            FluxOp_Collectable.__f_m_fromVisualSourceIfAvailable(op) = true;
            PosC posC = PosC.Components.Get(a_collectableActorId);
            FluxOp_Collectable.__f_m_simStartPos(op) = posC.UnityWorldPosition;
            RotC rotC = RotC.Components.Get(a_collectableActorId);
            FluxOp_Collectable.__f_m_simStartRot(op) = rotC.WorldRotation;
            FluxOp_Collectable.__f_m_params(op) = FluxOp_Collectable.FluxVars.CollectableDefaults;
            FluxSystem.DoFlux(op, a_collectableActorId, false, false);
            PosC playerPosC = PosC.Components.Get(a_player);
            PosC.SetPosition(a_collectableActorId, PosC.__f_m_levelPosition(ref playerPosC), true, false, false);
        }

        [Restores(FCO, ".ctor")]
        public static void Collectable_Ctor(FluxOp_Collectable self) { }

        [Restores(FCO, "SerializeChild")]
        public static void Collectable_SerializeChild(FluxOp_Collectable self, Serializer a_serializer) {
            a_serializer.AddFloat(14, ref self.m_lifeTime, 0f);
            a_serializer.AddChildSerialize(85, ref FluxOp_Collectable.__f_m_params(self));
            a_serializer.AddInt(85, ref self.CollectableActor, 0);
            a_serializer.AddInt(85, ref self.TargetPlayer, 0);
            a_serializer.AddVec3(85, ref FluxOp_Collectable.__f_m_simStartPos(self), Vector3.zero);
            a_serializer.AddQuaternion(85, ref FluxOp_Collectable.__f_m_simStartRot(self), Quaternion.identity);
            a_serializer.AddBool(85, ref FluxOp_Collectable.__f_m_fromVisualSourceIfAvailable(self), false);
        }

        [Restores(FCO, "PrimeVisualData")]
        public static VisSync Collectable_PrimeVisualData(FluxOp_Collectable self, int a_actorId, ref FluxVisData a_fluxVisData) {
            if (FluxOp_Collectable.__f_m_fromVisualSourceIfAvailable(self)) return VisSync.FLUX_PIVOT;
            a_fluxVisData.m_startScale = Vector3.one;
            a_fluxVisData.m_startPos = FluxOp_Collectable.__f_m_simStartPos(self);
            a_fluxVisData.m_startRot = FluxOp_Collectable.__f_m_simStartRot(self);
            return VisSync.NONE;
        }

        // MoveSpeed is the duration in seconds.
        [Restores(FCO, "TickInternal")]
        public static bool Collectable_TickInternal(FluxOp_Collectable self, float a_timeDelta, int a_actorID) {
            self.m_lifeTime = a_timeDelta / FluxOp_Collectable.__f_m_params(self).MoveSpeed + self.m_lifeTime;
            return self.m_lifeTime >= 1f;
        }

        // Eases towards the player's current position (a quadratic curve whose control point is the midpoint, so no
        // arc), keeping the start rotation.
        [Restores(FCO, "Evaluate")]
        public static void Collectable_Evaluate(FluxOp_Collectable self, int a_targetId, ref FluxVisData a_fluxVisData, Transform a_transform, ActorVisual a_actorVisual) {
            Vector3 destination = a_transform.position;
            if (PositionModule.Components.TryGet(self.TargetPlayer, out PosC posC)) destination = posC.UnityWorldPosition;
            float t = Mathf.Clamp01(self.m_lifeTime);
            Vector3 start = a_fluxVisData.m_startPos;
            Vector3 middle = (destination + start) * 0.5f;
            a_transform.position = BaseExtensions.QuadraticLerp(start, middle, destination, t);
            a_transform.rotation = a_fluxVisData.m_startRot;
        }

        [Restores(FCO, "OnEnd")]
        public static void Collectable_OnEnd(FluxOp_Collectable self, int a_actorId) {
            CollectableSystem.Collect(self.CollectableActor, self.TargetPlayer);
        }

        // ======================= FluxOp_MultiPointJump.Params =======================

        // PointPos is given in the anchor's frame (x = right, y = up, z = forward).
        [Restores(FMP, "EvalPos")]
        public static Vector3 MultiParams_EvalPos(ref MultiParams self, Vector3 a_anchorPos, Quaternion a_anchorRot) {
            return a_anchorPos
                + a_anchorRot * Vector3.forward * self.PointPos.z
                + a_anchorRot * Vector3.up * self.PointPos.y
                + a_anchorRot * Vector3.right * self.PointPos.x;
        }

        [Restores(FMP, "EvalRot")]
        public static Quaternion MultiParams_EvalRot(ref MultiParams self, Quaternion a_anchorRot) {
            return a_anchorRot * Quaternion.Euler(self.RotateEuler);
        }

        [Restores(FMP, "Serialize")]
        public static void MultiParams_Serialize(ref MultiParams self, Serializer a_serializer) => a_serializer.SerializeStruct(ref self);

        [Restores(FMP, "SerializeChild")]
        public static void MultiParams_SerializeChild(ref MultiParams self, Serializer a_serializer) {
            a_serializer.AddVec3(14, ref self.PointPos, Vector3.zero);
            a_serializer.AddVec3(14, ref self.RotateEuler, Vector3.zero);
            a_serializer.AddFloat(14, ref self.MoveSpeed, 0f);
            a_serializer.AddFloat(14, ref self.ArcHeightByDist, 0f);
            a_serializer.AddFloat(14, ref self.StartArcHeight, 0f);
        }

        // ======================= FluxOp_MultiPointJump =======================

        [Restores(FM, "PrimeVisualData")]
        public static VisSync Multi_PrimeVisualData(FluxOp_MultiPointJump self, int a_actorId, ref FluxVisData a_fluxVisData) => VisSync.VISUAL_ACTOR_TRANSFORM;

        [Restores(FM, ".ctor")]
        public static void Multi_Ctor(FluxOp_MultiPointJump self) { }

        [Restores(FM, ".ctor")]
        public static void Multi_Ctor(FluxOp_MultiPointJump self, Vector3 a_initPosition, Quaternion a_initRotation, Vector3 a_anchorPos, Quaternion a_anchorRot,
            float a_delay, MultiParams[] a_jumpParams) {
            self.Init(a_delay);
            self.m_simStartPos = a_initPosition;
            self.m_simStartRot = a_initRotation;
            self.m_simAnchorPos = a_anchorPos;
            self.m_simAnchorRot = a_anchorRot;
            FluxOp_MultiPointJump.__f_m_simParams(self) = a_jumpParams;
        }

        [Restores(FM, "SerializeChild")]
        public static void Multi_SerializeChild(FluxOp_MultiPointJump self, Serializer a_serializer) {
            a_serializer.AddFloat(14, ref self.m_lifeTime, 0f);
            a_serializer.AddChildArray(14, ref FluxOp_MultiPointJump.__f_m_simParams(self), null);
            a_serializer.AddVec3(14, ref self.m_simStartPos, Vector3.zero);
            a_serializer.AddQuaternion(14, ref self.m_simStartRot, Quaternion.identity);
            a_serializer.AddVec3(14, ref self.m_simAnchorPos, Vector3.zero);
            a_serializer.AddQuaternion(14, ref self.m_simAnchorRot, Quaternion.identity);
        }

        // Like FluxOp_Jump.Create this does not remove a running flux first (Component.GetNew and the ctor are inlined
        // natively); movement stays enabled.
        [Restores(FM, "Create")]
        public static void Multi_Create(int a_actorId, float a_delay, Vector3 a_anchorPos, Quaternion a_anchorRot, MultiParams[] a_jumpParams) {
            if (!PosC.Components.TryGet(a_actorId, out PosC posC)) return;
            if (!RotationModule.Components.TryGet(a_actorId, out RotC rotC)) return;
            FluxC fluxC = FluxC.GetNew(false);
            Vector3 position = posC.UnityWorldPosition;
            Quaternion rotation = rotC.WorldRotation;
            FluxOp_MultiPointJump op = new FluxOp_MultiPointJump(position, rotation, a_anchorPos, a_anchorRot, a_delay, a_jumpParams);
            fluxC.ActivateFluxOperator(op, a_actorId);
            FluxC.Components.Add(a_actorId, fluxC, true, false);
        }

        // The integer part of the life time is the hop that is playing, the fraction its progress. When a hop ends its
        // end pose becomes the start of the next one. Done after the last hop; a negative life time is the delay.
        [Restores(FM, "TickInternal")]
        public static bool Multi_TickInternal(FluxOp_MultiPointJump self, float a_timeDelta, int a_actorID) {
            if (self.m_lifeTime < 0f) {
                self.m_lifeTime = self.m_lifeTime + a_timeDelta;
                return false;
            }
            int index = Mathf.FloorToInt(self.m_lifeTime);
            MultiParams[] simParams = FluxOp_MultiPointJump.__f_m_simParams(self);
            if (index < simParams.Length) {
                self.m_lifeTime = a_timeDelta / simParams[index].MoveSpeed + self.m_lifeTime;
                if (self.m_lifeTime > (float)(index + 1)) {
                    self.m_simStartPos = simParams[index].EvalPos(self.m_simAnchorPos, self.m_simAnchorRot);
                    self.m_simStartRot = FluxOp_MultiPointJump.__f_m_simParams(self)[index].EvalRot(self.m_simAnchorRot);
                    self.m_lifeTime = (float)(index + 1);
                }
            }
            return index >= FluxOp_MultiPointJump.__f_m_simParams(self).Length;
        }

        // Every hop but the last goes to its point (in the anchor's frame); the last one lands on the pose the sim
        // has given the visual.
        [Restores(FM, "Evaluate")]
        public static void Multi_Evaluate(FluxOp_MultiPointJump self, int a_targetId, ref FluxVisData a_fluxVisData, Transform a_transform, ActorVisual a_actorVisual) {
            MultiParams[] simParams = FluxOp_MultiPointJump.__f_m_simParams(self);
            int index = Mathf.Clamp(Mathf.FloorToInt(self.m_lifeTime), 0, simParams.Length - 1);
            bool isLast = index == simParams.Length - 1;
            Vector3 destination = isLast ? a_transform.position : simParams[index].EvalPos(self.m_simAnchorPos, self.m_simAnchorRot);
            Quaternion destinationRot = isLast ? a_transform.rotation : simParams[index].EvalRot(self.m_simAnchorRot);
            float t = Mathf.Clamp01(self.m_lifeTime - (float)index);
            float distance = (self.m_simStartPos - destination).magnitude;
            Vector3 start = self.m_simStartPos;
            Vector3 middle = (destination + start) * 0.5f;
            float arcHeight = distance * simParams[index].ArcHeightByDist + simParams[index].StartArcHeight;
            Vector3 control = Vector3.up * arcHeight + middle;
            Vector3 position = BaseExtensions.QuadraticLerp(start, control, destination, t);
            Quaternion rotation = Quaternion.Slerp(self.m_simStartRot, destinationRot, t);
            a_transform.position = position;
            a_transform.rotation = rotation;
        }
    }

    // FluxOp_TreasureLaunch: FluxOp_ItemLaunch's arc for a dug-up treasure, with the whoosh / impact sounds and the
    // impact particles of the treasure's TreasureProxyData. Translated from FluxOp_TreasureLaunch.txt.
    public static class RestoredFluxOpsTreasure {
        const string FTL = "Core.Actors.Modules.FluxOp_TreasureLaunch";

        [Restores(FTL, "SerializeChild")]
        public static void Treasure_SerializeChild(FluxOp_TreasureLaunch self, Serializer a_serializer) {
            a_serializer.AddFloat(14, ref self.m_lifeTime, 0f);
            a_serializer.AddChildSerialize(14, ref self.m_params);
            a_serializer.AddInt(14, ref self.TargetActor, 0);
            a_serializer.AddBool(14, ref FluxOp_TreasureLaunch.__f_m_fromVisualSourceIfAvailable(self), false);
            a_serializer.AddVec3(14, ref FluxOp_TreasureLaunch.__f_m_simStartPos(self), Vector3.zero);
            a_serializer.AddQuaternion(14, ref FluxOp_TreasureLaunch.__f_m_simStartRot(self), Quaternion.identity);
        }

        [Restores(FTL, ".ctor")]
        public static void Treasure_Ctor(FluxOp_TreasureLaunch self) => self.m_params = default;

        [Restores(FTL, ".ctor")]
        public static void Treasure_Ctor(FluxOp_TreasureLaunch self, Vector3 a_startPosition, Quaternion a_startRotation, bool a_fromVisualSourceIfAvailable, float a_delay) {
            self.m_params = default;
            self.Init(a_delay);
            GlobalVariableManager.TryGet(out GlobalVars_Flux fluxVars);
            self.m_params = fluxVars.TreasureLaunchParamDefaults;
            FluxOp_TreasureLaunch.__f_m_fromVisualSourceIfAvailable(self) = a_fromVisualSourceIfAvailable;
            FluxOp_TreasureLaunch.__f_m_simStartPos(self) = a_startPosition;
            FluxOp_TreasureLaunch.__f_m_simStartRot(self) = a_startRotation;
        }

        [Restores(FTL, "PrimeVisualData")]
        public static VisSync Treasure_PrimeVisualData(FluxOp_TreasureLaunch self, int a_actorId, ref FluxVisData a_fluxVisData) {
            if (FluxOp_TreasureLaunch.__f_m_fromVisualSourceIfAvailable(self)) return VisSync.FLUX_PIVOT;
            a_fluxVisData.m_startScale = Vector3.one;
            a_fluxVisData.m_startPos = FluxOp_TreasureLaunch.__f_m_simStartPos(self);
            a_fluxVisData.m_startRot = FluxOp_TreasureLaunch.__f_m_simStartRot(self);
            return VisSync.NONE;
        }

        [Restores(FTL, "From")]
        public static FluxOp_TreasureLaunch Treasure_From(int a_actorId) {
            if (!PosC.Components.TryGet(a_actorId, out PosC posC)) return null;
            if (!RotationModule.Components.TryGet(a_actorId, out RotC rotC)) return null;
            Vector3 position = posC.UnityWorldPosition;
            Quaternion rotation = rotC.WorldRotation;
            FluxOp_TreasureLaunch op = new FluxOp_TreasureLaunch(position, rotation, false, 0f);
            op.TargetActor = a_actorId;
            FluxSystem.DoFlux(op, a_actorId, true, false);
            return op;
        }

        // MoveSpeed is the flight duration in seconds.
        [Restores(FTL, "TickInternal")]
        public static bool Treasure_TickInternal(FluxOp_TreasureLaunch self, float a_timeDelta, int a_actorID) {
            self.m_lifeTime = a_timeDelta / self.m_params.MoveSpeed + self.m_lifeTime;
            return self.m_lifeTime >= 1f;
        }

        // Same arc and flips as FluxOp_ItemLaunch.Evaluate, always towards the pose the sim has given the visual.
        // Native inlines PlayStartAudio.
        [Restores(FTL, "Evaluate")]
        public static void Treasure_Evaluate(FluxOp_TreasureLaunch self, int a_targetId, ref FluxVisData a_fluxVisData, Transform a_transform, ActorVisual a_actorVisual) {
            Vector3 destination = a_transform.position;
            Quaternion currentRotation = a_transform.rotation;
            float distance = (a_fluxVisData.m_startPos - destination).magnitude;
            if (!FluxOp_TreasureLaunch.__f_m_isPostFirstIteration(self)) {
                FluxOp_TreasureLaunch.__f_m_isPostFirstIteration(self) = true;
                if (distance > float.Epsilon) {
                    FluxOp_TreasureLaunch.__f_m_flipAxis(self) = (a_fluxVisData.m_startPos - destination).normalized;
                    FluxOp_TreasureLaunch.__f_m_flipAxis(self) = Vector3.Cross(FluxOp_TreasureLaunch.__f_m_flipAxis(self), Vector3.up);
                } else {
                    FluxOp_TreasureLaunch.__f_m_flipAxis(self) = Vector3.forward;
                }
                self.PlayStartAudio(a_fluxVisData.m_startPos);
            }

            float t = Mathf.Clamp01(self.m_lifeTime);
            Vector3 start = a_fluxVisData.m_startPos;
            Vector3 middle = (destination + start) * 0.5f;
            float arcHeight = distance * self.m_params.ArcHeightByDist + self.m_params.StartArcHeight;
            Vector3 control = Vector3.up * arcHeight + middle;
            Vector3 position = BaseExtensions.QuadraticLerp(start, control, destination, t);
            Quaternion blended = Quaternion.Slerp(a_fluxVisData.m_startRot, currentRotation, t);
            Quaternion flip = Quaternion.AngleAxis(t * 360f * self.m_params.NumberOfFlips, FluxOp_TreasureLaunch.__f_m_flipAxis(self));
            a_transform.position = position;
            a_transform.rotation = flip * blended;
        }

        // Impact sound (the proxy's FluxImpactSound, else its BugAlertSound) and particles where the treasure lands.
        // Native inlines PlayEndAudio.
        [Restores(FTL, "OnEnd")]
        public static void Treasure_OnEnd(FluxOp_TreasureLaunch self, int a_actorId) {
            if (!PositionModule.Components.TryGet(self.TargetActor, out PosC posC)) return;
            if (!self.TryGetTreasureFluxProxy(out TreasureProxyData proxyData)) return;
            Vector3 position = posC.UnityWorldPosition;
            SoundData audio = proxyData.FluxImpactSound != null ? proxyData.FluxImpactSound : proxyData.BugAlertSound;
            self.PlayEndAudio(position, audio);
            self.PlayEndFX(position);
        }

        [Restores(FTL, "PlayStartAudio")]
        public static void Treasure_PlayStartAudio(FluxOp_TreasureLaunch self, Vector3 a_pos) {
            if (!self.TryGetTreasureFluxProxy(out TreasureProxyData proxyData)) return;
            if (proxyData.FluxWhooshSound != null)
                SingletonManager<AudioManager>.Instance.PlaySoundPositional(a_pos, proxyData.FluxWhooshSound, true, false);
        }

        [Restores(FTL, "PlayEndAudio")]
        public static void Treasure_PlayEndAudio(FluxOp_TreasureLaunch self, Vector3 a_pos, SoundData a_audio) {
            if (a_audio != null) SingletonManager<AudioManager>.Instance.PlaySoundPositional(a_pos, a_audio, true, false);
        }

        // The proxy's own impact particles, else the global default (nothing when that is not set either).
        [Restores(FTL, "PlayEndFX")]
        public static void Treasure_PlayEndFX(FluxOp_TreasureLaunch self, Vector3 a_pos) {
            GameObject prefab;
            if (self.TryGetTreasureFluxProxy(out TreasureProxyData proxyData) && proxyData.FluxImpactPFX != null) {
                prefab = proxyData.FluxImpactPFX;
            } else {
                GlobalVariableManager.TryGet(out GlobalVars_Flux fluxVars);
                if (!(fluxVars.TreasureLaunchPFXDefault != null)) return;
                prefab = fluxVars.TreasureLaunchPFXDefault;
            }
            GenericPooling.GetParticleObjectFromPool(prefab, a_pos, Quaternion.identity, true, 1);
        }

        // The TreasureProxyData module of the treasure type the launched proxy actor stands for.
        [Restores(FTL, "TryGetTreasureFluxProxy")]
        public static bool Treasure_TryGetTreasureFluxProxy(FluxOp_TreasureLaunch self, out TreasureProxyData a_proxyData) {
            a_proxyData = null;
            if (!TreasureProxyActorType.Component.Components.TryGet(self.TargetActor, out TreasureProxyActorType.Component proxyC)) return false;
            if (!(proxyC.TreasureType != null)) return false;
            return proxyC.TreasureType.HasModule(out a_proxyData);
        }
    }
}
