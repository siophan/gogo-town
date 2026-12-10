using System;
using System.Collections.Generic;
using Animancer;
using Core.Actors;
using Core.Actors.Events;
using Core.Actors.Modules;
using Core.ContentLibrary;
using Core.Debugging;
using Core.Managers;
using Core.Managers.Common;
using Core.NPC;
using Core.Tools.Extensions;
using Core.Utils;
using Core.Visuals;
using Core.Visuals.Types;
using UnityEngine;
using AnimEventState = Core.Visuals.Types.ActorVisualAnimated.AnimEventState;
using AnimStateInfo = Core.Visuals.Types.ActorVisualAnimated.AnimStateInfo;
using RandomChanceAnimInfo = Core.Actors.ActorEventSO.RandomChanceAnimInfo;

namespace GGT.Recovery.States {
    // Game side of character animation, translated from native code: ActorVisualAnimated (Animancer layers, actor
    // event animations, props), ActorVisualHuman (idle / locomotion mixer / held item layer), the NPC animation
    // definition lookup and the AnimationModule component / ActorEventSO accessors they read.
    // Animancer members are called through the library's public API (Animancer.dll is rebuilt separately).
    // approx: native inlines several Animancer members and touches their private fields directly; the public member
    // is used here instead: LayerList indexer (Count / _Layers), AnimancerNode.Weight setter (SetWeight, TargetWeight,
    // FadeSpeed), AnimancerState.IsPlaying setter (_IsPlaying, _IsPlayingDirty, RequireUpdate, OnSetIsPlaying),
    // AnimancerEvent.Sequence.OnEnd (_EndEvent.callback), ClipTransition.Clip (_Clip), ManualMixerTransition.Animations
    // (_Animations), AnimancerLayer.SetMask and AnimancerLayer.Play(ITransition).
    public static class RestoredCharacterAnim {
        // =====================================================================================
        // ActorVisualAnimated
        // =====================================================================================
        // Layer 0 is the idle layer, layer 1 the locomotion layer (AnimancerComponent.Layers grows on index access).
        [Restores("Core.Visuals.Types.ActorVisualAnimated", "InitAnims")]
        public static void Animated_InitAnims(ActorVisualAnimated self, bool a_ForceReinit) {
            if (self.m_animancer == null) return;
            self.m_idleLayer = self.m_animancer.Layers[0];
            self.m_locoLayer = self.m_animancer.Layers[1];
        }

        [Restores("Core.Visuals.Types.ActorVisualAnimated", "SignedMax")]
        public static float Animated_SignedMax(ActorVisualAnimated self, float a, float b) => a * a > b * b ? a : b;

        [Restores("Core.Visuals.Types.ActorVisualAnimated", "GetLayer")]
        public static AnimancerLayer Animated_GetLayer(ActorVisualAnimated self, AnimLayer layer, AnimancerComponent animancer) {
            if (layer != null) return animancer.Layers[layer.Id];
            return animancer.Layers[0];
        }

        [Restores("Core.Visuals.Types.ActorVisualAnimated", "ResetIdleAnim")]
        public static void Animated_ResetIdleAnim(ActorVisualAnimated self) { }

        // Fades out the states whose actor event left the AnimationModule component, then (re)plays every event the
        // component currently holds.
        [Restores("Core.Visuals.Types.ActorVisualAnimated", "UpdateAnimState")]
        public static void Animated_UpdateAnimState(ActorVisualAnimated self, ref AnimationModule.Component animComp) {
            foreach (var pair in self.m_animStates) {
                ActorEventSO.InstanceData data = pair.Key;
                AnimStateInfo info = pair.Value;
                ActorEventSO.Instance parent = data.Parent;
                if ((animComp.heldEvent != null && animComp.heldEvent == parent) || animComp.GetAnimEventIndex(parent) >= 0) {
                    if (info.State.EffectiveWeight > 0.99f) self.ResetIdleAnim();
                    continue;
                }
                float fade = data.FadeOnComplete ? info.Instance.eventRef.TransitionTime : 0f;
                info.State.StartFade(0f, fade);
                AnimancerLayer layer = info.Layer;
                if (layer != null && layer != self.m_locoLayer && layer != self.m_idleLayer) layer.StartFade(0f, fade);
                self.m_animsToStop.Add(data);
            }

            if (self.m_animsToStop.Count > 0) {
                foreach (var data in self.m_animsToStop) {
                    if (self.m_animStates.TryGetValue(data, out var info) && info.Events != null) {
                        var events = info.Events;
                        for (int i = 0; i < events.Length; i++) {
                            events[i].Activated = false;
                            self.UpdateProps(events[i]);
                        }
                    }
                    self.m_animStates.Remove(data);
                }
                self.m_animsToStop.Clear();
                foreach (var pair in self.m_animStates) pair.Value.Replay = true;
            }

            if (animComp.animEvents != null) {
                foreach (var animEvent in animComp.animEvents) self.PlayAnim(animEvent);
            }
            if (animComp.heldEvent != null) self.PlayAnim(animComp.heldEvent);
        }

