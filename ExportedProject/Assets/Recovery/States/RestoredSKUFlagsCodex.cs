using Core.Managers;
using Core.Managers.Common;
using Core.SKUData;
using UnityEngine;

namespace GGT.Recovery.States
{
    public static class RestoredSKUFlagsCodex
    {
        const string T = "Core.SKUData.SKUDataSetup";
        const string NewsletterKey = "HasSubscribedToNewsletter";
        static SKUDataSetup Active => SingletonManager<GameManager>.Instance.SKU;
        [Restores(T, "IsAppType")]
        public static bool AppType(AppTypeEnum type) => Active.AppType == type;
        [Restores(T, "get_IsFeedbackEnabled")]
        public static bool Feedback() => Active.EnableFeedback;
        [Restores(T, "get_SupportsMultiplayer")]
        public static bool Multiplayer() => Active.m_supportsMultiplayer;
        [Restores(T, "get_ShouldShowWishlist")]
        public static bool Wishlist() => Active.ShowWishlist;
        [Restores(T, "get_ShouldShowSocials")]
        public static bool Socials() => Active.ShowSocials;
        [Restores(T, "get_ShouldShowCredits")]
        public static bool Credits() => Active.ShowCredits;
        [Restores(T, "get_DisplayExitSplash")]
        public static bool ExitSplash() => Active.ShowExitSplash && PlayerPrefs.GetInt(NewsletterKey, 0) != 1;
        [Restores(T, "get_HasSubscribedToNewsletter")]
        public static bool Subscribed() => PlayerPrefs.GetInt(NewsletterKey, 0) == 1;
        [Restores(T, "MarkAsSubscribed")]
        public static void MarkSubscribed() => PlayerPrefs.SetInt(NewsletterKey, 1);
    }
}
