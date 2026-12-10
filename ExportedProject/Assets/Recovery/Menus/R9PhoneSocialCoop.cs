using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Types;
using Core.Assets;
using Core.Input.Modules;
using Core.Input.Wrapper;
using Core.Localization;
using Core.Managers;
using Core.Managers.Common;
using Core.Networking;
using Core.Player;
using Core.SKUData;
using Core.UI;
using Core.UI.Menus.Phone.AppMenus.Coop;
using Core.UI.Selectables;
using Core.UI.Visuals.Buttons;
using Core.Utils;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Utilities;
using UnityEngine.UI;
using Tile = Core.UI.Menus.Phone.AppMenus.Coop.UIV_CoopTile;
using GameInputManager = Core.Input.InputManager;

namespace GGT.Recovery.Menus {
    // Phone co-op app visuals (ISIL UIV_CoopTile*.txt, UIV_ControllerIcon.txt, UIV_PermissionSelect.txt): one tile per player
    // slot (empty / invite / filled, filled = local with controller icons or remote), and the host's permission selector.
    public static class R9PhoneSocialCoop {
        const string NS = "Core.UI.Menus.Phone.AppMenus.Coop.";
        const string ICON = NS + "UIV_ControllerIcon";
        const string TILE = NS + "UIV_CoopTile";
        const string CONT = TILE + "/TileStateContainer";
        const string STATE = TILE + "/TileState";
        const string EMPTY = TILE + "/TileState_Empty";
        const string FILLED = TILE + "/TileState_Filled";
        const string LOCAL = TILE + "/FilledState_Local";
        const string REMOTE = TILE + "/FilledState_Remote";
        const string INVITE = TILE + "/TileState_Invite";
        const string PERM = NS + "UIV_PermissionSelect";

        static ComponentManagerEvents ComponentEvents => SingletonManager<ActorManager>.Instance.m_components.Events;

        // ================================================================ UIV_ControllerIcon
        // Device is an auto-property (working in the baseline): not restored.

        [Restores(ICON, ".ctor")]
        public static void Icon_Ctor(UIV_ControllerIcon self) { }

        // Device icon by layout (mouse / keyboard icon for a mouse), plus the trailing number of the device name ("XInputController2").
        [Restores(ICON, "Set")]
        public static void Icon_Set(UIV_ControllerIcon self, InputDevice a_device) {
            if (!SingletonManager<GameInputManager>.Instance.TryGetModule(out InputGlyphModule glyphs)) return;
            self.Device = a_device;
            if (glyphs == null || a_device == null) throw new NullReferenceException();
            // inlined InputGlyphModule.GetInputSprite
            Sprite sprite;
            if (a_device is Mouse) {
                sprite = glyphs.m_mkbIcon;
            } else {
                string deviceLayout = a_device.layout;
                InputGlyphModule.InputIcon[] icons = glyphs.m_inputIcons;
                sprite = null;
                bool found = false;
                for (int i = 0; i < icons.Length && !found; i++) {
                    InputGlyphModule.InputIcon icon = icons[i];
                    for (int j = 0; j < icon.Layouts.Length; j++) {
                        if (InputSystem.IsFirstLayoutBasedOnSecond(deviceLayout, icon.Layouts[j])) {
                            sprite = icon.Icon;
                            found = true;
                            break;
                        }
                    }
                }
                if (!found) sprite = glyphs.m_defaultIcon;
            }
            self.m_image.sprite = sprite;
            self.m_countContainer.SetActive(false);
            if (a_device.name.Length > a_device.layout.Length) {
                string number = a_device.name.Substring(a_device.layout.Length, a_device.name.Length - a_device.layout.Length);
                if (int.TryParse(number, out int _)) {
                    self.m_countContainer.SetActive(true);
                    self.m_countLabel.text = number;
                }
            }
        }

        [Restores(ICON, "OnReturnToPoolInternal")]
        public static void Icon_OnReturnToPoolInternal(UIV_ControllerIcon self) {
            self.__base_OnReturnToPoolInternal(); // inlined UIVisualBase.OnReturnToPoolInternal
            self.Device = null;
        }

        // ================================================================ UIV_CoopTile
        // HasFocus is an auto-property (working in the baseline): not restored.

        [Restores(TILE, ".ctor")]
        public static void Tile_Ctor(Tile self) {
            self.m_stateContainer = new Tile.TileStateContainer();
            self.OnRemove = new Callback<Tile>();
            self.OnLocalInvite = new Callback<Tile>();
            self.OnFocusChanged = new Callback();
        }

