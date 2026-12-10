using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Core.Actors;
using Core.Calendar;
using Core.Managers;
using Core.Options;
using Core.Twitch;
using Core.UI.PlayerModules;
using UnityEngine;

namespace GGT.Recovery.States
{
    // Pass par7, area "twitchA" (part A): TwitchSDKManager (synchronous members), TwitchThreadDispatcher, ChatterInfo,
    // TwitchChatMessage, TwitchConfig / DeviceCodeInfo (leaves, see report). Translated from native ISIL / Ghidra.
    public static class P7TwitchAA
    {
        const string SDK = "Core.Twitch.TwitchSDKManager";

        // Compiler-generated event accessors: native is the usual Interlocked.CompareExchange loop around Delegate.Combine /
        // Delegate.Remove on the backing field.
        internal static void AddDelegate<T>(ref T a_field, T a_value) where T : class
        {
            T current = a_field, prev;
            do
            {
                prev = current;
                T next = (T)(object)Delegate.Combine((Delegate)(object)prev, (Delegate)(object)a_value);
                current = Interlocked.CompareExchange(ref a_field, next, prev);
            } while (current != prev);
        }

        internal static void RemoveDelegate<T>(ref T a_field, T a_value) where T : class
        {
            T current = a_field, prev;
            do
            {
                prev = current;
                T next = (T)(object)Delegate.Remove((Delegate)(object)prev, (Delegate)(object)a_value);
                current = Interlocked.CompareExchange(ref a_field, next, prev);
            } while (current != prev);
        }

        // ---------------- TwitchSDKManager: events ----------------
        // approx: each event and its backing field share one name in the publicized DLL (CS0229) and no __f_ accessor exists,
        // so the field is reached by reflection (precedent R10ServerLifecycle.add_OnListeningStopped); native is the usual
        // Delegate.Combine / Remove + Interlocked.CompareExchange loop on the field.
        static readonly Dictionary<string, System.Reflection.FieldInfo> s_sdkEventFields = new Dictionary<string, System.Reflection.FieldInfo>();

