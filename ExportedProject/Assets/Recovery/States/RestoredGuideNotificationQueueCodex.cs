using System;using System.Collections.Generic;using Core.Audio;using Core.Calendar;using Core.Events;using Core.Localization;using Core.Managers.Common;using Core.UI.Visuals.Notifications;
namespace GGT.Recovery.States {public static class RestoredGuideNotificationQueueCodex {
 const string D="Core.UI.Visuals.Notifications.NotificationData",S="Core.UI.Visuals.Notifications.NotificationStyleSO",T=S+"/TextNotification";
 [Restores(D,".ctor")]public static void Constructor(NotificationData self){self.m_pendingNotifications=new List<NotificationStyleSO.INotification>();self.m_consumers=new List<INotificationConsumer>();GlobalEvents.OnTreasureCollected.AddListener(self.EVENT_OnTreasureCollected);}
 [Restores(D,"Dispose")]public static void Dispose(NotificationData self)=>GlobalEvents.OnTreasureCollected.RemoveListener(self.EVENT_OnTreasureCollected);
 [Restores(D,"Add")]public static void Add(NotificationStyleSO.INotification a_notification){if(RuntimeDataManager.Instance.TryGetData<NotificationData>(out var data)){a_notification.TrySetTriggerTime();data.AddInternal(a_notification);}}
 [Restores(D,"AddInternal")]public static void AddInternal(NotificationData self,NotificationStyleSO.INotification a_notification){self.m_pendingNotifications.Add(a_notification);self.m_pendingNotifications.Sort(Compare);self.InformConsumers();}
 static int Compare(NotificationStyleSO.INotification a,NotificationStyleSO.INotification b){int ap=a.Style?a.Style.SortOrder:0;int bp=b.Style?b.Style.SortOrder:0;return bp.CompareTo(ap);}
 [Restores(D,"InformConsumers")]public static void Inform(NotificationData self)=>UnityMainThreadDispatcher.Enqueue(()=>Ready(self));
 [Restores(D,"<InformConsumers>b__9_0")]public static void Ready(NotificationData self){if(self.m_consumers.Count!=0)self.m_consumers[self.m_consumers.Count-1].NotificationsReadyToConsume();}
 [Restores(S,"Trigger")]public static void Trigger(NotificationStyleSO self,LocalizedString a_text)=>NotificationData.Add(new NotificationStyleSO.TextNotification(self,a_text));
 [Restores(T,".ctor")]public static void Text(ref NotificationStyleSO.TextNotification self,LocalizedString a_text){self.m_style=null;self.Text=a_text;self.m_customDisplayTime=-1;self.m_overrideSoundData=null;self.TriggerTime=CalendarManager.Instance.m_time.MinuteCount;}
 [Restores(T,".ctor")]public static void StyledText(ref NotificationStyleSO.TextNotification self,NotificationStyleSO a_style,LocalizedString a_text){self.m_style=a_style;self.Text=a_text;self.m_customDisplayTime=-1;self.m_overrideSoundData=null;self.TriggerTime=CalendarManager.Instance.m_time.MinuteCount;}
 [Restores(T,"get_Style")]public static NotificationStyleSO Style(ref NotificationStyleSO.TextNotification self)=>self.m_style;
 [Restores(T,"get_OverrideSoundData")]public static SoundData Sound(ref NotificationStyleSO.TextNotification self)=>self.m_overrideSoundData;
 [Restores(T,"get_CustomDisplayTime")]public static int DisplayTime(ref NotificationStyleSO.TextNotification self)=>self.m_customDisplayTime;
 [Restores(S+"/INotification","TrySetTriggerTime")]public static void Time(NotificationStyleSO.INotification self){if(self.TriggerTime<=0)self.TriggerTime=CalendarManager.Instance.m_time.MinuteCount;}
 [Restores("Core.Localization.LocalizedString","AddParameter")]public static void Parameter(ref LocalizedString self,string a_key,LocalizedString a_value){ref var dict=ref LocalizedString.__f_m_localizedParameters(ref self);if(dict==null)dict=new Dictionary<string,LocalizedString>();dict.Add(a_key,a_value);}
}}