        [Restores(TILE, "CreateInternal")]
        public static void Tile_CreateInternal(Tile self) {
            self.__base_CreateInternal();
            self.m_tileSelectable = self.GetComponent<UIS_Selectable>();
            self.m_stateContainer.Init(self);
            self.m_stateContainer.RegisterState(self.m_emptyState);
            self.m_stateContainer.RegisterState(self.m_filledState);
            self.m_stateContainer.RegisterState(self.m_inviteState);
        }

        [Restores(TILE, "OnDeactivateInternal")]
        public static void Tile_OnDeactivateInternal(Tile self, bool a_saveDesiredState) {
            self.__base_OnDeactivateInternal(a_saveDesiredState); // inlined UIVisualBase.OnDeactivateInternal
            self.HasFocus = false;
            self.OnFocusChanged?.Invoke();
            self.m_stateContainer.Clear(); // inlined
        }

        [Restores(TILE, "OnActivateInternal")]
        public static void Tile_OnActivateInternal(Tile self, bool a_saveDesiredState) {
            self.__base_OnActivateInternal(a_saveDesiredState); // inlined UIVisualBase.OnActivateInternal
            self.m_stateContainer.SetState(self.m_emptyState);
        }

        [Restores(TILE, "RegisterEventsInternal")]
        public static void Tile_RegisterEventsInternal(Tile self) {
            ComponentEvents.AddEventListener<PlayerActorType.Component>(new ComponentManagerEvents.ComponentEvents.Delegate(self.EVENT_OnPlayerInfo));
            self.m_tileSelectable.OnSelected.AddListener(self.EVENT_OnSelected);
            self.m_tileSelectable.OnSubmitted.AddListener(self.EVENT_OnSubmitted);
            self.m_stateContainer.RegisterEventListeners(); // inlined
        }

        [Restores(TILE, "DeregisterEventsInternal")]
        public static void Tile_DeregisterEventsInternal(Tile self) {
            ComponentEvents.RemoveEventListener<PlayerActorType.Component>(new ComponentManagerEvents.ComponentEvents.Delegate(self.EVENT_OnPlayerInfo));
            self.m_tileSelectable.OnSelected.RemoveListener(self.EVENT_OnSelected);
            self.m_tileSelectable.OnSubmitted.RemoveListener(self.EVENT_OnSubmitted);
            self.m_stateContainer.DeregisterEventListeners(); // inlined
        }

        // Native evaluates the player check and discards the result: the guarded branch is empty (no call follows).
        [Restores(TILE, "EVENT_OnPlayerInfo")]
        public static void Tile_EVENT_OnPlayerInfo(Tile self, int a_actorId) {
            if (a_actorId != self.m_target) return;
            SingletonManager<PlayerManager>.Instance.HasPlayerWithIndex(self.m_target);
        }

        [Restores(TILE, "EVENT_OnSelected")]
        public static void Tile_EVENT_OnSelected(Tile self, UIS_Selectable a_arg1, bool a_isSelected) {
            self.HasFocus = a_isSelected;
            self.OnFocusChanged?.Invoke();
        }

        [Restores(TILE, "EVENT_OnSubmitted")]
        public static void Tile_EVENT_OnSubmitted(Tile self, UIS_Selectable a_arg1) {
            if (self.m_stateContainer.m_currentState is Tile.TileState_Invite invite) invite.BeginInvite();
        }

        [Restores(TILE, "SetFocus")]
        public static void Tile_SetFocus(Tile self, bool a_isFocused) {
            self.HasFocus = a_isFocused;
            self.OnFocusChanged?.Invoke();
        }

        [Restores(TILE, "Set")]
        public static void Tile_Set(Tile self, int a_index, bool a_displayUnbound) {
            self.m_target = a_index;
            self.m_displayUnbound = a_displayUnbound;
            self.RefreshState();
        }

        // Filled when the slot has a player, "invite" for the first free slot after a taken one, else empty.
        [Restores(TILE, "RefreshState")]
        public static void Tile_RefreshState(Tile self) {
            if (SingletonManager<PlayerManager>.Instance.HasPlayerWithIndex(self.m_target)) {
                self.m_stateContainer.SetState(self.m_filledState);
                return;
            }
            if (self.m_target > 0 && SingletonManager<PlayerManager>.Instance.HasPlayerWithIndex(self.m_target - 1)) {
                self.m_stateContainer.SetState(self.m_inviteState);
                return;
            }
            self.m_stateContainer.SetState(self.m_emptyState);
        }

