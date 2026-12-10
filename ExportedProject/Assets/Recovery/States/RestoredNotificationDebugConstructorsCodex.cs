using Core.Calendar;using Core.Localization;using Core.UI.Visuals.Notifications;
namespace GGT.Recovery.States {public static class RestoredNotificationDebugConstructorsCodex {
 const string T="Core.UI.Visuals.Notifications.NotificationStyleSO/TextNotification";
 [Restores(T,".ctor")]public static void Styled(ref NotificationStyleSO.TextNotification self,NotificationStyleSO style,string debugText){self.m_style=style;self.Text=LocalizedString.Empty;self.m_customDisplayTime=-1;self.m_overrideSoundData=null;self.TriggerTime=CalendarManager.Instance.m_time.MinuteCount;}
 [Restores(T,".ctor")]public static void Plain(ref NotificationStyleSO.TextNotification self,string debugText){self.m_style=null;self.Text=LocalizedString.Empty;self.m_customDisplayTime=-1;self.m_overrideSoundData=null;self.TriggerTime=CalendarManager.Instance.m_time.MinuteCount;}
}}