        // First call for an event instance creates its AnimancerState (and prop / random-chance bookkeeping); later
        // calls drive the state's normalized time from the event's own timer.
        [Restores("Core.Visuals.Types.ActorVisualAnimated", "PlayAnim")]
        public static void Animated_PlayAnim(ActorVisualAnimated self, ActorEventSO.Instance animEvent) {
            if (animEvent == null) return;
            ActorEventSO eventRef = animEvent.eventRef;
            if (eventRef == null) return;
            if (eventRef.Clips == null || eventRef.Clips.Length == 0) return;

            if (!self.m_animStates.TryGetValue(animEvent.Data, out AnimStateInfo stateInfo)) {
                AnimancerLayer layer = self.GetLayer(eventRef.Layer, self.m_animancer);
                layer.SetMask(eventRef.Mask != null ? eventRef.Mask : SingletonManager<VisualManager>.Instance.m_nullAnimAvatarMask);

                AnimationClip clip = null;
                if (!(animEvent.eventRef is ActorEvent_LoopingSO) && eventRef.RandomChanceClips != null && eventRef.RandomChanceClips.Length != 0) {
                    self.m_chanceAnimShuffleBagScratch.Clear();
                    var chanceClips = eventRef.RandomChanceClips;
                    for (int i = 0; i < chanceClips.Length; i++) {
                        RandomChanceAnimInfo chance = chanceClips[i];
                        if (chance.Clips != null && chance.Clips.Length != 0) self.m_chanceAnimShuffleBagScratch.AddEntry(chance, chance.Chance);
                    }
                    var main = new RandomChanceAnimInfo { Chance = 1f, Clips = eventRef.Clips, Layer = eventRef.Layer };
                    if (main.Clips != null && main.Clips.Length != 0) self.m_chanceAnimShuffleBagScratch.AddEntry(main, 1f);
                    if (self.m_chanceAnimShuffleBagScratch.GetCount() > 0) clip = self.m_chanceAnimShuffleBagScratch.GetRandom().Clips.Random();
                }
                if (clip == null) clip = eventRef.Clips.Random();
                if (clip == null) {
                    Debug.LogError("Null Clip on " + self.gameObject.GetFullName() + " via " + (eventRef != null ? eventRef.m_threadSafeName : "Null Anim"));
                    return;
                }

                AnimancerState state = layer.Play(clip, eventRef.TransitionTime, FadeMode.FixedSpeed);

                AnimEventState[] eventStates = null;
                if (eventRef.AnimEvents != null && eventRef.AnimEvents.Length != 0) {
                    eventStates = new AnimEventState[eventRef.AnimEvents.Length];
                    for (int i = 0; i < eventRef.AnimEvents.Length; i++) eventStates[i] = new AnimEventState { animEvent = eventRef.AnimEvents[i] };
                }

                Rando.ShuffleBag<RandomChanceAnimInfo> chanceBag = null;
                if (eventRef.RandomChanceClips != null && eventRef.RandomChanceClips.Length != 0) {
                    chanceBag = new Rando.ShuffleBag<RandomChanceAnimInfo>();
                    float total = 0f;
                    var chanceClips = eventRef.RandomChanceClips;
                    for (int i = 0; i < chanceClips.Length; i++) {
                        RandomChanceAnimInfo chance = chanceClips[i];
                        if (chance.Clips == null || chance.Clips.Length == 0) continue;
                        chanceBag.AddEntry(chance, chance.Chance);
                        total += chance.Chance;
                    }
                    if (total < 1f) chanceBag.AddEntry(default, 1f - total);
                }

                animEvent.Data.AnimLength = clip.length;
                self.m_animStates[animEvent.Data] = new AnimStateInfo {
                    Layer = layer,
                    State = state,
                    Events = eventStates,
                    Clip = clip,
                    RandomChanceAnimShuffleBag = chanceBag,
                    ActorId = self.Id,
                    Instance = animEvent,
                };
                return;
            }

            float normalizedTime = animEvent.Data.GetNormalizedTime(stateInfo.Clip.length);
            float previousNormalizedTime = stateInfo.State.NormalizedTime;
            if (stateInfo.Replay) {
                stateInfo.State = stateInfo.Layer.Play(stateInfo.Clip, eventRef.TransitionTime, FadeMode.FixedSpeed);
                stateInfo.Replay = false;
            }
            stateInfo.State.NormalizedTime = normalizedTime;

            // A looping clip wrapped around: roll for one of the random-chance clips and return to the main clips
            // when it ends.
            // approx: native captures animEvent / eventRef / stateInfo in the compiler-generated closure class
            // <>c__DisplayClass29_0 and its <PlayAnim>b__0 method; that class cannot be named from C#, so the same
            // body is a C# lambda here and the native closure type stays an unused placeholder.
            if (stateInfo.RandomChanceAnimShuffleBag != null && stateInfo.State.Clip.isLooping && previousNormalizedTime % 1f > normalizedTime % 1f) {
                RandomChanceAnimInfo pick = stateInfo.RandomChanceAnimShuffleBag.GetRandom();
                if (pick.Clips != null && pick.Clips.Length != 0) {
                    AnimationClip chanceClip = pick.Clips.Random();
                    AnimancerLayer chanceLayer = null;
                    if (pick.Layer != null) chanceLayer = self.GetLayer(pick.Layer, self.m_animancer);
                    if (chanceLayer == null) chanceLayer = stateInfo.Layer;
                    AnimancerState chanceState = chanceLayer.Play(chanceClip, ActorEventSO.DefaultTransitionTime, FadeMode.FixedSpeed);
                    chanceState.Events.OnEnd += () => {
                        if (!AnimationModule.Component.Components.TryGet(stateInfo.ActorId, out var component)) return;
                        if (!((component.heldEvent != null && component.heldEvent == animEvent) || component.GetAnimEventIndex(animEvent) >= 0)) return;
                        if (eventRef.Clips == null || eventRef.Clips.Length == 0) return;
                        stateInfo.Layer.Play(eventRef.Clips.Random(), ActorEventSO.DefaultTransitionTime, FadeMode.FixedSpeed);
                    };
                }
            }

            if (stateInfo.Events == null) return;
            var states = stateInfo.Events;
            for (int i = 0; i < states.Length; i++) {
                AnimEventState eventState = states[i];
                bool wasActive = eventState.Activated;
                bool active;
                if (eventState.animEvent.EventType == ActorEventSO.EventInfoType.MIN_MAX_TIMELINE)
                    active = normalizedTime >= eventState.animEvent.MinNormalizedTime && eventState.animEvent.MaxNormalizedTime >= normalizedTime;
                else
                    active = eventState.animEvent.EventType == ActorEventSO.EventInfoType.ALWAYS;
                eventState.Activated = active;
                if (wasActive != active) self.UpdateProps(eventState);
            }
        }