        [Restores(TILE, "RefreshBoundInfo")]
        public static void Tile_RefreshBoundInfo(Tile self) { }

        [Restores(TILE, "Remove")]
        public static void Tile_Remove(Tile self) => self.OnRemove?.Invoke(self);

        [Restores(TILE, "Refresh")]
        public static void Tile_Refresh(Tile self) => self.RefreshState();

        // ================================================================ TileStateContainer

        [Restores(CONT, "RegisterState")]
        public static void Cont_RegisterState(Tile.TileStateContainer self, Tile.TileState a_state) {
            self.m_states.Add(a_state);
            a_state.Init(self.m_parent);
        }

        [Restores(CONT, "RegisterEventListeners")]
        public static void Cont_RegisterEventListeners(Tile.TileStateContainer self) {
            if (self.m_parent) self.m_parent.OnFocusChanged.AddListener(self.EVENT_OnFocusChanged);
        }

        [Restores(CONT, "DeregisterEventListeners")]
        public static void Cont_DeregisterEventListeners(Tile.TileStateContainer self) {
            if (self.m_parent) self.m_parent.OnFocusChanged.RemoveListener(self.EVENT_OnFocusChanged);
        }

        [Restores(CONT, "Init")]
        public static void Cont_Init(Tile.TileStateContainer self, Tile a_parent) {
            self.m_states.Clear();
            self.m_parent = a_parent;
        }

        [Restores(CONT, "Clear")]
        public static void Cont_Clear(Tile.TileStateContainer self) {
            if (self.m_currentState != null) self.m_currentState.Deactivate();
            self.m_currentState = null;
        }

        [Restores(CONT, "EVENT_OnFocusChanged")]
        public static void Cont_EVENT_OnFocusChanged(Tile.TileStateContainer self) {
            if (self.m_currentState != null) self.m_currentState.SetFocus(self.m_parent.HasFocus);
        }

        [Restores(CONT, "SetState")]
        public static void Cont_SetState(Tile.TileStateContainer self, Tile.TileState a_state) {
            if (self.m_currentState == a_state) return;
            if (self.m_currentState != null) self.m_currentState.Deactivate();
            self.m_currentState = null;
            if (a_state == null) return;
            if (!self.m_states.Contains(a_state)) return;
            self.m_currentState = a_state;
            self.m_currentState.Activate();
        }

        // ================================================================ TileState (+ Empty / Remote)

        [Restores(STATE, ".ctor")]
        public static void State_Ctor(Tile.TileState self) { }

        [Restores(STATE, "Init")]
        public static void State_Init(Tile.TileState self, Tile a_parent) {
            self.m_parent = a_parent;
            self.Container.SetActive(false);
        }

        [Restores(STATE, "Activate")]
        public static void State_Activate(Tile.TileState self) {
            self.Container.SetActive(true);
            self.Refresh();
        }

        [Restores(STATE, "Deactivate")]
        public static void State_Deactivate(Tile.TileState self) {
            self.Container.SetActive(false);
        }

        [Restores(STATE, "Refresh")]
        public static void State_Refresh(Tile.TileState self) { }

        [Restores(STATE, "SetFocus")]
        public static void State_SetFocus(Tile.TileState self, bool a_parentHasFocus) { }

        [Restores(EMPTY, ".ctor")]
        public static void Empty_Ctor(Tile.TileState_Empty self) { }

        [Restores(REMOTE, ".ctor")]
        public static void Remote_Ctor(Tile.FilledState_Remote self) { }

        // ================================================================ TileState_Filled

        [Restores(FILLED, ".ctor")]
        public static void Filled_Ctor(Tile.TileState_Filled self) {
            self.m_container = new Tile.TileStateContainer();
        }

        [Restores(FILLED, "Init")]
        public static void Filled_Init(Tile.TileState_Filled self, Tile a_parent) {
            self.__base_Init(a_parent); // inlined TileState.Init
            self.m_container.Init(a_parent);
            self.m_container.RegisterState(self.m_localState);
            self.m_container.RegisterState(self.m_remoteState);
        }

        [Restores(FILLED, "SetFocus")]
        public static void Filled_SetFocus(Tile.TileState_Filled self, bool a_parentHasFocus) {
            self.m_removeButton.ShowPrompts(a_parentHasFocus); // inlined
            self.m_permissions.ShowPrompts(a_parentHasFocus);  // inlined
        }

