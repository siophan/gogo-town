using System;
using System.Collections.Generic;
using Animancer;
using Core.Actors.Modules;
using Core.Audio;
using Core.ContentLibrary;
using Core.Debugging;
using Core.Grids;
using Core.Level;
using Core.Managers;
using Core.Managers.Common;
using Core.NPC;
using Core.Utils;
using Core.Visuals;
using Core.Visuals.Types;
using UnityEngine;
using FlyState = Core.Visuals.ActorVisualWildlifeBird.FlyState;
using LevelPosition = Core.Actors.Modules.PositionModule.Component.LevelPosition;

namespace GGT.Recovery.States {
    // Core.Visuals pass 4, part A: the animated town visuals that are not humans (critters, bin chicken, ground
    // wildlife, birds, swarm), the mannequin, and the trivial members of the visual sub modules.
    // approx (whole file, as in RestoredCharacterAnim.cs): native inlines several Animancer members and touches their
    // private fields; the public member is used instead: AnimancerLayer.Play(AnimationClip) (GetKey + GetOrCreateState
    // + Play), AnimancerLayer.Play(ITransition) (FadeDuration + FadeMode + Play), AnimancerLayer.CurrentState
    // (_CurrentState), AnimancerNode.Weight setter (SetWeight + TargetWeight + FadeSpeed), AnimancerNode.Weight getter
    // (_Weight), AnimancerEvent.Sequence.OnEnd (_EndEvent.callback), ClipTransition.Clip (_Clip),
    // AnimancerComponent.Playable (InitializePlayable + _Playable).
    public static class P4VisAA {
        // =====================================================================================
        // ActorVisualCritter
        // =====================================================================================
        [Restores("Core.Visuals.ActorVisualCritter", ".ctor")]
        public static void Critter_Ctor(ActorVisualCritter self) {
            self.m_VelocitySmoothing = 8f;
            self.m_idleIDX = -1;
        }

        [Restores("Core.Visuals.ActorVisualCritter", ".cctor")]
        public static void Critter_Cctor() => ActorVisualCritter.s_idleWeight = 0.1f;

        [Restores("Core.Visuals.ActorVisualCritter", "InitInternal")]
        public static void Critter_InitInternal(ActorVisualCritter self) {
            self.__base_InitInternal();
            if (self.m_facialFeatures != null) self.m_facialFeatures.Init(true, true);
        }

        [Restores("Core.Visuals.ActorVisualCritter", "InitAnims")]
        public static void Critter_InitAnims(ActorVisualCritter self, bool a_ForceReinit) {
            self.__base_InitAnims(a_ForceReinit);

            if (self.m_idleLayer != null) {
                if (a_ForceReinit && self.m_idleLayer.IsAnyStatePlaying()) self.m_idleLayer.CurrentState.Destroy();
                self.m_idleState = self.m_idleLayer.Play(self.m_idleBaseClip);
                self.m_idleState.Events.OnEnd = new Action(self.ChooseIdleRandom);
            }

            if (self.m_locoLayer != null) {
                if (a_ForceReinit && self.m_locoLayer.IsAnyStatePlaying()) self.m_locoLayer.CurrentState.Destroy();
                self.m_moveState = (LinearMixerState)self.m_locoLayer.Play(self.m_moveTransition);
            }
        }

        [Restores("Core.Visuals.ActorVisualCritter", "TryGetFacialTransform")]
        public static bool Critter_TryGetFacialTransform(ActorVisualCritter self, out Transform a_transform) {
            if (self.m_facialFeatures != null) {
                a_transform = self.m_facialFeatures.transform;
                return true;
            }
            a_transform = null;
            return false;
        }

        [Restores("Core.Visuals.ActorVisualCritter", "SetActorBindInternal")]
        public static void Critter_SetActorBindInternal(ActorVisualCritter self, bool a_isFreshlyCreated) =>
            self.__base_SetActorBindInternal(a_isFreshlyCreated);

        [Restores("Core.Visuals.ActorVisualCritter", "ReturnVisualInternal")]
        public static void Critter_ReturnVisualInternal(ActorVisualCritter self) => self.__base_ReturnVisualInternal();

