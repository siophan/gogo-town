using System;
using Core.Actors;
using Core.Actors.Treasure;
using Core.Audio;
using Core.Managers;
using Core.Sim.Systems;
using Core.Utils;
using UnityEngine;

namespace GGT.Recovery.States {
    // Treasure proxy visual modules: TreasureProxyVisualModule (base: present begin/end bookkeeping), TreasureGeneric (periodic
    // attract sound + PFX while not presented) and TreasurePresentationVis (spin + PFX/sound while presented).
    // Translated from isil-annotated/TreasureProxyVisualModule.txt, TreasureGeneric.txt, TreasurePresentationVis.txt.
    // Virtual slots: 4 OnInitializedInternal, 5 OnReturnToPool, 6 OnPresentBeginInternal, 7 OnPresentEndInternal, 8 DoUpdate.
    public static class R7TreasureSysVis {
        const string PV = "Core.Actors.Treasure.TreasureProxyVisualModule";
        const string TG = "Core.Actors.Treasure.TreasureGeneric";
        const string TP = "Core.Actors.Treasure.TreasurePresentationVis";

        // ======================= TreasureProxyVisualModule =======================

        [Restores(PV, ".ctor")]
        public static void Module_Ctor(TreasureProxyVisualModule self) { }

        // Native inlines OnPresentBegin(IsPresenting).
        [Restores(PV, "OnInitialized")]
        public static void Module_OnInitialized(TreasureProxyVisualModule self, TreasureProxyData a_proxyData, bool a_isPresenting) {
            self.IsPresenting = a_isPresenting;
            self.OnInitializedInternal(a_proxyData);
            if (self.IsPresenting) self.OnPresentBegin(self.IsPresenting);
        }

        [Restores(PV, "OnReturnToPool")]
        public static void Module_OnReturnToPool(TreasureProxyVisualModule self) => self.IsPresenting = false;

        [Restores(PV, "OnPresentBegin")]
        public static void Module_OnPresentBegin(TreasureProxyVisualModule self, bool a_wasPresentingWhenShown) {
            if (self.IsPresenting && !a_wasPresentingWhenShown) return;
            self.IsPresenting = true;
            self.OnPresentBeginInternal(a_wasPresentingWhenShown);
        }

        [Restores(PV, "OnPresentEnd")]
        public static void Module_OnPresentEnd(TreasureProxyVisualModule self) {
            if (!self.IsPresenting) return;
            self.IsPresenting = false;
            self.OnPresentEndInternal();
        }

        [Restores(PV, "DoUpdate")]
        public static void Module_DoUpdate(TreasureProxyVisualModule self, float a_deltaTime) { }

        // ======================= TreasureGeneric =======================

        [Restores(TG, ".ctor")]
        public static void Generic_Ctor(TreasureGeneric self) { }

        [Restores(TG, "OnInitializedInternal")]
        public static void Generic_OnInitializedInternal(TreasureGeneric self, TreasureProxyData a_proxyData) {
            if (a_proxyData == null) self.m_attractSoundOp = self.m_attractSoundDefault;
            else self.m_attractSoundOp = a_proxyData.BugAlertSound != null ? a_proxyData.BugAlertSound : self.m_attractSoundDefault;
            self.m_attractTimer = self.m_attractDelay.RandomInRange_IncludeToNearestFloat(Rando.global);
        }

        [Restores(TG, "OnPresentBeginInternal")]
        public static void Generic_OnPresentBeginInternal(TreasureGeneric self, bool a_wasPresentingWhenShown) { }

        [Restores(TG, "OnPresentEndInternal")]
        public static void Generic_OnPresentEndInternal(TreasureGeneric self) { }

        [Restores(TG, "DoUpdate")]
        public static void Generic_DoUpdate(TreasureGeneric self, float a_deltaTime) {
            if (!self.IsPresenting) self.UpdateAttract(a_deltaTime);
        }

        [Restores(TG, "UpdateAttract")]
        public static void Generic_UpdateAttract(TreasureGeneric self, float a_deltaTime) {
            self.m_attractTimer -= a_deltaTime;
            if (self.m_attractTimer > 0f) return;
            self.m_attractTimer = self.m_attractDelay.RandomInRange_IncludeToNearestFloat(Rando.global);
            if (self.m_attractSoundOp != null)
                SingletonManager<AudioManager>.Instance.PlaySoundPositional(self.transform.position, self.m_attractSoundOp, true, false);
            if (self.m_attractPFX != null)
                GenericPooling.GetParticleObjectFromPool(self.m_attractPFX, self.transform.position, Quaternion.identity, true, 1);
        }

        // ======================= TreasurePresentationVis =======================

        [Restores(TP, ".ctor")]
        public static void Presentation_Ctor(TreasurePresentationVis self) => self.m_orbitRotation = true;

        [Restores(TP, "OnInitializedInternal")]
        public static void Presentation_OnInitializedInternal(TreasurePresentationVis self, TreasureProxyData a_proxyData) {
            self.transform.rotation = Quaternion.identity;
            if (self.m_presentParticles != null) {
                self.m_presentParticles.ReturnToPool(true);
                self.m_presentParticles = null;
            }
        }

        [Restores(TP, "OnPresentBeginInternal")]
        public static void Presentation_OnPresentBeginInternal(TreasurePresentationVis self, bool a_wasPresentingWhenShown) =>
            self.SetPresentationMode(true, a_wasPresentingWhenShown);

        [Restores(TP, "OnPresentEndInternal")]
        public static void Presentation_OnPresentEndInternal(TreasurePresentationVis self) => self.SetPresentationMode(false, false);

        // Native inlines base.OnReturnToPool (IsPresenting = false).
        [Restores(TP, "OnReturnToPool")]
        public static void Presentation_OnReturnToPool(TreasurePresentationVis self) {
            self.IsPresenting = false;
            self.transform.rotation = Quaternion.identity;
            if (self.m_presentParticles != null) {
                self.m_presentParticles.ReturnToPool(true);
                self.m_presentParticles = null;
            }
        }

        [Restores(TP, "SetPresentationMode")]
        public static void Presentation_SetPresentationMode(TreasurePresentationVis self, bool bSet, bool a_wasPresentingWhenShown) {
            if (!bSet) {
                if (self.m_presentParticles != null) {
                    self.m_presentParticles.ReturnToPool(false);
                    self.m_presentParticles = null;
                }
                return;
            }
            self.m_orbitTimer = a_wasPresentingWhenShown ? 2.5f : 0f;
            self.transform.rotation = Quaternion.identity;
            if (!a_wasPresentingWhenShown && self.m_presentationSoundDefault != null)
                SingletonManager<AudioManager>.Instance.PlaySoundUI(self.m_presentationSoundDefault, 0f);
            if (self.m_presentParticles == null && self.m_presentationPFXDefault != null)
                self.m_presentParticles = GenericPooling.GetParticleObjectFromPool(self.m_presentationPFXDefault, self.transform, false);
        }

        // Spins fast at first, easing to a slow orbit over 2.5 s.
        [Restores(TP, "DoUpdate")]
        public static void Presentation_DoUpdate(TreasurePresentationVis self, float a_deltaTime) {
            if (!self.IsPresenting) return;
            self.m_orbitTimer += a_deltaTime;
            float t = Mathf.Clamp01(self.m_orbitTimer / 2.5f);
            float ease = Mathf.Clamp01((1f - t) * (1f - t));
            self.transform.Rotate(new Vector3(0f, (ease * 7.8f + 0.2f) * (a_deltaTime * 360f), 0f), Space.Self);
        }
    }
}