        // Shows / hides the prop named by an anim event (instantiated under its attach transform on first use).
        [Restores("Core.Visuals.Types.ActorVisualAnimated", "UpdateProps")]
        public static void Animated_UpdateProps(ActorVisualAnimated self, AnimEventState eventState) {
            string name = eventState.animEvent.Name;
            ActorVisualAnimated.PropInfo prop = null;
            var props = self.Props;
            for (int i = 0; i < props.Length; i++) {
                if (props[i].Name == name) { prop = props[i]; break; }
            }
            if (prop == null) return;

            if (!eventState.Activated) {
                if (prop.Instance != null) prop.Instance.SetActive(false);
                return;
            }
            if (prop.Instance != null) {
                prop.Instance.SetActive(true);
                return;
            }
            prop.Instance = UnityEngine.Object.Instantiate(prop.Prefab, prop.AttachT);
            Transform propTransform = prop.Instance.transform;
            propTransform.localPosition = Vector3.zero;
            propTransform.localRotation = Quaternion.identity;
        }

        // =====================================================================================
        // ActorVisualHuman: layers, idle, locomotion
        // =====================================================================================
        [Restores("Core.Visuals.ActorVisualHuman", "InitAnims")]
        public static void Human_InitAnims(ActorVisualHuman self, bool a_ForceReinit) {
            self.__base_InitAnims(a_ForceReinit);

            if (self.m_idleLayer != null) {
                if (a_ForceReinit && self.m_idleLayer.IsAnyStatePlaying()) {
                    AnimationClip clip = self.m_idleLayer.CurrentState.Clip;
                    float time = self.m_idleLayer.CurrentState.Time;
                    self.m_idleLayer.CurrentState.Destroy();
                    self.m_idleState = self.m_idleLayer.Play(self.m_idleTransition, 0f, FadeMode.FixedSpeed);
                    self.m_idleState.Clip = clip;
                    self.m_idleState.Time = time;
                } else {
                    self.m_idleState = self.m_idleLayer.Play(self.m_idleTransition);
                }
                self.m_idleState.Events.OnEnd = self.ChooseIdleRandom;
            }

            if (self.m_locoLayer != null) {
                if (a_ForceReinit && self.m_locoLayer.IsAnyStatePlaying()) {
                    float time = self.m_locoLayer.CurrentState.Time;
                    self.m_locoLayer.CurrentState.Destroy();
                    self.m_moveState = (MixerState<Vector2>)self.m_locoLayer.Play(self.m_moveTransition, 0f, FadeMode.FixedSpeed);
                    self.m_moveState.Time = time;
                } else {
                    self.m_moveState = (MixerState<Vector2>)self.m_locoLayer.Play(self.m_moveTransition);
                }
            }

            if (self.m_heldItemLayer != null) {
                self.m_heldItemLayerAnimancer = self.m_animancer.Layers[self.m_heldItemLayer.Id];
                self.m_heldItemLayerAnimancer.SetMask(self.m_heldItemMask);
                self.m_heldItemState = self.m_heldItemLayerAnimancer.Play(self.m_heldItemTransition);
            }
        }