        [Restores("Core.Visuals.ActorVisualCritter", "ConsumeAnimationTick")]
        public static void Critter_ConsumeAnimationTick(ActorVisualCritter self, ref AnimationModule.Component animationComponent, ref PositionModule.Component positionComponent, ref RotationModule.Component rotationComponent, ref MoveableModule.Component moveComponent) {
            self.AnimateLocomotion(ref animationComponent, ref positionComponent, ref rotationComponent, ref moveComponent);
            if (self.m_facialFeatures != null)
                self.m_facialFeatures.TickExpressions(SingletonManager<TimeManager>.Instance.AppTime_LastDelta);
        }

        // One-dimensional locomotion mixer: parameter = smoothed forward speed (visual-local z, normalised by the
        // actor's top speed); the locomotion layer cross-fades over the idle layer with the smoothed speed.
        [Restores("Core.Visuals.ActorVisualCritter", "AnimateLocomotion")]
        public static void Critter_AnimateLocomotion(ActorVisualCritter self, ref AnimationModule.Component animationComponent, ref PositionModule.Component positionComponent, ref RotationModule.Component rotationComponent, ref MoveableModule.Component moveComponent) {
            Vector3 velocity = moveComponent.Velocity;
            Transform visualTransform = self.transform;
            MoveableModule source = moveComponent.Source;
            float topSpeed = Mathf.Min(source.Acceleration / source.DecaySpeed, source.MaxVelocity);
            Vector3 localVelocity = visualTransform.InverseTransformDirection(velocity / topSpeed);

            float deltaTime = SingletonManager<TimeManager>.Instance.AppTime_LastDelta;
            self.m_smoothVelocity = Vector3.Lerp(self.m_smoothVelocity, localVelocity, 1f - Mathf.Exp(-deltaTime * self.m_VelocitySmoothing));
            self.m_moveState.Parameter = self.m_smoothVelocity.z;

            self.m_locoLayer.Weight = Mathf.Clamp01(self.m_smoothVelocity.magnitude / ActorVisualCritter.s_idleWeight);
            if (self.m_locoLayer.Weight > 0.99f) self.ResetIdleAnim();
            else if (self.m_locoLayer.Weight < 0.01f) self.m_moveState.Time = 0f;
        }

        [Restores("Core.Visuals.ActorVisualCritter", "ResetIdleAnim")]
        public static void Critter_ResetIdleAnim(ActorVisualCritter self) {
            self.m_idleIDX = -1;
            self.m_idleState.Clip = self.m_idleBaseClip;
            self.m_idleState.Time = 0f;
        }

        [Restores("Core.Visuals.ActorVisualCritter", "ResetLocoPhase")]
        public static void Critter_ResetLocoPhase(ActorVisualCritter self) => self.m_moveState.Time = 0f;

        // End event of the idle state: back to the base idle after a spice clip, else a 66% chance of a spice clip.
        [Restores("Core.Visuals.ActorVisualCritter", "ChooseIdleRandom")]
        public static void Critter_ChooseIdleRandom(ActorVisualCritter self) {
            if (self.m_idleIDX >= 0) self.m_idleIDX = -1;
            else if (UnityEngine.Random.value < 0.66f) self.m_idleIDX = UnityEngine.Random.Range(0, self.m_idleSpiceClips.Length);
            self.m_idleState.Time = 0f;
            self.m_idleState.Clip = self.m_idleIDX < 0 ? self.m_idleBaseClip : self.m_idleSpiceClips[self.m_idleIDX];
        }

        [Restores("Core.Visuals.ActorVisualCritter", "Core.NPC.FacialFeatures.IFacialAnimTrigger.set_FacialBindId")]
        public static void Critter_set_FacialBindId(ActorVisualCritter self, int value) =>
            ActorVisualCritter.__bf_Core_NPC_FacialFeatures_IFacialAnimTrigger_FacialBindId(self) = value;

        [Restores("Core.Visuals.ActorVisualCritter", "InvokeFacialAnimationEvent")]
        public static void Critter_InvokeFacialAnimationEvent(ActorVisualCritter self, NPCEmoteSO a_emoteIn, float a_holdTime, float a_audioChance) {
            if (self.m_facialFeatures != null) self.m_facialFeatures.TriggerEmote(self.Id, self.m_NPCVoice, a_emoteIn, a_holdTime, a_audioChance);
        }

