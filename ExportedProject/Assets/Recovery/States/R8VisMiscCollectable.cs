using System;
using Core.Actors.Modules;
using Core.Audio;
using Core.Managers;
using Core.Managers.Common;
using Core.Networking;
using Core.Sim.Systems;
using Core.Utils;
using Core.Visuals.Types;
using UnityEngine;

namespace GGT.Recovery.States {
    // ActorVisual_Collectable: a floating collectable (hover bob + orbit spin scaled by an attract alpha that fades out
    // while the actor is being fluxed), its ambient particle loop, and the collect burst + sound played when
    // OnCollected fires for this actor. Translated from ActorVisual_Collectable.txt (+ objdis for the float math).
    public static class R8VisMiscCollectable {
        const string VC = "Core.Visuals.Types.ActorVisual_Collectable";

        [Restores(VC, ".ctor")]
        public static void Ctor(ActorVisual_Collectable self) {
            self.m_orbitSpeed = 50f;
            self.m_hoverSpeed = 0.333f;
            self.m_hoverOffset = 0.25f;
            self.m_hoverDistance = 0.05f;
        }

        [Restores(VC, ".cctor")]
        public static void Cctor() {
            ActorVisual_Collectable.OnCollected = new NetworkCallback<int>((NetworkMessage.MessageType)114, NetworkSerializers.Int);
        }

        // Native does not call base.OnActorBindInternal.
        [Restores(VC, "OnActorBindInternal")]
        public static void OnActorBindInternal(ActorVisual_Collectable self) {
            self.m_rSeed = UnityEngine.Random.value * Mathf.PI * 2f;
            self.m_rotation = UnityEngine.Random.value * 360f;
            if (!self.HasFlux()) {
                self.m_attractAlpha = 1f;
                self.BeginAmbientFX();
            } else {
                self.m_attractAlpha = 0f;
            }
            ActorVisual_Collectable.OnCollected.AddListener(new Action<int>(self.EVENT_OnTriggerCollect));
        }

        [Restores(VC, "HasFlux")]
        public static bool HasFlux(ActorVisual_Collectable self) => FluxModule.Component.Components.Has(self.Id);

        // Native does not call base.ReturnVisualInternal; it inlines RemoveAmbientFX.
        [Restores(VC, "ReturnVisualInternal")]
        public static void ReturnVisualInternal(ActorVisual_Collectable self) {
            ActorVisual_Collectable.OnCollected.RemoveListener(new Action<int>(self.EVENT_OnTriggerCollect));
            if (self.m_ambientFX == null) return;
            self.m_ambientFX.ReturnToPool(true);
            self.m_ambientFX = null;
        }

        [Restores(VC, "EVENT_OnTriggerCollect")]
        public static void EVENT_OnTriggerCollect(ActorVisual_Collectable self, int a_obj) {
            if (self.Id == a_obj) self.PlayCollectFX();
        }

        [Restores(VC, "BeginAmbientFX")]
        public static void BeginAmbientFX(ActorVisual_Collectable self) {
            if (self.m_ambientFX != null) return;
            self.m_ambientFX = GenericPooling.GetParticleObjectFromPool(self.m_ambientFXPrefab, self.transform, false);
        }

        [Restores(VC, "RemoveAmbientFX")]
        public static void RemoveAmbientFX(ActorVisual_Collectable self) {
            if (self.m_ambientFX == null) return;
            self.m_ambientFX.ReturnToPool(true);
            self.m_ambientFX = null;
        }

        // Native inlines base.DoUpdate (PreUpdateInternal, SyncTransformWithMode, PostUpdateInternal) and Mathf.Clamp01.
        [Restores(VC, "DoUpdate")]
        public static void DoUpdate(ActorVisual_Collectable self) {
            self.__base_DoUpdate();
            bool hasFlux = self.HasFlux();
            float alpha = self.m_attractAlpha;
            float target = (hasFlux ? -4f : 1.5f) * SingletonManager<TimeManager>.Instance.AppTime_LastDelta + alpha;
            if (0f > target) target = 0f;
            else if (target > 1f) target = 1f;
            self.m_attractAlpha = target;
            float wave = Mathf.Sin(SingletonManager<TimeManager>.Instance.AppTime_Last * self.m_hoverSpeed + self.m_rSeed);
            float height = (wave * 0.5f + 0.5f) * self.m_hoverDistance + self.m_hoverOffset;
            self.m_hoverTransform.localPosition = Vector3.up * height * self.m_attractAlpha;
            float rotation = self.m_rotation;
            float orbit = self.m_orbitSpeed * SingletonManager<TimeManager>.Instance.AppTime_LastDelta * self.m_attractAlpha + rotation;
            self.m_rotation = orbit;
            self.m_orbitTransform.localRotation = Quaternion.Euler(0f, orbit, 0f);
            if (!hasFlux) self.BeginAmbientFX();
        }

        [Restores(VC, "PlayCollectFX")]
        public static void PlayCollectFX(ActorVisual_Collectable self) {
            GenericPooling.GetParticleObjectFromPool(self.m_collectFXPrefab, self.m_hoverTransform.position, Quaternion.identity, true, 1);
            AudioManager audio = SingletonManager<AudioManager>.Instance;
            audio.PlaySoundPositional(self.m_hoverTransform.position, self.m_collectSound, true, false);
        }
    }
}
