using System;
using System.Collections.Generic;
using System.IO;
using System.Net.WebSockets;
using System.Threading;
using System.Threading.Tasks;
using Core.Actors.Components;
using Core.Calendar;
using Core.Managers;
using Core.Pooling;
using Core.Twitch;
using Core.Utils;
using UnityEngine;

namespace GGT.Recovery.States
{
    // Pass par7, area "twitchA" (part B): TwitchActorNameCache, TwitchChatterList (synchronous members),
    // EventSubClient (synchronous members), TwitchCommandRouter (simple members). Translated from native ISIL / Ghidra.
    public static class P7TwitchAB
    {
        const string NC = "Core.Twitch.TwitchActorNameCache";
        const string CL = "Core.Twitch.TwitchChatterList";
        const string ES = "Core.Twitch.EventSubClient";
        const string CR = "Core.Twitch.TwitchCommandRouter";

        // ---------------- TwitchActorNameCache ----------------
        [Restores(NC, ".ctor")]
        public static void NameCache_Ctor(TwitchActorNameCache self, TwitchSDKManager a_manager)
        {
            TwitchActorNameCache.__f_m_lastSpoke(self) = new Dictionary<string, float>();
            TwitchActorNameCache.__f_m_cooldown(self) = new Dictionary<string, float>();
            TwitchActorNameCache.__f_m_rollingChatParticipants(self) = new List<ChatterInfo>();
            TwitchActorNameCache.__f_m_userIdToActorId(self) = new Dictionary<string, int>();
            TwitchActorNameCache.__f_m_actorIdToUserId(self) = new Dictionary<int, string>();
            self.OnChatMessage = new Callback<string, string>();
            if (a_manager == null) throw new ArgumentNullException("a_manager");
            TwitchActorNameCache.__f_m_manager(self) = a_manager;
            P7TwitchAA.SdkSubscribe(TwitchActorNameCache.__f_m_manager(self), "ChatMessageReceived", new Action<TwitchChatMessage>(self.EVENT_OnChatMessage), true); // approx: event name ambiguous with its field (CS0229): accessor called by reflection
        }

        [Restores(NC, "OnGameExit")]
        public static void NameCache_OnGameExit(TwitchActorNameCache self)
        {
            TwitchActorNameCache.__f_m_userIdToActorId(self).Clear();
            TwitchActorNameCache.__f_m_actorIdToUserId(self).Clear();
            TwitchActorNameCache.__f_m_cooldown(self).Clear();
        }

        [Restores(NC, "Dispose")]
        public static void NameCache_Dispose(TwitchActorNameCache self)
        {
            TwitchActorNameCache.__f_m_userIdToActorId(self).Clear();
            TwitchActorNameCache.__f_m_actorIdToUserId(self).Clear();
            TwitchActorNameCache.__f_m_cooldown(self).Clear();
            TwitchActorNameCache.__f_m_lastSpoke(self).Clear();
            TwitchActorNameCache.__f_m_rollingChatParticipants(self).Clear();
            P7TwitchAA.SdkSubscribe(TwitchActorNameCache.__f_m_manager(self), "ChatMessageReceived", new Action<TwitchChatMessage>(self.EVENT_OnChatMessage), false); // approx: event name ambiguous with its field (CS0229): accessor called by reflection
        }