        [Restores("Core.Visuals.ActorVisualHuman", "ConsumeAnimationTick")]
        public static void Human_ConsumeAnimationTick(ActorVisualHuman self, ref AnimationModule.Component animationComponent, ref PositionModule.Component positionComponent, ref RotationModule.Component rotationComponent, ref MoveableModule.Component moveComponent) {
            self.AnimateLocomotion(ref rotationComponent, ref moveComponent);
            if (self.m_facialFeatures != null)
                self.m_facialFeatures.TickExpressions(SingletonManager<TimeManager>.Instance.AppTime_LastDelta);
        }

        // Feeds the 2D locomotion mixer with the actor's velocity in visual-local space (x = strafe or turn rate,
        // y = forward), normalised by the actor's top speed, and cross-fades the locomotion layer over the idle layer.
        [Restores("Core.Visuals.ActorVisualHuman", "AnimateLocomotion")]
        public static void Human_AnimateLocomotion(ActorVisualHuman self, ref RotationModule.Component rotationComponent, ref MoveableModule.Component moveComponent) {
            Vector3 velocity = moveComponent.Velocity;
            Transform visualTransform = self.transform;
            MoveableModule source = moveComponent.Source;
            float topSpeed = Mathf.Min(source.Acceleration / source.DecaySpeed, source.MaxVelocity);
            Vector3 localVelocity = visualTransform.InverseTransformDirection(velocity / topSpeed);
            self.SetFootPuffActive(velocity.sqrMagnitude > 0.001f);

            // Native feeds radians into Mathf.DeltaAngle (a degrees helper); kept as is.
            Vector3 previousForward = self.m_prevRot * Vector3.forward;
            float previousAngle = Mathf.Atan2(previousForward.x, previousForward.z);
            Vector3 forward = rotationComponent.Rotation * Vector3.forward;
            float angle = Mathf.Atan2(forward.x, forward.z);
            float turn = -(Mathf.DeltaAngle(angle, previousAngle) * ActorVisualHuman.s_turnRadiansToVelocity);
            float strafe = Mathf.Clamp(self.SignedMax(localVelocity.x, turn), -1f, 1f);

            float deltaTime = SingletonManager<TimeManager>.Instance.AppTime_LastDelta;
            self.m_smoothVelocity = Vector3.Lerp(self.m_smoothVelocity, new Vector3(strafe, localVelocity.y, localVelocity.z), 1f - Mathf.Exp(-deltaTime * self.m_VelocitySmoothing));
            self.m_moveState.Parameter = new Vector2(self.m_smoothVelocity.x, self.m_smoothVelocity.z);

            self.m_locoLayer.Weight = Mathf.Clamp01(self.m_smoothVelocity.magnitude / self.m_idleWeight);
            if (self.m_locoLayer.Weight > 0.99f && self.m_idleIDX >= 0) self.ResetIdleAnim();
            else if (self.m_locoLayer.Weight < 0.01f) self.m_moveState.Time = 0f;

            if (self.m_moveState != null) self.m_moveState.IsPlaying = self.m_locoLayer.Weight > 0.001f;
            if (self.m_idleState != null) self.m_idleState.IsPlaying = self.m_locoLayer.Weight < 0.99f;

            self.m_prevRot = rotationComponent.Rotation;
            self.UpdateHeldItemAnim();
        }

