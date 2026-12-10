using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Core.Twitch;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace GGT.Recovery.States
{
    // Pass par7, area "twitchA" (part D): TwitchAuth (OAuth device flow / refresh / validate), TwitchApi (Helix),
    // TokenStore.FileTokenStore (token file). Endpoints: https://id.twitch.tv/oauth2/{device,token,validate},
    // https://api.twitch.tv/helix/{eventsub/subscriptions, chat/chatters?...}.
    public static class P7TwitchAD
    {
        const string AU = "Core.Twitch.TwitchAuth";
        const string API = "Core.Twitch.TwitchApi";
        const string FTS = "Core.Twitch.TokenStore/FileTokenStore";
        const string DeviceUrl = "https://id.twitch.tv/oauth2/device";
        const string TokenUrl = "https://id.twitch.tv/oauth2/token";
        const string ValidateUrl = "https://id.twitch.tv/oauth2/validate";
        const string HelixBase = "https://api.twitch.tv/helix/";
        const string DeviceGrantType = "urn:ietf:params:oauth:grant-type:device_code";

        // ---------------- TwitchAuth ----------------
        [Restores(AU, ".ctor")]
        public static void Auth_Ctor(TwitchAuth self, TwitchConfig a_config, TokenStore.ITokenStore a_store, HttpClient a_http)
        {
            TwitchAuth.__f_m_refreshGate(self) = new SemaphoreSlim(1, 1);
            if (a_config == null) throw new ArgumentNullException("a_config");
            TwitchAuth.__f_m_config(self) = a_config;
            if (a_store == null) throw new ArgumentNullException("a_store");
            TwitchAuth.__f_m_store(self) = a_store;
            if (a_http == null) throw new ArgumentNullException("a_http");
            TwitchAuth.__f_m_http(self) = a_http;
        }

        [Restores(AU, "get_IsAuthenticated")]
        public static bool Auth_GetIsAuthenticated(TwitchAuth self)
        {
            TokenStore.TwitchTokens cur = TwitchAuth.__bf_Current(self);
            return cur != null && cur.RefreshToken != null && cur.RefreshToken.Length > 0;
        }

        [Restores(AU, "get_BroadcasterId")]
        public static string Auth_GetBroadcasterId(TwitchAuth self)
        {
            TokenStore.TwitchTokens cur = TwitchAuth.__bf_Current(self);
            return cur?.UserId;
        }

        [Restores(AU, "get_BroadcasterLogin")]
        public static string Auth_GetBroadcasterLogin(TwitchAuth self)
        {
            TokenStore.TwitchTokens cur = TwitchAuth.__bf_Current(self);
            return cur?.Login;
        }

        [Restores(AU, "LoadAsync")]
        public static async Task<bool> Auth_LoadAsync(TwitchAuth self, CancellationToken a_ct)
        {
            TokenStore.TwitchTokens loaded = await TwitchAuth.__f_m_store(self).LoadAsync(a_ct).ConfigureAwait(false);
            TwitchAuth.__bf_Current(self) = loaded;
            TokenStore.TwitchTokens cur = TwitchAuth.__bf_Current(self);
            return cur != null && cur.HasRefreshToken; // approx: get_HasRefreshToken inlined natively (restored, same body)
        }

        [Restores(AU, "AuthorizeWithDeviceFlowAsync")]
        public static async Task Auth_AuthorizeWithDeviceFlowAsync(TwitchAuth self, Action<DeviceCodeInfo> a_onCode, CancellationToken a_ct)
        {
            Dictionary<string, string> form = new Dictionary<string, string>();
            form["client_id"] = TwitchAuth.__f_m_config(self).ClientId;
            form["scopes"] = TwitchAuth.__f_m_config(self).ScopeString;
            string json = await self.PostFormAsync(DeviceUrl, form, a_ct).ConfigureAwait(false);
            TwitchAuth.DeviceResponse device = JsonConvert.DeserializeObject<TwitchAuth.DeviceResponse>(json);
            if (a_onCode != null) a_onCode(new DeviceCodeInfo(device.UserCode, device.VerificationUri, device.ExpiresIn));
            int intervalMs = Math.Max(1, device.Interval) * 1000;
            DateTime deadline = DateTime.UtcNow.AddSeconds(device.ExpiresIn);
            while (true)
            {
                a_ct.ThrowIfCancellationRequested();
                if (DateTime.UtcNow >= deadline) throw new TwitchNeedsReauthException("Device code expired before authorization");
                await Task.Delay(intervalMs, a_ct).ConfigureAwait(false);
                Dictionary<string, string> poll = new Dictionary<string, string>();
                poll["client_id"] = TwitchAuth.__f_m_config(self).ClientId;
                poll["scopes"] = TwitchAuth.__f_m_config(self).ScopeString;
                poll["device_code"] = device.DeviceCode;
                poll["grant_type"] = DeviceGrantType;
                if (!P7Gates.IsOn("net:twitch")) return; // approx: gated by P7Gates (net:twitch), off by default; off = give up polling without a request (unreachable when off: PostFormAsync above is gated too)
                using (HttpResponseMessage resp = await TwitchAuth.__f_m_http(self).PostAsync(TokenUrl, new FormUrlEncodedContent(poll), a_ct).ConfigureAwait(false))
                {
                    string body = await resp.Content.ReadAsStringAsync().ConfigureAwait(false);
                    if (resp.IsSuccessStatusCode)
                    {
                        TwitchAuth.TokenResponse token = JsonConvert.DeserializeObject<TwitchAuth.TokenResponse>(body);
                        await self.AdoptTokensAsync(token, a_ct, false).ConfigureAwait(false);
                        return;
                    }
                    string error = TwitchAuth.TryReadMessage(body);
                    if (error == "authorization_pending") continue;
                    if (error == "slow_down")
                    {
                        intervalMs += 1000;
                        continue;
                    }
                    throw new TwitchNeedsReauthException("Device flow failed: " + (error ?? body));
                }
            }
        }

        [Restores(AU, "GetValidAccessTokenAsync")]
        public static async Task<string> Auth_GetValidAccessTokenAsync(TwitchAuth self, CancellationToken a_ct)
        {
            TokenStore.TwitchTokens cur = TwitchAuth.__bf_Current(self);
            if (cur == null || string.IsNullOrEmpty(cur.RefreshToken)) throw new TwitchNeedsReauthException("No stored credentials");
            if (DateTime.UtcNow < TwitchAuth.__bf_Current(self).ExpiresAtUtc - TwitchAuth.__f_m_config(self).RefreshMargin)
                return TwitchAuth.__bf_Current(self).AccessToken;
            return await self.RefreshAsync(a_ct, false, null).ConfigureAwait(false);
        }

        [Restores(AU, "ForceRefreshAsync")]
        public static Task<string> Auth_ForceRefreshAsync(TwitchAuth self, string a_staleToken, CancellationToken a_ct)
        {
            return self.RefreshAsync(a_ct, true, a_staleToken);
        }

        [Restores(AU, "RefreshAsync")]
        public static async Task<string> Auth_RefreshAsync(TwitchAuth self, CancellationToken a_ct, bool a_force, string a_staleToken)
        {
            await TwitchAuth.__f_m_refreshGate(self).WaitAsync(a_ct).ConfigureAwait(false);
            try
            {
                if (a_force && a_staleToken != null && TwitchAuth.__bf_Current(self) != null
                    && TwitchAuth.__bf_Current(self).AccessToken != a_staleToken)
                    return TwitchAuth.__bf_Current(self).AccessToken;
                TokenStore.TwitchTokens cur = TwitchAuth.__bf_Current(self);
                if (cur == null || string.IsNullOrEmpty(cur.RefreshToken)) throw new TwitchNeedsReauthException("No refresh token available");
                Dictionary<string, string> form = new Dictionary<string, string>
                {
                    { "grant_type", "refresh_token" },
                    { "refresh_token", TwitchAuth.__bf_Current(self).RefreshToken },
                    { "client_id", TwitchAuth.__f_m_config(self).ClientId },
                };
                if (!P7Gates.IsOn("net:twitch")) return null; // approx: gated by P7Gates (net:twitch), off by default; off = no request, no token
                using (HttpResponseMessage resp = await TwitchAuth.__f_m_http(self).PostAsync(TokenUrl, new FormUrlEncodedContent(form), a_ct).ConfigureAwait(false))
                {
                    string body = await resp.Content.ReadAsStringAsync().ConfigureAwait(false);
                    if ((int)resp.StatusCode == 401 || (int)resp.StatusCode == 400)
                    {
                        await self.SignOutAsync(a_ct).ConfigureAwait(false);
                        throw new TwitchNeedsReauthException("Refresh token rejected; re-authorization required");
                    }
                    resp.EnsureSuccessStatusCode();
                    TwitchAuth.TokenResponse token = JsonConvert.DeserializeObject<TwitchAuth.TokenResponse>(body);
                    await self.AdoptTokensAsync(token, a_ct, true).ConfigureAwait(false);
                    return TwitchAuth.__bf_Current(self).AccessToken;
                }
            }
            finally
            {
                TwitchAuth.__f_m_refreshGate(self).Release();
            }
        }

        [Restores(AU, "SignOutAsync")]
        public static async Task Auth_SignOutAsync(TwitchAuth self, CancellationToken a_ct)
        {
            TwitchAuth.__bf_Current(self) = null;
            await TwitchAuth.__f_m_store(self).ClearAsync(a_ct).ConfigureAwait(false);
        }

        [Restores(AU, "ValidateAsync")]
        public static async Task<TwitchAuth.ValidateResponse> Auth_ValidateAsync(TwitchAuth self, string a_accessToken, CancellationToken a_ct)
        {
            using (HttpRequestMessage req = new HttpRequestMessage(HttpMethod.Get, ValidateUrl))
            {
                req.Headers.TryAddWithoutValidation("Authorization", "OAuth " + a_accessToken);
                if (!P7Gates.IsOn("net:twitch")) return null; // approx: gated by P7Gates (net:twitch), off by default; off = no request, no result
                using (HttpResponseMessage resp = await TwitchAuth.__f_m_http(self).SendAsync(req, a_ct).ConfigureAwait(false))
                {
                    string body = await resp.Content.ReadAsStringAsync().ConfigureAwait(false);
                    if (!resp.IsSuccessStatusCode)
                        throw new TwitchNeedsReauthException(string.Format("Token validation failed ({0})", (int)resp.StatusCode));
                    return JsonConvert.DeserializeObject<TwitchAuth.ValidateResponse>(body);
                }
            }
        }

        [Restores(AU, "AdoptTokensAsync")]
        public static async Task Auth_AdoptTokensAsync(TwitchAuth self, TwitchAuth.TokenResponse a_token, CancellationToken a_ct, bool a_reuseIdentity)
        {
            TwitchAuth.ValidateResponse validated = await self.ValidateAsync(a_token.AccessToken, a_ct).ConfigureAwait(false);
            TwitchAuth.__bf_Current(self) = new TokenStore.TwitchTokens
            {
                AccessToken = a_token.AccessToken,
                RefreshToken = a_token.RefreshToken,
                ExpiresAtUtc = DateTime.UtcNow.AddSeconds(a_token.ExpiresIn),
                Scopes = a_token.Scope ?? validated.Scopes,
                UserId = a_reuseIdentity ? (TwitchAuth.__bf_Current(self)?.UserId ?? validated.UserId) : validated.UserId,
                Login = a_reuseIdentity ? (TwitchAuth.__bf_Current(self)?.Login ?? validated.Login) : validated.Login,
            };
            await TwitchAuth.__f_m_store(self).SaveAsync(TwitchAuth.__bf_Current(self), a_ct).ConfigureAwait(false);
        }

        [Restores(AU, "PostFormAsync")]
        public static async Task<string> Auth_PostFormAsync(TwitchAuth self, string a_url, Dictionary<string, string> a_form, CancellationToken a_ct)
        {
            if (!P7Gates.IsOn("net:twitch")) return null; // approx: gated by P7Gates (net:twitch), off by default; off = no request, no response body
            using (HttpResponseMessage resp = await TwitchAuth.__f_m_http(self).PostAsync(a_url, new FormUrlEncodedContent(a_form), a_ct).ConfigureAwait(false))
            {
                string body = await resp.Content.ReadAsStringAsync().ConfigureAwait(false);
                if (!resp.IsSuccessStatusCode)
                    throw new TwitchNeedsReauthException(string.Format("{0} -> {1}: {2}", a_url, (int)resp.StatusCode, TwitchAuth.TryReadMessage(body) ?? body));
                return body;
            }
        }

        [Restores(AU, "TryReadMessage")]
        public static string Auth_TryReadMessage(string a_body)
        {
            try
            {
                return (string)JObject.Parse(a_body)["message"];
            }
            catch (Exception) // approx: catch type not verifiable (FH4 metadata)
            {
                return null;
            }
        }

        // ---------------- TwitchApi ----------------
        [Restores(API, ".ctor")]
        public static void Api_Ctor(TwitchApi self, TwitchConfig a_config, TwitchAuth a_auth, HttpClient a_http)
        {
            if (a_config == null) throw new ArgumentNullException("a_config");
            TwitchApi.__f_m_config(self) = a_config;
            if (a_auth == null) throw new ArgumentNullException("a_auth");
            TwitchApi.__f_m_auth(self) = a_auth;
            if (a_http == null) throw new ArgumentNullException("a_http");
            TwitchApi.__f_m_http(self) = a_http;
        }

        [Restores(API, "CreateChatMessageSubscriptionAsync")]
        public static async Task Api_CreateChatMessageSubscriptionAsync(TwitchApi self, string a_sessionId, CancellationToken a_ct)
        {
            string broadcasterId = TwitchApi.__f_m_auth(self).BroadcasterId; // approx: get_BroadcasterId inlined natively (restored, same body)
            if (broadcasterId == null) throw new TwitchNeedsReauthException("Broadcaster id unknown; not authenticated");
            JObject body = new JObject
            {
                ["type"] = "channel.chat.message",
                ["version"] = "1",
                ["condition"] = new JObject
                {
                    ["broadcaster_user_id"] = broadcasterId,
                    ["user_id"] = broadcasterId,
                },
                ["transport"] = new JObject
                {
                    ["method"] = "websocket",
                    ["session_id"] = a_sessionId,
                },
            };
            using (HttpResponseMessage resp = await self.SendHelixAsync(HttpMethod.Post, "eventsub/subscriptions", body.ToString(Formatting.None), a_ct).ConfigureAwait(false))
            {
                if ((int)resp.StatusCode == 202 || resp.IsSuccessStatusCode) return;
                string text = await resp.Content.ReadAsStringAsync().ConfigureAwait(false);
                throw new Exception(string.Format("[Twitch] Failed to create chat subscription ({0}): {1}", (int)resp.StatusCode, text));
            }
        }

        [Restores(API, "GetChattersAsync")]
        public static async Task<List<ChatterInfo>> Api_GetChattersAsync(TwitchApi self, CancellationToken a_ct)
        {
            string broadcasterId = TwitchApi.__f_m_auth(self).BroadcasterId; // approx: get_BroadcasterId inlined natively (restored, same body)
            if (broadcasterId == null) throw new TwitchNeedsReauthException("Broadcaster id unknown; not authenticated");
            List<ChatterInfo> result = new List<ChatterInfo>(128);
            string cursor = null;
            do
            {
                string path = string.Concat(new string[] { "chat/chatters?broadcaster_id=", broadcasterId, "&moderator_id=", broadcasterId, "&first=1000" });
                if (!string.IsNullOrEmpty(cursor)) path = path + "&after=" + Uri.EscapeDataString(cursor);
                using (HttpResponseMessage resp = await self.SendHelixAsync(HttpMethod.Get, path, null, a_ct).ConfigureAwait(false))
                {
                    string text = await resp.Content.ReadAsStringAsync().ConfigureAwait(false);
                    resp.EnsureSuccessStatusCode();
                    JObject root = JObject.Parse(text);
                    foreach (JToken item in (JArray)root["data"])
                    {
                        result.Add(new ChatterInfo((string)item["user_id"], (string)item["user_login"], (string)item["user_name"]));
                    }
                    cursor = (string)root["pagination"]?["cursor"];
                }
            }
            while (!string.IsNullOrEmpty(cursor));
            return result;
        }

        [Restores(API, "SendHelixAsync")]
        public static async Task<HttpResponseMessage> Api_SendHelixAsync(TwitchApi self, HttpMethod a_method, string a_pathAndQuery, string a_jsonBody, CancellationToken a_ct)
        {
            for (int attempt = 0; ; attempt++)
            {
                if (attempt > 1) throw new TwitchNeedsReauthException("Authorization failed after refresh");
                string token = await TwitchApi.__f_m_auth(self).GetValidAccessTokenAsync(a_ct).ConfigureAwait(false);
                HttpRequestMessage req = new HttpRequestMessage(a_method, HelixBase + a_pathAndQuery);
                req.Headers.TryAddWithoutValidation("Authorization", "Bearer " + token);
                req.Headers.TryAddWithoutValidation("Client-Id", TwitchApi.__f_m_config(self).ClientId);
                if (a_jsonBody != null) req.Content = new StringContent(a_jsonBody, Encoding.UTF8, "application/json");
                if (!P7Gates.IsOn("net:twitch")) return null; // approx: gated by P7Gates (net:twitch), off by default; off = no request, no response
                HttpResponseMessage resp = await TwitchApi.__f_m_http(self).SendAsync(req, a_ct).ConfigureAwait(false);
                req.Dispose();
                if ((int)resp.StatusCode != 401 || attempt != 0) return resp;
                resp.Dispose();
                await TwitchApi.__f_m_auth(self).RefreshAsync(a_ct, true, token).ConfigureAwait(false);
            }
        }

        // ---------------- TokenStore.FileTokenStore ----------------
        [Restores(FTS, ".ctor")]
        public static void Store_Ctor(TokenStore.FileTokenStore self, string a_fullPath)
        {
            TokenStore.FileTokenStore.__f_m_gate(self) = new SemaphoreSlim(1, 1);
            if (a_fullPath == null) throw new ArgumentNullException("a_fullPath");
            TokenStore.FileTokenStore.__f_m_path(self) = a_fullPath;
        }

        [Restores(FTS, "LoadAsync")]
        public static async Task<TokenStore.TwitchTokens> Store_LoadAsync(TokenStore.FileTokenStore self, CancellationToken a_ct)
        {
            await TokenStore.FileTokenStore.__f_m_gate(self).WaitAsync(a_ct).ConfigureAwait(false);
            try
            {
                if (!File.Exists(TokenStore.FileTokenStore.__f_m_path(self))) return null;
                string json = await TokenStore.FileTokenStore.ReadAllTextAsync(TokenStore.FileTokenStore.__f_m_path(self), a_ct).ConfigureAwait(false);
                if (string.IsNullOrWhiteSpace(json)) return null;
                return JsonConvert.DeserializeObject<TokenStore.TwitchTokens>(json); // approx: Deserialize inlined natively (restored, same body)
            }
            finally
            {
                TokenStore.FileTokenStore.__f_m_gate(self).Release();
            }
        }

        [Restores(FTS, "SaveAsync")]
        public static async Task Store_SaveAsync(TokenStore.FileTokenStore self, TokenStore.TwitchTokens a_tokens, CancellationToken a_ct)
        {
            if (a_tokens == null) throw new ArgumentNullException("a_tokens");
            await TokenStore.FileTokenStore.__f_m_gate(self).WaitAsync(a_ct).ConfigureAwait(false);
            try
            {
                string dir = Path.GetDirectoryName(TokenStore.FileTokenStore.__f_m_path(self));
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                string tmp = TokenStore.FileTokenStore.__f_m_path(self) + ".tmp";
                await TokenStore.FileTokenStore.WriteAllTextAsync(tmp, JsonConvert.SerializeObject(a_tokens, Formatting.None), a_ct).ConfigureAwait(false); // approx: Serialize inlined natively (restored, same body)
                if (File.Exists(TokenStore.FileTokenStore.__f_m_path(self)))
                    File.Replace(tmp, TokenStore.FileTokenStore.__f_m_path(self), null);
                else
                    File.Move(tmp, TokenStore.FileTokenStore.__f_m_path(self));
            }
            finally
            {
                TokenStore.FileTokenStore.__f_m_gate(self).Release();
            }
        }

        [Restores(FTS, "ClearAsync")]
        public static async Task Store_ClearAsync(TokenStore.FileTokenStore self, CancellationToken a_ct)
        {
            await TokenStore.FileTokenStore.__f_m_gate(self).WaitAsync(a_ct).ConfigureAwait(false);
            try
            {
                if (File.Exists(TokenStore.FileTokenStore.__f_m_path(self))) File.Delete(TokenStore.FileTokenStore.__f_m_path(self));
            }
            finally
            {
                TokenStore.FileTokenStore.__f_m_gate(self).Release();
            }
        }

        [Restores(FTS, "Serialize")]
        public static string Store_Serialize(TokenStore.TwitchTokens a_tokens)
        {
            return JsonConvert.SerializeObject(a_tokens, Formatting.None);
        }

        [Restores(FTS, "Deserialize")]
        public static TokenStore.TwitchTokens Store_Deserialize(string a_json)
        {
            return JsonConvert.DeserializeObject<TokenStore.TwitchTokens>(a_json);
        }

        [Restores(FTS, "ReadAllTextAsync")]
        public static async Task<string> Store_ReadAllTextAsync(string a_fullPath, CancellationToken a_ct)
        {
            await using (FileStream fs = new FileStream(a_fullPath, FileMode.Open, FileAccess.Read, FileShare.Read, 4096, FileOptions.Asynchronous))
            {
                using (StreamReader reader = new StreamReader(fs, Encoding.UTF8, true, 1024, false))
                {
                    return await reader.ReadToEndAsync().ConfigureAwait(false);
                }
            }
        }

        [Restores(FTS, "WriteAllTextAsync")]
        public static async Task Store_WriteAllTextAsync(string a_fullPath, string a_contents, CancellationToken a_ct)
        {
            await using (FileStream fs = new FileStream(a_fullPath, FileMode.Create, FileAccess.Write, FileShare.None, 4096, FileOptions.Asynchronous))
            {
                await using (StreamWriter writer = new StreamWriter(fs))
                {
                    await writer.WriteAsync(a_contents).ConfigureAwait(false);
                    await writer.FlushAsync().ConfigureAwait(false);
                }
            }
        }
    }
}