        [Restores(NC, "EVENT_OnChatMessage")]
        public static void NameCache_EVENT_OnChatMessage(TwitchActorNameCache self, TwitchChatMessage a_obj)
        {
            if (a_obj.IsBroadcaster) return;
            float now = Time.realtimeSinceStartup;
            TwitchActorNameCache.__f_m_lastSpoke(self)[a_obj.ChatterUserId] = now;
            TwitchActorNameCache.Prune(ref TwitchActorNameCache.__f_m_lastSpoke(self), ref TwitchActorNameCache.__f_m_nextStalePruneTime(self), now, 60f, 600f);
            TwitchActorNameCache.Prune(ref TwitchActorNameCache.__f_m_cooldown(self), ref TwitchActorNameCache.__f_m_nextCooldownPruneTime(self), now, 60f, 300f);
            ChatterInfo chatter = new ChatterInfo(a_obj.ChatterUserId, a_obj.ChatterLogin, a_obj.ChatterDisplayName);
            List<ChatterInfo> rolling = TwitchActorNameCache.__f_m_rollingChatParticipants(self);
            rolling.Remove(chatter);
            TwitchActorNameCache.__f_m_rollingChatParticipants(self).Add(chatter);
            if (TwitchActorNameCache.__f_m_rollingChatParticipants(self).Count > 30)
                TwitchActorNameCache.__f_m_rollingChatParticipants(self).RemoveAt(0);
        }

        [Restores(NC, "Prune")]
        public static void NameCache_Prune(ref Dictionary<string, float> a_data, ref float a_nextPruneTime, float a_now, float a_pruneInterval, float a_timeThreshold)
        {
            if (a_nextPruneTime > a_now) return;
            a_nextPruneTime = a_now + a_pruneInterval;
            using (ThreadSafeListPool<string>.Get(out List<string> toRemove))
            {
                foreach (KeyValuePair<string, float> pair in a_data)
                {
                    if (a_now - pair.Value >= a_timeThreshold) toRemove.Add(pair.Key);
                }
                foreach (string key in toRemove) a_data.Remove(key);
            }
        }

        [Restores(NC, "TryAssignName", IsStatic = false)]
        public static void NameCache_TryAssignName(TwitchActorNameCache self, int a_actorId)
        {
            TwitchSDKManager manager = SingletonManager<TwitchSDKManager>.Instance;
            if (!manager.IsAuthenticated) return; // approx: inlined get_IsAuthenticated (restored, same body)
            if (SingletonManager<TwitchSDKManager>.Instance.ChatterList == null) return;
            IReadOnlyList<ChatterInfo> chatters = TwitchChatterList.__f_m_chatters(SingletonManager<TwitchSDKManager>.Instance.ChatterList);
            int count = SingletonManager<TwitchSDKManager>.Instance.ChatterList.Count; // approx: inlined get_Count (restored, same body)
            List<ChatterInfo> rolling = TwitchActorNameCache.__f_m_rollingChatParticipants(self);
            if (self.TryAssignName(a_actorId, rolling.Count, rolling)) return;
            self.TryAssignName(a_actorId, count, chatters);
        }

        [Restores(NC, "TryAssignName", IsStatic = false)]
        public static bool NameCache_TryAssignNameFrom(TwitchActorNameCache self, int a_actorId, int a_chatterCount, IReadOnlyList<ChatterInfo> a_chatters)
        {
            if (a_chatterCount == 0) return false;
            float now = Time.realtimeSinceStartup;
            int start = Rando.transitory.Next(0, a_chatterCount);
            for (int i = 0; i < a_chatterCount; i++)
            {
                ChatterInfo chatter = a_chatters[(start + i) % a_chatterCount];
                if (TwitchActorNameCache.__f_m_userIdToActorId(self).ContainsKey(chatter.UserId)) continue;
                if (TwitchActorNameCache.__f_m_cooldown(self).TryGetValue(chatter.UserId, out float since) && 300f > now - since) continue;
                if (chatter.UserId == SingletonManager<TwitchSDKManager>.Instance.BroadcasterId) continue; // approx: inlined get_BroadcasterId (restored, same body)
                if (self.IsLurker(chatter, now)) continue;
                self.Register(chatter, a_actorId);
                return true;
            }
            return false;
        }

        [Restores(NC, "IsLurker")]
        public static bool NameCache_IsLurker(TwitchActorNameCache self, ChatterInfo a_chatter, float a_now)
        {
            if (!TwitchActorNameCache.__f_m_lastSpoke(self).TryGetValue(a_chatter.UserId, out float lastSpoke)) return true;
            return a_now - lastSpoke >= 600f;
        }

