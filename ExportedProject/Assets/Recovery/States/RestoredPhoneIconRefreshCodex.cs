using Core.GameData;
using Core.GameData.Data;
using Core.Phone;
using Core.UI.Menus.Phone;
using DG.Tweening;

namespace GGT.Recovery.States
{
    public static class RestoredPhoneIconRefreshCodex
    {
        const string T = "Core.UI.Menus.Phone.UIV_PhoneAppIcon";
        [Restores(T, "Set")]
        public static void Set(UIV_PhoneAppIcon self, PhoneAppDef definition)
        {
            self.Def = definition;
            self.Refresh();
        }

        [Restores(T, "Refresh")]
        public static void Refresh(UIV_PhoneAppIcon self)
        {
            GameDataManager.Instance.TryGetData<GameData_Inventory_Apps>(out var apps);
            if (apps.IsReadyToInstall(self.OwnerActorId, self.Def))
            {
                self.m_bgImage.color = self.m_readyToInstallColour;
                self.m_borderGO.SetActive(true);
            }
            else
            {
                self.m_bgImage.color = self.Def.AppTileColour;
                self.m_borderGO.SetActive(false);
            }
            self.m_iconImage.sprite = self.Def.AppIcon;
            self.m_title.Set(self.Def.AppName);
            self.RefreshNotifications();
        }

        [Restores(T, "RefreshNotifications")]
        public static void Notifications(UIV_PhoneAppIcon self)
        {
            (self.m_parent as UIMenu_Phone).m_appManagement.RefreshNotifs(self.OwnerActorId, self.Def, ref self.m_notify);
            self.TryPlayNotifySequence();
        }

        [Restores(T, "TryPlayNotifySequence")]
        public static void Animate(UIV_PhoneAppIcon self)
        {
            if (self.m_notify.HasCount)
            {
                if (self.m_notifySequence != null)
                {
                    self.m_notifySequence.Kill(false);
                    self.m_notify.Group.alpha = 1f;
                    self.m_notifySequence = null;
                }
                return;
            }
            if (self.m_notifySequence != null && self.m_notifySequence.IsPlaying()) return;
            self.m_notifySequence = DOTween.Sequence();
            self.m_notifySequence.Append(self.m_notify.Group.DOFade(.15f, .5f));
            self.m_notifySequence.Append(self.m_notify.Group.DOFade(1f, .35f));
            self.m_notifySequence.AppendInterval(.15f);
            self.m_notifySequence.SetLoops(-1);
        }
    }
}