        // Local / remote sub state, player info + permission selector bound to the slot's player, banner in the player colour,
        // remove button when the tile owner may remove that player.
        [Restores(FILLED, "Refresh")]
        public static void Filled_Refresh(Tile.TileState_Filled self) {
            bool isLocal = SingletonManager<PlayerManager>.Instance.IsLocalPlayer(self.m_parent.m_target);
            self.m_container.SetState(isLocal ? (Tile.TileState)self.m_localState : self.m_remoteState);
            self.m_playerInfo.Bind(self.m_parent.m_target);
            self.m_permissions.Bind(self.m_parent.m_target);
            Image banner = self.m_banner;
            PlayerManager players = SingletonManager<PlayerManager>.Instance;
            int target = self.m_parent.m_target;
            Color colour;
            if (target - 1 < players.m_playerColourData.Colours.Length)
                colour = players.m_playerColourData.Colours[target - 1].BaseColour;
            else
                colour = ColourUtils.GetRandomColour(target - 1, 0f, 1f);
            banner.color = colour;
            if (!PlayerManager.CanRemovePlayer(self.m_parent.OwnerPlayerId, self.m_parent.m_target)) {
                self.m_removeButton.Deactivate(true);
                return;
            }
            self.m_removeButton.Activate(true);
            self.m_removeButton.OnSubmitted.AddListener(self.EVENT_OnRemove);
        }

        [Restores(FILLED, "EVENT_OnRemove")]
        public static void Filled_EVENT_OnRemove(Tile.TileState_Filled self) {
            self.m_parent.Remove(); // inlined
        }

        [Restores(FILLED, "Deactivate")]
        public static void Filled_Deactivate(Tile.TileState_Filled self) {
            self.__base_Deactivate(); // inlined TileState.Deactivate
            self.m_playerInfo.Clear();  // inlined UIV_ActorBind.Clear
            self.m_permissions.Clear(); // inlined UIV_ActorBind.Clear
            self.m_container.SetState(null);
            self.m_removeButton.Deactivate(true);
            self.m_removeButton.OnSubmitted.RemoveListener(self.EVENT_OnRemove);
        }

        // ================================================================ FilledState_Local

        [Restores(LOCAL, ".ctor")]
        public static void Local_Ctor(Tile.FilledState_Local self) {
            self.m_icons = new List<UIV_ControllerIcon>();
        }

        // Icons of the player's own devices; the primary player also shows every connected device nobody uses yet.
        [Restores(LOCAL, "Refresh")]
        public static void Local_Refresh(Tile.FilledState_Local self) {
            self.m_parent.m_parent.ReturnAllChildren(self.m_iconPrefab, ref self.m_icons);
            if (!SingletonManager<PlayerManager>.Instance.TryGetActorIdToLocalWrapper(self.m_parent.m_target, out PlayerWrapper_Local wrapper))
                return;
            self.GenerateControllerIcons(wrapper.PlayerInput.devices, false);
            if (SingletonManager<PlayerManager>.Instance.LocalPrimaryPlayerWrapper == wrapper)
                self.GenerateControllerIcons(InputSystem.devices, true);
        }

        [Restores(LOCAL, "Deactivate")]
        public static void Local_Deactivate(Tile.FilledState_Local self) {
            self.__base_Deactivate(); // inlined TileState.Deactivate
            self.m_parent.m_parent.ReturnAllChildren(self.m_iconPrefab, ref self.m_icons);
        }

        [Restores(LOCAL, "GenerateControllerIcons")]
        public static void Local_GenerateControllerIcons(Tile.FilledState_Local self, ReadOnlyArray<InputDevice> devices, bool a_checkIsFree) {
            foreach (InputDevice device in devices) {
                if (device is Keyboard || device is Touchscreen) continue;
                if (self.HasIcon(device)) continue;
                if (a_checkIsFree && !self.IsFreeDevice(device)) continue;
                UIV_ControllerIcon icon = self.m_parent.m_parent.CreatePooledChild(self.m_iconPrefab, (Transform)self.m_iconContainer);
                icon.Set(device);
                self.m_icons.Add(icon);
            }
        }

        [Restores(LOCAL, "HasIcon")]
        public static bool Local_HasIcon(Tile.FilledState_Local self, InputDevice a_device) {
            foreach (UIV_ControllerIcon icon in self.m_icons) {
                if (icon.Device == a_device) return true;
            }
            return false;
        }