        // Held item layer weight follows "a visible actor is held in a child HoldModule".
        [Restores("Core.Visuals.ActorVisualHuman", "UpdateHeldItemAnim")]
        public static void Human_UpdateHeldItemAnim(ActorVisualHuman self) {
            if (self.m_heldItemLayerAnimancer == null) return;
            self.m_heldItemWeightTarget = 0f;
            if (HoldModule.Component.Components.TryGetInChildren(self.Id, out HoldModule.Component hold, out int _))
                self.m_heldItemWeightTarget = hold.HasVisibleHeldActor ? 1f : 0f;

            float deltaTime = SingletonManager<TimeManager>.Instance.AppTime_LastDelta;
            self.m_heldItemWeight = Mathf.Clamp01(Mathf.MoveTowards(self.m_heldItemWeight, self.m_heldItemWeightTarget, self.m_heldItemWeightSmoothing * deltaTime));
            self.m_heldItemLayerAnimancer.Weight = self.m_heldItemWeight;
            if (self.m_heldItemState != null)
                self.m_heldItemState.IsPlaying = self.m_heldItemWeightTarget > 0f || self.m_heldItemWeight > 0.001f;
        }

        [Restores("Core.Visuals.ActorVisualHuman", "ResetLocoPhase")]
        public static void Human_ResetLocoPhase(ActorVisualHuman self) => self.m_moveState.Time = 0f;

        [Restores("Core.Visuals.ActorVisualHuman", "ResetIdleAnim")]
        public static void Human_ResetIdleAnim(ActorVisualHuman self) {
            self.m_idleIDX = -1;
            self.m_idleState.Clip = self.m_idleBaseClip;
            self.m_idleState.Time = 0f;
        }

        // End event of the idle state: the clip swap is deferred to DoUpdate (already restored), which inlines
        // ChooseIdleRandomInternal.
        [Restores("Core.Visuals.ActorVisualHuman", "ChooseIdleRandom")]
        public static void Human_ChooseIdleRandom(ActorVisualHuman self) => self.m_updateIdleRandom = true;

        [Restores("Core.Visuals.ActorVisualHuman", "ChooseIdleRandomInternal")]
        public static void Human_ChooseIdleRandomInternal(ActorVisualHuman self) {
            if (self.m_idleIDX >= 0) self.m_idleIDX = -1;
            else if (UnityEngine.Random.value < 0.66f) self.m_idleIDX = UnityEngine.Random.Range(0, self.m_idleSpiceClips.Length);
            self.m_idleState.Time = 0f;
            self.m_idleState.Clip = self.m_idleIDX < 0 ? self.m_idleBaseClip : self.m_idleSpiceClips[self.m_idleIDX];
        }

