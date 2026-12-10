using Core.UI.Visuals.Notifications;
using UnityEngine;

namespace GGT.Recovery.States
{
    public static class RestoredNotificationStyleFxCodex
    {
        // Native fallback vector at 0x184809010 is (1, 0, 1, 1).
        [Restores("Core.UI.Visuals.Notifications.NotificationStyleSO", "get_Colour")]
        public static Color Colour(NotificationStyleSO self)
        {
            Color value;
            return self.m_colour.TryGetValue(out value) ? value : Color.magenta;
        }

        [Restores("Core.UI.Visuals.Notifications.UIC_NotificationStyle_FX", "TryTriggerFX")]
        public static void TryTrigger(UIC_NotificationStyle_FX self, NotificationStyleSO.INotification notification)
        {
            // Query Style on each iteration, retaining native null/empty-array behavior.
            foreach (var style in self.m_style)
            {
                if (style == notification.Style)
                {
                    self.BeginTrigger();
                    return;
                }
            }
            self.gameObject.SetActive(false);
        }

        [Restores("Core.UI.Visuals.Notifications.UIC_NotificationStyle_FX", "BeginTrigger")]
        public static void Begin(UIC_NotificationStyle_FX self)
        {
            self.gameObject.SetActive(true);
            self.BeginTriggerInternal();
        }

        [Restores("Core.UI.Visuals.Notifications.UIC_NotificationStyle_FX", "Clean")]
        public static void Clean(UIC_NotificationStyle_FX self) => self.gameObject.SetActive(false);
        // BeginTriggerInternal is originally empty and is not counted as a restoration.
    }
}