        [Restores(NC, "Register")]
        public static void NameCache_Register(TwitchActorNameCache self, ChatterInfo a_chatterInfo, int a_actorId)
        {
            if (!ActorComponent.Components.TryGet(a_actorId, out ActorComponent actorC)) return;
            if (TwitchActorNameCache.__f_m_actorIdToUserId(self).ContainsKey(a_actorId)) return;
            actorC.CustomUserString = a_chatterInfo.DisplayName;
            actorC.Commit(true);
            TwitchActorNameCache.__f_m_userIdToActorId(self).Add(a_chatterInfo.UserId, a_actorId);
            TwitchActorNameCache.__f_m_actorIdToUserId(self).Add(a_actorId, a_chatterInfo.UserId);
        }

        [Restores(NC, "TryClear")]
        public static void NameCache_TryClear(TwitchActorNameCache self, int a_actorId)
        {
            if (!TwitchActorNameCache.__f_m_actorIdToUserId(self).Remove(a_actorId, out string userId)) return;
            TwitchActorNameCache.__f_m_userIdToActorId(self).Remove(userId);
            TwitchActorNameCache.__f_m_cooldown(self)[userId] = Time.realtimeSinceStartup;
        }

        [Restores(NC, "TryGetActorIdForUserId")]
        public static bool NameCache_TryGetActorIdForUserId(TwitchActorNameCache self, string a_userId, out int a_actorId)
        {
            return TwitchActorNameCache.__f_m_userIdToActorId(self).TryGetValue(a_userId, out a_actorId);
        }

        [Restores(NC, "TryGetUserIdForActorId")]
        public static bool NameCache_TryGetUserIdForActorId(TwitchActorNameCache self, int a_actorId, out string a_userId)
        {
            return TwitchActorNameCache.__f_m_actorIdToUserId(self).TryGetValue(a_actorId, out a_userId);
        }

        // ---------------- TwitchChatterList ----------------
        [Restores(CL, "get_Chatters")]
        public static IReadOnlyList<ChatterInfo> ChatterList_GetChatters(TwitchChatterList self)
        {
            return TwitchChatterList.__f_m_chatters(self);
        }

        [Restores(CL, "get_Count")]
        public static int ChatterList_GetCount(TwitchChatterList self)
        {
            return TwitchChatterList.__f_m_chatters(self).Count;
        }

        [Restores(CL, "get_IsRunning")]
        public static bool ChatterList_GetIsRunning(TwitchChatterList self)
        {
            Task run = TwitchChatterList.__f_m_runTask(self);
            return run != null && !run.IsCompleted;
        }

        [Restores(CL, ".ctor")]
        public static void ChatterList_Ctor(TwitchChatterList self, TwitchApi a_api, float a_pollIntervalSeconds)
        {
            TwitchChatterList.__f_m_chatters(self) = Array.Empty<ChatterInfo>();
            if (a_api == null) throw new ArgumentNullException("a_api");
            TwitchChatterList.__f_m_api(self) = a_api;
            float seconds = 10f > a_pollIntervalSeconds ? 10f : a_pollIntervalSeconds;
            TwitchChatterList.__f_m_intervalMs(self) = (int)(seconds * 1000f);
        }

        [Restores(CL, "Dispose")]
        public static void ChatterList_Dispose(TwitchChatterList self)
        {
            if (TwitchChatterList.__f_m_cts(self) != null) TwitchChatterList.__f_m_cts(self).Cancel();
            if (TwitchChatterList.__f_m_cts(self) != null) TwitchChatterList.__f_m_cts(self).Dispose();
        }

