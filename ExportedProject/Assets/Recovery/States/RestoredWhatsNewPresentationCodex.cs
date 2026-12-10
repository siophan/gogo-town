using System;
using Core.Input.Wrapper;
using Core.Localization;
using Core.UI.Menus.WhatsNew;
using UnityEngine.AddressableAssets;
using UnityEngine.Video;

namespace GGT.Recovery.States
{
    public static class RestoredWhatsNewPresentationCodex
    {
        private const string Menu = "Core.UI.Menus.WhatsNew.UIMenu_WhatsNew";

        [Restores(Menu, ".ctor")]
        public static void Construct(UIMenu_WhatsNew self)
        {
            self.m_inputDelayTime = 3f;
        }

        [Restores(Menu, "SetHeadingVisibility")]
        public static void SetHeading(UIMenu_WhatsNew self, bool visible)
        {
            self.m_titlePanel.SetActive(visible);
        }

        [Restores(Menu, "SetText")]
        public static void SetText(UIMenu_WhatsNew self, LocalizedString title, LocalizedString description)
        {
            self.m_titleLabel.Set(title, ELocalPlayerId.None);
            self.m_descriptionLabel.Set(description, ELocalPlayerId.None);
        }

        [Restores(Menu, "LoadVideo")]
        public static void LoadVideo(UIMenu_WhatsNew self, AssetReferenceT<VideoClip> video)
        {
            self.m_videoContainer.SetActive(true);
            self.m_imageContainer.SetActive(false);
            self.m_contentVideo.Load(video);
        }

        [Restores(Menu, "LoadScreenshot")]
        public static void LoadScreenshot(UIMenu_WhatsNew self, AssetReferenceSprite image)
        {
            self.m_videoContainer.SetActive(false);
            self.m_imageContainer.SetActive(true);
            self.m_contentImage.SetSprite(image);
        }

        [Restores("Core.UI.Menus.WhatsNew.WhatsNewSO", "Load")]
        public static void Load(WhatsNewSO self, UIMenu_WhatsNew menu)
        {
            menu.SetText(self.m_title, self.m_description);
            menu.SetHeadingVisibility(!self.m_hideHeading);
            switch ((int)self.m_style)
            {
                case 0:
                    menu.LoadVideo(self.m_videoClip);
                    break;
                case 1:
                    menu.LoadScreenshot(self.m_image);
                    break;
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }
    }
}