        // True when no local player has the device paired.
        [Restores(LOCAL, "IsFreeDevice")]
        public static bool Local_IsFreeDevice(Tile.FilledState_Local self, InputDevice a_device) {
            foreach (ELocalPlayerId localId in SingletonManager<PlayerManager>.Instance.LocalPlayerIds) {
                foreach (InputDevice device in SingletonManager<PlayerManager>.Instance.GetLocalWrapper(localId).PlayerInput.devices) {
                    if (device == a_device) return false;
                }
            }
            return true;
        }

        // ================================================================ TileState_Invite

        [Restores(INVITE, ".ctor")]
        public static void Invite_Ctor(Tile.TileState_Invite self) { }

        [Restores(INVITE, "Activate")]
        public static void Invite_Activate(Tile.TileState_Invite self) {
            self.__base_Activate(); // inlined TileState.Activate
            if (self.m_parent.OwnerPlayerId != ELocalPlayerId.Primary) {
                self.m_remotePermissionsDisplay.SetActive(false);
                self.m_localPermissionsDisplay.SetActive(false);
                self.m_localInviteButton.Deactivate(true);
                return;
            }
            self.m_localInviteButton.Activate(true);
            self.m_localInviteButton.OnSubmitted.AddListener(self.EVENT_OnInvite);
            ComponentEvents.AddEventListener<PlayerActorType.Component>(new ComponentManagerEvents.ComponentEvents.Delegate(self.EVENT_OnPermissionsChanged));
            self.RefreshInvite();
        }

        [Restores(INVITE, "Deactivate")]
        public static void Invite_Deactivate(Tile.TileState_Invite self) {
            self.__base_Deactivate(); // inlined TileState.Deactivate
            self.m_localInviteButton.OnSubmitted.RemoveListener(self.EVENT_OnInvite);
            ComponentEvents.RemoveEventListener<PlayerActorType.Component>(new ComponentManagerEvents.ComponentEvents.Delegate(self.EVENT_OnPermissionsChanged));
        }

        [Restores(INVITE, "EVENT_OnPermissionsChanged")]
        public static void Invite_EVENT_OnPermissionsChanged(Tile.TileState_Invite self, int a_playerId) => self.RefreshInvite();

        // Invite button usable with the "add local player" permission; texts naming the default permission group of
        // remote (multiplayer SKUs only) and local guests.
        [Restores(INVITE, "RefreshInvite")]
        public static void Invite_RefreshInvite(Tile.TileState_Invite self) {
            bool canAdd = PlayerPermissionSO.HasPermission(self.m_parent.OwnerActorId, PlayerPermissionSO.EMPPermission.Can_Add_Local);
            self.m_localInviteButton.Button.interactable = canAdd;
            SKUDataSetup sku = SingletonManager<GameManager>.Instance.SKU;
            if (!sku.m_supportsMultiplayer) {
                self.m_remotePermissionsDisplay.SetActive(false);
            } else {
                self.m_remotePermissionsDisplay.SetActive(true);
                PlayerPermissionSO remote = PlayerPermissionSO.GetDefaultPermissions(false);
                LocalizedString remoteText = self.m_remotePermissionsDescription.m_text; // inlined Value
                remoteText.SetParameter("VALUE", remote.PermissionGroupName);
                self.m_remotePermissionsDescription.Set(remoteText); // inlined
            }
            PlayerPermissionSO local = PlayerPermissionSO.GetDefaultPermissions(true);
            LocalizedString localText = self.m_localPermissionsDescription.m_text; // inlined Value
            localText.SetParameter("VALUE", local.PermissionGroupName);
            self.m_localPermissionsDescription.Set(localText); // inlined
            self.m_localPermissionsDisplay.SetActive(true);
        }

        [Restores(INVITE, "EVENT_OnInvite")]
        public static void Invite_EVENT_OnInvite(Tile.TileState_Invite self, UIV_ButtonWrapper a_obj) => self.BeginInvite();

        [Restores(INVITE, "BeginInvite")]
        public static void Invite_BeginInvite(Tile.TileState_Invite self) {
            if (self.m_parent.OwnerPlayerId != ELocalPlayerId.Primary) return;
            self.m_parent.OnLocalInvite?.Invoke(self.m_parent);
        }

        [Restores(INVITE, "Refresh")]
        public static void Invite_Refresh(Tile.TileState_Invite self) { }

        // ================================================================ UIV_PermissionSelect

        [Restores(PERM, ".ctor")]
        public static void Perm_Ctor(UIV_PermissionSelect self) { }

