using Core.UI.Visuals;
using DG.Tweening;
using UnityEngine;

namespace GGT.Recovery.States
{
    public static class RestoredPurchaseFxCodex
    {
        private const string Target = "Core.UI.Visuals.UI_PurchaseFX";

        [Restores(Target, "OnEnable")]
        public static void Enable(UI_PurchaseFX self)
        {
            self.m_onPurchaseFXImage.gameObject.SetActive(false);
        }

        [Restores(Target, "OnDisable")]
        public static void Disable(UI_PurchaseFX self)
        {
            if (self.m_sequence != null)
            {
                self.m_sequence.Kill(false);
                self.m_sequence = null;
            }
        }

        [Restores(Target, "Trigger")]
        public static void Trigger(UI_PurchaseFX self)
        {
            if (self.m_sequence != null)
            {
                self.m_sequence.Kill(false);
                self.m_sequence = null;
            }
            self.m_onPurchaseFXImage.gameObject.SetActive(true);
            self.m_onPurchaseFXImage.color = Color.white;
            self.m_onPurchaseFXImage.rectTransform.anchorMin = Vector2.zero;
            self.m_onPurchaseFXImage.rectTransform.anchorMax = Vector2.one;
            self.m_sequence = DOTween.Sequence();
            self.m_sequence.Insert(0, self.m_onPurchaseFXImage.DOFade(0, .5f).SetEase(self.m_purchaseFXAlphaCurve));
            self.m_sequence.Insert(0, self.m_onPurchaseFXImage.rectTransform.DOAnchorMin(new Vector2(-.1f, 0), .5f).SetEase(Ease.OutExpo));
            self.m_sequence.Insert(0, self.m_onPurchaseFXImage.rectTransform.DOAnchorMax(new Vector2(1.1f, 1), .5f).SetEase(Ease.OutExpo));
            self.m_sequence.OnComplete(self.OnSuccessfulComplete);
        }

        [Restores(Target, "OnSuccessfulComplete")]
        public static void Complete(UI_PurchaseFX self)
        {
            self.m_onPurchaseFXImage.gameObject.SetActive(false);
            self.m_onPurchaseFXImage.rectTransform.anchorMin = Vector2.zero;
            self.m_onPurchaseFXImage.rectTransform.anchorMax = Vector2.one;
            if (self.m_sequence != null)
            {
                self.m_sequence.Kill(false);
                self.m_sequence = null;
            }
        }
    }
}
