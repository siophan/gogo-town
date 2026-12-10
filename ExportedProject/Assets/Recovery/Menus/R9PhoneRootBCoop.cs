using System;
using System.Collections.Generic;
using Core.Common;
using Core.Input;
using Core.Input.Wrapper;
using Core.Localization;
using Core.Managers;
using Core.Managers.Common;
using Core.Networking;
using Core.Platform;
using Core.Player;
using Core.Tools.Extensions;
using Core.UI;
using Core.UI.Menus.Phone.AppMenus;
using Core.UI.Menus.Phone.AppMenus.Coop;
using Core.UI.Visuals.Buttons;
using Core.UISelection;
using Core.Utils;
using DG.Tweening;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using ETransitioningState = Core.UI.UIBehaviour.ETransitioningState;

namespace GGT.Recovery.Menus
{
    // Native: UIMenu_PhoneApp_Coop.txt (objdis 0x1806b89c0 RefreshHeader, 0x1806ba910 RefreshNavigation and the small ones).
    // Fields: m_defaultContainer +232, m_joiningContainer +240, m_canHostContainer +248, m_hostButton +256, m_hostSpinner +264,
    // m_isHostingContainer +272, m_inviteGroupContainer +280, m_inviteCodeDisplay +288, m_copiedPrompt +296,
    // m_invitePromptButton +304, m_inviteCode +312, m_inviteButton +320, m_stopHostingButton +328, m_showInviteString +336,
    // m_tileContainers +360, m_tiles +368, m_activeTiles +376, m_isWaitingForJoin +384, m_isWaitingForServer +385,
    // m_lastIsStartingUp +386, m_lastIsShuttingDown +387, m_isActive +388.
    public static class R9PhoneRootBCoop
    {
        const string T = "Core.UI.Menus.Phone.AppMenus.UIMenu_PhoneApp_Coop";

        // UIBehaviour.IsActiveOrTransitioningIn, inlined natively (m_active == FalseToTrue || m_active == True).
        static bool ActiveOrIn(UIBehaviour a_behaviour) =>
            a_behaviour.m_active == ETransitioningState.FalseToTrue || a_behaviour.m_active == ETransitioningState.True;

        // Inlined natively three times in RefreshHeader and in the INPUT_ handlers.
        static bool IsMultiplayerHostMachine() =>
            SingletonManager<GameManager>.Instance.SKU.m_supportsMultiplayer && NetworkState.IsHostMachine;

        static bool OwnerIsPrimary(UIMenu_PhoneApp_Coop self) =>
            self.OwnerPlayer == SingletonManager<PlayerManager>.Instance.LocalPrimaryPlayerWrapper;

        // ServerManager.OnListeningStopped: the event and its backing field share a name in the publicized DLL (CS0229) and
        // the exported add/remove accessors are empty, so the backing field (+152) is combined directly, as native inlines it.
        static readonly System.Reflection.FieldInfo ListeningStoppedField = typeof(ServerManager).GetField("OnListeningStopped",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);

        static void ListeningStopped(ServerManager a_server, Action a_handler, bool a_add)
        {
            Action current = (Action)ListeningStoppedField.GetValue(a_server);
            ListeningStoppedField.SetValue(a_server,
                a_add ? (Action)Delegate.Combine(current, a_handler) : (Action)Delegate.Remove(current, a_handler));
        }

        [Restores(T, ".ctor")]
        public static void Ctor(UIMenu_PhoneApp_Coop self)
        {
            self.m_activeTiles = new List<UIV_CoopTile>();
        }

        [Restores(T, "DoUpdateInternal")]
        public static void DoUpdateInternal(UIMenu_PhoneApp_Coop self, float a_deltaTime)
        {
            self.__base_DoUpdateInternal(a_deltaTime);
            if (self.m_isWaitingForServer)
                self.WaitForInviteCode();
            if (!self.m_isActive) return;
            bool startingUp = SingletonManager<ServerManager>.Instance.IsStartingUp;
            bool shuttingDown = SingletonManager<ServerManager>.Instance.IsShuttingDown;
            if (startingUp == self.m_lastIsStartingUp && shuttingDown == self.m_lastIsShuttingDown) return;
            self.m_lastIsStartingUp = startingUp;
            self.m_lastIsShuttingDown = shuttingDown;
            self.RefreshHeader(true);
        }