        // Writes the clips picked from the NPC's animation definition stack into the serialized transitions (idle
        // clip + the nine locomotion mixer children), then rebuilds the Animancer states.
        [Restores("Core.Visuals.ActorVisualHuman", "RegenAnimations")]
        public static void Human_RegenAnimations(ActorVisualHuman self, int a_persistentSeed, List<NPCAnimationDefinitionSO> a_animationStack) {
            NPCAnimationDefinitionSO fallback = SingletonManager<ContentLibraries>.Instance.GetLibraryNPCVisuals(a_persistentSeed).m_defaultNPCAnimDef;
            NPCAnimationDefinitionSO[] stack = a_animationStack == null ? Array.Empty<NPCAnimationDefinitionSO>() : a_animationStack.ToArray();

            if (self.m_idleTransition is ClipTransition idleTransition) {
                self.m_idleBaseClip = NPCAnimationDefinitionSO.GetAnimAsset(NPCAnimDefTypes.Idle, a_persistentSeed, fallback, stack);
                self.m_idleSpiceClips = NPCAnimationDefinitionSO.GetAnimAssetIdleSpice(a_persistentSeed, fallback, stack);
                idleTransition.Clip = self.m_idleBaseClip;
            }

            // Native dereferences the cast result without a check: a missing / different move transition throws here.
            var moveTransition = self.m_moveTransition as MixerTransition2D;
            moveTransition.Animations[0] = NPCAnimationDefinitionSO.GetAnimAsset(NPCAnimDefTypes.ShuffleF, a_persistentSeed, fallback, stack);
            moveTransition.Animations[1] = NPCAnimationDefinitionSO.GetAnimAsset(NPCAnimDefTypes.ShuffleL, a_persistentSeed, fallback, stack);
            moveTransition.Animations[2] = NPCAnimationDefinitionSO.GetAnimAsset(NPCAnimDefTypes.ShuffleR, a_persistentSeed, fallback, stack);
            moveTransition.Animations[3] = NPCAnimationDefinitionSO.GetAnimAsset(NPCAnimDefTypes.WalkF, a_persistentSeed, fallback, stack);
            moveTransition.Animations[4] = NPCAnimationDefinitionSO.GetAnimAsset(NPCAnimDefTypes.WalkL, a_persistentSeed, fallback, stack);
            moveTransition.Animations[5] = NPCAnimationDefinitionSO.GetAnimAsset(NPCAnimDefTypes.WalkR, a_persistentSeed, fallback, stack);
            moveTransition.Animations[6] = NPCAnimationDefinitionSO.GetAnimAsset(NPCAnimDefTypes.RunF, a_persistentSeed, fallback, stack);
            moveTransition.Animations[7] = NPCAnimationDefinitionSO.GetAnimAsset(NPCAnimDefTypes.RunL, a_persistentSeed, fallback, stack);
            moveTransition.Animations[8] = NPCAnimationDefinitionSO.GetAnimAsset(NPCAnimDefTypes.RunR, a_persistentSeed, fallback, stack);

            self.InitAnims(true);
        }