        [Restores("Core.Visuals.ActorVisualCritter", "InvokeFacialVoiceEvent")]
        public static void Critter_InvokeFacialVoiceEvent(ActorVisualCritter self, SoundData_NPCVoice.VoiceSound a_voiceIn) {
            if (self.m_facialFeatures != null) self.m_facialFeatures.TriggerVoice(self.Id, self.m_NPCVoice, a_voiceIn);
        }

        // =====================================================================================
        // ActorVisualBinChicken: on the ground it follows the sampled floor height, in the air it does not
        // =====================================================================================
        [Restores("Core.Visuals.ActorVisualBinChicken", "get_UseSampledYPos")]
        public static bool BinChicken_get_UseSampledYPos(ActorVisualBinChicken self) {
            PositionModule.Component position = PositionModule.Component.Components.Get(self.Id);
            return PositionModule.Component.__f_m_levelPosition(ref position).WorldPosition.y < 0.15f;
        }

        // =====================================================================================
        // ActorVisualWildlifeGround
        // =====================================================================================
        [Restores("Core.Visuals.ActorVisualWildlifeGround", ".ctor")]
        public static void Ground_Ctor(ActorVisualWildlifeGround self) {
            self.m_VelocitySmoothing = 8f;
            self.m_idleIDX = -1;
        }

        [Restores("Core.Visuals.ActorVisualWildlifeGround", ".cctor")]
        public static void Ground_Cctor() {
            ActorVisualWildlifeGround.s_idleWeight = 0.1f;
            ActorVisualWildlifeGround.s_turnRadiansToVelocity = 14.323945f;
        }

        [Restores("Core.Visuals.ActorVisualWildlifeGround", "InitInternal")]
        public static void Ground_InitInternal(ActorVisualWildlifeGround self) => self.__base_InitInternal();

        [Restores("Core.Visuals.ActorVisualWildlifeGround", "ConsumeAnimationTick")]
        public static void Ground_ConsumeAnimationTick(ActorVisualWildlifeGround self, ref AnimationModule.Component animationComponent, ref PositionModule.Component positionComponent, ref RotationModule.Component rotationComponent, ref MoveableModule.Component moveComponent) =>
            self.AnimateLocomotion(ref animationComponent, ref positionComponent, ref rotationComponent, ref moveComponent);

        [Restores("Core.Visuals.ActorVisualWildlifeGround", "InitAnims")]
        public static void Ground_InitAnims(ActorVisualWildlifeGround self, bool a_ForceReinit) {
            self.__base_InitAnims(a_ForceReinit);
            if (self.m_animancer == null) Log.Error((object)("ERROR: no Animancer on " + self.gameObject.name), (UnityEngine.Object)null);

            if (self.m_idleLayer != null) {
                if (a_ForceReinit && self.m_idleLayer.IsAnyStatePlaying()) self.m_idleLayer.CurrentState.Destroy();
                self.m_idleState = self.m_idleLayer.Play(self.m_idleTransition);
                self.m_idleState.Events.OnEnd = new Action(self.ChooseIdleRandom);
            }

            if (self.m_locoLayer != null) {
                if (a_ForceReinit && self.m_locoLayer.IsAnyStatePlaying()) self.m_locoLayer.CurrentState.Destroy();
                self.m_moveState = (MixerState<float>)self.m_locoLayer.Play(self.m_moveTransition);
            }
        }