        [Restores(T, "TryBack")]
        public static bool TryBack(UIMenu_PhoneApp_Coop self)
        {
            if (!self.m_isWaitingForJoin) return true;
            self.ClearWaitForInput();
            return false;
        }

        [Restores(T, "AlignTiles")]
        public static void AlignTiles(UIMenu_PhoneApp_Coop self)
        {
            for (int i = 0; i < self.m_tileContainers.Length; i++)
                self.m_tileContainers[i].gameObject.SetActive(i < 4);
            self.m_tileContainers[0].anchorMin = new Vector2(0f, 0.5f);
            self.m_tileContainers[0].anchorMax = new Vector2(0.5f, 1f);
            self.m_tileContainers[1].anchorMin = new Vector2(0.5f, 0.5f);
            self.m_tileContainers[1].anchorMax = new Vector2(1f, 1f);
            self.m_tileContainers[2].anchorMin = new Vector2(0f, 0f);
            self.m_tileContainers[2].anchorMax = new Vector2(0.5f, 0.5f);
            self.m_tileContainers[3].anchorMin = new Vector2(0.5f, 0f);
            self.m_tileContainers[3].anchorMax = new Vector2(1f, 0.5f);
        }

        [Restores(T, "RefreshHeader")]
        public static void RefreshHeader(UIMenu_PhoneApp_Coop self, bool a_refreshNavigation)
        {
            self.m_hostSpinner.SetActive(SingletonManager<ServerManager>.Instance.IsStartingUp);
            bool canHost = IsMultiplayerHostMachine() && !SingletonManager<ServerManager>.Instance.IsListening &&
                           !SingletonManager<ServerManager>.Instance.IsShuttingDown && OwnerIsPrimary(self);
            bool isHosting = IsMultiplayerHostMachine() && SingletonManager<ServerManager>.Instance.IsListening &&
                             !SingletonManager<ServerManager>.Instance.IsStartingUp && OwnerIsPrimary(self);
            bool isStarting = IsMultiplayerHostMachine() && SingletonManager<ServerManager>.Instance.IsStartingUp &&
                              OwnerIsPrimary(self);
            if (canHost || isStarting)
            {
                self.m_canHostContainer.SetActive(true);
                self.m_isHostingContainer.SetActive(false);
                self.m_hostButton.Activate(true);
                Selectable hostButton = self.m_hostButton.Button;
                bool interactable = false;
                if (canHost) interactable = SingletonManager<PlayerManager>.Instance.ActiveActorIds.Count < 4;
                hostButton.interactable = interactable;
            }
            else if (!isHosting)
            {
                self.m_canHostContainer.SetActive(false);
                self.m_isHostingContainer.SetActive(false);
                self.m_inviteCodeDisplay.SetActive(false);
                self.m_inviteCode.text = "";
                self.m_invitePromptButton.SetLabel(self.m_showInviteString);
            }
            else
            {
                self.m_canHostContainer.SetActive(false);
                self.m_isHostingContainer.SetActive(true);
                self.m_stopHostingButton.Activate(true);
                if (!(PlatformController.__f_m_platform(Singleton<PlatformController>.Instance) is IInvitePlatform))
                {
                    self.m_inviteButton.Deactivate(true);
                    self.m_inviteGroupContainer.SetActive(false);
                }
                else
                {
                    self.m_inviteButton.Activate(true);
                    // inlined RefreshInvite
                    self.m_invitePromptButton.Activate(true);
                    self.WaitForInviteCode();
                    Selectable inviteButton = self.m_inviteButton.Button;
                    inviteButton.interactable = SingletonManager<PlayerManager>.Instance.ActiveActorIds.Count < 4;
                }
            }
            if (a_refreshNavigation && self.m_isActive)
                self.RefreshNavigation();
        }

        [Restores(T, "RefreshInvite")]
        public static void RefreshInvite(UIMenu_PhoneApp_Coop self)
        {
            self.m_invitePromptButton.Activate(true);
            self.WaitForInviteCode();
        }

