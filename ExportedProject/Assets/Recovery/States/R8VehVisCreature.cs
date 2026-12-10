using System;
using Animancer;
using Core.Actors.Modules;
using Core.Debugging;
using Core.Managers;
using Core.Managers.Common;
using Core.Visuals.Types;
using UnityEngine;
using MoveC = Core.Actors.Modules.MoveableModule.Component;

namespace GGT.Recovery.States {
    // ActorVisual_VehicleCreature (ridden creature: idle layer 0 + locomotion mixer layer 1, weights driven by the smoothed
    // speed ratio). Translated from the objdis output of Core.Visuals.Types.ActorVisual_VehicleCreature.
    public static class R8VehVisCreature {
        const string C = "Core.Visuals.Types.ActorVisual_VehicleCreature";

        [Restores(C, ".ctor")]
        public static void Ctor(ActorVisual_VehicleCreature self) {
            self.m_VelocitySmoothing = 8f;
            self.m_ApplyVelocitySpeedToAnims = true;
            self.m_idleWeight = 0.1f;
            self.m_idleIDX = -1;
        }

        [Restores(C, "SetActorBindInternal")]
        public static void SetActorBindInternal(ActorVisual_VehicleCreature self, bool a_isFreshlyCreated) {
            self.__base_SetActorBindInternal(a_isFreshlyCreated);
            self.InitAnims(false);
        }

        // Native inlines AnimancerComponent.Layers[i], AnimancerLayer.Play(ITransition) and AnimancerState.Events.OnEnd.
        [Restores(C, "InitAnims")]
        public static void InitAnims(ActorVisual_VehicleCreature self, bool a_ForceReinit) {
            if (self.m_animancer == null)
                Log.Error((object)("ERROR: no Animancer on " + self.gameObject.name), null);
            self.m_idleLayer = self.m_animancer.Layers[0];
            self.m_locoLayer = self.m_animancer.Layers[1];
            if (self.m_idleLayer != null) {
                if (a_ForceReinit && self.m_idleLayer.IsAnyStatePlaying()) self.m_idleLayer.CurrentState.Destroy();
                ITransition idle = self.m_idleUnoccupiedTransitions[0];
                self.m_idleState = self.m_idleLayer.Play(idle, idle.FadeDuration, idle.FadeMode);
                self.m_idleState.Events.OnEnd = new Action(self.ChooseIdleRandom);
            }
            if (self.m_locoLayer != null) {
                if (a_ForceReinit && self.m_locoLayer.IsAnyStatePlaying()) self.m_locoLayer.CurrentState.Destroy();
                ITransition move = self.m_moveTransition;
                self.m_moveState = (MixerState<float>)self.m_locoLayer.Play(move, move.FadeDuration, move.FadeMode);
            }
        }

        [Restores(C, "ReturnVisualInternal")]
        public static void ReturnVisualInternal(ActorVisual_VehicleCreature self) {
            self.__base_ReturnVisualInternal();
            self.m_locoLayer = null;
            self.m_idleLayer = null;
        }

        // Native inlines AnimancerNode.Weight's setter and ResetLocoPhase.
        [Restores(C, "UpdatePositionInternal")]
        public static void UpdatePositionInternal(ActorVisual_VehicleCreature self) {
            self.__base_UpdatePositionInternal();
            float speedRatio = 0f;
            if (MoveC.Components.TryGet(self.Id, out MoveC moveC)) {
                speedRatio = moveC.Velocity.magnitude;
                MoveableModule src = moveC.Source;
                speedRatio /= Mathf.Min(src.MaxVelocity, src.Acceleration / src.DecaySpeed);
            }
            float previous = self.m_smoothVelocity;
            float t = Mathf.Clamp01(1f - Mathf.Exp(-TimeManager.Instance.AppTime_LastDelta * self.m_VelocitySmoothing));
            float smooth = (speedRatio - previous) * t + previous;
            self.m_smoothVelocity = smooth;
            self.m_moveState.Parameter = self.m_ApplyVelocitySpeedToAnims ? smooth : 1f;
            self.m_locoLayer.Weight = Mathf.Clamp01(self.m_smoothVelocity / self.m_idleWeight);
            if (self.m_locoLayer.Weight > 0.99f) self.ResetIdleAnim();
            else if (self.m_locoLayer.Weight < 0.01f) self.m_moveState.Time = 0f;
            if (self.m_smoothVelocity > 0.001f)
                self.m_transformDirtyFrames = Math.Max(self.m_transformDirtyFrames, 1); // ActorVisual.SetDirty(1) inlined
        }

        [Restores(C, "ResetIdleAnim")]
        public static void ResetIdleAnim(ActorVisual_VehicleCreature self) {
            self.m_idleIDX = -1;
            ITransition[] transitions = self.m_prevDriving ? self.m_idleDrivingTransitions : self.m_idleUnoccupiedTransitions;
            ITransition idle = transitions[0];
            self.m_idleState = self.m_idleLayer.Play(idle, idle.FadeDuration, idle.FadeMode);
            self.m_idleState.Events.OnEnd = new Action(self.ChooseIdleRandom);
        }

        [Restores(C, "ResetLocoPhase")]
        public static void ResetLocoPhase(ActorVisual_VehicleCreature self) {
            self.m_moveState.Time = 0f;
        }

        // Alternates between the base idle (index -1 -> element 0) and, with 66% chance, a random idle variant.
        [Restores(C, "ChooseIdleRandom")]
        public static void ChooseIdleRandom(ActorVisual_VehicleCreature self) {
            ITransition[] transitions = self.m_prevDriving ? self.m_idleDrivingTransitions : self.m_idleUnoccupiedTransitions;
            if (self.m_idleIDX >= 0) self.m_idleIDX = -1;
            else if (UnityEngine.Random.value < 0.66f) self.m_idleIDX = UnityEngine.Random.Range(0, transitions.Length);
            ITransition idle = self.m_idleIDX < 0 ? transitions[0] : transitions[self.m_idleIDX];
            self.m_idleState = self.m_idleLayer.Play(idle, idle.FadeDuration, idle.FadeMode);
            self.m_idleState.Events.OnEnd = new Action(self.ChooseIdleRandom);
        }
    }
}