        // Same shape as the human locomotion: x = strafe or turn rate (whichever is larger in magnitude), z = forward
        // speed; only z feeds the one-dimensional mixer.
        [Restores("Core.Visuals.ActorVisualWildlifeGround", "AnimateLocomotion")]
        public static void Ground_AnimateLocomotion(ActorVisualWildlifeGround self, ref AnimationModule.Component animationComponent, ref PositionModule.Component positionComponent, ref RotationModule.Component rotationComponent, ref MoveableModule.Component moveComponent) {
            Vector3 velocity = moveComponent.Velocity;
            Transform visualTransform = self.transform;
            MoveableModule source = moveComponent.Source;
            float topSpeed = Mathf.Min(source.Acceleration / source.DecaySpeed, source.MaxVelocity);
            Vector3 localVelocity = visualTransform.InverseTransformDirection(velocity / topSpeed);

            // Native feeds radians into Mathf.DeltaAngle (a degrees helper); kept as is.
            Vector3 previousForward = self.m_prevRot * Vector3.forward;
            float previousAngle = Mathf.Atan2(previousForward.x, previousForward.z);
            Vector3 forward = rotationComponent.Rotation * Vector3.forward;
            float angle = Mathf.Atan2(forward.x, forward.z);
            float turn = -(Mathf.DeltaAngle(angle, previousAngle) * ActorVisualWildlifeGround.s_turnRadiansToVelocity);
            float strafe = localVelocity.x * localVelocity.x > turn * turn ? localVelocity.x : turn;
            strafe = Mathf.Clamp(strafe, -1f, 1f);

            float deltaTime = SingletonManager<TimeManager>.Instance.AppTime_LastDelta;
            self.m_smoothVelocity = Vector3.Lerp(self.m_smoothVelocity, new Vector3(strafe, localVelocity.y, localVelocity.z), 1f - Mathf.Exp(-deltaTime * self.m_VelocitySmoothing));
            self.m_moveState.Parameter = self.m_smoothVelocity.z;

            self.m_locoLayer.Weight = Mathf.Clamp01(self.m_smoothVelocity.magnitude / ActorVisualWildlifeGround.s_idleWeight);
            if (self.m_locoLayer.Weight > 0.99f) self.ResetIdleAnim();
            else if (self.m_locoLayer.Weight < 0.01f) self.m_moveState.Time = 0f;

            self.m_prevRot = rotationComponent.Rotation;
        }

        [Restores("Core.Visuals.ActorVisualWildlifeGround", "ResetIdleAnim")]
        public static void Ground_ResetIdleAnim(ActorVisualWildlifeGround self) {
            self.m_idleIDX = -1;
            self.m_idleState.Clip = self.m_idleBaseClip;
            self.m_idleState.Time = 0f;
        }

        [Restores("Core.Visuals.ActorVisualWildlifeGround", "ResetLocoPhase")]
        public static void Ground_ResetLocoPhase(ActorVisualWildlifeGround self) => self.m_moveState.Time = 0f;

        [Restores("Core.Visuals.ActorVisualWildlifeGround", "ChooseIdleRandom")]
        public static void Ground_ChooseIdleRandom(ActorVisualWildlifeGround self) {
            if (self.m_idleIDX >= 0) self.m_idleIDX = -1;
            else if (UnityEngine.Random.value < 0.66f) self.m_idleIDX = UnityEngine.Random.Range(0, self.m_idleSpiceClips.Length);
            self.m_idleState.Time = 0f;
            self.m_idleState.Clip = self.m_idleIDX < 0 ? self.m_idleBaseClip : self.m_idleSpiceClips[self.m_idleIDX];
        }

        // =====================================================================================
        // ActorVisualWildlifeBird
        // =====================================================================================
        [Restores("Core.Visuals.ActorVisualWildlifeBird", ".cctor")]
        public static void Bird_Cctor() {
            ActorVisualWildlifeBird.s_defaultTransitionTime = 0.15f;
            ActorVisualWildlifeBird.s_flyVelThresholdSq = 0.01f;
            ActorVisualWildlifeBird.s_heightSettleEpsilon = 0.001f;
        }

        [Restores("Core.Visuals.ActorVisualWildlifeBird", "InitInternal")]
        public static void Bird_InitInternal(ActorVisualWildlifeBird self) => self.__base_InitInternal();