        [Restores(T, "WaitForInviteCode")]
        public static void WaitForInviteCode(UIMenu_PhoneApp_Coop self)
        {
            if (!SingletonManager<ServerManager>.Instance.TryGetInviteCode(out string code))
            {
                self.m_inviteGroupContainer.SetActive(false);
                self.m_isWaitingForServer =
                    PlatformController.__f_m_platform(Singleton<PlatformController>.Instance) is ICodeInvitePlatform;
                return;
            }
            self.m_inviteGroupContainer.SetActive(true);
            self.m_inviteCode.text = code;
            self.m_isWaitingForServer = false;
            if (self.m_isActive)
                self.RefreshNavigation();
        }

        [Restores(T, "OnActivateInternal")]
        public static void OnActivateInternal(UIMenu_PhoneApp_Coop self, bool a_saveDesiredState)
        {
            self.__base_OnActivateInternal(a_saveDesiredState);
            self.m_isActive = true;
            self.m_lastIsStartingUp = SingletonManager<ServerManager>.Instance.IsStartingUp;
            self.m_lastIsShuttingDown = SingletonManager<ServerManager>.Instance.IsShuttingDown;
            self.m_inviteCodeDisplay.SetActive(false);
            self.m_invitePromptButton.SetLabel(self.m_showInviteString);
            self.RefreshHeader(false);
            for (int i = 0; i < 4; i++)
            {
                UIV_CoopTile tile = self.m_tiles[i];
                // inlined UIV_CoopTile target setter
                tile.m_displayUnbound = false;
                tile.m_target = i + 1;
                tile.RefreshState();
                self.m_activeTiles.Add(self.m_tiles[i]);
            }
            self.AlignTiles();
            self.m_defaultContainer.SetActive(true);
            self.m_joiningContainer.SetActive(false);
        }

        [Restores(T, "OnDeactivateInternal")]
        public static void OnDeactivateInternal(UIMenu_PhoneApp_Coop self, bool a_saveDesiredState)
        {
            self.__base_OnDeactivateInternal(a_saveDesiredState);
            self.m_isActive = false;
            if (self.m_isWaitingForJoin)
                self.ClearWaitForInput();
            self.m_isWaitingForServer = false;
        }

        [Restores(T, "RegisterEventsInternal")]
        public static void RegisterEventsInternal(UIMenu_PhoneApp_Coop self)
        {
            self.__base_RegisterEventsInternal();
            self.m_inviteButton.OnSubmitted.AddListener(new Action<UIV_ButtonWrapper>(self.INPUT_OnInvite));
            self.m_hostButton.OnSubmitted.AddListener(new Action<UIV_ButtonWrapper>(self.INPUT_OnHost));
            self.m_stopHostingButton.OnSubmitted.AddListener(new Action<UIV_ButtonWrapper>(self.INPUT_OnStopHost));
            self.m_invitePromptButton.OnSubmitted.AddListener(new Action<UIV_ButtonWrapper>(self.INPUT_OnPromptRequest));
            SingletonManager<PlayerManager>.Instance.OnPlayerJoined.AddListener(new Action<int>(self.EVENT_OnPlayerJoined));
            SingletonManager<PlayerManager>.Instance.OnPlayerLeft.AddListener(new Action<int>(self.EVENT_OnPlayerLeft));
            SingletonManager<PlayerManager>.Instance.OnPlayerRequestSent.AddListener(new Action(self.EVENT_OnPlayerRequestSent));
            // approx: field written by reflection (name clash event/field); native does an interlocked Delegate.Combine
            ListeningStopped(SingletonManager<ServerManager>.Instance, new Action(self.EVENT_OnListeningStopped), true);
            for (int i = 0; i < self.m_activeTiles.Count; i++)
            {
                self.m_activeTiles[i].OnLocalInvite.AddListener(new Action<UIV_CoopTile>(self.Event_OnLocalInvite));
                self.m_activeTiles[i].OnRemove.AddListener(new Action<UIV_CoopTile>(self.Event_OnRemove));
            }
        }