        [Restores("Core.Visuals.ActorVisualHuman", "SetFootPuffActive")]
        public static void Human_SetFootPuffActive(ActorVisualHuman self, bool a_footPuffActive) {
            if (a_footPuffActive) {
                if (!self.m_footPuffParticles.isPlaying) self.m_footPuffParticles.Play(true);
            } else if (self.m_footPuffParticles.isPlaying) {
                self.m_footPuffParticles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
        }

        // =====================================================================================
        // NPCAnimationDefinitionSO: clip lookup through the definition stack (last entry wins), then the fallback
        // =====================================================================================
        [Restores("Core.NPC.NPCAnimationDefinitionSO", "GetAnimAsset")]
        public static AnimationClip AnimDef_GetAnimAsset(NPCAnimDefTypes a_assetDef, int a_seed, NPCAnimationDefinitionSO a_fallbackDef, NPCAnimationDefinitionSO[] a_primaryDefMembers) {
            if (a_primaryDefMembers != null) {
                for (int i = a_primaryDefMembers.Length - 1; i >= 0; i--)
                    if (a_primaryDefMembers[i].GetAnimAsset(a_assetDef, a_seed, out AnimationClip clip)) return clip;
            }
            return a_fallbackDef.GetAnimAsset(a_assetDef, a_seed, out AnimationClip fallbackClip) ? fallbackClip : null;
        }

        [Restores("Core.NPC.NPCAnimationDefinitionSO", "GetAnimAssetIdleSpice")]
        public static AnimationClip[] AnimDef_GetAnimAssetIdleSpice(int a_seed, NPCAnimationDefinitionSO a_fallbackDef, NPCAnimationDefinitionSO[] a_primaryDefMembers) {
            if (a_primaryDefMembers != null) {
                for (int i = a_primaryDefMembers.Length - 1; i >= 0; i--)
                    if (a_primaryDefMembers[i].GetAnimAssetIdleSpice(a_seed, out AnimationClip[] clips)) return clips;
            }
            return a_fallbackDef.GetAnimAssetIdleSpice(a_seed, out AnimationClip[] fallbackClips) ? fallbackClips : null;
        }

        [Restores("Core.NPC.NPCAnimationDefinitionSO", "GetAnimAssetIdleSpice")]
        public static bool AnimDef_GetAnimAssetIdleSpice(NPCAnimationDefinitionSO self, int a_seed, out AnimationClip[] a_result) {
            a_result = self.m_locoIdleSpice;
            return a_result != null && a_result.Length > 0;
        }

        [Restores("Core.NPC.NPCAnimationDefinitionSO", "GetAnimAsset")]
        public static bool AnimDef_GetAnimAsset(NPCAnimationDefinitionSO self, NPCAnimDefTypes a_assetDef, int a_seed, out AnimationClip a_result) {
            switch (a_assetDef) {
                case NPCAnimDefTypes.Idle: a_result = self.m_locoIdle; break;
                case NPCAnimDefTypes.WalkF: a_result = self.m_locoWalkForward; break;
                case NPCAnimDefTypes.WalkL: a_result = self.m_locoWalkLeft; break;
                case NPCAnimDefTypes.WalkR: a_result = self.m_locoWalkRight; break;
                case NPCAnimDefTypes.ShuffleF: a_result = self.m_locoShuffleForward; break;
                case NPCAnimDefTypes.ShuffleL: a_result = self.m_locoShuffleLeft; break;
                case NPCAnimDefTypes.ShuffleR: a_result = self.m_locoShuffleRight; break;
                case NPCAnimDefTypes.RunF: a_result = self.m_locoRunForward; break;
                case NPCAnimDefTypes.RunL: a_result = self.m_locoRunLeft; break;
                case NPCAnimDefTypes.RunR: a_result = self.m_locoRunRight; break;
                default:
                    Log.Error("Error: undefined type = " + a_assetDef.ToString(), null);
                    a_result = null;
                    return false;
            }
            return a_result != null;
        }

        [Restores("Core.NPC.NPCAnimationDefinitionSO", "PickRandomAsset")]
        public static bool AnimDef_PickRandomAsset(NPCAnimationDefinitionSO self, AnimationClip[] a_gameObjectArrayRef, int a_randomSeed, out AnimationClip a_result) {
            if (a_gameObjectArrayRef == null || a_gameObjectArrayRef.Length == 0) {
                a_result = null;
                return false;
            }
            a_result = a_gameObjectArrayRef[Rando.SeededNext(a_gameObjectArrayRef.Length, a_randomSeed)];
            return true;
        }

        // =====================================================================================
        // AnimationModule.Component: the actor's running animation events
        // =====================================================================================
        // Same instance, or another instance of the same event asset.
        [Restores("Core.Actors.Modules.AnimationModule/Component", "GetAnimEventIndex")]
        public static int Animation_Component_GetAnimEventIndex(ref AnimationModule.Component self, ActorEventSO.Instance animInstance) {
            if (self.animEvents == null) return -1;
            for (int i = 0; i < self.animEvents.Count; i++) {
                ActorEventSO.Instance current = self.animEvents[i];
                if (current == animInstance) return i;
                if (current.eventRef.GUID == animInstance.eventRef.GUID) return i;
            }
            return -1;
        }

        [Restores("Core.Actors.Modules.AnimationModule/Component", "ContainsAnimEvent")]
        public static bool Animation_Component_ContainsAnimEvent(ref AnimationModule.Component self, ActorEventSO.Instance animInstance) {
            if (self.heldEvent != null && self.heldEvent == animInstance) return true;
            return self.GetAnimEventIndex(animInstance) >= 0;
        }

        [Restores("Core.Actors.Modules.AnimationModule/Component", "StartAnimation")]
        public static void Animation_Component_StartAnimation(ref AnimationModule.Component self, ActorEventSO.Instance animInstance) {
            if (self.ContainsAnimEvent(animInstance)) return;
            if (self.heldEvent != null) self.heldEvent = null;
            self.animEvents.Add(animInstance);
        }

        // A "held" event stays as the component's heldEvent (its last pose keeps playing) after it is removed.
        [Restores("Core.Actors.Modules.AnimationModule/Component", "EndAnimation")]
        public static void Animation_Component_EndAnimation(ref AnimationModule.Component self, ActorEventSO.Instance animInstance) {
            int index = self.GetAnimEventIndex(animInstance);
            if (index < 0) return;
            ActorEventSO.Instance current = self.animEvents[index];
            if (current.eventRef.IsHeld) self.heldEvent = current;
            self.animEvents.RemoveAt(index);
        }

        // =====================================================================================
        // ActorEventSO and its instance / instance data accessors
        // =====================================================================================
        [Restores("Core.Actors.ActorEventSO", ".cctor")]
        public static void ActorEvent_Cctor() => ActorEventSO.DefaultTransitionTime = 0.25f;

        [Restores("Core.Actors.ActorEventSO", "get_TransitionTime")]
        public static float ActorEvent_TransitionTime(ActorEventSO self) => self.OverrideTransitionTime.GetOrElse(ActorEventSO.DefaultTransitionTime);

        [Restores("Core.Actors.ActorEventSO/Instance", "get_eventRef")]
        public static ActorEventSO ActorEvent_Instance_eventRef(ActorEventSO.Instance self) => (ActorEventSO)Core.Common.SOInstance.__f_m_source(self);

        [Restores("Core.Actors.ActorEventSO/Instance", "get_Data")]
        public static ActorEventSO.InstanceData ActorEvent_Instance_Data(ActorEventSO.Instance self) => Core.Common.SOInstance.__f_m_data(self) as ActorEventSO.InstanceData;

        [Restores("Core.Actors.ActorEventSO/InstanceData", "get_Parent")]
        public static ActorEventSO.Instance ActorEvent_InstanceData_Parent(ActorEventSO.InstanceData self) => (ActorEventSO.Instance)self.Instance;

        // Placeholder constructors chain to SOInstanceData(null): redo the base constructor's only assignment.
        [Restores("Core.Actors.ActorEventSO/InstanceData", ".ctor")]
        public static void ActorEvent_InstanceData_Ctor(ActorEventSO.InstanceData self, Core.Common.SOInstance a_instance) =>
            Core.Common.SOInstanceData.__bf_Instance(self) = a_instance;

        [Restores("Core.Common.SOInstance", "get_Source")]
        public static Core.Common.InstantiableScriptableObject SOInstance_Source(Core.Common.SOInstance self) => Core.Common.SOInstance.__f_m_source(self);

        [Restores("Core.Common.SOInstance", "Create")]
        public static void SOInstance_Create(Core.Common.SOInstance self, Core.Common.InstantiableScriptableObject a_source, Core.Common.SOInstanceData a_data) {
            Core.Common.SOInstance.__f_m_source(self) = a_source;
            Core.Common.SOInstance.__f_m_data(self) = a_data;
        }

        [Restores("Core.Common.SOInstanceData", ".ctor")]
        public static void SOInstanceData_Ctor(Core.Common.SOInstanceData self, Core.Common.SOInstance a_instance) =>
            Core.Common.SOInstanceData.__bf_Instance(self) = a_instance;
    }
}
