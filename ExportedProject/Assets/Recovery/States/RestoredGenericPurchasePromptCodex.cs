using Core.Audio;
using Core.Input.Wrapper;
using Core.Localization;
using Core.UI.Visuals.Buttons;
using Core.Utils;
using UnityEngine;

namespace GGT.Recovery.States
{
    public static class RestoredGenericPurchasePromptCodex
    {
        private const string Target = "Core.UI.Visuals.Buttons.UIV_GenericPurchasePrompt";

        [Restores(Target, ".ctor")]
        public static void Construct(UIV_GenericPurchasePrompt self)
        {
            self.OnPurchaseComplete = new Callback();
        }

        [Restores(Target, "RegisterEventsInternal")]
        public static void Register(UIV_GenericPurchasePrompt self)
        {
            self.m_achieveTimer = 0;
            self.m_onPurchaseFXImage.gameObject.SetActive(false);
            self.m_button.OnTargetReached.AddListener(self.EVENT_OnTargetReached);
            self.m_button.OnHeldActive.AddListener(self.EVENT_JiggleInteractHeld);
            self.m_button.OnHeldEnd.AddListener(self.EVENT_HeldEnd);
        }

        [Restores(Target, "DeregisterEventsInternal")]
        public static void Deregister(UIV_GenericPurchasePrompt self)
        {
            self.m_button.OnTargetReached.RemoveListener(self.EVENT_OnTargetReached);
            self.m_button.OnHeldActive.RemoveListener(self.EVENT_JiggleInteractHeld);
            self.m_button.OnHeldEnd.RemoveListener(self.EVENT_HeldEnd);
            self.RemoveChargeSound();
        }

        [Restores(Target, "DoUpdateInternal")]
        public static void Update(UIV_GenericPurchasePrompt self, float deltaTime)
        {
            if (!(self.m_achieveTimer > 0))
            {
                return;
            }
            self.m_achieveTimer -= deltaTime * 1.5f;
            float progress = 1f - Mathf.Clamp01(self.m_achieveTimer);
            float alpha = self.m_purchaseFXAlphaCurve.Evaluate(progress);
            self.m_onPurchaseFXImage.color = new Color(1, 1, 1, alpha);
            self.m_onPurchaseFXImage.gameObject.SetActive(self.m_achieveTimer > 0);
            float timer = self.m_achieveTimer;
            float expansion = 1f - Mathf.Clamp01(timer * timer * timer);
            self.m_onPurchaseFXImage.rectTransform.localScale = Vector3.one + Vector3.right * expansion;
        }

        [Restores(Target, "EVENT_OnTargetReached")]
        public static void Reached(UIV_GenericPurchasePrompt self)
        {
            self.RemoveChargeSound();
            self.OnPurchaseComplete?.Invoke();
            AudioManager.Instance.PlaySoundGlobal(self.m_onPurchaseSound, true, false);
            self.m_button.m_eventDispatched = false;
            self.m_button.StopHold();
            self.m_achieveTimer = 1;
        }

        [Restores(Target, "EVENT_JiggleInteractHeld")]
        public static void Held(UIV_GenericPurchasePrompt self, float heldProgress)
        {
            self.SetChargeSound(heldProgress);
        }

        [Restores(Target, "EVENT_HeldEnd")]
        public static void HeldEnd(UIV_GenericPurchasePrompt self)
        {
            self.RemoveChargeSound();
        }

        [Restores(Target, "SetChargeSound")]
        public static void Charge(UIV_GenericPurchasePrompt self, float alpha)
        {
            if (!self.m_onPurchaseChargeSound)
            {
                return;
            }
            if (self.m_opChargeSound == null)
            {
                self.m_opChargeSound = AudioManager.Instance.PlaySoundGlobal(self.m_onPurchaseChargeSound, false, true);
            }
            float volume = self.m_chargeCurveVolume.Evaluate(Mathf.Clamp01(alpha));
            float pitch = self.m_chargeCurvePitch.Evaluate(Mathf.Clamp01(alpha));
            self.m_opChargeSound.SetModVolumeImmediate(volume);
            self.m_opChargeSound.SetPitchImmediate(pitch);
        }

        [Restores(Target, "RemoveChargeSound")]
        public static void RemoveCharge(UIV_GenericPurchasePrompt self)
        {
            if (self.m_opChargeSound == null)
            {
                return;
            }
            AudioManager.Instance.TerminateEvent(self.m_opChargeSound);
            self.m_opChargeSound = null;
        }

        [Restores(Target, "SetNoAction")]
        public static void SetNoAction(UIV_GenericPurchasePrompt self, LocalizedString text)
        {
            self.m_noActionContainer.SetActive(true);
            self.m_actionContainer.SetActive(false);
            self.m_noActionLabel.Set(text, ELocalPlayerId.None);
        }

        [Restores(Target, "SetAction")]
        public static void SetAction(UIV_GenericPurchasePrompt self, LocalizedString text)
        {
            self.m_noActionContainer.SetActive(false);
            self.m_actionContainer.SetActive(true);
            self.m_button.m_label.Set(text, ELocalPlayerId.None);
        }

        [Restores(Target, "SetBackgroundColor")]
        public static void Background(UIV_GenericPurchasePrompt self, Color colour)
        {
            self.m_backgroundImage.color = colour;
        }
    }
}