        [Restores(T, "DeregisterEventsInternal")]
        public static void DeregisterEventsInternal(UIMenu_PhoneApp_Coop self)
        {
            self.__base_DeregisterEventsInternal();
            self.m_inviteButton.OnSubmitted.RemoveListener(new Action<UIV_ButtonWrapper>(self.INPUT_OnInvite));
            self.m_hostButton.OnSubmitted.RemoveListener(new Action<UIV_ButtonWrapper>(self.INPUT_OnHost));
            self.m_stopHostingButton.OnSubmitted.RemoveListener(new Action<UIV_ButtonWrapper>(self.INPUT_OnStopHost));
            self.m_invitePromptButton.OnSubmitted.RemoveListener(new Action<UIV_ButtonWrapper>(self.INPUT_OnPromptRequest));
            SingletonManager<PlayerManager>.Instance.OnPlayerJoined.RemoveListener(new Action<int>(self.EVENT_OnPlayerJoined));
            SingletonManager<PlayerManager>.Instance.OnPlayerLeft.RemoveListener(new Action<int>(self.EVENT_OnPlayerLeft));
            SingletonManager<PlayerManager>.Instance.OnPlayerRequestSent.RemoveListener(new Action(self.EVENT_OnPlayerRequestSent));
            // approx: field written by reflection (name clash event/field); native does an interlocked Delegate.Remove
            ListeningStopped(SingletonManager<ServerManager>.Instance, new Action(self.EVENT_OnListeningStopped), false);
            for (int i = 0; i < self.m_activeTiles.Count; i++)
            {
                self.m_activeTiles[i].OnLocalInvite.RemoveListener(new Action<UIV_CoopTile>(self.Event_OnLocalInvite));
                self.m_activeTiles[i].OnRemove.RemoveListener(new Action<UIV_CoopTile>(self.Event_OnRemove));
            }
        }

        [Restores(T, "INPUT_OnPromptRequest")]
        public static void INPUT_OnPromptRequest(UIMenu_PhoneApp_Coop self, UIV_ButtonWrapper a_obj)
        {
            if (!self.m_inviteGroupContainer.activeSelf) return;
            if (!self.m_inviteCodeDisplay.activeSelf)
            {
                self.m_inviteCodeDisplay.SetActive(true);
                self.m_invitePromptButton.SetLabel(LocalizedString.Empty);
                return;
            }
            self.m_copiedPrompt.alpha = 1f;
            self.m_copiedPrompt.DOFade(0f, 1f).SetEase(Ease.Flash);
            if (string.IsNullOrEmpty(self.m_inviteCode.text)) return;
            GUIUtility.systemCopyBuffer = self.m_inviteCode.text;
        }

        [Restores(T, "Event_OnRemove")]
        public static void Event_OnRemove(UIMenu_PhoneApp_Coop self, UIV_CoopTile a_obj)
        {
            if (a_obj.m_target == 1) return;
            if (!PlayerManager.CanRemovePlayer(self.OwnerPlayerId, a_obj.m_target)) return;
            if (NetworkState.IsOnlineCoopHost && !SingletonManager<PlayerManager>.Instance.IsLocalPlayer(a_obj.m_target))
            {
                ServerManager.ConnectionInfo info = SingletonManager<ServerManager>.Instance.GetConnectionInfo(a_obj.m_target);
                if (info == null) return;
                if (!info.Connection.ClientIsFullyLoaded) return; // IConnection slot 7
            }
            SingletonManager<PlayerManager>.Instance.TryRemovePlayer(a_obj.m_target, false);
        }