        static System.Reflection.FieldInfo SdkEventField(string a_name)
        {
            lock (s_sdkEventFields)
            {
                if (!s_sdkEventFields.TryGetValue(a_name, out System.Reflection.FieldInfo f))
                {
                    f = typeof(TwitchSDKManager).GetField(a_name, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
                    s_sdkEventFields[a_name] = f;
                }
                return f;
            }
        }

        // Current value of the backing field of event a_name.
        internal static T SdkEventValue<T>(TwitchSDKManager self, string a_name) where T : class
        {
            return (T)SdkEventField(a_name).GetValue(self);
        }

        // Calls the game's add_/remove_ accessor of event a_name (the C# name is ambiguous with the backing field).
        internal static void SdkSubscribe(TwitchSDKManager a_manager, string a_name, Delegate a_handler, bool a_add)
        {
            System.Reflection.EventInfo ev = typeof(TwitchSDKManager).GetEvent(a_name);
            if (a_add) ev.AddEventHandler(a_manager, a_handler);
            else ev.RemoveEventHandler(a_manager, a_handler);
        }

        static void SdkEvent<T>(TwitchSDKManager self, string a_name, T a_value, bool a_add) where T : class
        {
            System.Reflection.FieldInfo f = SdkEventField(a_name);
            lock (f) // approx: lock instead of the CompareExchange loop (no ref to the field)
            {
                Delegate cur = (Delegate)f.GetValue(self);
                f.SetValue(self, a_add ? Delegate.Combine(cur, (Delegate)(object)a_value) : Delegate.Remove(cur, (Delegate)(object)a_value));
            }
        }
        [Restores(SDK, "add_DeviceCodeReady")] public static void AddDeviceCodeReady(TwitchSDKManager self, Action<DeviceCodeInfo> value) { SdkEvent<Action<DeviceCodeInfo>>(self, "DeviceCodeReady", value, true); }
        [Restores(SDK, "remove_DeviceCodeReady")] public static void RemoveDeviceCodeReady(TwitchSDKManager self, Action<DeviceCodeInfo> value) { SdkEvent<Action<DeviceCodeInfo>>(self, "DeviceCodeReady", value, false); }
        [Restores(SDK, "add_Authenticated")] public static void AddAuthenticated(TwitchSDKManager self, Action value) { SdkEvent<Action>(self, "Authenticated", value, true); }
        [Restores(SDK, "remove_Authenticated")] public static void RemoveAuthenticated(TwitchSDKManager self, Action value) { SdkEvent<Action>(self, "Authenticated", value, false); }
        [Restores(SDK, "add_AuthFailed")] public static void AddAuthFailed(TwitchSDKManager self, Action<string> value) { SdkEvent<Action<string>>(self, "AuthFailed", value, true); }
        [Restores(SDK, "remove_AuthFailed")] public static void RemoveAuthFailed(TwitchSDKManager self, Action<string> value) { SdkEvent<Action<string>>(self, "AuthFailed", value, false); }
        [Restores(SDK, "add_NeedsReauthentication")] public static void AddNeedsReauthentication(TwitchSDKManager self, Action value) { SdkEvent<Action>(self, "NeedsReauthentication", value, true); }
        [Restores(SDK, "remove_NeedsReauthentication")] public static void RemoveNeedsReauthentication(TwitchSDKManager self, Action value) { SdkEvent<Action>(self, "NeedsReauthentication", value, false); }
        [Restores(SDK, "add_ChatConnectionChanged")] public static void AddChatConnectionChanged(TwitchSDKManager self, Action<bool> value) { SdkEvent<Action<bool>>(self, "ChatConnectionChanged", value, true); }
        [Restores(SDK, "remove_ChatConnectionChanged")] public static void RemoveChatConnectionChanged(TwitchSDKManager self, Action<bool> value) { SdkEvent<Action<bool>>(self, "ChatConnectionChanged", value, false); }
        [Restores(SDK, "add_ChatMessageReceived")] public static void AddChatMessageReceived(TwitchSDKManager self, Action<TwitchChatMessage> value) { SdkEvent<Action<TwitchChatMessage>>(self, "ChatMessageReceived", value, true); }
        [Restores(SDK, "remove_ChatMessageReceived")] public static void RemoveChatMessageReceived(TwitchSDKManager self, Action<TwitchChatMessage> value) { SdkEvent<Action<TwitchChatMessage>>(self, "ChatMessageReceived", value, false); }
        [Restores(SDK, "add_SignedOut")] public static void AddSignedOut(TwitchSDKManager self, Action value) { SdkEvent<Action>(self, "SignedOut", value, true); }
        [Restores(SDK, "remove_SignedOut")] public static void RemoveSignedOut(TwitchSDKManager self, Action value) { SdkEvent<Action>(self, "SignedOut", value, false); }

        // ---------------- TwitchSDKManager: getters ----------------
        // m_enabled && TwitchAuth.IsAuthenticated (inlined: Current != null && Current.HasRefreshToken).
        [Restores(SDK, "get_IsAuthenticated")]
        public static bool GetIsAuthenticated(TwitchSDKManager self)
        {
            if (!self.m_enabled || self.m_auth == null) return false;
            TokenStore.TwitchTokens tokens = self.m_auth.Current;
            return tokens != null && tokens.RefreshToken != null && tokens.RefreshToken.Length > 0;
        }

        [Restores(SDK, "get_BroadcasterId")]
        public static string GetBroadcasterId(TwitchSDKManager self)
        {
            if (self.m_auth == null) return null;
            TokenStore.TwitchTokens tokens = self.m_auth.Current;
            return tokens != null ? tokens.UserId : null;
        }

        [Restores(SDK, "get_BroadcasterLogin")]
        public static string GetBroadcasterLogin(TwitchSDKManager self)
        {
            if (self.m_auth == null) return null;
            TokenStore.TwitchTokens tokens = self.m_auth.Current;
            return tokens != null ? tokens.Login : null;
        }

        // m_eventSub?.IsConnected (inlined: field m_connectionUp).
        [Restores(SDK, "get_IsChatConnected")]
        public static bool GetIsChatConnected(TwitchSDKManager self)
        {
            return self.m_eventSub != null && EventSubClient.__f_m_connectionUp(self.m_eventSub);
        }

        // ---------------- TwitchSDKManager: manager lifecycle ----------------
        [Restores(SDK, "OnGameStart")]
        public static void OnGameStart(TwitchSDKManager self, bool a_isNewGame)
        {
            self.__base_OnGameStart(a_isNewGame);
            SingletonManager<ActorManager>.Instance.OnActorDestroyed.AddListener(new Action<int, ActorType>(self.EVENT_OnActorDestroyed));
        }

        [Restores(SDK, "OnGameExitInternal")]
        public static void OnGameExitInternal(TwitchSDKManager self)
        {
            if (self.m_actorNameCache != null) self.m_actorNameCache.OnGameExit(); // approx: inlined TwitchActorNameCache.OnGameExit (restored, same body)
            SingletonManager<ActorManager>.Instance.OnActorDestroyed.RemoveListener(new Action<int, ActorType>(self.EVENT_OnActorDestroyed));
        }

        [Restores(SDK, "EVENT_OnActorDestroyed")]
        public static void EVENT_OnActorDestroyed(TwitchSDKManager self, int a_arg1, ActorType a_arg2)
        {
            if (self.m_actorNameCache != null) self.m_actorNameCache.TryClear(a_arg1);
        }

        [Restores(SDK, "InitInternal")]
        public static void InitInternal(TwitchSDKManager self)
        {
            self.__base_InitInternal(); // approx: native inlines SingletonManager<TwitchSDKManager>.InitInternal (set_Instance(this))
            self.Setup();
        }

        [Restores(SDK, "PostInitInternal")]
        public static void PostInitInternal(TwitchSDKManager self)
        {
            GameOptions.AddEventListener(EOptionsKeys.twitch_settings, new Action<EOptionsKeys>(self.EVENT_OnOpenTwitchSettings));
            GameOptions.AddEventListener(EOptionsKeys.twitch_enabled, new Action<EOptionsKeys>(self.EVENT_OnTwitchEnabled));
            self.EVENT_OnTwitchEnabled(EOptionsKeys.twitch_enabled);
        }

        [Restores(SDK, "EVENT_OnTwitchEnabled")]
        public static void EVENT_OnTwitchEnabled(TwitchSDKManager self, EOptionsKeys a_twitchEnabled)
        {
            self.m_enabled = GameOptions.Options.GetOption(EOptionsKeys.twitch_enabled, false);
            if (self.m_enabled) self.StartAsync();
            else self.StopAsync();
        }

        [Restores(SDK, "Setup")]
        public static void Setup(TwitchSDKManager self)
        {
            self.m_dispatcher = self.GetComponent<TwitchThreadDispatcher>();
            self.m_config = new TwitchConfig();
            HttpClient http = new HttpClient();
            http.Timeout = TimeSpan.FromSeconds(20.0);
            self.m_httpClient = http;
            self.m_store = new TokenStore.FileTokenStore(Path.Combine(Application.persistentDataPath, "twitch_tokens.json"));
            self.m_auth = new TwitchAuth(self.m_config, self.m_store, self.m_httpClient);
            self.m_api = new TwitchApi(self.m_config, self.m_auth, self.m_httpClient); // native inlines the TwitchApi ctor (restored, same body)
            self.m_chatterList = new TwitchChatterList(self.m_api, 60f); // native inlines the ctor (restored, same body)
            self.m_commandRouter = new TwitchCommandRouter(self);
            self.m_actorNameCache = new TwitchActorNameCache(self);
            self.m_eventSub = new EventSubClient(self.m_api, self.m_dispatcher);
            self.m_lifetimeCts = new CancellationTokenSource();
            self.m_eventSub.ChatMessageReceived += m => { Action<TwitchChatMessage> h = SdkEventValue<Action<TwitchChatMessage>>(self, "ChatMessageReceived"); if (h != null) h(m); }; // <Setup>b__62_0
            self.m_eventSub.ConnectionStateChanged += up => { Action<bool> h = SdkEventValue<Action<bool>>(self, "ChatConnectionChanged"); if (h != null) h(up); }; // <Setup>b__62_1
            self.m_eventSub.AuthenticationLost += new Action(self.OnAuthenticationLost);
            self.m_commandRouter.Bind(); // approx: inlined TwitchCommandRouter.Bind (restored, same body)
        }

        [Restores(SDK, "BeginRun")]
        public static CancellationToken BeginRun(TwitchSDKManager self)
        {
            if (self.m_runCts == null || self.m_runCts.IsCancellationRequested)
            {
                if (self.m_runCts != null) self.m_runCts.Dispose();
                self.m_runCts = CancellationTokenSource.CreateLinkedTokenSource(new CancellationToken[] { self.m_lifetimeCts.Token });
            }
            return self.m_runCts.Token;
        }

        // Native starts the <OnDestroyAsync>d__67 state machine inline (= calling the async void method).
        [Restores(SDK, "OnDestroy")]
        public static void OnDestroy(TwitchSDKManager self)
        {
            self.OnDestroyAsync();
        }

        [Restores(SDK, "GetChattersAsync")]
        public static Task<List<ChatterInfo>> GetChattersAsync(TwitchSDKManager self)
        {
            CancellationTokenSource cts = self.m_runCts ?? self.m_lifetimeCts;
            return self.m_api.GetChattersAsync(cts.Token);
        }

        static string DeviceCodeText(DeviceCodeInfo a_info)
        {
            return string.Concat(new string[] {
                "#Twitch# Authorize at ", a_info.VerificationUri, " — enter code ", a_info.UserCode, " ",
                string.Format("(expires in {0}s).", a_info.ExpiresInSeconds) });
        }

        [Restores(SDK, "TryOpenDeviceCodeURL")]
        public static void TryOpenDeviceCodeURL(TwitchSDKManager self, DeviceCodeInfo a_info)
        {
            Debug.Log(DeviceCodeText(a_info));
            if (!self.TryOpenInSteamOverlay(a_info.VerificationUri))
                self.TryOpenExternal(a_info.VerificationUri);
        }

        [Restores(SDK, "TryOpenExternal")]
        public static bool TryOpenExternal(TwitchSDKManager self, string a_url)
        {
            try
            {
                Application.OpenURL(a_url);
                return true;
            }
            catch (Exception ex) // approx: catch type not verifiable (FH4 metadata); handler reads Exception.Message
            {
                Debug.LogWarning("#Twitch# External browser failed: " + ex.Message);
                return false;
            }
        }

        [Restores(SDK, "ShowCodePanel")]
        public static void ShowCodePanel(TwitchSDKManager self, DeviceCodeInfo a_info)
        {
            Debug.Log(DeviceCodeText(a_info));
        }

        [Restores(SDK, "EVENT_OnOpenTwitchSettings")]
        public static void EVENT_OnOpenTwitchSettings(TwitchSDKManager self, EOptionsKeys a_eOptionsKeys)
        {
            if (GameOptions.Options.GetOption(EOptionsKeys.twitch_enabled, false))
                IUIStack.OpenPrimary<UIMenu_Twitch>(null);
        }

        // ---------------- TwitchThreadDispatcher ----------------
        [Restores("Core.Twitch.TwitchThreadDispatcher", ".ctor")]
        public static void Dispatcher_Ctor(TwitchThreadDispatcher self)
        {
            self.m_queue = new ConcurrentQueue<Action>();
        }

        [Restores("Core.Twitch.TwitchThreadDispatcher", "Enqueue")]
        public static void Dispatcher_Enqueue(TwitchThreadDispatcher self, Action a_action)
        {
            if (a_action == null) return;
            self.m_queue.Enqueue(a_action);
        }

        [Restores("Core.Twitch.TwitchThreadDispatcher", "Update")]
        public static void Dispatcher_Update(TwitchThreadDispatcher self)
        {
            Action action;
            while (self.m_queue.TryDequeue(out action))
            {
                try
                {
                    action();
                }
                catch (Exception ex) // approx: catch type not verifiable (FH4 metadata); handler logs the exception
                {
                    Debug.LogException(ex);
                }
            }
        }

        // ---------------- ChatterInfo ----------------
        static readonly System.Reflection.FieldInfo s_chatterUserId = typeof(ChatterInfo).GetField("UserId");
        static readonly System.Reflection.FieldInfo s_chatterLogin = typeof(ChatterInfo).GetField("Login");
        static readonly System.Reflection.FieldInfo s_chatterDisplayName = typeof(ChatterInfo).GetField("DisplayName");
        [Restores("Core.Twitch.ChatterInfo", ".ctor")]
        public static void ChatterInfo_Ctor(ref ChatterInfo self, string a_userId, string a_login, string a_displayName)
        {
            object boxed = default(ChatterInfo);
            s_chatterUserId.SetValue(boxed, a_userId); // approx: readonly struct fields are set through a boxed copy by reflection
            s_chatterLogin.SetValue(boxed, a_login);
            s_chatterDisplayName.SetValue(boxed, a_displayName);
            self = (ChatterInfo)boxed;
        }

        [Restores("Core.Twitch.ChatterInfo", "Equals", IsStatic = false)]
        public static bool ChatterInfo_Equals(ref ChatterInfo self, ChatterInfo a_other)
        {
            return string.Equals(self.UserId, a_other.UserId);
        }

        [Restores("Core.Twitch.ChatterInfo", "Equals", IsStatic = false)]
        public static bool ChatterInfo_EqualsObj(ref ChatterInfo self, object a_obj)
        {
            if (a_obj is ChatterInfo other) return string.Equals(self.UserId, other.UserId); // approx: inlined Equals(ChatterInfo)
            return false;
        }

        [Restores("Core.Twitch.ChatterInfo", "GetHashCode")]
        public static int ChatterInfo_GetHashCode(ref ChatterInfo self)
        {
            return self.UserId != null ? self.UserId.GetHashCode() : 0;
        }

        // ---------------- TwitchChatMessage ----------------
        [Restores("Core.Twitch.TwitchChatMessage", "GetChatter")]
        public static ChatterInfo ChatMessage_GetChatter(TwitchChatMessage self)
        {
            return new ChatterInfo(self.ChatterUserId, self.ChatterLogin, self.ChatterDisplayName);
        }

        // ---------------- TokenStore.TwitchTokens ----------------
        [Restores("Core.Twitch.TokenStore/TwitchTokens", "get_HasRefreshToken")]
        public static bool Tokens_GetHasRefreshToken(TokenStore.TwitchTokens self)
        {
            return self.RefreshToken != null && self.RefreshToken.Length > 0;
        }

        // (TwitchConfig .ctor / get_ScopeString and DeviceCodeInfo .ctor are restored in P7TwitchBB.cs: identical code, removed here at merge)
    }
}
