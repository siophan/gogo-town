using Core.Managers.Common;using Core.UI.Visuals.Notifications;
namespace GGT.Recovery.States {public static class RestoredNotificationConsumersCodex {
 const string T="Core.UI.Visuals.Notifications.NotificationData";
 [Restores(T,"PushConsumer")]public static void Push(INotificationConsumer a_consumer){if(RuntimeDataManager.Instance.TryGetData<NotificationData>(out var data))data.PushConsumerInternal(a_consumer);}
 [Restores(T,"PopConsumer")]public static void Pop(INotificationConsumer a_consumer){if(RuntimeDataManager.Instance.TryGetData<NotificationData>(out var data))data.PopConsumerInternal(a_consumer);}
 [Restores(T,"PushConsumerInternal")]public static void PushInternal(NotificationData self,INotificationConsumer a_consumer)=>self.m_consumers.Add(a_consumer);
 [Restores(T,"PopConsumerInternal")]public static void PopInternal(NotificationData self,INotificationConsumer a_consumer){var consumers=self.m_consumers;for(int i=consumers.Count-1;i>=0;i--)if(object.ReferenceEquals(consumers[i],a_consumer)){consumers.RemoveAt(i);return;}}
 [Restores(T,"HasPendingConsumes")]public static bool Pending()=>RuntimeDataManager.Instance.TryGetData<NotificationData>(out var data)&&data.m_pendingNotifications.Count>0;
}}