        [Restores(PERM, "AddBinds")]
        public static void Perm_AddBinds(UIV_PermissionSelect self) {
            ComponentEvents.AddEventListener<PlayerActorType.Component>(self.BindTarget,
                new ComponentManagerEvents.ComponentEvents.Delegate(self.EVENT_OnComponentUpdated));
            self.Refresh();
        }

        [Restores(PERM, "RemoveBinds")]
        public static void Perm_RemoveBinds(UIV_PermissionSelect self) {
            ComponentEvents.RemoveEventListener<PlayerActorType.Component>(self.BindTarget,
                new ComponentManagerEvents.ComponentEvents.Delegate(self.EVENT_OnComponentUpdated));
        }

        [Restores(PERM, "EVENT_OnComponentUpdated")]
        public static void Perm_EVENT_OnComponentUpdated(UIV_PermissionSelect self, int a_actorId) => self.Refresh();

        // Label = "host" for player 1, else the player's permission group; only the host may edit other players.
        [Restores(PERM, "Refresh")]
        public static void Perm_Refresh(UIV_PermissionSelect self) {
            if (!PlayerActorType.Component.Components.TryGet(self.BindTarget, out PlayerActorType.Component playerC)) return;
            if (self.BindTarget == 1) {
                self.m_label.Set(self.m_hostString); // inlined
            } else if (playerC.PermissionType) {
                self.m_label.Set(playerC.PermissionType.PermissionGroupName); // inlined
            } else {
                self.m_label.Clear();
            }
            if (NetworkState.IsHostMachine) {
                int owner = self.OwnerActorId;
                if (owner == 1 && self.BindTarget != owner) {
                    self.EnableEditing(); // inlined
                    return;
                }
            }
            self.DisableEditing(); // inlined
        }

        [Restores(PERM, "EnableEditing")]
        public static void Perm_EnableEditing(UIV_PermissionSelect self) {
            if (!self.m_listening) {
                self.m_listening = true;
                self.m_leftButton.OnSubmitted.AddListener(self.EVENT_OnLeft);
                self.m_rightButton.OnSubmitted.AddListener(self.EVENT_OnRight);
            }
            self.m_leftButton.Activate(true);
            self.m_rightButton.Activate(true);
        }

        [Restores(PERM, "DisableEditing")]
        public static void Perm_DisableEditing(UIV_PermissionSelect self) {
            if (self.m_listening) {
                self.m_listening = false;
                self.m_leftButton.OnSubmitted.RemoveListener(self.EVENT_OnLeft);
                self.m_rightButton.OnSubmitted.RemoveListener(self.EVENT_OnRight);
            }
            self.m_leftButton.Deactivate(true);
            self.m_rightButton.Deactivate(true);
        }

        [Restores(PERM, "EVENT_OnRight")]
        public static void Perm_EVENT_OnRight(UIV_PermissionSelect self) => self.Move(1);

        [Restores(PERM, "EVENT_OnLeft")]
        public static void Perm_EVENT_OnLeft(UIV_PermissionSelect self) => self.Move(-1);

        // Host only: steps the bound player's permission group through every PlayerPermissionSO asset (wrapping).
        [Restores(PERM, "Move")]
        public static void Perm_Move(UIV_PermissionSelect self, int a_direction) {
            if (!NetworkState.IsHostMachine) return;
            if (self.OwnerActorId != 1) return;
            if (self.m_permissionList == null) self.Cache(); // inlined
            if (!PlayerActorType.Component.Components.TryGet(self.BindTarget, out PlayerActorType.Component playerC)) return;
            int index = self.m_permissionList.IndexOf(playerC.PermissionType);
            if (index == -1) return;
            int next = MathsHelper.Wrap(index + a_direction, 0, self.m_permissionList.Count - 1);
            PlayerPermissionSO.SetPermissions(ref playerC, self.m_permissionList[next]);
            playerC.Commit(true);
        }

        [Restores(PERM, "Cache")]
        public static void Perm_Cache(UIV_PermissionSelect self) {
            self.m_permissionList = new List<PlayerPermissionSO>();
            SingletonManager<AssetManager>.Instance.GetAssetsOfType(ref self.m_permissionList);
        }

        [Restores(PERM, "ShowPrompts")]
        public static void Perm_ShowPrompts(UIV_PermissionSelect self, bool a_parentHasFocus) {
            self.m_leftButton.ShowPrompts(self.m_listening & a_parentHasFocus);  // inlined
            self.m_rightButton.ShowPrompts(self.m_listening & a_parentHasFocus); // inlined
        }
    }
}