        [Restores(T, "RefreshNavigation")]
        public static void RefreshNavigation(UIMenu_PhoneApp_Coop self)
        {
            self.m_invitePromptButton.Button.navigation = default;
            self.m_hostButton.Button.navigation = default;
            self.m_stopHostingButton.Button.navigation = default;
            self.m_inviteButton.Button.navigation = default;
            using (ThreadSafeListPool<Selectable>.Get(out List<Selectable> selectables))
            {
                if (!self.m_canHostContainer.activeSelf)
                {
                    if (self.m_isHostingContainer.activeSelf)
                    {
                        if (ActiveOrIn(self.m_inviteButton)) selectables.Add(self.m_inviteButton.Button);
                        if (ActiveOrIn(self.m_stopHostingButton)) selectables.Add(self.m_stopHostingButton.Button);
                        if (ActiveOrIn(self.m_invitePromptButton)) selectables.Add(self.m_invitePromptButton.Button);
                    }
                }
                else if (ActiveOrIn(self.m_hostButton))
                {
                    selectables.Add(self.m_hostButton.Button);
                }
                foreach (UIV_CoopTile tile in self.m_activeTiles)
                    selectables.Add(tile.m_tileSelectable);
                // inlined navigation helper over IList<Selectable>
                IList<Selectable> list = selectables;
                for (int i = 0; i < list.Count; i++)
                    list[i].navigation = new Navigation { mode = Navigation.Mode.Explicit };
                for (int i = 0; i < list.Count; i++)
                {
                    Navigation navigation = list[i].navigation;
                    // native also reads list[i].isActiveAndEnabled here and discards the result
                    navigation.selectOnUp = list[i].FindSelectable(new Vector3(0f, 1f, 0f), list);
                    navigation.selectOnDown = list[i].FindSelectable(new Vector3(0f, -1f, 0f), list);
                    navigation.selectOnLeft = list[i].FindSelectable(new Vector3(-1f, 0f, 0f), list);
                    navigation.selectOnRight = list[i].FindSelectable(new Vector3(1f, 0f, 0f), list);
                    list[i].navigation = navigation;
                }
                self.ResumeSelection();
            }
        }

        [Restores(T, "OnFocusSetInternal")]
        public static void OnFocusSetInternal(UIMenu_PhoneApp_Coop self) => self.RefreshNavigation();

        [Restores(T, "ResumeSelection")]
        public static void ResumeSelection(UIMenu_PhoneApp_Coop self)
        {
            if (self.m_canHostContainer.activeSelf)
            {
                self.m_hostButton.Select(true);
                return;
            }
            if (self.m_isHostingContainer.activeSelf)
            {
                self.m_stopHostingButton.Select(true);
                return;
            }
            foreach (UIV_CoopTile tile in self.m_activeTiles)
            {
                SingletonManager<SelectionManager>.Instance.Get(self.OwnerPlayerId).SetSelectedObject(tile.gameObject, true);
                break;
            }
        }

        [Restores(T, "EVENT_OnPlayerLeft")]
        public static void EVENT_OnPlayerLeft(UIMenu_PhoneApp_Coop self, int a_obj)
        {
            self.RefreshAll();
            self.ResumeSelection();
        }

        [Restores(T, "EVENT_OnPlayerJoined")]
        public static void EVENT_OnPlayerJoined(UIMenu_PhoneApp_Coop self, int a_obj)
        {
            self.RefreshAll();
            self.ClearWaitForInput();
        }

        [Restores(T, "EVENT_OnPlayerRequestSent")]
        public static void EVENT_OnPlayerRequestSent(UIMenu_PhoneApp_Coop self)
        {
            self.RefreshAll();
            self.ClearWaitForInput();
        }

        [Restores(T, "INPUT_OnInvite")]
        public static void INPUT_OnInvite(UIMenu_PhoneApp_Coop self, UIV_ButtonWrapper a_obj)
        {
            if (a_obj.m_active != ETransitioningState.True) return;
            if (!IsMultiplayerHostMachine()) return;
            if (PlatformController.__f_m_platform(Singleton<PlatformController>.Instance) is IInvitePlatform platform)
                platform.TriggerInviteEvent();
        }

        [Restores(T, "INPUT_OnHost")]
        public static void INPUT_OnHost(UIMenu_PhoneApp_Coop self, UIV_ButtonWrapper a_obj)
        {
            if (a_obj.m_active != ETransitioningState.True) return;
            if (!IsMultiplayerHostMachine()) return;
            if (self.m_hostSpinner.activeSelf) return;
            // inlined TryStartHosting
            self.m_hostSpinner.SetActive(true);
            SingletonManager<ServerManager>.Instance.StartListening();
            self.RefreshHeader(true);
        }

        [Restores(T, "TryStartHosting")]
        public static void TryStartHosting(UIMenu_PhoneApp_Coop self)
        {
            self.m_hostSpinner.SetActive(true);
            SingletonManager<ServerManager>.Instance.StartListening();
            self.RefreshHeader(true);
        }

        [Restores(T, "EVENT_OnHostSuccess")]
        public static void EVENT_OnHostSuccess(UIMenu_PhoneApp_Coop self)
        {
            SingletonManager<ServerManager>.Instance.StartListening();
            self.RefreshHeader(true);
        }

