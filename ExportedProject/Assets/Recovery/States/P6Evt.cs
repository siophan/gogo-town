using System;
using System.Collections.Generic;
using Core.Commands;
using Core.Events;
using GGT.Recovery;

namespace GGT.Recovery.States
{
    // Core.Events.DelayedEventContainer`2 (fully shared generic struct, read from the
    // __Il2CppFullySharedGeneric instantiation; rgctx slots resolved from the type's RGCTX table)
    // and the natively empty leftovers of Core.Commands.
    public static class P6Evt
    {
        const string DEC = "Core.Events.DelayedEventContainer`2";

        [Restores(DEC, "Clear")]
        public static void DEC_Clear<TEventType, TData>(ref DelayedEventContainer<TEventType, TData> self) where TEventType : Enum
        {
            ref var subscribers = ref DelayedEventContainer<TEventType, TData>.__f_m_subscribers(ref self);
            ref var events = ref DelayedEventContainer<TEventType, TData>.__f_m_events(ref self);
            if (subscribers != null)
                subscribers.Clear();
            if (events != null)
                events.Clear();
        }

        [Restores(DEC, "TryClean")]
        public static void DEC_TryClean<TEventType, TData>(ref DelayedEventContainer<TEventType, TData> self) where TEventType : Enum
        {
            ref var subscribers = ref DelayedEventContainer<TEventType, TData>.__f_m_subscribers(ref self);
            ref var events = ref DelayedEventContainer<TEventType, TData>.__f_m_events(ref self);
            foreach (string name in Enum.GetNames(typeof(TEventType)))
            {
                TEventType eventType = (TEventType)Enum.Parse(typeof(TEventType), name);
                if (events.ContainsKey(eventType))
                {
                    for (int i = events[eventType].Count - 1; i >= 0; i--)
                    {
                        if (self.Matches(events[eventType][i].SeenBy, subscribers))
                            events[eventType].RemoveAt(i);
                    }
                }
            }
        }

        [Restores(DEC, "Matches")]
        public static bool DEC_Matches<TEventType, TData>(ref DelayedEventContainer<TEventType, TData> self,
            List<DelayedEventContainer<TEventType, TData>.ISubscriber> a_subscribersA,
            List<DelayedEventContainer<TEventType, TData>.ISubscriber> a_subscribersB) where TEventType : Enum
        {
            if (a_subscribersA.Count != a_subscribersB.Count)
                return false;
            foreach (var subscriber in a_subscribersA)
            {
                if (!a_subscribersB.Contains(subscriber))
                    return false;
            }
            return true;
        }

        [Restores(DEC, "TryGetNext")]
        public static bool DEC_TryGetNext<TEventType, TData>(ref DelayedEventContainer<TEventType, TData> self,
            DelayedEventContainer<TEventType, TData>.ISubscriber a_subscriber, TEventType a_eventType, out TData a_event) where TEventType : Enum
        {
            ref var events = ref DelayedEventContainer<TEventType, TData>.__f_m_events(ref self);
            a_event = default;
            int info = 0;
            if (events != null)
            {
                if (events.TryGetValue(a_eventType, out var list))
                {
                    if (self.FindNextUnseen(list, a_subscriber, out info))
                    {
                        list[info].SeenBy.Add(a_subscriber);
                        a_event = list[info].Data;
                        // native: cmp info, list.Count; setge (returns false whenever an unseen event was found)
                        return info >= list.Count;
                    }
                }
            }
            return false;
        }

        [Restores(DEC, "FindNextUnseen")]
        public static bool DEC_FindNextUnseen<TEventType, TData>(ref DelayedEventContainer<TEventType, TData> self,
            List<DelayedEventContainer<TEventType, TData>.DataInfo> a_events,
            DelayedEventContainer<TEventType, TData>.ISubscriber a_subscriber, out int a_info) where TEventType : Enum
        {
            for (int i = 0; ; i++)
            {
                if (a_events.Count <= i)
                {
                    a_info = 0;
                    return false;
                }
                if (!a_events[i].SeenBy.Contains(a_subscriber))
                {
                    a_info = i;
                    return true;
                }
            }
        }