        // Height above the floor: the higher of the floor under the bird and the floor one velocity step ahead, plus
        // the fly state's offset, approached exponentially (three times faster when the floor rises above the bird).
        [Restores("Core.Visuals.ActorVisualWildlifeBird", "SetSampledYPos")]
        public static bool Bird_SetSampledYPos(ActorVisualWildlifeBird self, bool a_onlyUpdateIfMoved) {
            PositionModule.Component position = PositionModule.Component.Components.Get(self.Id);
            MoveableModule.Component move = MoveableModule.Component.Components.Get(self.Id);
            Vector3 worldPos = self.transform.position;
            Vector3 ahead = worldPos + move.Velocity;

            LevelData.Level level = LevelPosition.__f_m_level(ref PositionModule.Component.__f_m_levelPosition(ref position));
            GridManager gridManager = SingletonManager<GridManager>.Instance;
            GridManager.Grid grid = SingletonManager<GridManager>.Instance.m_indexToGrid[level.LevelIndex];
            float floorHere = gridManager.SampleFloorHeight(level, grid.UnityWorldToGridSpace(worldPos));

            gridManager = SingletonManager<GridManager>.Instance;
            grid = SingletonManager<GridManager>.Instance.m_indexToGrid[level.LevelIndex];
            float floorAhead = gridManager.SampleFloorHeight(level, grid.UnityWorldToGridSpace(ahead));

            float target = Mathf.Max(floorHere, floorAhead) + self.m_heightOffsetTarget;
            float height;
            if (self.m_heightInterpSpeed < 0f) {
                // A negative speed asks for a snap (set by the immediate fly state changes).
                self.m_heightInterpSpeed = -self.m_heightInterpSpeed;
                height = target;
            } else {
                float previous = self.m_prevPosHeight;
                float deltaTime = SingletonManager<TimeManager>.Instance.AppTime_LastDelta;
                if (floorHere > previous) height = Mathf.Lerp(previous, target, 1f - Mathf.Exp(-deltaTime * self.m_heightInterpSpeed * 3f));
                else height = Mathf.Lerp(previous, target, 1f - Mathf.Exp(-deltaTime * self.m_heightInterpSpeed));
            }
            self.m_prevPosHeight = height;
            self.m_heightSettled = Mathf.Abs(height - target) <= ActorVisualWildlifeBird.s_heightSettleEpsilon;

            worldPos.y = self.m_prevPosHeight;
            self.transform.position = worldPos;
            return true;
        }

        [Restores("Core.Visuals.ActorVisualWildlifeBird", "ConsumeAnimationTick")]
        public static void Bird_ConsumeAnimationTick(ActorVisualWildlifeBird self, ref AnimationModule.Component animationComponent, ref PositionModule.Component positionComponent, ref RotationModule.Component rotationComponent, ref MoveableModule.Component moveComponent) =>
            self.AnimateLocomotion(ref animationComponent, ref positionComponent, ref rotationComponent, ref moveComponent);

        [Restores("Core.Visuals.ActorVisualWildlifeBird", "InitAnims")]
        public static void Bird_InitAnims(ActorVisualWildlifeBird self, bool a_ForceReinit) {
            self.__base_InitAnims(a_ForceReinit);
            if (self.m_animancer == null) Log.Error((object)("ERROR: no Animancer on " + self.gameObject.name), (UnityEngine.Object)null);
            self.m_flyStateID = FlyState.UNDEFINED;
            self.m_heightSettled = false;
            self.m_prevPosHeight = 0f;
            self.m_heightOffsetTarget = 0f;
            self.m_heightInterpSpeed = 0f;
            self.RollNewIdle();
        }

