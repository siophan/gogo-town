using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Core.Actors.Modules;
using Core.Calendar;
using Core.Managers;
using Core.Twitch;
using Core.Twitch.Commands;
using UnityEngine;

namespace GGT.Recovery.States
{
    // Pass par7, area "twitchA" (part E): TwitchSDKManager async void flows and TwitchChatterList polling.
    public static class P7TwitchAE
    {
        const string SDK = "Core.Twitch.TwitchSDKManager";
        const string CL = "Core.Twitch.TwitchChatterList";
        const string CR = "Core.Twitch.TwitchCommandRouter";
        const string HI = "Core.Twitch.TwitchCommandRouter/History";

        // ---------------- TwitchSDKManager ----------------
        [Restores(SDK, "StartAsync")]
        public static async void SDK_StartAsync(TwitchSDKManager self)
        {
            CancellationToken ct = self.BeginRun();
            try
            {
                if (await self.m_auth.LoadAsync(ct))
                {
                    await self.m_auth.GetValidAccessTokenAsync(ct);
                    Action authenticated = P7TwitchAA.SdkEventValue<Action>(self, "Authenticated");
                    if (authenticated != null) authenticated();
                    self.m_eventSub.Start();
                    self.m_chatterList.Start();
                }
            }
            catch (TwitchNeedsReauthException)
            {
                Action needsReauth = P7TwitchAA.SdkEventValue<Action>(self, "NeedsReauthentication");
                if (needsReauth != null) needsReauth();
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
        }

        [Restores(SDK, "StopAsync")]
        public static async void SDK_StopAsync(TwitchSDKManager self)
        {
            if (self.m_runCts != null) self.m_runCts.Cancel();
            if (self.m_eventSub != null) await self.m_eventSub.StopAsync();
            if (self.m_chatterList != null) await self.m_chatterList.StopAsync();
            if (self.m_runCts != null) self.m_runCts.Dispose();
            self.m_runCts = null;
        }

        [Restores(SDK, "OnDestroyAsync")]
        public static async void SDK_OnDestroyAsync(TwitchSDKManager self)
        {
            if (self.m_runCts != null) self.m_runCts.Cancel();
            if (self.m_lifetimeCts != null) self.m_lifetimeCts.Cancel();
            if (self.m_eventSub != null) await self.m_eventSub.StopAsync();
            if (self.m_chatterList != null) await self.m_chatterList.StopAsync();
            if (self.m_chatterList != null) self.m_chatterList.Dispose();
            if (self.m_eventSub != null) self.m_eventSub.Dispose();
            if (self.m_httpClient != null) self.m_httpClient.Dispose();
            if (self.m_runCts != null) self.m_runCts.Dispose();
            if (self.m_lifetimeCts != null) self.m_lifetimeCts.Dispose();
            if (self.m_actorNameCache != null) self.m_actorNameCache.Dispose(); // approx: TwitchActorNameCache.Dispose inlined natively (restored, same body)
        }

        [Restores(SDK, "OnApplicationPause")]
        public static async void SDK_OnApplicationPause(TwitchSDKManager self, bool a_paused)
        {
            if (self.m_eventSub == null) return;
            if (a_paused)
            {
                self.m_wasActiveBeforePause = self.m_enabled && self.IsAuthenticated; // approx: get_IsAuthenticated inlined natively (restored, same body)
                await self.m_eventSub.StopAsync();
                if (self.m_chatterList != null) await self.m_chatterList.StopAsync();
            }
            else if (self.m_wasActiveBeforePause && self.m_enabled && self.IsAuthenticated) // approx: get_IsAuthenticated inlined natively (restored, same body)
            {
                self.m_eventSub.Start();
                if (self.m_chatterList != null) self.m_chatterList.Start();
            }
        }

        [Restores(SDK, "BeginAuthentication")]
        public static async void SDK_BeginAuthentication(TwitchSDKManager self)
        {
            CancellationToken ct = self.BeginRun();
            try
            {
                // <BeginAuthentication>b__69_0: queue the DeviceCodeReady notification on the main thread
                // (<>c__DisplayClass69_0.<BeginAuthentication>b__1); TwitchThreadDispatcher.Enqueue is inlined natively.
                await self.m_auth.AuthorizeWithDeviceFlowAsync(info =>
                {
                    self.m_dispatcher.Enqueue(() =>
                    {
                        Action<DeviceCodeInfo> ready = P7TwitchAA.SdkEventValue<Action<DeviceCodeInfo>>(self, "DeviceCodeReady");
                        if (ready != null) ready(info);
                    });
                }, ct);
                Action authenticated = P7TwitchAA.SdkEventValue<Action>(self, "Authenticated");
                if (authenticated != null) authenticated();
                self.m_eventSub.Start();
                self.m_chatterList.Start();
            }
            catch (OperationCanceledException)
            {
            }
            catch (TwitchNeedsReauthException e)
            {
                Action<string> failed = P7TwitchAA.SdkEventValue<Action<string>>(self, "AuthFailed");
                if (failed != null) failed(e.Message);
            }
            catch (Exception e)
            {
                Action<string> failed = P7TwitchAA.SdkEventValue<Action<string>>(self, "AuthFailed");
                if (failed != null) failed(e.Message);
                Debug.LogException(e);
            }
        }

        [Restores(SDK, "SignOut")]
        public static async void SDK_SignOut(TwitchSDKManager self)
        {
            try
            {
                if (self.m_eventSub != null) await self.m_eventSub.StopAsync();
                await self.m_auth.SignOutAsync(self.m_lifetimeCts.Token);
            }
            catch (Exception e) // approx: catch type not verifiable (FH4 metadata)
            {
                Debug.LogException(e);
            }
            finally
            {
                Action signedOut = P7TwitchAA.SdkEventValue<Action>(self, "SignedOut");
                if (signedOut != null) signedOut();
            }
        }

        [Restores(SDK, "OnAuthenticationLost")]
        public static async void SDK_OnAuthenticationLost(TwitchSDKManager self)
        {
            try
            {
                if (self.m_eventSub != null) await self.m_eventSub.StopAsync();
                await self.m_auth.SignOutAsync(self.m_lifetimeCts.Token);
            }
            catch (Exception e) // approx: catch type not verifiable (FH4 metadata)
            {
                Debug.LogException(e);
            }
            Action needsReauth = P7TwitchAA.SdkEventValue<Action>(self, "NeedsReauthentication");
            if (needsReauth != null) needsReauth();
        }

        // ---------------- TwitchChatterList ----------------
        [Restores(CL, "StopAsync")]
        public static async Task ChatterList_StopAsync(TwitchChatterList self)
        {
            if (TwitchChatterList.__f_m_cts(self) == null) return;
            TwitchChatterList.__f_m_cts(self).Cancel();
            try
            {
                if (TwitchChatterList.__f_m_runTask(self) != null)
                    await TwitchChatterList.__f_m_runTask(self).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
            }
            TwitchChatterList.__f_m_cts(self).Dispose();
            TwitchChatterList.__f_m_cts(self) = null;
            TwitchChatterList.__f_m_runTask(self) = null;
            TwitchChatterList.__f_m_chatters(self) = Array.Empty<ChatterInfo>();
        }

        [Restores(CL, "RefreshNowAsync")]
        public static async Task ChatterList_RefreshNowAsync(TwitchChatterList self, CancellationToken a_ct)
        {
            List<ChatterInfo> chatters = await TwitchChatterList.__f_m_api(self).GetChattersAsync(a_ct).ConfigureAwait(false);
            TwitchChatterList.__f_m_chatters(self) = chatters;
        }

        [Restores(CL, "RunAsync")]
        public static async Task ChatterList_RunAsync(TwitchChatterList self, CancellationToken a_ct)
        {
            while (!a_ct.IsCancellationRequested)
            {
                try
                {
                    List<ChatterInfo> chatters = await TwitchChatterList.__f_m_api(self).GetChattersAsync(a_ct).ConfigureAwait(false);
                    TwitchChatterList.__f_m_chatters(self) = chatters;
                }
                catch (OperationCanceledException) when (a_ct.IsCancellationRequested)
                {
                    return;
                }
                catch (TwitchNeedsReauthException)
                {
                    return;
                }
                catch (Exception)
                {
                }
                await Task.Delay(TwitchChatterList.__f_m_intervalMs(self), a_ct).ConfigureAwait(false);
            }
        }

        // ---------------- TwitchCommandRouter ----------------
        [Restores(CR, "ProcessChatMessage")]
        public static void Router_ProcessChatMessage(TwitchCommandRouter self, string a_userId, string a_text)
        {
            if (a_text == null || a_text.Length == 0 || a_text.Length < 2 || a_text[0] != '!') return;
            bool isDev = TwitchCommandRouter.__f_m_authorizedDevelopers(self).Contains(a_userId);
            TwitchActorNameCache nameCache = TwitchCommandRouter.__f_m_manager(self).m_actorNameCache;
            bool isTourist = TwitchActorNameCache.__f_m_userIdToActorId(nameCache).TryGetValue(a_userId, out int actorId); // approx: TryGetActorIdForUserId inlined natively (restored, same body)
            if (!isDev || isTourist)
            {
                if (!isTourist) return;
                if (!VisualModule.Component.Components.TryGet(actorId, out VisualModule.Component visual)) return;
                if (visual.State != VisualModule.Component.EState.Visible) return; // approx: State test inlined natively (likely an inlined IsVisible)
            }
            string body = a_text.Substring(1, a_text.Length - 1);
            int space = body.IndexOf(' ');
            string keyword, args;
            if (space < 0)
            {
                args = string.Empty;
                keyword = body;
            }
            else
            {
                keyword = body.Substring(0, space);
                args = body.Substring(space + 1, body.Length - (space + 1)).Trim();
            }
            if (isTourist)
            {
                if (keyword == "chat")
                {
                    TwitchCommandRouter.__f_m_manager(self).m_actorNameCache.OnChatMessage?.Invoke(a_userId, args);
                    return;
                }
                if (self.HasPendingCommand(a_userId)) return;
            }
            if (TwitchCommandRouter.__f_m_manager(self).m_twitchCommands.TryTrigger(a_userId, isDev, isTourist, actorId, keyword, self, out TwitchCommand.EFailReason reason))
            {
                if (isTourist) self.AddToHistory(a_userId, keyword);
            }
            else if (reason == TwitchCommand.EFailReason.Delay)
            {
                // approx: AddToPending inlined natively (restored, same body)
                if (!self.HasPendingCommand(a_userId))
                    TwitchCommandRouter.__f_m_pendingCommands(self).Add(new TwitchCommandRouter.PendingCommand { UserId = a_userId, TouristId = actorId, Command = keyword });
            }
        }

        [Restores(CR, "AddToHistory")]
        public static void Router_AddToHistory(TwitchCommandRouter self, string a_userId, string a_keyword)
        {
            int minute = SingletonManager<CalendarManager>.Instance.m_time.MinuteCount; // approx: CalendarManager.get_Time inlined natively
            TwitchCommandRouter.__f_m_commandHistory(self).TryAdd(a_userId, new List<TwitchCommandRouter.History>());
            List<TwitchCommandRouter.History> list = TwitchCommandRouter.__f_m_commandHistory(self)[a_userId];
            for (int i = 0; i < list.Count; i++)
            {
                TwitchCommandRouter.History h = list[i];
                if (h.Command == a_keyword)
                {
                    h.AddTrigger(minute); // native inlines History.AddTrigger (restored, same body)
                    list[i] = h;
                    return;
                }
            }
            TwitchCommandRouter.__f_m_commandHistory(self)[a_userId].Add(new TwitchCommandRouter.History { Command = a_keyword, TotalTriggerCount = 1, LastTriggerMinute = minute });
        }

        [Restores(CR, "HasPendingCommand")]
        public static bool Router_HasPendingCommand(TwitchCommandRouter self, string a_id)
        {
            foreach (TwitchCommandRouter.PendingCommand pending in TwitchCommandRouter.__f_m_pendingCommands(self))
            {
                if (pending.UserId == a_id) return true;
            }
            return false;
        }

        [Restores(CR, "AddToPending")]
        public static void Router_AddToPending(TwitchCommandRouter self, string a_id, string a_keyword, int a_touristId)
        {
            if (self.HasPendingCommand(a_id)) return;
            TwitchCommandRouter.__f_m_pendingCommands(self).Add(new TwitchCommandRouter.PendingCommand { UserId = a_id, TouristId = a_touristId, Command = a_keyword });
        }

        [Restores(CR, "TryProcessPending")]
        public static void Router_TryProcessPending(TwitchCommandRouter self)
        {
            for (int i = TwitchCommandRouter.__f_m_pendingCommands(self).Count - 1; i >= 0; i--)
            {
                TwitchCommandRouter.PendingCommand pending = TwitchCommandRouter.__f_m_pendingCommands(self)[i];
                self.ProcessPending(ref pending, out bool remove); // approx: ProcessPending inlined natively (restored, same body)
                if (remove) TwitchCommandRouter.__f_m_pendingCommands(self).RemoveAt(i);
                else TwitchCommandRouter.__f_m_pendingCommands(self)[i] = pending;
            }
        }

        [Restores(CR, "ProcessPending")]
        public static void Router_ProcessPending(TwitchCommandRouter self, ref TwitchCommandRouter.PendingCommand a_pending, out bool a_removeFromList)
        {
            a_removeFromList = false;
            if (!TwitchCommandRouter.__f_m_manager(self).m_twitchCommands.TryTrigger(a_pending.UserId, false, true, a_pending.TouristId, a_pending.Command, self, out TwitchCommand.EFailReason reason))
            {
                if (reason != TwitchCommand.EFailReason.Deny)
                {
                    a_pending.AttemptCount++;
                    a_removeFromList = a_pending.AttemptCount > 4;
                    return;
                }
            }
            else
            {
                self.AddToHistory(a_pending.UserId, a_pending.Command);
            }
            a_removeFromList = true;
        }

        [Restores(HI, "AddTrigger")]
        public static void History_AddTrigger(ref TwitchCommandRouter.History self, int a_minuteCount)
        {
            self.TotalTriggerCount++;
            self.LastTriggerMinute = a_minuteCount;
        }
    }
}