        [Restores(DEC, "Trigger")]
        public static void DEC_Trigger<TEventType, TData>(ref DelayedEventContainer<TEventType, TData> self, TEventType a_eventType, TData a_data) where TEventType : Enum
        {
            ref var subscribers = ref DelayedEventContainer<TEventType, TData>.__f_m_subscribers(ref self);
            ref var events = ref DelayedEventContainer<TEventType, TData>.__f_m_events(ref self);
            if (subscribers == null)
                return;
            var seenBy = new List<DelayedEventContainer<TEventType, TData>.ISubscriber>();
            foreach (var subscriber in subscribers)
            {
                if (!subscriber.OnEvent(a_eventType, a_data))
                    seenBy.Add(subscriber);
            }
            if (self.Matches(seenBy, subscribers))
                return;
            if (events == null)
                events = new Dictionary<TEventType, List<DelayedEventContainer<TEventType, TData>.DataInfo>>();
            if (!events.ContainsKey(a_eventType))
                events[a_eventType] = new List<DelayedEventContainer<TEventType, TData>.DataInfo>();
            var info = default(DelayedEventContainer<TEventType, TData>.DataInfo);
            info.Data = a_data;
            info.SeenBy = seenBy;
            events[a_eventType].Add(info);
        }

        [Restores(DEC, "AddEventListener")]
        public static void DEC_AddEventListener<TEventType, TData>(ref DelayedEventContainer<TEventType, TData> self,
            DelayedEventContainer<TEventType, TData>.ISubscriber a_subscriber) where TEventType : Enum
        {
            ref var subscribers = ref DelayedEventContainer<TEventType, TData>.__f_m_subscribers(ref self);
            ref var events = ref DelayedEventContainer<TEventType, TData>.__f_m_events(ref self);
            if (subscribers == null)
                subscribers = new List<DelayedEventContainer<TEventType, TData>.ISubscriber>();
            subscribers.Add(a_subscriber);
            if (events != null)
            {
                foreach (var pair in events)
                {
                    foreach (var info in pair.Value)
                        info.SeenBy.Add(a_subscriber);
                }
            }
        }

        [Restores(DEC, "RemoveEventListener")]
        public static void DEC_RemoveEventListener<TEventType, TData>(ref DelayedEventContainer<TEventType, TData> self,
            DelayedEventContainer<TEventType, TData>.ISubscriber a_subscriber) where TEventType : Enum
        {
            ref var subscribers = ref DelayedEventContainer<TEventType, TData>.__f_m_subscribers(ref self);
            ref var events = ref DelayedEventContainer<TEventType, TData>.__f_m_events(ref self);
            if (subscribers != null)
            {
                subscribers.Remove(a_subscriber);
                if (events != null)
                {
                    foreach (var pair in events)
                    {
                        foreach (var info in pair.Value)
                            info.SeenBy.Remove(a_subscriber);
                    }
                }
            }
        }

        // ---- Core.Commands: natively empty bodies (single Return) ----

        [Restores("Core.Commands.CommandPool`1", "Pool_OnGet")]
        public static void CommandPool_Pool_OnGet<TCommand>(TCommand a_command) where TCommand : CommandBase, new()
        {
        }

        [Restores("Core.Commands.CommandPool`1", "Pool_OnRelease")]
        public static void CommandPool_Pool_OnRelease<TCommand>(TCommand a_command) where TCommand : CommandBase, new()
        {
        }

        [Restores("Core.Commands.CommandPool`1", "Pool_OnDestroy")]
        public static void CommandPool_Pool_OnDestroy<TCommand>(TCommand a_command) where TCommand : CommandBase, new()
        {
        }

        [Restores("Core.Commands.CommandBase", "LogMsg")]
        public static void CommandBase_LogMsg(CommandBase self, string a_log)
        {
        }

        [Restores("Core.Commands.ComponentCommandBase`1", "ExecuteInternal")]
        public static void ComponentCommandBase_ExecuteInternal<T>(ComponentCommandBase<T> self) where T : Core.Actors.IActorComponent
        {
        }
    }
}
