using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Modules;
using Core.Actors.Modules.PlayerModules;
using Core.Cameras;
using Core.Cameras.Solvers;
using Core.Commands;
using Core.Grids;
using Core.Input.Wrapper;
using Core.Level;
using Core.Managers;
using Core.Managers.Common;
using Core.Networking;
using Core.Networking.Messages;
using Core.States;
using Core.Tools.Extensions;
using Core.UI;
using Core.UI.Customisation;
using Core.UI.Menus;
using Core.UI.Menus.Phone;
using Core.UI.PlayerModules;
using Core.UI.Visuals.Buttons;
using Core.UI.Visuals.TabGroup;
using Core.UISelection;
using Core.Utils;
using UnityEngine;
using UnityEngine.InputSystem;
using DSO = Core.UI.Customisation.CustomisationDataSO;
using EState = Core.UI.UIBehaviour.EState;
using TState = Core.UI.UIBehaviour.ETransitioningState;
using LevelPosition = Core.Actors.Modules.PositionModule.Component.LevelPosition;
using Menu = Core.UI.Customisation.UIMenu_Customisation;

namespace GGT.Recovery.Menus {
    // The character customisation menu and what it stands on: CustomisationSequenceHelper (who opens it),
    // the per-player UI stack module the open/close calls go through, UIMenu_ActorBind, UIMenu_Customisation
    // itself and the tab strip (UIV_TabGroup / UIV_Tab). Translated from native code
    // (Recovery/native-analysis/IsilDump/DWC.Core/Core/UI/Customisation, .../UI/PlayerModules,
    // .../UI/Visuals/TabGroup, .../UI/Menus/UIMenu_ActorBind.txt).
    // The inventory grid, item/icon widgets, hover tooltip and common icon are in RestoredCustomisationMenu2/4,
    // CustomisationDataSO and its sections in RestoredCustomisationMenu3.
    //
    // Flow: GameState_Run_In (last phase) -> CustomisationSequenceHelper.OpenMenu -> IUIStack.OpenAndBind ->
    // UIStackPlayerModule_Local.OpenAndBind -> UIMenu_ActorBind.Bind + layer activation. The last tab is the
    // confirm tab; its button calls EVENT_OnConfirm -> TryClose, and OnDeactivateInternal then runs
    // CustomisationSequenceHelper.OnCustomisationComplete while the player is still on the customisation level.
    public static class RestoredCustomisationMenu {
        const string T_Helper = "Core.UI.Customisation.CustomisationSequenceHelper";
        const string T_Module = "Core.UI.PlayerModules.UIStackPlayerModule_Local";
        const string T_Bind = "Core.UI.Menus.UIMenu_ActorBind";
        const string T_Menu = "Core.UI.Customisation.UIMenu_Customisation";
        const string T_TabGroup = "Core.UI.Visuals.TabGroup.UIV_TabGroup";
        const string T_Tab = "Core.UI.Visuals.TabGroup.UIV_Tab";

        // ================= CustomisationSequenceHelper =================

        [Restores(T_Helper, "GetCustomisationRotation")]
        public static Quaternion GetCustomisationRotation() => Quaternion.LookRotation(new Vector3(0f, 0f, -1f), Vector3.up);

        [Restores(T_Helper, "SetRotation")]
        public static void SetRotation(int a_actorId) =>
            RotationModule.Component.SetRotation(a_actorId, CustomisationSequenceHelper.GetCustomisationRotation());

        [Restores(T_Helper, "ShouldCustomize")]
        public static bool ShouldCustomize() => GameModeData.ExpectedPrimaryLevel.m_hasCustomisation;

        // True on the host while the joining connection still owns a single player.
        [Restores(T_Helper, "IsNewConnection")]
        public static bool IsNewConnection(int a_actorId) {
            if (!NetworkState.IsHostMachine) return false;
            var info = SingletonManager<ServerManager>.Instance.GetConnectionInfo(a_actorId);
            return info != null && info.PlayerIds.Count == 1;
        }

        // Pushes an empty action map (no gameplay input while customising) and opens the menu bound to the actor.
        [Restores(T_Helper, "OpenMenu")]
        public static void OpenMenu(int a_actorId) {
            var component = ActionMapModule.Component.Components.Get(a_actorId);
            component.PushMap(null, -1, true);
            component.Commit(true);
            // Inlined IsNewConnection.
            if (NetworkState.IsHostMachine) {
                var info = SingletonManager<ServerManager>.Instance.GetConnectionInfo(a_actorId);
                if (info != null && info.PlayerIds.Count == 1) return;
            }
            IUIStack.OpenAndBind(typeof(Menu), a_actorId, a_actorId);
        }

        // ================= PositionUtils / Vector3Extensions (leaf utilities the menu camera needs) =================

        // pivot + rotation * (point - pivot)
        [Restores("Core.Tools.Extensions.Vector3Extensions", "RotatePointAroundPivot")]
        public static Vector3 RotatePointAroundPivot(Vector3 point, Vector3 pivot, Quaternion quaternionRot) =>
            quaternionRot * (point - pivot) + pivot;