        // Fly state -> target height offset + approach speed + locomotion layer animation.
        [Restores("Core.Visuals.ActorVisualWildlifeBird", "SetFlyState")]
        public static void Bird_SetFlyState(ActorVisualWildlifeBird self, FlyState a_flyState, bool a_immediateBlend) {
            while (true) {
                if (self.m_flyStateID == a_flyState) return;
                self.m_flyStateID = a_flyState;
                self.m_heightSettled = false;

                switch (a_flyState) {
                    case FlyState.IDLE:
                        self.m_heightInterpSpeed = 6f;
                        self.m_heightOffsetTarget = 0f;
                        if (!a_immediateBlend) {
                            self.m_locoLayer.StartFade(0f, ActorVisualWildlifeBird.s_defaultTransitionTime);
                            return;
                        }
                        self.m_locoLayer.Stop();
                        self.m_heightInterpSpeed = -self.m_heightInterpSpeed;
                        return;

                    case FlyState.FLY:
                    case FlyState.ESCAPE:
                        if (a_flyState == FlyState.FLY) {
                            self.m_heightOffsetTarget = 0.4f;
                            self.m_heightInterpSpeed = 2f;
                        } else {
                            self.m_heightOffsetTarget = 30f;
                            self.m_heightInterpSpeed = 0.1f;
                        }
                        if (!a_immediateBlend) {
                            self.m_locoLayer.Play(self.m_fly, 0.1f, FadeMode.FixedSpeed);
                            return;
                        }
                        self.m_locoLayer.Play(self.m_flyImmediate);
                        self.m_locoLayer.StartFade(1f, 0f);
                        self.m_heightInterpSpeed = -self.m_heightInterpSpeed;
                        return;

                    case FlyState.LAND:
                        if (a_immediateBlend) {
                            // Native loops back as SetFlyState(IDLE, true).
                            a_flyState = FlyState.IDLE;
                            continue;
                        }
                        self.m_heightOffsetTarget = 0f;
                        self.m_heightInterpSpeed = 6f;
                        AnimancerState landState = self.m_locoLayer.Play(self.m_land.Clip, ActorVisualWildlifeBird.s_defaultTransitionTime, FadeMode.FixedSpeed);
                        landState.Events.OnEnd += () => Bird_SetFlyState_b22_0(self);
                        return;

                    default:
                        return;
                }
            }
        }

        // End of the landing clip: fade the locomotion layer out.
        [Restores("Core.Visuals.ActorVisualWildlifeBird", "<SetFlyState>b__22_0")]
        public static void Bird_SetFlyState_b22_0(ActorVisualWildlifeBird self) =>
            self.m_locoLayer.StartFade(0f, ActorVisualWildlifeBird.s_defaultTransitionTime);

        // Picks the fly state from the wildlife AI state and the horizontal speed, and counts the idle clip down.
        [Restores("Core.Visuals.ActorVisualWildlifeBird", "AnimateLocomotion")]
        public static void Bird_AnimateLocomotion(ActorVisualWildlifeBird self, ref AnimationModule.Component animationComponent, ref PositionModule.Component positionComponent, ref RotationModule.Component rotationComponent, ref MoveableModule.Component moveComponent) {
            Vector3 velocity = moveComponent.Velocity;
            float speedSq = velocity.z * velocity.z + velocity.x * velocity.x;

            WildlifeActorModule.Component wildlife = WildlifeActorModule.Component.Components.Get(self.Id);
            if (wildlife.m_currentState == WildlifeActorModule.Component.AIState.ESCAPE) {
                self.SetFlyState(FlyState.ESCAPE, false); // approx: inlined SetFlyState (same statements as its ESCAPE case)
                self.m_transformDirtyFrames = Mathf.Max(self.m_transformDirtyFrames, 1);
                return;
            }

            if (!self.m_heightSettled) self.m_transformDirtyFrames = Mathf.Max(self.m_transformDirtyFrames, 1);

            switch (self.m_flyStateID) {
                case FlyState.UNDEFINED:
                    self.SetFlyState(ActorVisualWildlifeBird.s_flyVelThresholdSq >= speedSq ? FlyState.IDLE : FlyState.FLY, true);
                    break;
                case FlyState.IDLE:
                    if (speedSq > ActorVisualWildlifeBird.s_flyVelThresholdSq) self.SetFlyState(FlyState.FLY, false);
                    break;
                case FlyState.FLY:
                    if (ActorVisualWildlifeBird.s_flyVelThresholdSq >= speedSq) self.SetFlyState(FlyState.LAND, false);
                    break;
                case FlyState.LAND:
                    self.m_flyStateID = FlyState.IDLE;
                    break;
            }

            self.m_idleTimer -= SingletonManager<TimeManager>.Instance.AppTime_LastDelta;
            if (self.m_idleTimer <= 0f) self.RollNewIdle();
        }