        [Restores(CL, "Start")]
        public static void ChatterList_Start(TwitchChatterList self)
        {
            Task run = TwitchChatterList.__f_m_runTask(self);
            if (run != null && !run.IsCompleted) return;
            TwitchChatterList.__f_m_cts(self) = new CancellationTokenSource();
            TwitchChatterList.__f_m_runTask(self) = Task.Run(() => self.RunAsync(TwitchChatterList.__f_m_cts(self).Token)); // <Start>b__14_0
        }

        // ---------------- EventSubClient (synchronous) ----------------
        [Restores(ES, "add_ChatMessageReceived")] public static void ES_AddChatMessageReceived(EventSubClient self, Action<TwitchChatMessage> value) { P7TwitchAA.AddDelegate(ref EventSubClient.__f_ChatMessageReceived(self), value); }
        [Restores(ES, "remove_ChatMessageReceived")] public static void ES_RemoveChatMessageReceived(EventSubClient self, Action<TwitchChatMessage> value) { P7TwitchAA.RemoveDelegate(ref EventSubClient.__f_ChatMessageReceived(self), value); }
        [Restores(ES, "add_ConnectionStateChanged")] public static void ES_AddConnectionStateChanged(EventSubClient self, Action<bool> value) { P7TwitchAA.AddDelegate(ref EventSubClient.__f_ConnectionStateChanged(self), value); }
        [Restores(ES, "remove_ConnectionStateChanged")] public static void ES_RemoveConnectionStateChanged(EventSubClient self, Action<bool> value) { P7TwitchAA.RemoveDelegate(ref EventSubClient.__f_ConnectionStateChanged(self), value); }
        [Restores(ES, "add_AuthenticationLost")] public static void ES_AddAuthenticationLost(EventSubClient self, Action value) { P7TwitchAA.AddDelegate(ref EventSubClient.__f_AuthenticationLost(self), value); }
        [Restores(ES, "remove_AuthenticationLost")] public static void ES_RemoveAuthenticationLost(EventSubClient self, Action value) { P7TwitchAA.RemoveDelegate(ref EventSubClient.__f_AuthenticationLost(self), value); }

        [Restores(ES, ".ctor")]
        public static void ES_Ctor(EventSubClient self, TwitchApi a_api, TwitchThreadDispatcher a_dispatcher)
        {
            EventSubClient.__f_m_recvBuffer(self) = new byte[8192];
            EventSubClient.__f_m_recvMs(self) = new MemoryStream(8192);
            EventSubClient.__f_m_keepAliveTimeoutSeconds(self) = 10;
            if (a_api == null) throw new ArgumentNullException("a_api");
            EventSubClient.__f_m_api(self) = a_api;
            if (a_dispatcher == null) throw new ArgumentNullException("a_dispatcher");
            EventSubClient.__f_m_dispatcher(self) = a_dispatcher;
        }

        [Restores(ES, "Start")]
        public static void ES_Start(EventSubClient self)
        {
            Task run = EventSubClient.__f_m_runTask(self);
            if (run != null && !run.IsCompleted) return;
            EventSubClient.__f_m_authLost(self) = false;
            EventSubClient.__f_m_cts(self) = new CancellationTokenSource();
            EventSubClient.__f_m_runTask(self) = Task.Run(() => self.RunAsync(EventSubClient.__f_m_cts(self).Token)); // <Start>b__22_0
        }

        [Restores(ES, "Marshal")]
        public static void ES_Marshal(EventSubClient self, Action a_action)
        {
            EventSubClient.__f_m_dispatcher(self).Enqueue(a_action); // approx: inlined TwitchThreadDispatcher.Enqueue (restored, same body)
        }

