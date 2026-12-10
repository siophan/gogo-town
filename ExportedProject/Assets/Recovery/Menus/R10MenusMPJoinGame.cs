using System;
using System.Collections.Generic;
using Core.Input.Wrapper;
using Core.Localization;
using Core.Managers;
using Core.Networking;
using Core.Networking.Platforms;
using Core.Platform;
using Core.UI;
using Core.UI.Menus.Prompt;
using Core.UI.Multiplayer;
using Core.UI.Multiplayer.Modes;
using Core.UI.Visuals.Buttons;
using Core.UI.Visuals.TabGroup;
using Core.Utils;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GGT.Recovery.Menus {
    // Core.UI.Multiplayer.* join-game UI (pass 10, area menusmp): UIMenu_JoinGame, UIV_JoinGamePanel, UIV_JoinGameList,
    // UIV_JoinGameItem, UIV_VersionDisplay and the join modes (Code / IP / Lobby).
    // ISIL: UIMenu_JoinGame.txt, UIV_JoinGamePanel.txt, UIV_JoinGameList.txt, UIV_JoinGameItem.txt, UIV_VersionDisplay.txt,
    // UIV_JoinGameMode*.txt. Interface slots (from the interface dumps): ILobbyInfo 0 Owner, 1 IsLoading, 2 MemberLimit,
    // 3 CurrentPlayers, 4 Version, 5 TryConnect; IUserInfo 0 Name, 1 Avatar; ICodeInvitePlatform 0 IsValidInviteCode,
    // 1 TryConnectWithInviteCode; IInvitePlatform 3 TryJoinPendingServer; INetwork 21 GetAvailableLobbies.
    // 0x180011670 = UIManager.CloseTopInstance<UIMenu_Prompt>(ELocalPlayerId.None).
    public static class R10MenusMPJoinGame {
        const string MD = "Core.UI.Multiplayer.Modes.UIV_JoinGameMode";
        const string MC = "Core.UI.Multiplayer.Modes.UIV_JoinGameMode_Code";
        const string MI = "Core.UI.Multiplayer.Modes.UIV_JoinGameMode_IP";
        const string ML = "Core.UI.Multiplayer.Modes.UIV_JoinGameMode_Lobby";
        const string MJ = "Core.UI.Multiplayer.UIMenu_JoinGame";
        const string VD = "Core.UI.Multiplayer.UIV_VersionDisplay";
        const string JI = "Core.UI.Multiplayer.UIV_JoinGameItem";
        const string JL = "Core.UI.Multiplayer.UIV_JoinGameList";
        const string JP = "Core.UI.Multiplayer.UIV_JoinGamePanel";

        static IPlatform Platform() => PlatformController.__f_m_platform(Singleton<PlatformController>.Instance);

        // approx: inlined ClientNetworking.CancelConnect (placeholder): native inlines it into every caller below and the game
        // method is still a placeholder, so its statements are written out here.
        static void CancelConnect(ClientNetworking a_client) {
            if (a_client.m_network != null) a_client.OnDisconnected(a_client.m_connection);
        }


        // ---------------- UIV_JoinGameMode (0x78 m_tabLabel, 0x90 m_fullLabel, 0xA8 m_tabSprite, 0xB0 OnConnectAttempt) ----------------
        // TryCancel returns false natively (same as the placeholder, not restored).

        [Restores(MD, ".ctor")]
        public static void Mode_Ctor(UIV_JoinGameMode self) {
            self.OnConnectAttempt = new Callback<UIV_JoinGameMode>();
        }

        [Restores(MD, "DispatchConnectEvent")]
        public static void Mode_DispatchConnectEvent(UIV_JoinGameMode self) {
            self.OnConnectAttempt?.Invoke(self);
        }

        // ---------------- UIV_JoinGameMode_Code (0xB8 m_addressInput, 0xC0 m_submitButton, 0xC8 m_tabGroup) ----------------

        [Restores(MC, "get_IsValidForPlatform")]
        public static bool Code_get_IsValidForPlatform(UIV_JoinGameMode_Code self) => SteamManager.Initialized;

        [Restores(MC, "Focus")]
        public static void Code_Focus(UIV_JoinGameMode_Code self) {
            self.m_addressInput.Select();
            self.m_tabGroup.IgnoreInputFunc = new UIV_TabGroup.BoolDelegate(() => self.m_addressInput.IsEditing); // approx: inlined UIS_TextInput.IsEditing; lambda is <Focus>b__5_0
        }

        [Restores(MC, "<Focus>b__5_0")]
        public static bool Code_Focus_b__5_0(UIV_JoinGameMode_Code self) => self.m_addressInput.IsEditing; // approx: inlined UIS_TextInput.IsEditing

        [Restores(MC, "TryCancel")]
        public static bool Code_TryCancel(UIV_JoinGameMode_Code self) => self.m_addressInput.IsEditing; // approx: inlined UIS_TextInput.IsEditing

        [Restores(MC, "SetCanSubmit")]
        public static void Code_SetCanSubmit(UIV_JoinGameMode_Code self, bool a_value) {
            self.m_submitButton.Button.interactable = a_value;
            self.m_submitButton.Button.enabled = a_value;
        }

        [Restores(MC, "OnActivateInternal")]
        public static void Code_OnActivateInternal(UIV_JoinGameMode_Code self, bool a_saveDesiredState) {
            if (a_saveDesiredState) self.m_desiredActiveState = Core.UI.UIBehaviour.EState.True;
            self.m_addressInput.SetText(""); // approx: inlined UIS_TextInput.SetText
            self.SetCanSubmit(false); // approx: inlined SetCanSubmit
        }

        [Restores(MC, "OnDeactivateInternal")]
        public static void Code_OnDeactivateInternal(UIV_JoinGameMode_Code self, bool a_saveDesiredState) {
            if (a_saveDesiredState && self.m_desiredActiveState != Core.UI.UIBehaviour.EState.None)
                self.m_desiredActiveState = Core.UI.UIBehaviour.EState.False;
            self.m_tabGroup.IgnoreInputFunc = null;
        }

        [Restores(MC, "RegisterEventsInternal")]
        public static void Code_RegisterEventsInternal(UIV_JoinGameMode_Code self) {
            self.m_submitButton.OnSubmitted.AddListener(new Action<UIV_ButtonWrapper>(self.EVENT_OnAttemptConnect));
            self.m_addressInput.OnTextChanged.AddListener(new Action<string>(self.EVENT_OnTextChanged));
        }

        [Restores(MC, "DeregisterEventsInternal")]
        public static void Code_DeregisterEventsInternal(UIV_JoinGameMode_Code self) {
            self.m_submitButton.OnSubmitted.RemoveListener(new Action<UIV_ButtonWrapper>(self.EVENT_OnAttemptConnect)); // approx: inlined CallbackBase.RemoveListener
            self.m_addressInput.OnTextChanged.RemoveListener(new Action<string>(self.EVENT_OnTextChanged)); // approx: inlined CallbackBase.RemoveListener
        }

        [Restores(MC, "EVENT_OnTextChanged")]
        public static void Code_EVENT_OnTextChanged(UIV_JoinGameMode_Code self, string a_obj) {
            if (Platform() is ICodeInvitePlatform platform) self.SetCanSubmit(platform.IsValidInviteCode(a_obj));
            else self.SetCanSubmit(false);
        }

        [Restores(MC, "EVENT_OnAttemptConnect")]
        public static void Code_EVENT_OnAttemptConnect(UIV_JoinGameMode_Code self, UIV_ButtonWrapper a_obj) {
            if (!(Platform() is ICodeInvitePlatform platform)) return;
            if (!platform.TryConnectWithInviteCode(self.m_addressInput.Value)) return; // approx: inlined UIS_TextInput.Value
            self.DispatchConnectEvent(); // approx: inlined DispatchConnectEvent
        }

        // ---------------- UIV_JoinGameMode_IP (0xB8 m_addressInput, 0xC0 m_submitButton, 0xC8 m_tabGroup) ----------------
        // get_IsValidForPlatform returns false natively (same as the placeholder, not restored).

        [Restores(MI, "OnActivateInternal")]
        public static void IP_OnActivateInternal(UIV_JoinGameMode_IP self, bool a_saveDesiredState) {
            if (a_saveDesiredState) self.m_desiredActiveState = Core.UI.UIBehaviour.EState.True;
            self.SetConnect(); // approx: inlined SetConnect
            if (string.IsNullOrEmpty(self.m_addressInput.Value)) self.m_addressInput.SetText("127.0.0.1"); // approx: inlined UIS_TextInput.Value / SetText
        }

        [Restores(MI, "OnDeactivateInternal")]
        public static void IP_OnDeactivateInternal(UIV_JoinGameMode_IP self, bool a_saveDesiredState) {
            if (a_saveDesiredState && self.m_desiredActiveState != Core.UI.UIBehaviour.EState.None)
                self.m_desiredActiveState = Core.UI.UIBehaviour.EState.False;
            self.m_tabGroup.IgnoreInputFunc = null;
        }

        [Restores(MI, "RegisterEventsInternal")]
        public static void IP_RegisterEventsInternal(UIV_JoinGameMode_IP self) {
            self.m_submitButton.OnSubmitted.AddListener(new Action<UIV_ButtonWrapper>(self.EVENT_OnAttemptConnect));
        }

        [Restores(MI, "DeregisterEventsInternal")]
        public static void IP_DeregisterEventsInternal(UIV_JoinGameMode_IP self) {
            self.m_submitButton.OnSubmitted.RemoveListener(new Action<UIV_ButtonWrapper>(self.EVENT_OnAttemptConnect)); // approx: inlined CallbackBase.RemoveListener
        }

        [Restores(MI, "Focus")]
        public static void IP_Focus(UIV_JoinGameMode_IP self) {
            self.m_addressInput.Select();
            self.m_tabGroup.IgnoreInputFunc = new UIV_TabGroup.BoolDelegate(() => self.m_addressInput.IsEditing); // approx: inlined UIS_TextInput.IsEditing; lambda is <Focus>b__9_0
        }

        [Restores(MI, "<Focus>b__9_0")]
        public static bool IP_Focus_b__9_0(UIV_JoinGameMode_IP self) => self.m_addressInput.IsEditing; // approx: inlined UIS_TextInput.IsEditing

        [Restores(MI, "TryCancel")]
        public static bool IP_TryCancel(UIV_JoinGameMode_IP self) => self.m_addressInput.IsEditing; // approx: inlined UIS_TextInput.IsEditing

        [Restores(MI, "EVENT_OnAttemptConnect")]
        public static void IP_EVENT_OnAttemptConnect(UIV_JoinGameMode_IP self, UIV_ButtonWrapper a_obj) {
            if (ClientNetworking.Instance.m_network != null) {
                CancelConnect(ClientNetworking.Instance); // approx: inlined ClientNetworking.CancelConnect (placeholder)
                return;
            }
            self.DispatchConnectEvent(); // approx: inlined DispatchConnectEvent
            ClientNetworking.Instance.ConnectIP(self.m_addressInput.Value, out INetwork _); // approx: inlined UIS_TextInput.Value
        }

        [Restores(MI, "SetConnect")]
        public static void IP_SetConnect(UIV_JoinGameMode_IP self) {
            self.m_addressInput.interactable = true;
            self.m_submitButton.SetLabel(new LocalizedString("UI/MP/JoinGame"));
        }

        // ---------------- UIV_JoinGameMode_Lobby ----------------
        // 0xB8 m_list, 0xC0 m_refreshPrompt, 0xC8 m_currentConnection, 0xD0 m_refreshTimer, 0xD4 m_pendingDisconnectRefreshTimer.

        [Restores(ML, ".ctor")]
        public static void Lobby_Ctor(UIV_JoinGameMode_Lobby self) {
            self.m_pendingDisconnectRefreshTimer = -1f;
        }

        [Restores(ML, "get_IsValidForPlatform")]
        public static bool Lobby_get_IsValidForPlatform(UIV_JoinGameMode_Lobby self) => SteamManager.Initialized;

        [Restores(ML, "DoUpdateInternal")]
        public static void Lobby_DoUpdateInternal(UIV_JoinGameMode_Lobby self, float a_deltaTime) {
            if (self.m_refreshTimer > 0f) self.m_refreshTimer -= a_deltaTime;
            if (!(self.m_pendingDisconnectRefreshTimer > 0f)) return;
            self.m_pendingDisconnectRefreshTimer -= a_deltaTime;
            if (0f < self.m_pendingDisconnectRefreshTimer) return;
            self.m_pendingDisconnectRefreshTimer = -1f;
            self.m_refreshTimer = 0f;
            self.m_list.Refresh();
        }

        [Restores(ML, "OnActivateInternal")]
        public static void Lobby_OnActivateInternal(UIV_JoinGameMode_Lobby self, bool a_saveDesiredState) {
            if (a_saveDesiredState) self.m_desiredActiveState = Core.UI.UIBehaviour.EState.True;
            self.m_refreshTimer = 5f;
            self.m_pendingDisconnectRefreshTimer = -1f;
            self.m_currentConnection = null;
            self.m_list.Refresh();
            self.m_refreshPrompt.RegisterPrompts();
        }

        [Restores(ML, "OnDeactivateInternal")]
        public static void Lobby_OnDeactivateInternal(UIV_JoinGameMode_Lobby self, bool a_saveDesiredState) {
            if (a_saveDesiredState && self.m_desiredActiveState != Core.UI.UIBehaviour.EState.None)
                self.m_desiredActiveState = Core.UI.UIBehaviour.EState.False;
            self.m_refreshPrompt.DeregisterPrompts();
            self.m_pendingDisconnectRefreshTimer = -1f;
            ClientNetworking.Instance.OnNetworkDisconnected.RemoveListener(new Action(self.EVENT_OnDisconnected)); // approx: inlined CallbackBase.RemoveListener
        }

        [Restores(ML, "RegisterEventsInternal")]
        public static void Lobby_RegisterEventsInternal(UIV_JoinGameMode_Lobby self) {
            self.m_list.OnItemSubmitted.AddListener(new Action<ILobbyInfo>(self.EVENT_OnSubmitted));
            self.m_refreshPrompt.OnSubmitted.AddListener(new Action(self.EVENT_OnRefresh));
            ClientNetworking.Instance.OnNetworkDisconnected.AddListener(new Action(self.EVENT_OnDisconnected));
        }

        [Restores(ML, "EVENT_OnDisconnected")]
        public static void Lobby_EVENT_OnDisconnected(UIV_JoinGameMode_Lobby self) {
            self.m_pendingDisconnectRefreshTimer = 1.5f;
        }

        [Restores(ML, "EVENT_OnRefresh")]
        public static void Lobby_EVENT_OnRefresh(UIV_JoinGameMode_Lobby self) {
            if (self.m_refreshTimer > 0f) return;
            self.m_refreshTimer = 5f;
            self.m_list.Refresh();
        }

        [Restores(ML, "DeregisterEventsInternal")]
        public static void Lobby_DeregisterEventsInternal(UIV_JoinGameMode_Lobby self) {
            self.m_list.OnItemSubmitted.RemoveListener(new Action<ILobbyInfo>(self.EVENT_OnSubmitted)); // approx: inlined CallbackBase.RemoveListener
            self.m_refreshPrompt.OnSubmitted.RemoveListener(new Action(self.EVENT_OnRefresh)); // approx: inlined CallbackBase.RemoveListener
        }

        [Restores(ML, "EVENT_OnSubmitted")]
        public static void Lobby_EVENT_OnSubmitted(UIV_JoinGameMode_Lobby self, ILobbyInfo a_obj) {
            self.DispatchConnectEvent(); // approx: inlined DispatchConnectEvent
            self.m_currentConnection = a_obj;
            self.m_currentConnection.TryConnect();
        }

        [Restores(ML, "Focus")]
        public static void Lobby_Focus(UIV_JoinGameMode_Lobby self) {
            self.m_list.ResumeSelection(); // approx: inlined UIV_ItemList.ResumeSelection
        }

        // ---------------- UIMenu_JoinGame (0xD0 m_joinGamePanel, 0xD8 m_isPerformingNetworkRequest) ----------------

        [Restores(MJ, "OnActivateInternal")]
        public static void Menu_OnActivateInternal(UIMenu_JoinGame self, bool a_saveDesiredState) {
            self.__base_OnActivateInternal(a_saveDesiredState);
            self.m_isPerformingNetworkRequest = false;
            self.m_joinGamePanel.Activate(false);
        }

        [Restores(MJ, "OnNetworkFail")]
        public static void Menu_OnNetworkFail(UIMenu_JoinGame self) {
            self.m_isPerformingNetworkRequest = false;
            UIManager.Instance.m_primaryStack.DeferredClose(self); // approx: inlined UIStack.DeferredClose
        }

        [Restores(MJ, "OnNetworkSuccess")]
        public static void Menu_OnNetworkSuccess(UIMenu_JoinGame self) {
            self.m_isPerformingNetworkRequest = false;
            self.m_joinGamePanel.Activate(false);
        }

        [Restores(MJ, "INPUT_OnCancel")]
        public static bool Menu_INPUT_OnCancel(UIMenu_JoinGame self, InputAction.CallbackContext a_obj) {
            if (self.m_isPerformingNetworkRequest) return false;
            if (self.m_joinGamePanel.IsActive() && self.m_joinGamePanel.TryCancel()) return false; // approx: inlined UIV_JoinGamePanel.TryCancel
            return self.TryClose();
        }

        // ---------------- UIV_VersionDisplay ----------------
        // 0x78 m_label, 0x80 m_bg, 0x88 m_validObject, 0x90 m_invalidObject, 0x98 m_defaultColour, 0xA8 m_invalidColour.

        [Restores(VD, "DisplayVersion")]
        public static void Version_DisplayVersion(UIV_VersionDisplay self, string a_version) {
            self.m_label.text = a_version;
            bool valid = string.Equals(a_version, NetworkState.NetworkingVersion, StringComparison.OrdinalIgnoreCase); // approx: inlined NetworkState.NetworkingVersion
            self.m_validObject.SetActive(valid);
            self.m_invalidObject.SetActive(!valid);
            self.m_bg.color = valid ? self.m_defaultColour : self.m_invalidColour;
        }

        // ---------------- UIV_JoinGameItem ----------------
        // base UIV_Item<ILobbyInfo>: 0x98 BindTarget. 0xA0 m_icon, 0xA8 m_nameLabel, 0xB0 m_loadingContainer,
        // 0xB8 m_readyContainer, 0xC0 m_descriptionLabel, 0xC8 m_numPlayersLabel, 0xD0 m_versionDisplay, 0xD8 m_initialised.

        [Restores(JI, "OnReady")]
        public static void Item_OnReady(UIV_JoinGameItem self) {
            self.m_initialised = true;
            self.m_loadingContainer.SetActive(false);
            self.m_readyContainer.SetActive(true);
            object current = self.BindTarget.CurrentPlayers;
            object limit = self.BindTarget.MemberLimit;
            self.m_numPlayersLabel.text = string.Format("{0}/{1}", current, limit);
            self.m_descriptionLabel.text = "";
            self.m_versionDisplay.DisplayVersion(self.BindTarget.Version);
        }

        [Restores(JI, "OnLoading")]
        public static void Item_OnLoading(UIV_JoinGameItem self) {
            self.m_loadingContainer.SetActive(true);
            self.m_readyContainer.SetActive(false);
        }

        [Restores(JI, "AddBinds")]
        public static void Item_AddBinds(UIV_JoinGameItem self) {
            self.m_initialised = false;
            self.m_nameLabel.text = self.BindTarget.Owner.Name;
            self.m_icon.texture = self.BindTarget.Owner.Avatar;
            self.m_numPlayersLabel.text = "";
            self.m_descriptionLabel.text = "";
            if (self.BindTarget.IsLoading) {
                self.OnLoading(); // approx: inlined OnLoading
                return;
            }
            self.OnReady();
        }

        [Restores(JI, "RemoveBinds")]
        public static void Item_RemoveBinds(UIV_JoinGameItem self) {
            self.m_loadingContainer.SetActive(false);
            self.m_readyContainer.SetActive(false);
            self.m_nameLabel.text = "";
            self.m_icon.texture = null;
            self.m_numPlayersLabel.text = "";
            self.m_descriptionLabel.text = "";
        }

        [Restores(JI, "DoUpdateInternal")]
        public static void Item_DoUpdateInternal(UIV_JoinGameItem self, float a_deltaTime) {
            if (self.m_initialised) return;
            if (self.BindTarget.IsLoading) return;
            self.OnReady();
        }

        // ---------------- UIV_JoinGameList ----------------
        // base UIV_ItemList<ILobbyInfo>: 0x90 Items, 0x98 OnItemSubmitted. 0xA8 m_networksCreated, 0xB0 m_potentialNetworks,
        // 0xB8 m_potentialLobbies, 0xC0 m_loadedLobbies.

        [Restores(JL, ".ctor")]
        public static void List_Ctor(UIV_JoinGameList self) {
            self.m_potentialNetworks = new List<INetwork>();
            self.m_potentialLobbies = new List<ILobbyInfo>();
            self.m_loadedLobbies = new List<ILobbyInfo>();
        }

        [Restores(JL, "RegisterEventsInternal")]
        public static void List_RegisterEventsInternal(UIV_JoinGameList self) {
            self.__base_RegisterEventsInternal(); // approx: inlined UIV_ItemList.RegisterEventsInternal
            ILobbyInfo.OnLobbyLoaded.AddListener(new Action<ILobbyInfo>(self.EVENT_OnLobbyLoaded));
        }

        [Restores(JL, "DeregisterEventsInternal")]
        public static void List_DeregisterEventsInternal(UIV_JoinGameList self) {
            self.__base_DeregisterEventsInternal(); // approx: inlined UIV_ItemList.DeregisterEventsInternal
            ILobbyInfo.OnLobbyLoaded.RemoveListener(new Action<ILobbyInfo>(self.EVENT_OnLobbyLoaded)); // approx: inlined CallbackBase.RemoveListener
        }

        [Restores(JL, "OnDeactivateInternal")]
        public static void List_OnDeactivateInternal(UIV_JoinGameList self, bool a_saveDesiredState) {
            if (a_saveDesiredState && self.m_desiredActiveState != Core.UI.UIBehaviour.EState.None)
                self.m_desiredActiveState = Core.UI.UIBehaviour.EState.False;
            self.m_potentialLobbies.Clear();
            self.m_loadedLobbies.Clear();
            self.m_potentialNetworks.Clear();
            self.m_networksCreated = false;
        }

        [Restores(JL, "TryCreateNetworks")]
        public static void List_TryCreateNetworks(UIV_JoinGameList self) {
            if (self.m_networksCreated) return;
            // approx: inlined ClientNetworking.CreatePotentialNetworks (placeholder): statements written out, including the
            // null check native makes on the ClientNetworking instance.
            if (ClientNetworking.Instance == null) throw new NullReferenceException();
            self.m_potentialNetworks.Add(new UDPUnityNetwork());
            self.m_potentialNetworks.Add(new SteamRelayNetwork());
            self.m_networksCreated = true;
        }

        [Restores(JL, "Refresh")]
        public static void List_Refresh(UIV_JoinGameList self) {
            self.m_potentialLobbies.Clear();
            self.m_loadedLobbies.Clear();
            self.Populate(self.m_loadedLobbies, true);
            self.GetLobbies();
        }

        [Restores(JL, "GetLobbies")]
        public static void List_GetLobbies(UIV_JoinGameList self) {
            self.TryCreateNetworks(); // approx: inlined TryCreateNetworks
            foreach (INetwork network in self.m_potentialNetworks)
                network.GetAvailableLobbies(new Action<INetwork, List<ILobbyInfo>>(self.EVENT_OnLobbiesUpdated));
        }

        [Restores(JL, "EVENT_OnLobbyLoaded")]
        public static void List_EVENT_OnLobbyLoaded(UIV_JoinGameList self, ILobbyInfo a_obj) {
            if (!self.m_potentialLobbies.Contains(a_obj)) return;
            self.m_loadedLobbies.Add(a_obj);
            self.Populate(self.m_loadedLobbies, false);
        }

        [Restores(JL, "EVENT_OnLobbiesUpdated")]
        public static void List_EVENT_OnLobbiesUpdated(UIV_JoinGameList self, INetwork a_network, List<ILobbyInfo> a_lobbyInfo) {
            if (a_lobbyInfo == null) return;
            self.m_potentialLobbies.Clear();
            self.m_loadedLobbies.Clear();
            foreach (ILobbyInfo lobby in a_lobbyInfo) {
                self.m_potentialLobbies.Add(lobby);
                if (!lobby.IsLoading) self.m_loadedLobbies.Add(lobby);
            }
            self.Populate(self.m_loadedLobbies, true);
        }

        // ---------------- UIV_JoinGamePanel ----------------
        // 0x78 m_potentialModes, 0x80 m_headingLabel, 0x88 m_tabGroup, 0x90 m_statusPanel, 0x98 m_currentMode, 0xA0 m_isConnecting.

        [Restores(JP, "OnActivateInternal")]
        public static void Panel_OnActivateInternal(UIV_JoinGamePanel self, bool a_saveDesiredState) {
            if (a_saveDesiredState) self.m_desiredActiveState = Core.UI.UIBehaviour.EState.True;
            self.m_isConnecting = false;
            self.InitAvailableModes(); // approx: inlined InitAvailableModes
            if (self.m_tabGroup.m_tabs.Count == 0) throw new Exception("No supported mp modes detected");
            self.m_tabGroup.SetTab(0);
            self.SetMode(self.m_tabGroup.GetCurrentTabData<UIV_JoinGameMode>());
        }

        [Restores(JP, "OnDeactivateInternal")]
        public static void Panel_OnDeactivateInternal(UIV_JoinGamePanel self, bool a_saveDesiredState) {
            if (a_saveDesiredState && self.m_desiredActiveState != Core.UI.UIBehaviour.EState.None)
                self.m_desiredActiveState = Core.UI.UIBehaviour.EState.False;
            if (ClientNetworking.Instance.m_network == null) return;
            if (ClientNetworking.Instance.m_connection != null) return;
            CancelConnect(ClientNetworking.Instance); // approx: inlined ClientNetworking.CancelConnect (placeholder)
        }

        [Restores(JP, "RegisterEventsInternal")]
        public static void Panel_RegisterEventsInternal(UIV_JoinGamePanel self) {
            self.m_tabGroup.OnTabSelected.AddListener(new Action<int, UIV_Tab.IBaseData>(self.EVENT_OnTabSelected));
            ClientNetworking.Instance.OnNetworkDisconnecting.AddListener(new Action<INetwork, IConnection>(self.EVENT_OnDisconnecting));
            ClientNetworking.Instance.OnNetworkConnected.AddListener(new Action<INetwork, IConnection>(self.EVENT_OnConnected));
        }

        [Restores(JP, "DoUpdateInternal")]
        public static void Panel_DoUpdateInternal(UIV_JoinGamePanel self, float a_deltaTime) {
            if (!self.m_isConnecting) return;
            if (Platform() is IInvitePlatform platform) platform.TryJoinPendingServer();
        }

        [Restores(JP, "EVENT_OnTabSelected")]
        public static void Panel_EVENT_OnTabSelected(UIV_JoinGamePanel self, int a_arg1, UIV_Tab.IBaseData a_arg2) {
            if (a_arg2 is UIV_JoinGameMode mode) self.SetMode(mode);
        }

        [Restores(JP, "SetMode")]
        public static void Panel_SetMode(UIV_JoinGamePanel self, UIV_JoinGameMode a_mode) {
            if (self.m_currentMode == a_mode) return;
            if (self.m_currentMode != null) {
                self.m_currentMode.Deactivate(true);
                self.m_currentMode.OnConnectAttempt.RemoveListener(new Action<UIV_JoinGameMode>(self.EVENT_OnConnectAttempt)); // approx: inlined CallbackBase.RemoveListener
            }
            self.m_currentMode = a_mode;
            if (self.m_currentMode == null) return;
            self.m_headingLabel.Set(self.m_currentMode.m_fullLabel, ELocalPlayerId.None); // approx: inlined LocalizedTextComponent.Set
            self.m_currentMode.Activate(true);
            self.m_currentMode.Focus();
            self.m_currentMode.OnConnectAttempt.AddListener(new Action<UIV_JoinGameMode>(self.EVENT_OnConnectAttempt));
        }

        [Restores(JP, "DeregisterEventsInternal")]
        public static void Panel_DeregisterEventsInternal(UIV_JoinGamePanel self) {
            if (self.m_currentMode != null) {
                self.m_currentMode.Deactivate(true);
                self.m_currentMode.OnConnectAttempt.RemoveListener(new Action<UIV_JoinGameMode>(self.EVENT_OnConnectAttempt)); // approx: inlined CallbackBase.RemoveListener
                self.m_currentMode = null;
            }
            self.m_tabGroup.OnTabSelected.RemoveListener(new Action<int, UIV_Tab.IBaseData>(self.EVENT_OnTabSelected)); // approx: inlined CallbackBase.RemoveListener
            ClientNetworking.Instance.OnNetworkDisconnecting.RemoveListener(new Action<INetwork, IConnection>(self.EVENT_OnDisconnecting)); // approx: inlined CallbackBase.RemoveListener
            ClientNetworking.Instance.OnNetworkConnected.RemoveListener(new Action<INetwork, IConnection>(self.EVENT_OnConnected)); // approx: inlined CallbackBase.RemoveListener
        }

        [Restores(JP, "TryCancel")]
        public static bool Panel_TryCancel(UIV_JoinGamePanel self) {
            if (self.m_currentMode != null && !self.m_currentMode.TryCancel()) {
                if (ClientNetworking.Instance.m_network == null) return false;
                CancelConnect(ClientNetworking.Instance); // approx: inlined ClientNetworking.CancelConnect (placeholder)
            }
            return true;
        }

        [Restores(JP, "InitAvailableModes")]
        public static void Panel_InitAvailableModes(UIV_JoinGamePanel self) {
            if (self.m_tabGroup.m_tabs.Count != 0) return;
            UIV_JoinGameMode[] modes = self.m_potentialModes;
            for (int i = 0; i < modes.Length; i++) {
                if (modes[i].IsValidForPlatform) self.m_tabGroup.AddTab(modes[i]);
            }
        }

        static void ShowConnectingPrompt(UIV_JoinGamePanel self) {
            self.m_isConnecting = true;
            LocalizedString text = new LocalizedString("UI/MP/Alerts/Connecting");
            LocalizedString cancel = new LocalizedString("Context/Prompts/Cancel");
            Action<int> callback = new Action<int>(self.EVENT_OnCancel);
            UIMenu_Prompt.Create(text, new LocalizedString[] { cancel }, null, callback);
        }

        [Restores(JP, "EVENT_OnConnectAttempt")]
        public static void Panel_EVENT_OnConnectAttempt(UIV_JoinGamePanel self, UIV_JoinGameMode a_obj) => self.BeginConnect(); // approx: inlined BeginConnect

        [Restores(JP, "BeginConnect")]
        public static void Panel_BeginConnect(UIV_JoinGamePanel self) => ShowConnectingPrompt(self);

        [Restores(JP, "EVENT_OnDisconnecting")]
        public static void Panel_EVENT_OnDisconnecting(UIV_JoinGamePanel self, INetwork a_network, IConnection a_connection) {
            UIManager.Instance.CloseTopInstance<UIMenu_Prompt>(ELocalPlayerId.None);
        }

        [Restores(JP, "EVENT_OnConnected")]
        public static void Panel_EVENT_OnConnected(UIV_JoinGamePanel self, INetwork a_network, IConnection a_connection) {
            UIManager.Instance.CloseTopInstance<UIMenu_Prompt>(ELocalPlayerId.None);
        }

        [Restores(JP, "EVENT_OnCancel")]
        public static void Panel_EVENT_OnCancel(UIV_JoinGamePanel self, int a_obj) {
            self.m_isConnecting = false;
            UIManager.Instance.CloseTopInstance<UIMenu_Prompt>(ELocalPlayerId.None);
            if (a_obj == -1) return;
            CancelConnect(ClientNetworking.Instance); // approx: inlined ClientNetworking.CancelConnect (placeholder)
        }

        [Restores(JP, "EndConnect")]
        public static void Panel_EndConnect(UIV_JoinGamePanel self) {
            self.m_isConnecting = false;
            UIManager.Instance.CloseTopInstance<UIMenu_Prompt>(ELocalPlayerId.None);
        }
    }
}
