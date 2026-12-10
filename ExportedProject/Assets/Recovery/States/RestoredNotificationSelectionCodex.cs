using System;using Core.Calendar;using Core.Common;using Core.Managers.Common;using Core.UI.Visuals.Notifications;
using N=Core.UI.Visuals.Notifications.NotificationStyleSO.INotification;
namespace GGT.Recovery.States {public static class RestoredNotificationSelectionCodex {
 const string D="Core.UI.Visuals.Notifications.NotificationData",I="Core.UI.Visuals.Notifications.NotificationStyleSO/INotification";
 [Restores(I,"GetDisplayTime")]public static int Display(N a_notification){if(a_notification.CustomDisplayTime!=-1)return a_notification.CustomDisplayTime;return a_notification.Style?a_notification.Style.CustomDisplayTime:-1;}
 [Restores(I,"HasExpired")]public static bool Expired(N a_notification,int a_totalTimeInMinutes){if(!a_notification.Style)return false;var style=a_notification.Style;if(!style.ExpiresInMinutes.Override)return false;int duration=OverrideValue<int>.__f_m_value(ref style.ExpiresInMinutes);return duration>0&&unchecked(a_notification.TriggerTime+duration)<=a_totalTimeInMinutes;}
 [Restores(D,"TryConsumeNext")]public static bool Next(INotificationConsumer a_consumer,float a_availableSpace,out N a_notification){a_notification=null;if(!RuntimeDataManager.Instance.TryGetData<NotificationData>(out var data))return false;if(data.m_consumers.Count==0||!data.m_consumers.Contains(a_consumer)||!object.ReferenceEquals(data.m_consumers[data.m_consumers.Count-1],a_consumer)||data.m_pendingNotifications.Count==0)return false;
  double seconds=CalendarManager.Instance.m_time.TotalTimeInSeconds;var calendar=CalendarManager.Instance.m_data;double rounded=Math.Floor(seconds/calendar.SecondsPerMinute);int minutes=double.IsNaN(rounded)||rounded>=2147483648d||rounded< -2147483648d?int.MinValue:(int)rounded; // Native CVTTSD2SI returns integer-indefinite on NaN/overflow.
  for(int i=0;i<data.m_pendingNotifications.Count;i++){var candidate=data.m_pendingNotifications[i];if(!a_consumer.CanConsume<N>(candidate,a_availableSpace))continue;if(candidate.Style&&candidate.Style&&candidate.Style.OnlyOneAtATime&&a_consumer.HasActiveNotificationOfStyle(candidate.Style))continue;
   if(N.HasExpired(candidate,minutes)){data.m_pendingNotifications.RemoveRange(0,i+1);continue;}
   a_notification=candidate;data.m_pendingNotifications.RemoveRange(0,i+1);return true;
  }return false;
 }
}}
