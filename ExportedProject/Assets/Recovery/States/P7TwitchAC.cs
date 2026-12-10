using System;
using System.Collections.Generic;
using System.IO;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Core.Twitch;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace GGT.Recovery.States
{
    // Pass par7, area "twitchA" (part C): EventSubClient asynchronous members (EventSub WebSocket client).
    // Endpoint: wss://eventsub.wss.twitch.tv/ws (plus the reconnect_url Twitch sends in session_reconnect).
    public static class P7TwitchAC
    {
        const string ES = "Core.Twitch.EventSubClient";
        const string EventSubUrl = "wss://eventsub.wss.twitch.tv/ws";

        [Restores(ES, "StopAsync")]
        public static async Task ES_StopAsync(EventSubClient self)
        {
            if (EventSubClient.__f_m_cts(self) == null) return;
            EventSubClient.__f_m_cts(self).Cancel();
            try
            {
                if (EventSubClient.__f_m_runTask(self) != null)
                    await EventSubClient.__f_m_runTask(self).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
            }
            EventSubClient.__f_m_cts(self).Dispose();
            EventSubClient.__f_m_cts(self) = null;
            EventSubClient.__f_m_runTask(self) = null;
        }

        [Restores(ES, "RunAsync")]
        public static async Task ES_RunAsync(EventSubClient self, CancellationToken a_ct)
        {
            string url = EventSubUrl;
            bool isReconnect = false;
            int backoffMs = 1000;
            while (!a_ct.IsCancellationRequested)
            {
                ClientWebSocket socket = null;
                bool keepState = false;
                try
                {
                    socket = new ClientWebSocket();
                    if (!P7Gates.IsOn("net:twitch")) // approx: gated by P7Gates (net:twitch), off by default; off = the native failed-connect path (catch (Exception) below)
                    {
                        url = EventSubUrl;
                        isReconnect = false;
                    }
                    else
                    {
                        await socket.ConnectAsync(new Uri(url), a_ct).ConfigureAwait(false);
                        string reconnectUrl = await self.ReceiveLoopAsync(socket, isReconnect, a_ct).ConfigureAwait(false);
                        if (EventSubClient.__f_m_authLost(self)) break;
                        backoffMs = 1000;
                        if (!string.IsNullOrEmpty(reconnectUrl))
                        {
                            url = reconnectUrl;
                            isReconnect = true;
                            keepState = true;
                            continue;
                        }
                        url = EventSubUrl;
                        isReconnect = false;
                    }
                }
                catch (OperationCanceledException) when (a_ct.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception)
                {
                    url = EventSubUrl;
                    isReconnect = false;
                }
                finally
                {
                    EventSubClient.SafeDispose(socket);
                    if (!keepState) self.SetConnectionState(false);
                }
                if (a_ct.IsCancellationRequested) break;
                try
                {
                    await Task.Delay(backoffMs, a_ct).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                backoffMs = Math.Min(backoffMs * 2, 30000);
            }
            self.SetConnectionState(false);
        }

        [Restores(ES, "ReceiveLoopAsync")]
        public static async Task<string> ES_ReceiveLoopAsync(EventSubClient self, ClientWebSocket a_socket, bool a_isReconnect, CancellationToken a_ct)
        {
            while (a_socket.State == WebSocketState.Open && !a_ct.IsCancellationRequested)
            {
                using (CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(new CancellationToken[] { a_ct }))
                {
                    timeout.CancelAfter(TimeSpan.FromSeconds(EventSubClient.__f_m_keepAliveTimeoutSeconds(self) + 5));
                    try
                    {
                        string raw = await self.ReceiveMessageAsync(a_socket, timeout.Token).ConfigureAwait(false);
                        if (raw == null) return null;
                        string reconnectUrl = await self.HandleMessageAsync(raw, a_isReconnect, a_ct).ConfigureAwait(false);
                        if (reconnectUrl != null) return reconnectUrl;
                        if (EventSubClient.__f_m_authLost(self)) return null;
                        a_isReconnect = true;
                    }
                    catch (OperationCanceledException) when (!a_ct.IsCancellationRequested)
                    {
                        Debug.LogWarning("#Twitch# EventSub keepalive timeout; reconnecting");
                        return null;
                    }
                }
            }
            return null;
        }

        [Restores(ES, "HandleMessageAsync")]
        public static async Task<string> ES_HandleMessageAsync(EventSubClient self, string a_raw, bool a_isReconnect, CancellationToken a_ct)
        {
            JObject root = JObject.Parse(a_raw);
            string messageType = (string)root["metadata"]?["message_type"];
            if (messageType == "session_welcome")
            {
                JToken session = root["payload"]?["session"];
                EventSubClient.__f_m_keepAliveTimeoutSeconds(self) = ((int?)session?["keepalive_timeout_seconds"]) ?? 10;
                if (a_isReconnect)
                {
                    self.SetConnectionState(true);
                    return null;
                }
                string sessionId = (string)session?["id"];
                try
                {
                    await EventSubClient.__f_m_api(self).CreateChatMessageSubscriptionAsync(sessionId, a_ct).ConfigureAwait(false);
                }
                catch (TwitchNeedsReauthException)
                {
                    EventSubClient.__f_m_authLost(self) = true;
                    self.Marshal(() => { Action h = EventSubClient.__f_AuthenticationLost(self); if (h != null) h(); }); // <HandleMessageAsync>b__30_1; approx: Marshal inlined natively (same body)
                    return null;
                }
                catch (Exception ex)
                {
                    Debug.LogError("[Twitch] Could not subscribe to chat: " + ex.Message);
                    return null;
                }
                self.SetConnectionState(true);
                return null;
            }
            if (messageType == "session_keepalive") return null;
            if (messageType == "session_reconnect")
            {
                return (string)root["payload"]?["session"]?["reconnect_url"];
            }
            if (messageType == "revocation")
            {
                string status = (string)root["payload"]?["subscription"]?["status"];
                if (status == "authorization_revoked" || status == "user_removed")
                {
                    EventSubClient.__f_m_authLost(self) = true;
                    self.Marshal(() => { Action h = EventSubClient.__f_AuthenticationLost(self); if (h != null) h(); }); // <HandleMessageAsync>b__30_0; approx: Marshal inlined natively (same body)
                }
            }
            else if (messageType == "notification")
            {
                string subscriptionType = (string)root["metadata"]?["subscription_type"];
                if (subscriptionType == "channel.chat.message")
                {
                    TwitchChatMessage msg = EventSubClient.ParseChatMessage(root["payload"]?["event"] as JObject);
                    if (msg != null)
                    {
                        self.Marshal(() => { Action<TwitchChatMessage> h = EventSubClient.__f_ChatMessageReceived(self); if (h != null) h(msg); }); // <>c__DisplayClass30_0.<HandleMessageAsync>b__2; approx: Marshal inlined natively (same body)
                    }
                }
            }
            return null;
        }

        // <ParseChatMessage>g__HasBadge|31_0 (local function) is written inline here; it is not bound separately.
        [Restores(ES, "ParseChatMessage")]
        public static TwitchChatMessage ES_ParseChatMessage(JObject a_obj)
        {
            if (a_obj == null) return null;
            TwitchChatMessage msg = new TwitchChatMessage();
            msg.MessageId = (string)a_obj["message_id"];
            msg.ChatterUserId = (string)a_obj["chatter_user_id"];
            msg.ChatterLogin = (string)a_obj["chatter_user_login"];
            msg.ChatterDisplayName = (string)a_obj["chatter_user_name"];
            msg.Text = (string)a_obj["message"]?["text"] ?? string.Empty;
            msg.Color = (string)a_obj["color"] ?? string.Empty;
            msg.IsBroadcaster = HasBadge("broadcaster", a_obj);
            msg.IsModerator = HasBadge("moderator", a_obj);
            msg.IsVip = HasBadge("vip", a_obj);
            msg.IsSubscriber = HasBadge("subscriber", a_obj) || HasBadge("founder", a_obj);
            msg.ReceivedUtc = DateTime.UtcNow;
            return msg;
        }

        // Body of EventSubClient.<ParseChatMessage>g__HasBadge|31_0.
        static bool HasBadge(string a_setId, JObject a_obj)
        {
            if (a_obj["badges"] is JArray badges)
            {
                foreach (JToken badge in badges)
                {
                    if ((string)badge["set_id"] == a_setId) return true;
                }
            }
            return false;
        }

        [Restores(ES, "ReceiveMessageAsync")]
        public static async Task<string> ES_ReceiveMessageAsync(EventSubClient self, ClientWebSocket a_socket, CancellationToken a_ct)
        {
            EventSubClient.__f_m_recvMs(self).SetLength(0L);
            WebSocketReceiveResult result;
            do
            {
                result = await a_socket.ReceiveAsync(new ArraySegment<byte>(EventSubClient.__f_m_recvBuffer(self)), a_ct).ConfigureAwait(false);
                if (result.MessageType == WebSocketMessageType.Close)
                {
                    await a_socket.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, string.Empty, a_ct).ConfigureAwait(false);
                    return null;
                }
                EventSubClient.__f_m_recvMs(self).Write(EventSubClient.__f_m_recvBuffer(self), 0, result.Count);
            }
            while (!result.EndOfMessage);
            Encoding utf8 = Encoding.UTF8;
            MemoryStream ms = EventSubClient.__f_m_recvMs(self);
            return utf8.GetString(ms.GetBuffer(), 0, (int)ms.Length);
        }
    }
}