        [Restores(ES, "SetConnectionState")]
        public static void ES_SetConnectionState(EventSubClient self, bool a_up)
        {
            if (EventSubClient.__f_m_connectionUp(self) == a_up) return;
            EventSubClient.__f_m_connectionUp(self) = a_up;
            Action notify = () => { Action<bool> h = EventSubClient.__f_ConnectionStateChanged(self); if (h != null) h(a_up); }; // <>c__DisplayClass25_0.b__0
            EventSubClient.__f_m_dispatcher(self).Enqueue(notify); // approx: inlined TwitchThreadDispatcher.Enqueue (restored, same body)
        }

        [Restores(ES, "SafeDispose")]
        public static void ES_SafeDispose(ClientWebSocket a_socket)
        {
            try
            {
                if (a_socket != null) a_socket.Dispose();
            }
            catch (Exception) // handler is empty (catch type read from the funclet)
            {
            }
        }

        [Restores(ES, "Dispose")]
        public static void ES_Dispose(EventSubClient self)
        {
            if (EventSubClient.__f_m_cts(self) != null) EventSubClient.__f_m_cts(self).Cancel();
            if (EventSubClient.__f_m_cts(self) != null) EventSubClient.__f_m_cts(self).Dispose();
            EventSubClient.__f_m_recvMs(self).Close();
        }

        // ---------------- TwitchCommandRouter (simple members) ----------------
        [Restores(CR, ".ctor")]
        public static void Router_Ctor(TwitchCommandRouter self, TwitchSDKManager a_manager)
        {
            TwitchCommandRouter.__f_m_authorizedDevelopers(self) = new HashSet<string>();
            TwitchCommandRouter.__f_m_pendingCommands(self) = new List<TwitchCommandRouter.PendingCommand>();
            TwitchCommandRouter.__f_m_commandHistory(self) = new Dictionary<string, List<TwitchCommandRouter.History>>();
            if (a_manager == null) throw new ArgumentNullException("a_manager");
            TwitchCommandRouter.__f_m_manager(self) = a_manager;
        }

        [Restores(CR, "Bind")]
        public static void Router_Bind(TwitchCommandRouter self)
        {
            if (TwitchCommandRouter.__f_m_subscribed(self)) return;
            P7TwitchAA.SdkSubscribe(TwitchCommandRouter.__f_m_manager(self), "ChatMessageReceived", new Action<TwitchChatMessage>(self.EVENT_OnChatMessageReceived), true); // approx: event name ambiguous with its field (CS0229): accessor called by reflection
            SingletonManager<CalendarManager>.Instance.OnNewMinute.AddListener(new Action(self.EVENT_OnNewMinute));
            TwitchCommandRouter.__f_m_subscribed(self) = true;
        }

        [Restores(CR, "Dispose")]
        public static void Router_Dispose(TwitchCommandRouter self)
        {
            if (!TwitchCommandRouter.__f_m_subscribed(self)) return;
            P7TwitchAA.SdkSubscribe(TwitchCommandRouter.__f_m_manager(self), "ChatMessageReceived", new Action<TwitchChatMessage>(self.EVENT_OnChatMessageReceived), false); // approx: event name ambiguous with its field (CS0229): accessor called by reflection
            SingletonManager<CalendarManager>.Instance.OnNewMinute.RemoveListener(new Action(self.EVENT_OnNewMinute));
            TwitchCommandRouter.__f_m_subscribed(self) = false;
            TwitchCommandRouter.__f_m_pendingCommands(self).Clear();
            TwitchCommandRouter.__f_m_commandHistory(self).Clear();
        }

        [Restores(CR, "EVENT_OnNewMinute")]
        public static void Router_EVENT_OnNewMinute(TwitchCommandRouter self)
        {
            self.TryProcessPending();
        }

        [Restores(CR, "EVENT_OnChatMessageReceived")]
        public static void Router_EVENT_OnChatMessageReceived(TwitchCommandRouter self, TwitchChatMessage a_msg)
        {
            if (a_msg == null || string.IsNullOrEmpty(a_msg.Text)) return;
            self.ProcessChatMessage(a_msg.ChatterUserId, a_msg.Text);
        }
    }
}