        [Restores("Core.Visuals.ActorVisualWildlifeBird", "RollNewIdle")]
        public static void Bird_RollNewIdle(ActorVisualWildlifeBird self) {
            int index = UnityEngine.Random.Range(0, self.m_idles.Length);
            self.m_idleState = self.m_idleLayer.Play(self.m_idles[index], ActorVisualWildlifeBird.s_defaultTransitionTime, FadeMode.FixedSpeed);
            self.m_idleTimer = self.m_idles[index].Length - ActorVisualWildlifeBird.s_defaultTransitionTime;
        }

        // =====================================================================================
        // ActorVisualWildlifeSwarm
        // =====================================================================================
        [Restores("Core.Visuals.ActorVisualWildlifeSwarm", "InitInternal")]
        public static void Swarm_InitInternal(ActorVisualWildlifeSwarm self) { }

        // =====================================================================================
        // ActorVisualMannequin: a human body frozen halfway through a pose clip
        // =====================================================================================
        [Restores("Core.Visuals.ActorVisualMannequin", "ConsumeAnimationTick")]
        public static void Mannequin_ConsumeAnimationTick(ActorVisualMannequin self, ref AnimationModule.Component animationComponent, ref PositionModule.Component positionComponent, ref RotationModule.Component rotationComponent, ref MoveableModule.Component moveComponent) { }

        [Restores("Core.Visuals.ActorVisualMannequin", "OnActorBindInternal")]
        public static void Mannequin_OnActorBindInternal(ActorVisualMannequin self) => self.SetMannequinPose(self.Id, -1);

        [Restores("Core.Visuals.ActorVisualMannequin", "SetMannequinPose")]
        public static void Mannequin_SetMannequinPose(ActorVisualMannequin self, int a_id, int a_specificIndex) {
            AnimationClip[] poses = self.m_mannequinPoses;
            if (poses == null || poses.Length == 0)
                poses = SingletonManager<ContentLibraries>.Instance.GetLibraryNPCVisuals(0).m_iconNPCPoseClips;

            int index = Rando.SeededNext((a_id << 6) + 32) % poses.Length;
            if (a_specificIndex >= 0 && a_specificIndex < poses.Length) index = a_specificIndex;

            AnimationClip clip = poses[index];
            self.m_idleState = self.m_animancer.Play(clip);
            self.m_animancer.Playable.Evaluate(clip.length * 0.5f); // approx: inlined AnimancerPlayable.Evaluate(float) (_Graph.Evaluate)
            self.m_animancer.Playable.PauseGraph(); // approx: inlined AnimancerPlayable.PauseGraph (_IsGraphPlaying / _Graph.Stop)

            if (self.m_facialFeatures != null) self.m_facialFeatures.UpdateMaterialDependencies(self.m_headMaterialInstance);
        }

        [Restores("Core.Visuals.ActorVisualMannequin", "ReturnVisualInternal")]
        public static void Mannequin_ReturnVisualInternal(ActorVisualMannequin self) {
            self.__base_ReturnVisualInternal();
            self.m_animancer.Stop();
            if (self.m_animancer.IsPlayableInitialized) self.m_animancer.Playable.DestroyGraph();
        }

        // =====================================================================================
        // Trivial members (native bodies are empty: stripped logging and empty virtuals)
        // =====================================================================================
        [Restores("Core.Visuals.ActorVisibility", "LogIfPlayer")]
        public static void ActorVisibility_LogIfPlayer(int a_id, string a_log) { }

        [Restores("Core.Visuals.ActorVisuals", "LogIfPlayer")]
        public static void ActorVisuals_LogIfPlayer(ActorVisuals self, int a_playerId, string a_log) { }

        [Restores("Core.Visuals.FakeActorVisual", "LogMsg")]
        public static void Fake_LogMsg(string a_msg) { }

        [Restores("Core.Visuals.VisualSubModule", "OnVisualSystemTick")]
        public static void SubModule_OnVisualSystemTick(VisualSubModule self, List<int> a_visibleActors, List<int> a_createdVisibleActors, List<int> a_hiddenActors) { }

        [Restores("Core.Visuals.VisualSubModule", "OnActorDestroyed")]
        public static void SubModule_OnActorDestroyed(VisualSubModule self, int a_actorId) { }
    }
}
