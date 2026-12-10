using Core.GameData;
using Core.ImportExport.UI;
using Core.UI;
using DG.Tweening;
using GGT.Recovery.Menus;
using UnityEngine;

namespace GGT.Recovery.States
{
    public static class RestoredImportItemCardCodex
    {
        const string Card = "Core.ImportExport.UI.UIVisual_ImportItem";

        [Restores(Card, "OnActivateInternal")]
        public static void Activate(UIVisual_ImportItem self, bool saveDesiredState)
        {
            RestoredGameMenu.WrapperOnActivateInternal(self, saveDesiredState);
            self.OnSuccessfulComplete();
        }

        [Restores(Card, "OnDeactivateInternal")]
        public static void Deactivate(UIVisual_ImportItem self, bool saveDesiredState)
        {
            if (saveDesiredState && self.m_desiredActiveState != 0)
                self.m_desiredActiveState = UIBehaviour.EState.False;
            self.OnSuccessfulComplete();
        }

        [Restores(Card, "RegisterEventsInternal")]
        public static void Register(UIVisual_ImportItem self) => RestoredGameMenu.WrapperRegisterEventsInternal(self);

        [Restores(Card, "DeregisterEventsInternal")]
        public static void Deregister(UIVisual_ImportItem self) => RestoredGameMenu.WrapperDeregisterEventsInternal(self);

        [Restores(Card, "INPUT_OnHoverInternal")]
        public static void Hover(UIVisual_ImportItem self, bool hovered) => MarkSeen(self, hovered);

        [Restores(Card, "INPUT_OnSelectedInternal")]
        public static void Select(UIVisual_ImportItem self, bool selected) => MarkSeen(self, selected);

        static void MarkSeen(UIVisual_ImportItem self, bool highlight)
        {
            GameDataManager.Instance.m_importExport.MarkAsSeen(self.Data);
            self.m_unseenImage.enabled = false;
            self.m_hoverContainer.SetActive(highlight);
        }

        [Restores(Card, "DoLateUpdateInternal")]
        public static void LateUpdate(UIVisual_ImportItem self, float deltaTime)
        {
            if (self.CanSubmitCheck != null)
            {
                bool canSubmit = self.CanSubmitCheck();
                self.Button.interactable = canSubmit;
            }
            if (self.m_isOutOfStock)
                self.RefreshOutOfStock();
        }

        [Restores(Card, "OnSetInternal")]
        public static void OnSet(UIVisual_ImportItem self)
        {
            self.m_icon.Load(self.Data.Contents.Icon);
            self.Refresh();
        }

        [Restores(Card, "Refresh")]
        public static void Refresh(UIVisual_ImportItem self)
        {
            self.RefreshCost();
            self.RefreshQuantity();
            self.RefreshRemaining();
            self.RefreshState();
        }

        [Restores(Card, "RefreshState")]
        public static void State(UIVisual_ImportItem self) =>
            self.m_unseenImage.enabled = !GameDataManager.Instance.m_importExport.IsSeen(self.Data);

        [Restores(Card, "RefreshOutOfStock")]
        public static void Restock(UIVisual_ImportItem self) =>
            self.m_refreshTimer.text = UIVisual_ImportRestockTimer.s_restockTimer.GetTranslation((Core.Input.Wrapper.ELocalPlayerId)(-1));

        [Restores(Card, "OnSuccessfulComplete")]
        public static void Complete(UIVisual_ImportItem self)
        {
            var image = self.m_onPurchaseFXImage;
            image.gameObject.SetActive(false);
            image.rectTransform.anchorMin = Vector2.zero;
            image.rectTransform.anchorMax = Vector2.one;
            if (self.m_sequence != null)
            {
                self.m_sequence.Kill();
                self.m_sequence = null;
            }
        }
    }
}