        // Footprint rotation in degrees, accumulated up the parent chain and wrapped to 0..359.
        [Restores("Core.Actors.PositionUtils", "GetFootprintRotation")]
        public static int GetFootprintRotation(int a_actorId) {
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_actorId, out var actor)) return 0;
            if (!FootprintModule.Component.Components.TryGet(a_actorId, out var footprint)) return 0;
            int parentId = Actor.__f_m_parentId(actor);
            if (parentId <= 0) return footprint.LocalRotation;
            int rotation = (footprint.LocalRotation + PositionUtils.GetFootprintRotation(parentId)) % 360;
            return rotation < 0 ? rotation + 360 : rotation;
        }

        [Restores("Core.Actors.PositionUtils", "GetFootprintRotationAsQuaternion")]
        public static Quaternion GetFootprintRotationAsQuaternion(int a_actorId, bool a_applyLocalRotation) {
            var rotation = Quaternion.Euler(0f, PositionUtils.GetFootprintRotation(a_actorId), 0f);
            if (a_applyLocalRotation) rotation = rotation * RotationModule.Component.Components.Get(a_actorId).LocalRotation;
            return rotation;
        }

        // Grid-space position; a child sits at its local offsets rotated by the parent's footprint rotation
        // (around the cell centre when the parent is a root actor).
        [Restores("Core.Actors.PositionUtils", "GetPosition")]
        public static Vector3 GetPosition(int a_actorId) {
            var actors = SingletonManager<ActorManager>.Instance.m_actors;
            if (!actors.TryGetValue(a_actorId, out var actor)) return Vector3.zero;
            if (!PositionModule.Component.Components.TryGet(a_actorId, out var component)) return Vector3.zero;
            ref var position = ref PositionModule.Component.__f_m_levelPosition(ref component);
            int parentId = Actor.__f_m_parentId(actor);
            if (parentId > 0 && actors.TryGetValue(parentId, out var parent)) {
                var parentPosition = PositionUtils.GetPosition(parentId);
                var parentRotation = PositionUtils.GetFootprintRotationAsQuaternion(parentId, false);
                var pivot = Actor.__f_m_parentId(parent) > 0 ? Vector3.zero : new Vector3(0.5f, 0f, 0.5f);
                return parentPosition + Vector3Extensions.RotatePointAroundPivot(LevelPosition.__f_m_localOffsets(ref position), pivot, parentRotation);
            }
            return LevelPosition.__f_m_localOffsetRotation(ref position) != 0
                ? LevelPosition.__bf_RotatedWorldPosition(ref position)
                : LevelPosition.__bf_RawWorldPosition(ref position);
        }

        [Restores("Core.Actors.PositionUtils", "LocalToWorld")]
        public static Vector3 LocalToWorld(Vector3 a_position, int a_actorId, Vector3 a_pivot) {
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_actorId, out _)) return a_position;
            var rotation = PositionUtils.GetFootprintRotationAsQuaternion(a_actorId, true);
            return Vector3Extensions.RotatePointAroundPivot(a_position, a_pivot, rotation) + PositionUtils.GetPosition(a_actorId);
        }

        // ================= UIStackPlayerModule_Local =================
        // Only the menu-facing half: the network listeners (OnCreated, OnDisposed, SetNetworkListen,
        // EVENT_OnNetworkStateChanged, EVENT_OnOpenMenu, EVENT_OnCloseMenu) stay placeholders.

        [Restores(T_Module, "get_LocalStack")]
        public static UIStack Module_get_LocalStack(UIStackPlayerModule_Local self) =>
            SingletonManager<UIManager>.Instance.m_playerStacks[self.LocalSource.LocalId];

        [Restores(T_Module, "get_ShouldInformHost")]
        public static bool Module_get_ShouldInformHost(UIStackPlayerModule_Local self) =>
            NetworkState.IsOnlineCoop && !NetworkState.IsHostMachine;

        [Restores(T_Module, "GetStack")]
        public static UIStack Module_GetStack(UIStackPlayerModule_Local self, bool a_isGlobal) {
            if (a_isGlobal) return SingletonManager<UIManager>.Instance.m_primaryStack;
            return SingletonManager<UIManager>.Instance.m_playerStacks[self.LocalSource.LocalId];
        }

        [Restores(T_Module, "Close")]
        public static void Module_Close(UIStackPlayerModule_Local self, UIMenuController a_menu) {
            if (!NetworkState.IsOnlineCoopClient) {
                var stack = self.GetStack(false);
                stack.CloseMenuInternal(stack.GetLayer(a_menu.m_layer), a_menu);
                stack.RecalculateVisibility();
                stack.m_closedThisFrame = true;
                return;
            }
            // Online client: ask the host to close it (message type 17).
            int menuId = SingletonManager<UIManager>.Instance.m_registry.GetMenuId(a_menu.GetType(), out _);
            var request = new NetworkMessage_CloseMenuRequest();
            request.SourcePlayerId = self.Source.ActorId;
            request.Value = menuId;
            NetworkMessage.SendMessage(1, (NetworkMessage.MessageType)17, request.Serialize(), false, false, -1);
        }

        [Restores(T_Module, "CloseTopInstance")]
        public static void Module_CloseTopInstance(UIStackPlayerModule_Local self, Type a_type, bool a_isGlobal) {
            self.GetStack(a_isGlobal).CloseTopInstance(a_type);
            _ = self.ShouldInformHost;   // native evaluates it and does nothing with the result
        }

        [Restores(T_Module, "IsMenuActive")]
        public static bool Module_IsMenuActive(UIStackPlayerModule_Local self, Type a_type, bool a_isGlobal, bool a_checkTransitioning) =>
            self.GetStack(a_isGlobal).IsMenuActive(a_type, a_checkTransitioning);

        [Restores(T_Module, "IsMenuActive")]
        public static bool Module_IsMenuActive(UIStackPlayerModule_Local self, Type a_type, int a_bindId, bool a_isGlobal, bool a_checkTransitioning) =>
            self.GetStack(a_isGlobal).IsMenuActive(a_type, a_bindId, a_checkTransitioning);

        // Phone apps open the phone menu and jump to the app; everything else opens its own menu.
        [Restores(T_Module, "Open")]
        public static void Module_Open(UIStackPlayerModule_Local self, Type a_type, bool a_isGlobal) {
            var stack = self.GetStack(a_isGlobal);
            UIMenuController menu;
            if (!a_type.InheritsFrom(typeof(UIMenu_PhoneApp))) {
                menu = stack.GetOrCreateMenu(a_type);
            } else {
                menu = stack.GetOrCreateMenu(typeof(UIMenu_Phone));
                ((UIMenu_Phone)menu).JumpToApp(a_type);   // <>c__DisplayClass15_0.<Open>b__0
            }
            stack.GetLayer(menu.m_layer).AddToLayer(menu);
            stack.RecalculateVisibility();
            _ = self.ShouldInformHost;   // native evaluates it and does nothing with the result
        }

        [Restores(T_Module, "OpenAndBind")]
        public static void Module_OpenAndBind(UIStackPlayerModule_Local self, Type a_type, bool a_isGlobal, int a_bindTarget) {
            var stack = self.GetStack(a_isGlobal);
            UIMenuController menu;
            if (!a_type.InheritsFrom(typeof(UIMenu_PhoneApp))) {
                menu = stack.GetOrCreateMenu(a_type);
                // <>c__DisplayClass16_0.<OpenAndBind>b__1
                if (menu is UIMenu_ActorBind bind) bind.Bind(a_bindTarget);
            } else {
                menu = stack.GetOrCreateMenu(typeof(UIMenu_Phone));
                // <>c__DisplayClass16_0.<OpenAndBind>b__0
                if (menu is UIMenu_ActorBind bind) bind.Bind(a_bindTarget);
                ((UIMenu_Phone)menu).JumpToApp(a_type);
            }
            stack.GetLayer(menu.m_layer).AddToLayer(menu);
            stack.RecalculateVisibility();
        }

        [Restores(T_Module, "CloseForCinematic")]
        public static void Module_CloseForCinematic(UIStackPlayerModule_Local self) => throw new NotImplementedException();

        // ================= UIMenu_ActorBind =================

        [Restores(T_Bind, ".ctor")]
        public static void Bind_Ctor(UIMenu_ActorBind self) => UIMenu_ActorBind.__bf_BindTarget(self) = -1;

        [Restores(T_Bind, "Bind")]
        public static void Bind_Bind(UIMenu_ActorBind self, int a_actorId) {
            if (self.BindTarget == a_actorId) return;
            if (self.BindTarget != -1) self.RemoveBinds();
            UIMenu_ActorBind.__bf_BindTarget(self) = a_actorId;
            if (a_actorId == -1) return;
            self.AddBinds();
            self.BindsChanged();
        }

        [Restores(T_Bind, "Clear")]
        public static void Bind_Clear(UIMenu_ActorBind self) {
            if (self.BindTarget == -1) return;
            self.RemoveBinds();
            UIMenu_ActorBind.__bf_BindTarget(self) = -1;
        }

        [Restores(T_Bind, "OnCloseMenuInternal")]
        public static void Bind_OnCloseMenuInternal(UIMenu_ActorBind self) {
            self.__base_OnCloseMenuInternal();
            Bind_Clear(self);
        }

        [Restores(T_Bind, "OnDestroy")]
        public static void Bind_OnDestroy(UIMenu_ActorBind self) {
            self.__base_OnDestroy();
            Bind_Clear(self);
        }

        // ================= UIMenu_Customisation: tab data =================

        [Restores(T_Menu + "/TabData", "get_Sprite")]
        public static Sprite TabData_get_Sprite(Menu.TabData self) => self.Section?.Icon;

        // The interface default: white.
        [Restores(T_Menu + "/TabData", "Core.UI.Visuals.TabGroup.UIV_Tab.IBaseData.get_Colour")]
        public static Color TabData_get_Colour(Menu.TabData self) => new Color(1f, 1f, 1f, 1f);

        [Restores(T_Menu + "/ConfirmTabData", ".ctor")]
        public static void ConfirmTabData_Ctor(Menu.ConfirmTabData self, Sprite a_sprite) => self.m_sprite = a_sprite;

        [Restores(T_Menu + "/ConfirmTabData", "get_Sprite")]
        public static Sprite ConfirmTabData_get_Sprite(Menu.ConfirmTabData self) => self.m_sprite;

        // ================= UIMenu_Customisation =================

        [Restores(T_Menu, ".ctor")]
        public static void Menu_Ctor(Menu self) {
            self.m_cameraDistance = 2f;
            self.m_cameraPositionHeight = 1f;
            self.m_cameraTargetHeight = 0.75f;
            self.m_expandedHeight = 125f;
            self.m_defaultHeight = 125f;
            UIMenu_ActorBind.__bf_BindTarget(self) = -1;
        }

        [Restores(T_Menu, "get_AddCancelAction")]
        public static bool Menu_get_AddCancelAction(Menu self) => true;

        [Restores(T_Menu, "CreateInternal")]
        public static void Menu_CreateInternal(Menu self) {
            self.__base_CreateInternal();
            self.m_inventorySelectionGroup =
                new UISelectionGroup<UIV_CustomisationInventoryItem>(self.OwnerPlayerId, self.m_customisationInventory.m_container, false, null);
            self.m_confirmSection = new Menu.ConfirmTabData(self.m_confirmSprite);
        }

        static DSO DataFor(Menu self) {
            int target = self.CustomisationTarget;
            return target >= 1 && target <= 4 ? self.m_playerData : self.m_mascotData;
        }

        [Restores(T_Menu, "OnActivateInternal")]
        public static void Menu_OnActivateInternal(Menu self, bool a_saveDesiredState) {
            self.__base_OnActivateInternal(a_saveDesiredState);
            var solver = self.GetPlayerCamera().Solver;
            if (PlayerCameraSolver.__f_m_solvers(solver).TryGetValue(Menu.CUSTOMISATION_CAMERA, out var customisation))
                solver.PushSolver(customisation, CameraTransition.Cut);
            self.RefreshCameraPosition();
            self.Populate(DataFor(self));
        }

        [Restores(T_Menu, "DoUpdateInternal")]
        public static void Menu_DoUpdateInternal(Menu self, float a_deltaTime) {
            self.__base_DoUpdateInternal(a_deltaTime);
            self.RefreshCameraPosition();
        }

        // Places the fixed customisation camera in front of the target: m_cameraDistance along the target's
        // footprint rotation, raised by m_cameraPositionHeight, looking at the target + m_cameraTargetHeight.
        [Restores(T_Menu, "RefreshCameraPosition")]
        public static void Menu_RefreshCameraPosition(Menu self) {
            var active = self.GetPlayerCamera().Solver.ActiveSolver;
            if (!(active is FixedPositionCamera.Solver fixedSolver)) return;
            var footprint = FootprintModule.Component.Components.Get(self.BindTarget);
            CustomisationTargetModule module = null;
            if (SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(self.BindTarget, out var actor))
                module = Actor.__f_m_actorType(actor).GetModule<CustomisationTargetModule>();
            Vector3 target;
            if (module != null) {
                var position = PositionModule.Component.Components.Get(self.BindTarget);
                // Inlined PositionUtils.LocalToWorld(offset, actor, pivot).
                var local = PositionUtils.LocalToWorld(module.Offset, self.BindTarget, module.Pivot);
                target = SingletonManager<GridManager>.Instance.GridToUnityWorldSpace(
                    LevelPosition.__f_m_level(ref PositionModule.Component.__f_m_levelPosition(ref position)), local);
            } else {
                var position = PositionModule.Component.Components.Get(self.CustomisationTarget);
                target = position.UnityWorldPosition;
            }
            float distance = self.m_cameraDistance;
            float angle = footprint.LocalRotation * Mathf.Deg2Rad;
            fixedSolver.CameraPosition = new Vector3(
                target.x - Mathf.Sin(angle) * distance,
                target.y - distance * 0f + self.m_cameraPositionHeight,
                target.z - Mathf.Cos(angle) * distance);
            fixedSolver.LookAtPosition = new Vector3(target.x, target.y + self.m_cameraTargetHeight, target.z);
        }

        // Closing the menu on the customisation level is what completes the customisation sequence.
        [Restores(T_Menu, "OnDeactivateInternal")]
        public static void Menu_OnDeactivateInternal(Menu self, bool a_saveDesiredState) {
            self.__base_OnDeactivateInternal(a_saveDesiredState);
            var solver = self.GetPlayerCamera().Solver;
            if (PlayerCameraSolver.__f_m_solvers(solver).TryGetValue(Menu.CUSTOMISATION_CAMERA, out var customisation))
                solver.PopSolver(customisation, CameraTransition.Cut);
            if (SingletonManager<ClientNetworking>.Instance.DeferredDisconnect) return;
            if (SingletonManager<GameManager>.Instance.Exiting) return;
            if (SingletonManager<GameManager>.Instance.StateMachine.CurrentState is GameState_Run_Out) return;
            CMD_MarkAsSeen.SendPendingSeen(self.OwnerActorId);
            if (CustomisationSequenceHelper.IsOnCustomisationLevel(self.OwnerPlayerId))
                CustomisationSequenceHelper.OnCustomisationComplete(self.OwnerPlayerId, self.OwnerActorId);
        }

        [Restores(T_Menu, "RegisterEventsInternal")]
        public static void Menu_RegisterEventsInternal(Menu self) {
            self.__base_RegisterEventsInternal();
            self.m_inventorySelectionGroup.RegisterEvents(true);
            self.m_customisationInventory.OnItemSelected.AddListener(self.EVENT_OnItemSelected);
            self.m_tabGroup.OnTabSelected.AddListener(self.EVENT_OnTabSelected);
            self.m_subTabGroup.OnTabSelected.AddListener(self.EVENT_OnSubTabSelected);
            self.m_confirmButton.OnSubmitted.AddListener(self.EVENT_OnConfirm);
        }

        [Restores(T_Menu, "DeregisterEventsInternal")]
        public static void Menu_DeregisterEventsInternal(Menu self) {
            self.__base_DeregisterEventsInternal();
            self.m_inventorySelectionGroup.DeregisterEvents();
            self.m_customisationInventory.OnItemSelected.RemoveListener(self.EVENT_OnItemSelected);
            self.m_tabGroup.OnTabSelected.RemoveListener(self.EVENT_OnTabSelected);
            self.m_subTabGroup.OnTabSelected.RemoveListener(self.EVENT_OnSubTabSelected);
            self.m_confirmButton.OnSubmitted.RemoveListener(self.EVENT_OnConfirm);
        }

        // The confirm button (only reachable on the confirm tab, where its container is active).
        [Restores(T_Menu, "EVENT_OnConfirm")]
        public static void Menu_EVENT_OnConfirm(Menu self, UIV_ButtonWrapper a_obj) {
            if (!self.m_confirmContainer.activeSelf) return;
            self.m_hoverInfo.Clear();
            self.TryClose();
        }

        // Top tab strip: the confirm tab shows the confirm button, a group fills the sub tab strip,
        // a contents section goes straight to the item grid.
        [Restores(T_Menu, "EVENT_OnTabSelected")]
        public static void Menu_EVENT_OnTabSelected(Menu self, int a_arg1, UIV_Tab.IBaseData a_data) {
            if (!(a_data is Menu.TabData tab)) return;
            if (tab == self.m_confirmSection) {
                self.m_groupContainer.Deactivate(true);
                self.m_inventoryVisualBase.gameObject.SetActive(false);
                self.m_confirmContainer.SetActive(true);
                self.m_confirmButton.Select(true);
                return;
            }
            var section = tab.Section;
            if (section == null) return;
            if (section is DSO.GroupSection group) {
                self.m_confirmContainer.SetActive(false);
                self.m_inventoryVisualBase.gameObject.SetActive(true);
                self.m_groupContainer.Activate(true);
                self.PopulateGroup(group);   // inlined natively
                self.m_subTabGroup.SetTab(0);
            } else if (section is DSO.ContentsSection contents) {
                self.m_confirmContainer.SetActive(false);
                self.m_inventoryVisualBase.gameObject.SetActive(true);
                self.m_groupContainer.Deactivate(true);
                self.EnterContents(contents);
            }
        }

        [Restores(T_Menu, "EVENT_OnSubTabSelected")]
        public static void Menu_EVENT_OnSubTabSelected(Menu self, int a_arg1, UIV_Tab.IBaseData a_data) {
            if (a_data is Menu.TabData tab && tab.Section is DSO.ContentsSection contents) self.EnterContents(contents);
        }

        // Hovering an item with a title shows the tooltip; anything else hides it.
        [Restores(T_Menu, "EVENT_OnItemSelected")]
        public static void Menu_EVENT_OnItemSelected(Menu self, UIV_CustomisationInventoryItem a_arg1, int a_arg2) {
            if (a_arg1 && !a_arg1.Title.IsEmpty) self.m_hoverInfo.SetTarget(a_arg1, false);
            else self.m_hoverInfo.Clear();
        }

        // Cancel never closes the menu: it jumps to the last (confirm) tab.
        [Restores(T_Menu, "INPUT_OnCancel")]
        public static bool Menu_INPUT_OnCancel(Menu self, InputAction.CallbackContext a_obj) {
            self.m_hoverInfo.Clear();
            self.m_tabGroup.SetTab(self.m_tabGroup.m_tabs.Count - 1);
            return false;
        }

        [Restores(T_Menu, "OnFocusSetInternal")]
        public static void Menu_OnFocusSetInternal(Menu self) => self.m_tabGroup.SetTab(0);

        // The actor whose NPC definition is edited: the bound actor, else its first child with one, else the owner.
        [Restores(T_Menu, "FindDefTarget")]
        public static int Menu_FindDefTarget(Menu self) {
            var definitions = NPCDefinitionModule.Component.Components;
            if (definitions.Has(self.BindTarget)) return self.BindTarget;
            if (definitions.TryGetInChildren(self.BindTarget, out _, out int child)) return child;
            return self.OwnerActorId;
        }

        [Restores(T_Menu, "AddBinds")]
        public static void Menu_AddBinds(Menu self) {
            self.CustomisationTarget = Menu_FindDefTarget(self);   // inlined natively
            var events = SingletonManager<ActorManager>.Instance.m_components.Events;
            events.AddEventListener<NPCDefinitionModule.Component>(self.CustomisationTarget, self.EVENT_OnNPCDefinitionChanged);
            events.AddEventListener<SeenDataModule.Component>(self.OwnerActorId, self.EVENT_OnSeenChanged);
        }

        [Restores(T_Menu, "RemoveBinds")]
        public static void Menu_RemoveBinds(Menu self) {
            var events = SingletonManager<ActorManager>.Instance.m_components.Events;
            events.RemoveEventListener<NPCDefinitionModule.Component>(self.CustomisationTarget, self.EVENT_OnNPCDefinitionChanged);
            events.RemoveEventListener<SeenDataModule.Component>(self.OwnerActorId, self.EVENT_OnSeenChanged);
        }

        [Restores(T_Menu, "EVENT_OnNPCDefinitionChanged")]
        public static void Menu_EVENT_OnNPCDefinitionChanged(Menu self, int a_actorId) => self.RefreshAll();

        [Restores(T_Menu, "EVENT_OnSeenChanged")]
        public static void Menu_EVENT_OnSeenChanged(Menu self, int a_actorId) => self.RefreshAll();

        static void RefreshTabIcons(Menu self, UIV_TabGroup a_group) {
            foreach (var tab in a_group.m_tabs) {
                var data = (Menu.TabData)tab.Data;
                if (data.Section != null) data.Section.SetIcon(tab, self.CustomisationTarget);
            }
        }

        [Restores(T_Menu, "RefreshAll")]
        public static void Menu_RefreshAll(Menu self) {
            foreach (var item in self.m_customisationInventory.m_visuals) item.Refresh();
            RefreshTabIcons(self, self.m_tabGroup);
            RefreshTabIcons(self, self.m_subTabGroup);
        }

        [Restores(T_Menu, "Populate")]
        public static void Menu_Populate(Menu self) => self.Populate(DataFor(self));

        // One tab per top-level section, then the confirm tab.
        [Restores(T_Menu, "Populate")]
        public static void Menu_Populate(Menu self, DSO a_customiseData) {
            self.m_tabGroup.ClearTabs(true);
            var sections = a_customiseData.m_sections;
            for (int i = 0; i < sections.Length; i++) {
                var section = sections[i];
                var tab = self.m_tabGroup.AddTab(new Menu.TabData { Section = section });
                section.SetIcon(tab, self.CustomisationTarget);
                tab.SetAlert(section.IsUnseen(self.OwnerActorId));
            }
            self.m_tabGroup.AddTab(self.m_confirmSection);
        }

        [Restores(T_Menu, "PopulateGroup")]
        public static void Menu_PopulateGroup(Menu self, DSO.GroupSection a_group) {
            self.m_subTabGroup.ClearTabs(true);
            for (int i = 0; i < a_group.Count; i++) {
                var section = a_group.GetSection(i);
                var tab = self.m_subTabGroup.AddTab(new Menu.TabData { Section = section });
                section.SetIcon(tab, self.CustomisationTarget);
                tab.SetAlert(false);
            }
        }

        // Fills the item grid from a contents section and restores selection on the equipped item.
        [Restores(T_Menu, "EnterContents")]
        public static void Menu_EnterContents(Menu self, DSO.ContentsSection a_contents) {
            var groupState = self.m_groupContainer.m_active;
            float height = groupState == TState.FalseToTrue || groupState == TState.True ? self.m_expandedHeight : self.m_defaultHeight;
            self.m_inventoryVisualBase.RectTransform.sizeDelta = new Vector2(0f, -height);
            var equipped = self.m_customisationInventory.Set(a_contents.GetContents());
            self.m_inventoryVisualBase.Activate(true);
            self.m_inventorySelectionGroup.PrevSelectedObject = null;
            if (equipped) self.m_inventorySelectionGroup.PrevSelectedObject = equipped.Button.gameObject;
            self.m_inventorySelectionGroup.ResumeSelection();
        }

        [Restores(T_Menu, "TryBeginGame")]
        public static void Menu_TryBeginGame(Menu self) {
            if (CustomisationSequenceHelper.IsOnCustomisationLevel(self.OwnerPlayerId))
                CustomisationSequenceHelper.OnCustomisationComplete(self.OwnerPlayerId, self.OwnerActorId);
        }

        // ================= UIV_TabGroup =================

        [Restores(T_TabGroup, ".ctor")]
        public static void TabGroup_Ctor(UIV_TabGroup self) {
            self.m_tabs = new List<UIV_Tab>();
            self.m_currentIndex = -1;
            self.m_prevIndex = -1;
            self.OnTabSelected = new Callback<int, UIV_Tab.IBaseData>();
        }

        [Restores(T_TabGroup, "get_Tabs")]
        public static List<UIV_Tab> TabGroup_get_Tabs(UIV_TabGroup self) => self.m_tabs;

        [Restores(T_TabGroup, "get_TabCount")]
        public static int TabGroup_get_TabCount(UIV_TabGroup self) => self.m_tabs.Count;

        [Restores(T_TabGroup, "get_CurrentIndex")]
        public static int TabGroup_get_CurrentIndex(UIV_TabGroup self) => self.m_currentIndex;

        [Restores(T_TabGroup, "GetDataWithIndex")]
        public static UIV_Tab.IBaseData TabGroup_GetDataWithIndex(UIV_TabGroup self, int a_index) => self.m_tabs[a_index].Data;

        [Restores(T_TabGroup, "RegisterEventsInternal")]
        public static void TabGroup_RegisterEventsInternal(UIV_TabGroup self) {
            var left = self.OwnerPlayer.GetAction(self.m_leftAction);
            left.Enable();
            left.performed += self.INPUT_OnLeft;
            var right = self.OwnerPlayer.GetAction(self.m_rightAction);
            right.Enable();
            right.performed += self.INPUT_OnRight;
        }

        [Restores(T_TabGroup, "DeregisterEventsInternal")]
        public static void TabGroup_DeregisterEventsInternal(UIV_TabGroup self) {
            var left = self.OwnerPlayer.GetAction(self.m_leftAction);
            left.Disable();
            left.performed -= self.INPUT_OnLeft;
            var right = self.OwnerPlayer.GetAction(self.m_rightAction);
            right.Disable();
            right.performed -= self.INPUT_OnRight;
        }

        // Shared tail of RefreshPrompts and RefreshAlignment.
        static void Align(UIV_TabGroup self) {
            if (self.m_autoAlign)
                UILayoutHelper.AlignHorizontally(self.m_tabContainer, self.m_autoAlignSpacing, self.m_autoAlignPadding, self.m_resizeContainerToFit, false);
            if (!self.m_autoAlign) {
                if (!self.m_resizeContainerToFit) return;
                UILayoutHelper.FitContents(self.m_tabContainer, self.m_autoAlignSpacing, false, true);
            }
            if (self.m_resizeContainerToFit) UILayoutHelper.MatchSize(self.RectTransform, self.m_tabContainer);
        }

        // The left/right prompts are only shown while there are tabs.
        [Restores(T_TabGroup, "RefreshPrompts")]
        public static void TabGroup_RefreshPrompts(UIV_TabGroup self) {
            if (self.m_prompts == null) return;
            foreach (var prompt in self.m_prompts) {
                if (!prompt) continue;
                if (self.m_tabs.Count > 0) prompt.Activate(false);
                else prompt.Deactivate(false);
            }
            Align(self);
        }

        [Restores(T_TabGroup, "RefreshAlignment")]
        public static void TabGroup_RefreshAlignment(UIV_TabGroup self) => Align(self);

        [Restores(T_TabGroup, "OnDeactivateInternal")]
        public static void TabGroup_OnDeactivateInternal(UIV_TabGroup self, bool a_saveDesiredState) {
            // Inlined UIVisualBase.OnDeactivateInternal.
            if (a_saveDesiredState && self.m_desiredActiveState != EState.None) self.m_desiredActiveState = EState.False;
            self.m_selectedTab = null;
            self.m_currentIndex = -1;
            self.m_prevIndex = -1;
        }

        [Restores(T_TabGroup, "ClearTabs")]
        public static void TabGroup_ClearTabs(UIV_TabGroup self, bool a_andCurrentIndex) {
            self.m_parent.ReturnAllChildren(self.m_tabPrefab, ref self.m_tabs);
            if (a_andCurrentIndex) {
                self.m_selectedTab = null;
                self.m_currentIndex = -1;
                self.m_prevIndex = -1;
            }
            self.RefreshPrompts();
        }

        [Restores(T_TabGroup, "AddTab")]
        public static UIV_Tab TabGroup_AddTab(UIV_TabGroup self, UIV_Tab.IBaseData a_tabData) {
            var tab = self.m_parent.CreatePooledChild(self.m_tabPrefab, (Transform)self.m_tabContainer);
            tab.TabGroup = self;
            tab.Set(a_tabData, self.m_tabs.Count);   // inlined natively
            self.m_tabs.Add(tab);
            self.RefreshPrompts();
            return tab;
        }

        [Restores(T_TabGroup, "GetCurrentTabData")]
        public static T TabGroup_GetCurrentTabData<T>(UIV_TabGroup self) where T : UIV_Tab.IData {
            var data = self.m_tabs[self.m_currentIndex].Data;
            return data == null ? default : (T)data;
        }

        [Restores(T_TabGroup, "RefreshTabs")]
        public static void TabGroup_RefreshTabs(UIV_TabGroup self) {
            foreach (var tab in self.m_tabs) tab.Refresh();
        }

        [Restores(T_TabGroup, "Resume")]
        public static void TabGroup_Resume(UIV_TabGroup self) => self.SetTab(self.m_prevIndex != -1 ? self.m_prevIndex : 0);

        [Restores(T_TabGroup, "SelectTab")]
        public static void TabGroup_SelectTab(UIV_TabGroup self, UIV_Tab a_tab) => self.SetTab(self.GetTabIndex(a_tab));

        [Restores(T_TabGroup, "GetTabIndex")]
        public static int TabGroup_GetTabIndex(UIV_TabGroup self, UIV_Tab a_tab) {
            for (int i = 0; i < self.m_tabs.Count; i++)
                if (self.m_tabs[i] == a_tab) return i;
            throw new Exception("Unable to find tab in tab group");
        }

        // Clamps (or wraps) the index, moves the highlight and raises OnTabSelected when the tab changes.
        [Restores(T_TabGroup, "SetTab")]
        public static void TabGroup_SetTab(UIV_TabGroup self, int a_index) {
            int count = self.m_tabs.Count;
            if (count == 0) return;
            if (self.m_wrap) a_index = MathsHelper.Wrap(a_index, 0, count - 1);
            else if (a_index < 0) a_index = 0;
            else if (a_index > count - 1) a_index = count - 1;
            if (a_index == self.m_currentIndex) return;
            if (self.m_selectedTab) self.m_selectedTab.SelectTab(false);   // inlined natively
            self.m_currentIndex = a_index;
            self.m_selectedTab = self.m_tabs[a_index];
            self.m_selectedTab.SelectTab(true);   // inlined natively
            if (self.OnTabSelected != null) self.OnTabSelected.Invoke(self.m_currentIndex, self.m_selectedTab.Data);
        }

        [Restores(T_TabGroup, "MoveTab")]
        public static void TabGroup_MoveTab(UIV_TabGroup self, int a_offset) => self.SetTab(self.m_currentIndex + a_offset);

        [Restores(T_TabGroup, "INPUT_OnLeft")]
        public static void TabGroup_INPUT_OnLeft(UIV_TabGroup self, InputAction.CallbackContext a_obj) {
            if (self.IgnoreInputFunc != null && self.IgnoreInputFunc()) return;
            self.SetTab(self.m_currentIndex - 1);
        }

        [Restores(T_TabGroup, "INPUT_OnRight")]
        public static void TabGroup_INPUT_OnRight(UIV_TabGroup self, InputAction.CallbackContext a_obj) {
            if (self.IgnoreInputFunc != null && self.IgnoreInputFunc()) return;
            self.SetTab(self.m_currentIndex + 1);
        }

        // ================= UIV_Tab =================

        [Restores(T_Tab, "get_Icon")]
        public static Core.UI.Visuals.UIV_CommonIcon Tab_get_Icon(UIV_Tab self) => self.m_icon;

        [Restores(T_Tab, "OnActivateInternal")]
        public static void Tab_OnActivateInternal(UIV_Tab self, bool a_saveDesiredState) {
            // Inlined UIVisualBase.OnActivateInternal.
            if (a_saveDesiredState) self.m_desiredActiveState = EState.True;
            self.m_selectedGraphic.CrossFadeAlpha(0f, 0f, true);
        }

        [Restores(T_Tab, "RegisterEventsInternal")]
        public static void Tab_RegisterEventsInternal(UIV_Tab self) => self.Button.OnSubmitted.AddListener(self.EVENT_OnSubmitted);

        [Restores(T_Tab, "DeregisterEventsInternal")]
        public static void Tab_DeregisterEventsInternal(UIV_Tab self) => self.Button.OnSubmitted.RemoveListener(self.EVENT_OnSubmitted);

        [Restores(T_Tab, "EVENT_OnSubmitted")]
        public static void Tab_EVENT_OnSubmitted(UIV_Tab self, Core.UI.Selectables.UIS_Button a_obj) {
            var group = self.TabGroup;
            group.SetTab(group.GetTabIndex(self));
        }

        [Restores(T_Tab, "Set")]
        public static void Tab_Set(UIV_Tab self, UIV_Tab.IBaseData a_data, int a_index) {
            self.Data = a_data;
            self.Index = a_index;
            self.Refresh();
        }

        // Icon from the data (addressable or plain sprite), button tint from the data's colour.
        [Restores(T_Tab, "Refresh")]
        public static void Tab_Refresh(UIV_Tab self) {
            if (self.m_icon) {
                if (self.Data is UIV_Tab.IData addressable) self.m_icon.SetSprite(addressable.Sprite);
                else if (self.Data is UIV_Tab.ISpriteData sprite) self.m_icon.SetSprite(sprite.Sprite, new Color(1f, 1f, 1f, 1f));
            }
            self.Button.image.color = self.Data.Colour;
            self.RefreshInternal();
        }

        [Restores(T_Tab, "SelectTab")]
        public static void Tab_SelectTab(UIV_Tab self, bool a_isSelected) {
            self.IsSelected = a_isSelected;
            self.m_selectedGraphic.CrossFadeAlpha(a_isSelected ? 1f : 0f, 0.1f, true);
        }

        [Restores(T_Tab, "SetAlert")]
        public static void Tab_SetAlert(UIV_Tab self, bool a_visible) {
            if (self.m_alertIndicator) self.m_alertIndicator.SetActive(a_visible);
        }
    }
}