        [Restores(T, "EVENT_OnHostFail")]
        public static void EVENT_OnHostFail(UIMenu_PhoneApp_Coop self)
        {
            self.m_hostSpinner.SetActive(false);
        }

        [Restores(T, "EVENT_OnListeningStopped")]
        public static void EVENT_OnListeningStopped(UIMenu_PhoneApp_Coop self) => self.RefreshHeader(true);

        [Restores(T, "INPUT_OnStopHost")]
        public static void INPUT_OnStopHost(UIMenu_PhoneApp_Coop self, UIV_ButtonWrapper a_obj)
        {
            if (a_obj.m_active != ETransitioningState.True) return;
            if (!IsMultiplayerHostMachine()) return;
            SingletonManager<ServerManager>.Instance.StopListening();
            self.RefreshHeader(true);
        }

        [Restores(T, "RefreshAll")]
        public static void RefreshAll(UIMenu_PhoneApp_Coop self)
        {
            self.RefreshHeader(false);
            foreach (UIV_CoopTile tile in self.m_activeTiles)
                tile.RefreshState();
            self.RefreshNavigation();
        }

        [Restores(T, "Event_OnLocalInvite")]
        public static void Event_OnLocalInvite(UIMenu_PhoneApp_Coop self, UIV_CoopTile a_tile)
        {
            if (PlayerPermissionSO.HasPermission(self.OwnerActorId, PlayerPermissionSO.EMPPermission.Can_Add_Local))
                self.BeginWaitForInput();
        }

        [Restores(T, "BeginWaitForInput")]
        public static void BeginWaitForInput(UIMenu_PhoneApp_Coop self)
        {
            PlayerManager playerManager = SingletonManager<PlayerManager>.Instance;
            // inlined PlayerManager.EnableLocalCoop
            PlayerWrapper_Local primary = playerManager.LocalPrimaryPlayerWrapper;
            if (!primary) throw new Exception("Unable to find primary player");
            // setter inlined natively: PlayerInput +0x60 m_NeverAutoSwitchControlSchemes = true, then
            // StopListeningForUnpairedDeviceActivity when m_Enabled (+0x9D) and m_OnUnpairedDeviceUsedHooked (+0x208)
            primary.PlayerInput.neverAutoSwitchControlSchemes = true;
            playerManager.UnbindAllDevices();
            // setter inlined natively: PlayerInputManager +0x2C m_JoinBehavior = 0 (JoinPlayersWhenButtonIsPressed), wrapped in
            // DisableJoining / EnableJoining when m_AllowJoining (+0x28)
            SingletonManager<InputManager>.Instance.m_playerInputManager.joinBehavior =
                PlayerJoinBehavior.JoinPlayersWhenButtonIsPressed;
            SingletonManager<InputManager>.Instance.m_playerInputManager.EnableJoining();
            self.m_joiningContainer.SetActive(true);
            self.m_defaultContainer.SetActive(false);
            SingletonManager<SelectionManager>.Instance.ClearSelection(self.OwnerPlayerId);
            self.RefreshAll();
            self.m_isWaitingForJoin = true;
        }

        [Restores(T, "ClearWaitForInput")]
        public static void ClearWaitForInput(UIMenu_PhoneApp_Coop self)
        {
            PlayerManager playerManager = SingletonManager<PlayerManager>.Instance;
            if (playerManager.ActiveLocalActors.Count == 1)
                playerManager.DisableLocalCoop();
            // setter inlined natively: PlayerInputManager +0x2C m_JoinBehavior = 0 (JoinPlayersWhenButtonIsPressed), wrapped in
            // DisableJoining / EnableJoining when m_AllowJoining (+0x28)
            SingletonManager<InputManager>.Instance.m_playerInputManager.joinBehavior =
                PlayerJoinBehavior.JoinPlayersWhenButtonIsPressed;
            SingletonManager<InputManager>.Instance.m_playerInputManager.DisableJoining();
            if (GameManager.IsQuitting) return;
            self.m_joiningContainer.SetActive(false);
            self.m_defaultContainer.SetActive(true);
            self.RefreshAll();
            self.ResumeSelection();
            self.m_isWaitingForJoin = false;
        }
    }
}
