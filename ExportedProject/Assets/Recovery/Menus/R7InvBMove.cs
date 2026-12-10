using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Components;
using Core.Actors.Dockable;
using Core.Actors.Modules;
using Core.Actors.Placement;
using Core.Actors.Types;
using Core.Commands;
using Core.Common;
using Core.Grids;
using Core.Input.Wrapper;
using Core.Level;
using Core.Localization;
using Core.Managers;
using Core.Managers.Common;
using Core.UI;
using Core.UI.Inventory;
using Core.UI.Inventory.Modes;
using Core.UI.Inventory.Modes.Move;
using Core.UI.Menus.PlaceStructure;
using Core.UI.Visuals.Prompts;
using Core.UI.WorldSpace;
using Core.UI.WorldSpace.Placement;
using Core.UI.WorldSpace.Validation;
using Core.Utils;
using Core.Visuals;
using Core.Zones;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GGT.Recovery.Menus {
    // Build menu "move" mode: InventoryMode_Move and its two MoveMode strategies (Move_Prop, Move_Dockable).
    // Translated from isil-annotated/InventoryMode_Move.txt, MoveMode.txt, Move_Prop.txt, Move_Dockable.txt
    // (float-heavy parts from objdis).
    public static class R7InvBMove {
        const string IMM = "Core.UI.Inventory.Modes.InventoryMode_Move";
        const string MM = "Core.UI.Inventory.Modes.Move.MoveMode";
        const string MP = "Core.UI.Inventory.Modes.Move.Move_Prop";
        const string MD = "Core.UI.Inventory.Modes.Move.Move_Dockable";

        // Inlined PlacementVisual offset reset (rawRotation / rawPosOffset / posOffset = 0) seen in many methods.
        static void ResetVisualOffsets(PlacementVisual a_visual) {
            a_visual.m_rawPosOffset = Vector3.zero;
            a_visual.m_posOffset = Vector3.zero;
            a_visual.m_rawRotation = 0;
        }

        static bool IsMenuFocused(InventoryMode a_mode) =>
            a_mode.Inventory.m_parent.m_focus == UIBehaviour.EState.True;

        // ================================================================ MoveMode

        static void MoveModeInit(MoveMode self, InventoryMode_Move a_parent) {
            self.m_selectionHistory = new List<int>();
            MoveMode.__bf_Targets(self) = new List<int>();
            self.Parent = a_parent;
        }

        [Restores(MM, ".ctor")]
        public static void MM_Ctor(MoveMode self, InventoryMode_Move a_parent) => MoveModeInit(self, a_parent);

        [Restores(MM, "get_CanPickupTarget")]
        public static bool MM_get_CanPickupTarget(MoveMode self) =>
            PropModifyUtils.CanPickUp(self.Parent.Inventory.OwnerActorId, self.TargetId);

        [Restores(MM, "get_CanMoveTarget")]
        public static bool MM_get_CanMoveTarget(MoveMode self) =>
            PropModifyUtils.CanMove(self.Parent.Inventory.OwnerActorId, self.TargetId);

        [Restores(MM, "get_CanDeleteTarget")]
        public static bool MM_get_CanDeleteTarget(MoveMode self) =>
            PropModifyUtils.CanDelete(self.Parent.Inventory.OwnerActorId, self.TargetId);

        [Restores(MM, "get_CanRotateTarget")]
        public static bool MM_get_CanRotateTarget(MoveMode self) =>
            PropModifyUtils.CanRotate(self.Parent.Inventory.OwnerActorId, self.TargetId);

        [Restores(MM, "get_CanCycleTargets")]
        public static bool MM_get_CanCycleTargets(MoveMode self) => self.Targets.Count > 1;

        [Restores(MM, "get_CanCycleVariants")]
        public static bool MM_get_CanCycleVariants(MoveMode self) {
            if (self.TargetId <= 0) return false;
            if (!VisualModule.Component.Components.TryGet(self.TargetId, out VisualModule.Component visualC)) return false;
            return visualC.Source.VisualModeType is VisualModule.VisualModeSelectable;
        }

        [Restores(MM, "AddToSelectionHistory")]
        public static void MM_AddToSelectionHistory(MoveMode self, int a_actorId) {
            if (a_actorId == -1) return;
            self.m_selectionHistory.Remove(a_actorId);
            self.m_selectionHistory.Add(a_actorId);
            if (self.m_selectionHistory.Count > 200) self.m_selectionHistory.RemoveAt(0);
        }

        [Restores(MM, "GetBestTargetIndex")]
        public static int MM_GetBestTargetIndex(MoveMode self) {
            if (self.Targets == null) throw new NullReferenceException();
            return 0;
        }

        [Restores(MM, "ClearTarget")]
        public static void MM_ClearTarget(MoveMode self) {
            self.TargetId = -1;
            self.TargetType = null;
            self.TargetIndex = -1;
            self.Targets.Clear();
            ResetVisualOffsets(self.Parent.Inventory.ValidVisual);
            self.m_originalRot = 0;
        }

        [Restores(MM, "SetTarget")]
        public static void MM_SetTarget(MoveMode self, int a_actorId, ActorType a_type) {
            self.TargetType = a_type;
            self.TargetId = a_actorId;
            self.AddToSelectionHistory(a_actorId);
            self.OnTargetSetInternal();
        }

        [Restores(MM, "SetTargetList")]
        public static void MM_SetTargetList(MoveMode self, List<int> a_list) {
            self.TargetType = null;
            self.TargetId = -1;
            self.Targets.Clear();
            self.Targets.AddRange(a_list);
            self.SetTargetIndex(self.GetBestTargetIndex());
        }

        [Restores(MM, "TrySetPrimary")]
        public static void MM_TrySetPrimary(MoveMode self, List<int> a_list) {
            if (self.Targets.Count == 0 && a_list.Count == 0) return;
            self.Targets.Clear();
            self.Targets.AddRange(a_list);
            self.SetTargetIndex(0);
        }

        [Restores(MM, "SetTargetIndex")]
        public static void MM_SetTargetIndex(MoveMode self, int a_targetIndex) {
            int index = a_targetIndex < 0 ? 0 : Math.Min(a_targetIndex, self.Targets.Count - 1);
            self.TargetIndex = index;
            self.TargetId = self.Targets[index];
            self.TargetType = SingletonManager<ActorManager>.Instance.GetActorType(self.TargetId);
            self.AddToSelectionHistory(self.TargetId);
            self.OnTargetSetInternal();
        }

        [Restores(MM, "TryCycleTarget")]
        public static bool MM_TryCycleTarget(MoveMode self) {
            if (self.Targets.Count <= 1) return false;
            self.SetTargetIndex(MathsHelper.Wrap(self.TargetIndex + 1, 0, self.Targets.Count - 1));
            return true;
        }

        [Restores(MM, "OnTargetSetInternal")]
        public static void MM_OnTargetSetInternal(MoveMode self) { }

        [Restores(MM, "GetName")]
        public static LocalizedString MM_GetName(MoveMode self) {
            if (self.TargetType == null) return LocalizedString.Empty;
            ToolStationModule station = self.TargetType.GetModule<ToolStationModule>();
            if (station != null && !station.OverrideDisplayName.IsEmpty) return station.OverrideDisplayName;
            return ActorUtils.GetActorName(self.TargetId, true);
        }

        [Restores(MM, "GetDescription")]
        public static LocalizedString MM_GetDescription(MoveMode self) {
            if (self.TargetType == null) return LocalizedString.Empty;
            ToolStationModule station = self.TargetType.GetModule<ToolStationModule>();
            if (station != null && !station.OverrideDisplayName.IsEmpty) return LocalizedString.Empty;
            if (self.TargetType is BuildingShellActorType)
                return ActorComponent.Components.Get(self.TargetId).DisplayName;
            return self.TargetType.m_displayDescription;
        }

        [Restores(MM, "GetTag")]
        public static LocalizedString MM_GetTag(MoveMode self) {
            if (self.TargetType == null) return LocalizedString.Empty;
            if (self.TargetType is PropActorType prop) return prop.DisplayTag;
            ToolStationModule station = self.TargetType.GetModule<ToolStationModule>();
            if (station != null && !station.OverrideDisplayName.IsEmpty) return LocalizedString.Empty;
            if (self.TargetType is BuildingShellActorType)
                return ActorComponent.Components.Get(self.TargetId).DisplayName;
            return self.TargetType.m_displayDescription;
        }

        [Restores(MM, "SetValidationMode")]
        public static void MM_SetValidationMode(MoveMode self, InventoryMode_Move.EMoveState a_state) {
            if (a_state == InventoryMode_Move.EMoveState.STATIONARY) {
                var inspect = self.Parent.Inventory.ValidVisual.SetValidationMode<PlacementValidation_ActorInspect>();
                inspect.Set(self.TargetId, self.TargetType, false);
                return;
            }
            if (a_state == InventoryMode_Move.EMoveState.PICKED_UP) {
                var move = self.Parent.Inventory.ValidVisual.SetValidationMode<PlacementValidation_ActorMove>();
                PlacementValidation_ActorMove.__bf_IsCreate(move) = false;
                move.Set(self.TargetId, self.TargetType, false);
                return;
            }
            throw new ArgumentOutOfRangeException("a_state", a_state, null);
        }

        [Restores(MM, "OnPickUp")]
        public static void MM_OnPickUp(MoveMode self) { }

        [Restores(MM, "ApplyPickUpOffset")]
        public static void MM_ApplyPickUpOffset(MoveMode self, bool a_isPickup) =>
            ResetVisualOffsets(self.Parent.Inventory.ValidVisual);

        [Restores(MM, "IsValidZone")]
        public static bool MM_IsValidZone(MoveMode self, int a_index, HashSet<ZonedPropActorType> a_constructionZones,
                                          bool a_isStartingLevel, bool a_canPlaceAnywhere, ref GridCell a_cell) => true;

        // ================================================================ InventoryMode_Move

        [Restores(IMM, "IsInRange")]
        public static bool IMM_IsInRange(InventoryMode_Move self, int a_index) => self.m_activeMode != null;

        static void InitModesInternal(InventoryMode_Move self) {
            self.m_modes = new MoveMode[] { new Move_Dockable(self), new Move_Prop(self) };
        }

        [Restores(IMM, "OnActivateInternal")]
        public static void IMM_OnActivateInternal(InventoryMode_Move self) {
            self.m_state = InventoryMode_Move.EMoveState.STATIONARY;
            ResetVisualOffsets(self.Inventory.ValidVisual);
            if (self.m_modes == null) InitModesInternal(self);
            foreach (MoveMode mode in self.m_modes) mode.ClearTarget();
        }

        [Restores(IMM, "TryCancel")]
        public static bool IMM_TryCancel(InventoryMode_Move self) {
            if (self.m_activeMode != null && self.m_state == InventoryMode_Move.EMoveState.PICKED_UP) {
                self.m_activeMode.OnCancel();
                self.m_state = InventoryMode_Move.EMoveState.STATIONARY;
                self.ClearAndRefreshTargets();
                return false;
            }
            return true;
        }

        [Restores(IMM, "ClearAndRefreshTargets")]
        public static void IMM_ClearAndRefreshTargets(InventoryMode_Move self) {
            ResetVisualOffsets(self.Inventory.ValidVisual);
            self.m_lastWorldPosition = Vector3.zero;
            foreach (MoveMode mode in self.m_modes) mode.ClearTarget();
            self.Inventory.ValidVisual.ClearValidationMode();
            UIV_Inventory inventory = self.Inventory;
            inventory.m_positionDirty = true;
            inventory.SetPosition(inventory.m_currentGridPosition, inventory.ActiveLevel);
            self.Inventory.ShowInfo(0);
        }

        static InputAction ActionOf(InputActionReference a_ref) => a_ref != null ? a_ref.action : null;

        [Restores(IMM, "RegisterEventListenersInternal")]
        public static void IMM_RegisterEventListenersInternal(InventoryMode_Move self) {
            PlayerInputActions actions = self.Inventory.OwnerPlayer.m_actions;
            actions.AddEventListener(ActionOf(self.Inventory.m_cycleVariantsDef.ActionReference),
                new PlayerInputActions.InputDelegate(self.INPUT_OnChangeVariant), PlayerInputActions.EEventType.PERFORMED, true);
            actions = self.Inventory.OwnerPlayer.m_actions;
            actions.AddEventListener(ActionOf(self.Inventory.m_cycleTargetDef.ActionReference),
                new PlayerInputActions.InputDelegate(self.INPUT_OnChangeTarget), PlayerInputActions.EEventType.PERFORMED, true);
            actions = self.Inventory.OwnerPlayer.m_actions;
            actions.AddEventListener(ActionOf(self.Inventory.m_cloneDef.ActionReference),
                new PlayerInputActions.InputDelegate(self.INPUT_OnEyeDrop), PlayerInputActions.EEventType.PERFORMED, true);
            SingletonManager<ActorManager>.Instance.m_components.Events.AddEventListener<LimboComponent>(
                new ComponentManagerEvents.ComponentEvents.Delegate(self.EVENT_OnComponentChanged));
            SingletonManager<ActorManager>.Instance.m_components.Events.AddEventListener<PositionModule.Component>(
                new ComponentManagerEvents.ComponentEvents.Delegate(self.EVENT_OnComponentChanged));
            SingletonManager<ActorManager>.Instance.m_components.Events.AddEventListener<FootprintModule.Component>(
                new ComponentManagerEvents.ComponentEvents.Delegate(self.EVENT_OnComponentChanged));
            SingletonManager<ActorManager>.Instance.OnActorDestroying.AddListener(new Action<int>(self.EVENT_OnActorDestroyed));
        }

        [Restores(IMM, "OnDeactivateInternal")]
        public static void IMM_OnDeactivateInternal(InventoryMode_Move self) {
            self.Inventory.ValidVisual.ClearValidationMode();
            if (self.m_activeMode != null && self.m_state == InventoryMode_Move.EMoveState.PICKED_UP) {
                self.m_activeMode.OnCancel();
                self.m_state = InventoryMode_Move.EMoveState.STATIONARY;
            }
            ResetVisualOffsets(self.Inventory.ValidVisual);
        }

        [Restores(IMM, "DeregisterEventListenersInternal")]
        public static void IMM_DeregisterEventListenersInternal(InventoryMode_Move self) {
            PlayerInputActions actions = self.Inventory.OwnerPlayer.m_actions;
            actions.RemoveEventListener(ActionOf(self.Inventory.m_cycleVariantsDef.ActionReference),
                new PlayerInputActions.InputDelegate(self.INPUT_OnChangeVariant), PlayerInputActions.EEventType.PERFORMED, true);
            actions = self.Inventory.OwnerPlayer.m_actions;
            actions.RemoveEventListener(ActionOf(self.Inventory.m_cycleTargetDef.ActionReference),
                new PlayerInputActions.InputDelegate(self.INPUT_OnChangeTarget), PlayerInputActions.EEventType.PERFORMED, true);
            actions = self.Inventory.OwnerPlayer.m_actions;
            actions.RemoveEventListener(ActionOf(self.Inventory.m_cloneDef.ActionReference),
                new PlayerInputActions.InputDelegate(self.INPUT_OnEyeDrop), PlayerInputActions.EEventType.PERFORMED, true);
            SingletonManager<ActorManager>.Instance.m_components.Events.RemoveEventListener<LimboComponent>(
                new ComponentManagerEvents.ComponentEvents.Delegate(self.EVENT_OnComponentChanged));
            SingletonManager<ActorManager>.Instance.m_components.Events.RemoveEventListener<PositionModule.Component>(
                new ComponentManagerEvents.ComponentEvents.Delegate(self.EVENT_OnComponentChanged));
            SingletonManager<ActorManager>.Instance.m_components.Events.RemoveEventListener<FootprintModule.Component>(
                new ComponentManagerEvents.ComponentEvents.Delegate(self.EVENT_OnComponentChanged));
            SingletonManager<ActorManager>.Instance.OnActorDestroying.RemoveListener(new Action<int>(self.EVENT_OnActorDestroyed));
        }

        [Restores(IMM, "EVENT_OnActorDestroyed")]
        public static void IMM_EVENT_OnActorDestroyed(InventoryMode_Move self, int a_actorId) => self.OnActorStateChange(a_actorId);

        [Restores(IMM, "EVENT_OnComponentChanged")]
        public static void IMM_EVENT_OnComponentChanged(InventoryMode_Move self, int a_actorId) => self.OnActorStateChange(a_actorId);

        [Restores(IMM, "OnActorStateChange")]
        public static void IMM_OnActorStateChange(InventoryMode_Move self, int a_actorId) {
            if (self.m_isDeleting) return;
            if (self.m_activeMode == null) return;
            if (self.m_activeMode.TargetId != a_actorId && !self.m_activeMode.Targets.Contains(a_actorId)) return;
            if (self.TryCancel()) self.ClearAndRefreshTargets();
        }

        [Restores(IMM, "INPUT_OnChangeTarget")]
        public static bool IMM_INPUT_OnChangeTarget(InventoryMode_Move self, InputAction.CallbackContext a_context) {
            if (!IsMenuFocused(self)) return false;
            if (!self.HasTarget) return false;
            if (self.m_state != InventoryMode_Move.EMoveState.STATIONARY) return false;
            if (!self.m_activeMode.CanCycleTargets) return false;
            if (!self.m_activeMode.TryCycleTarget()) return false;
            self.Inventory.ShowInfo(0);
            return true;
        }

        [Restores(IMM, "INPUT_OnChangeVariant")]
        public static bool IMM_INPUT_OnChangeVariant(InventoryMode_Move self, InputAction.CallbackContext a_context) {
            if (!IsMenuFocused(self)) return false;
            if (!self.HasTarget) return false;
            if (!self.m_activeMode.CanCycleVariants) return false;
            if (!(self.Inventory.ValidVisual.m_activePlacementValidation is PlacementValidation.IVariation variation)) return false;
            int targetId = self.m_activeMode.TargetId;
            int current = variation.VariationIndex;
            ActorType type = SingletonManager<ActorManager>.Instance.GetActorType(targetId);
            if (!VisualModule.VisualModeSelectable.TryCycleVisual(type, current, out int next)) return false;
            variation.OnVariationUpdated(next);
            if (self.m_state == InventoryMode_Move.EMoveState.STATIONARY)
                CMD_Build_SetVariation.Run(self.Inventory.OwnerActorId, self.m_activeMode.TargetId, next);
            return true;
        }

        [Restores(IMM, "INPUT_OnEyeDrop")]
        public static bool IMM_INPUT_OnEyeDrop(InventoryMode_Move self, InputAction.CallbackContext a_context) {
            if (!IsMenuFocused(self)) return false;
            if (!self.HasTarget) return false;
            MoveMode mode = self.m_activeMode;
            self.Inventory.TryJumpTo<ActorType>(mode.TargetId, mode.TargetType);
            return true;
        }

        [Restores(IMM, "Populate")]
        public static void IMM_Populate(InventoryMode_Move self) {
            if (self.m_state == InventoryMode_Move.EMoveState.PICKED_UP && self.m_activeMode != null)
                self.m_activeMode.UpdatePosition(false);
        }

        [Restores(IMM, "TryShowPanels")]
        public static void IMM_TryShowPanels(InventoryMode_Move self, int a_index, UIV_PlaceStructureResourcePanel a_resourcePanel,
                                             UIV_PlaceStructureRebuyPanel a_rebuyPanel, UIV_PlaceStructureDesirePanel a_desirePanel) {
            if (self.m_activeMode is Move_Prop prop && prop.TargetType is PropActorType propType) {
                a_resourcePanel.Deactivate(true);
                a_rebuyPanel.Deactivate(true);
                a_desirePanel.Set(propType);
                return;
            }
            a_resourcePanel.Deactivate(true);
            a_rebuyPanel.Deactivate(true);
            a_desirePanel.Deactivate(true);
        }

        [Restores(IMM, "GetName")]
        public static LocalizedString IMM_GetName(InventoryMode_Move self, int a_index) =>
            self.m_activeMode != null ? self.m_activeMode.GetName() : LocalizedString.Empty;

        [Restores(IMM, "GetDescription")]
        public static LocalizedString IMM_GetDescription(InventoryMode_Move self, int a_index) =>
            self.m_activeMode != null ? self.m_activeMode.GetDescription() : LocalizedString.Empty;

        [Restores(IMM, "GetTag")]
        public static LocalizedString IMM_GetTag(InventoryMode_Move self, int a_index) =>
            self.m_activeMode != null ? self.m_activeMode.GetTag() : LocalizedString.Empty;

        [Restores(IMM, "IsValidZone")]
        public static bool IMM_IsValidZone(InventoryMode_Move self, int a_index, HashSet<ZonedPropActorType> a_constructionZones,
                                           bool a_isStartingLevel, bool a_canPlaceAnywhere, ref GridCell a_cell) {
            if (self.m_state == InventoryMode_Move.EMoveState.PICKED_UP && self.m_activeMode != null)
                return self.m_activeMode.IsValidZone(a_index, a_constructionZones, a_isStartingLevel, a_canPlaceAnywhere, ref a_cell);
            return true;
        }

        [Restores(IMM, "OnNewWorldPosition")]
        public static void IMM_OnNewWorldPosition(InventoryMode_Move self) {
            if (self.m_state != InventoryMode_Move.EMoveState.STATIONARY) return;
            self.TrySetActiveMode(true);
            if (self.m_activeMode != null) self.m_activeMode.ApplyPickUpOffset(false);
        }

        [Restores(IMM, "UpdatePosition")]
        public static void IMM_UpdatePosition(InventoryMode_Move self, bool a_place) {
            if (self.m_activeMode != null) self.m_activeMode.UpdatePosition(a_place);
        }

        [Restores(IMM, "OnRotateLeft")]
        public static bool IMM_OnRotateLeft(InventoryMode_Move self) => self.OnRotate(-90);

        [Restores(IMM, "OnRotateRight")]
        public static bool IMM_OnRotateRight(InventoryMode_Move self) => self.OnRotate(90);

        [Restores(IMM, "OnRotate")]
        public static bool IMM_OnRotate(InventoryMode_Move self, int a_amount) {
            if (self.m_activeMode == null) return false;
            if (!self.m_activeMode.CanRotateTarget) {
                self.TryDisplayInUse(self.m_activeMode.TargetId);
                return false;
            }
            self.TryPickUpCurrentTarget();
            if (self.Inventory.ValidVisual.m_activePlacementValidation is PlacementValidation.IRotateable rotateable) {
                int raw = rotateable.Rotation + a_amount;
                int wrapped = (raw + (1 - raw / 360) * 360) % 360;
                self.Inventory.ValidVisual.OnRotationUpdated(wrapped);
                PlacementVisual visual = self.Inventory.ValidVisual;
                int delta = rotateable.Rotation - visual.m_rawRotation;
                // Inlined Vector3Extensions.RotateAroundPoint2D(m_rawPosOffset, (0.5, 0.5), delta) into m_posOffset.
                Vector3 raw3 = visual.m_rawPosOffset;
                float rad = delta * Mathf.Deg2Rad;
                float sin = Mathf.Sin(rad);
                float cos = Mathf.Cos(rad);
                float dx = raw3.x - 0.5f;
                float dz = raw3.z - 0.5f;
                visual.m_posOffset = new Vector3(dx * cos + dz * sin + 0.5f, raw3.y, -dx * sin + dz * cos + 0.5f);
            }
            return true;
        }

        [Restores(IMM, "TryPickUpCurrentTarget")]
        public static bool IMM_TryPickUpCurrentTarget(InventoryMode_Move self) {
            if (self.m_state == InventoryMode_Move.EMoveState.PICKED_UP) return true;
            if (!self.m_activeMode.CanPickupTarget) return false;
            if (!self.m_activeMode.CanMoveTarget) return false;
            self.m_activeMode.OnPickUp();
            self.m_state = InventoryMode_Move.EMoveState.PICKED_UP;
            self.m_activeMode.SetValidationMode(InventoryMode_Move.EMoveState.PICKED_UP);
            return true;
        }

        [Restores(IMM, "OnSelect")]
        public static bool IMM_OnSelect(InventoryMode_Move self, int a_index) {
            if (self.m_activeMode == null) return false;
            switch (self.m_state) {
                case InventoryMode_Move.EMoveState.STATIONARY:
                    return self.TryPickUpCurrentTarget();
                case InventoryMode_Move.EMoveState.PICKED_UP:
                    if (!self.m_activeMode.OnPlace()) return false;
                    self.m_state = InventoryMode_Move.EMoveState.STATIONARY;
                    self.ClearActiveMode();
                    return true;
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }

        [Restores(IMM, "GetSelectedActor")]
        public static bool IMM_GetSelectedActor(InventoryMode_Move self, Vector3 a_worldPosition, ref LevelData.Level a_level,
                                                bool a_resolveConstruction, out int a_actorId, out ActorType a_type) {
            a_actorId = -1;
            a_type = null;
            return false;
        }

        [Restores(IMM, "OnDelete")]
        public static bool IMM_OnDelete(InventoryMode_Move self) {
            if (self.m_activeMode == null) return false;
            if (!self.m_activeMode.CanDeleteTarget) {
                self.TryDisplayInUse(self.m_activeMode.TargetId);
                return false;
            }
            self.m_isDeleting = true;
            int refund = CMD_Build_Delete.CalculateRefund(self.m_activeMode.TargetId);
            self.Inventory.SpendAlerts.ShowCostAlert(self.Inventory.ValidVisual.RawUnityPosition, refund);
            CMD_Build_Delete.Run(self.Inventory.OwnerActorId, self.m_activeMode.TargetId);
            PlacementVisual visual = self.Inventory.ValidVisual;
            visual.ClearCells(false, true);
            if (visual.m_activePlacementValidation != null) visual.m_activePlacementValidation.ClearAll();
            visual.ClearValidationMode();
            PlacementVisual.__bf_IsValid(visual) = false;
            self.m_state = InventoryMode_Move.EMoveState.STATIONARY;
            self.m_activeMode.ClearTarget();
            self.ClearActiveMode();
            self.Inventory.m_promptGroup.Clear();
            self.m_isDeleting = false;
            return true;
        }

        [Restores(IMM, "OnHover")]
        public static void IMM_OnHover(InventoryMode_Move self, UIV_PlaceStructureHoverInfo a_hoverInfo, int a_index) {
            if (self.m_activeMode == null) return;
            if (self.m_state == InventoryMode_Move.EMoveState.STATIONARY) {
                a_hoverInfo.m_costContainer.SetActive(false);
                a_hoverInfo.m_spaceContainer.SetActive(false);
                a_hoverInfo.SetCallToAction(a_hoverInfo.m_pickUpText);
            } else if (self.m_state == InventoryMode_Move.EMoveState.PICKED_UP) {
                a_hoverInfo.m_costContainer.SetActive(false);
                a_hoverInfo.m_spaceContainer.SetActive(false);
                a_hoverInfo.SetCallToAction(a_hoverInfo.m_movePlaceText);
            }
            self.ShowPrompts();
        }

        [Restores(IMM, "SetHoverVisual")]
        public static void IMM_SetHoverVisual(InventoryMode_Move self, int a_index) {
            if (self.m_activeMode != null) self.m_activeMode.SetValidationMode(self.m_state);
        }

        [Restores(IMM, "ShowPrompts")]
        public static void IMM_ShowPrompts(InventoryMode_Move self) {
            if (!self.HasTarget) {
                self.Inventory.m_promptGroup.Clear();
                return;
            }
            using (ThreadSafeListPool<UIV_Prompt.Data>.Get(out List<UIV_Prompt.Data> prompts)) {
                switch (self.m_state) {
                    case InventoryMode_Move.EMoveState.STATIONARY:
                        if (self.m_activeMode.CanPickupTarget) prompts.Add(self.Inventory.m_pickUpDef);
                        break;
                    case InventoryMode_Move.EMoveState.PICKED_UP:
                        prompts.Add(self.Inventory.m_moveDef);
                        break;
                    default:
                        throw new ArgumentOutOfRangeException();
                }
                if (self.m_activeMode.CanRotateTarget) prompts.Add(self.Inventory.m_rotateDef);
                if (self.m_activeMode.CanDeleteTarget)
                    prompts.Add(self.m_activeMode.ShowStorePrompt() ? self.Inventory.m_storePrompt : self.Inventory.m_deleteDef);
                if (self.m_activeMode.CanCycleVariants) prompts.Add(self.Inventory.m_cycleVariantsDef);
                if (self.m_state == InventoryMode_Move.EMoveState.STATIONARY && self.m_activeMode.Targets.Count > 1)
                    prompts.Add(self.Inventory.m_cycleTargetDef);
                if (self.m_activeMode.TargetId > 0) prompts.Add(self.Inventory.m_cloneDef);
                if (prompts.Count != 0) self.Inventory.m_promptGroup.Set(prompts);
                else self.Inventory.m_promptGroup.Clear();
            }
        }

        [Restores(IMM, "InitModes")]
        public static void IMM_InitModes(InventoryMode_Move self) => InitModesInternal(self);

        [Restores(IMM, "ClearActiveMode")]
        public static void IMM_ClearActiveMode(InventoryMode_Move self) {
            self.m_activeMode = null;
            self.m_lastScreenPosition = Vector3.zero;
        }

        [Restores(IMM, "TrySetActiveMode")]
        public static void IMM_TrySetActiveMode(InventoryMode_Move self, bool a_canReplaceActiveMode) {
            if (self.m_activeMode != null && !a_canReplaceActiveMode) return;
            Vector3 lastScreen = self.m_lastScreenPosition;
            Vector2 cursor = (self.Inventory.m_parent as UIMenu_PlaceStructure).m_cursorScreenPos;
            bool changed = Math.Abs(lastScreen.x - cursor.x) > 0.01f || Math.Abs(lastScreen.y - cursor.y) > 0.01f
                           || Math.Abs(lastScreen.z - 0f) > 0.01f;
            if (!changed) {
                Vector3 raw = self.Inventory.ValidVisual.RawGridPosition;
                Vector3 lastWorld = self.m_lastWorldPosition;
                if (Math.Abs(lastWorld.x - raw.x) <= 0.01f && Math.Abs(lastWorld.y - raw.y) <= 0.01f
                    && Math.Abs(lastWorld.z - raw.z) <= 0.01f) return;
            }
            cursor = (self.Inventory.m_parent as UIMenu_PlaceStructure).m_cursorScreenPos;
            self.m_lastScreenPosition = new Vector3(cursor.x, cursor.y, 0f);
            self.m_lastWorldPosition = self.Inventory.ValidVisual.RawGridPosition;
            GridManager gridManager = SingletonManager<GridManager>.Instance;
            LevelData.Level level = Grid2D.__f_m_level(gridManager.GetActiveGrid(self.Inventory.OwnerPlayerId));
            using (ThreadSafeListPool<int>.Get(out List<int> targets)) {
                for (int i = 0; i < self.m_modes.Length; i++) {
                    targets.Clear();
                    MoveMode mode = self.m_modes[i];
                    if (mode.GetTargets(self.Inventory.ValidVisual.RawGridPosition, ref level, ref targets)) {
                        self.SetActiveModeFromGroup(self.m_modes[i], targets);
                        return;
                    }
                }
                self.SetActiveMode(null, -1, null);
            }
        }

        [Restores(IMM, "SetActiveModeFromGroup")]
        public static void IMM_SetActiveModeFromGroup(InventoryMode_Move self, MoveMode a_mode, List<int> a_list) {
            if (self.m_activeMode != null && a_mode != null && self.m_activeMode == a_mode) {
                if (InventoryMode_Move.HasSameTargets(a_list, self.m_activeMode.Targets)) return;
                self.m_activeMode.TrySetPrimary(a_list);
                self.Inventory.ShowInfo(0);
                return;
            }
            if (self.m_activeMode != null) self.m_activeMode.ClearTarget();
            self.m_activeMode = a_mode;
            if (self.m_activeMode != null) self.m_activeMode.SetTargetList(a_list);
            self.Inventory.ShowInfo(0);
        }

        [Restores(IMM, "HasSameTargets")]
        public static bool IMM_HasSameTargets(List<int> a_targetListA, List<int> a_targetListB) {
            if (a_targetListA.Count != a_targetListB.Count) return false;
            for (int i = 0; i < a_targetListA.Count; i++)
                if (a_targetListA[i] != a_targetListB[i]) return false;
            return true;
        }

        [Restores(IMM, "SetActiveMode")]
        public static void IMM_SetActiveMode(InventoryMode_Move self, MoveMode a_mode, int a_actorId, ActorType a_actorType) {
            if (self.m_activeMode != null) {
                if (a_mode != null && self.m_activeMode == a_mode && self.m_activeMode.TargetType == a_actorType
                    && self.m_activeMode.TargetId == a_actorId) return;
                self.m_activeMode.ClearTarget();
            }
            self.m_activeMode = a_mode;
            if (self.m_activeMode != null) self.m_activeMode.SetTarget(a_actorId, a_actorType);
            self.Inventory.ShowInfo(0);
        }

        [Restores(IMM, "TryDisplayInUse")]
        public static bool IMM_TryDisplayInUse(InventoryMode_Move self, int a_targetId) {
            SingletonManager<RuntimeDataManager>.Instance.GetOrCreateMPData<ActorInfoRuntimeData>(out ActorInfoRuntimeData info);
            if (!info.IsInUseByPlayer(a_targetId)) return false;
            UIV_SpendAlerts alerts = self.Inventory.SpendAlerts;
            Vector3 position = self.Inventory.ValidVisual.RawUnityPosition;
            alerts.ShowGenericAlert(position, new LocalizedString("UI/PlaceStructure/MoveProp/AddFail_InUse"), false);
            return true;
        }

        // ================================================================ Move_Prop

        [Restores(MP, ".ctor")]
        public static void MP_Ctor(Move_Prop self, InventoryMode_Move a_parent) => MoveModeInit(self, a_parent);

        [Restores(MP, ".cctor")]
        public static void MP_Cctor() {
            Move_Prop.s_getTargets = new ProfilerMarker("Move_Prop.GetTargets");
            Move_Prop.s_getTargetsSort = new ProfilerMarker("Move_Prop.GetTargets Sort");
            Move_Prop.s_getTargetsRaycast = new ProfilerMarker("Move_Prop.GetTargets Raycast");
        }

        [Restores(MP, "IsValidZone")]
        public static bool MP_IsValidZone(Move_Prop self, int a_index, HashSet<ZonedPropActorType> a_constructionZones,
                                          bool a_isStartingLevel, bool a_canPlaceAnywhere, ref GridCell a_cell) =>
            ActorUtils.CanPlaceActorInZone(self.TargetId, self.TargetType, a_constructionZones, a_isStartingLevel, a_canPlaceAnywhere, ref a_cell);

        [Restores(MP, "GetTargets")]
        public static bool MP_GetTargets(Move_Prop self, Vector3 a_position, ref LevelData.Level a_level, ref List<int> a_targets) {
            using (Move_Prop.s_getTargets.Auto()) {
                GridManager.Grid grid = SingletonManager<GridManager>.Instance.m_indexToGrid[a_level.LevelIndex];
                HashSet<int> actors = SingletonManager<GridManager>.Instance.GetActorsAtPos(a_position, grid);
                if (actors != null) {
                    foreach (int actorId in actors) {
                        if (self.IsValidActor(actorId, out ActorType _)) a_targets.Add(actorId);
                    }
                    using (Move_Prop.s_getTargetsSort.Auto()) {
                        a_targets.Sort(new Comparison<int>(self.SortActors));
                    }
                }
                using (Move_Prop.s_getTargetsRaycast.Auto()) {
                    if (self.TryRaycastProp(out int raycastId)) {
                        a_targets.Remove(raycastId);
                        a_targets.Insert(0, raycastId);
                    }
                }
                return a_targets.Count > 0;
            }
        }

        [Restores(MP, "SortActors")]
        public static int MP_SortActors(Move_Prop self, int a_x, int a_y) {
            int x = Move_Prop.GetSortOrder(a_x);
            int y = Move_Prop.GetSortOrder(a_y);
            if (x < y) return -1;
            return x > y ? 1 : 0;
        }

        [Restores(MP, "GetSortOrder")]
        public static int MP_GetSortOrder(int a_actorId) {
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_actorId, out Actor actor)) return int.MaxValue;
            if (Actor.__f_m_actorType(actor) is PropActorType prop) {
                switch ((int)prop.AdditivePropTag) {
                    case 6: return 50;
                    case 5: return 40;
                    case 3: return 30;
                    default: return 0;
                }
            }
            return int.MaxValue;
        }

        [Restores(MP, "HasTarget")]
        public static bool MP_HasTarget(Move_Prop self, Vector3 a_position, ref LevelData.Level a_level, out int a_actorId, out ActorType a_type) {
            GridManager.Grid grid = SingletonManager<GridManager>.Instance.m_indexToGrid[a_level.LevelIndex];
            HashSet<int> actors = SingletonManager<GridManager>.Instance.GetActorsAtPos(a_position, grid);
            a_actorId = -1;
            a_type = null;
            if (actors == null) return false;
            foreach (int actorId in actors) {
                if (self.IsValidActor(actorId, out ActorType type)) {
                    a_actorId = actorId;
                    a_type = type;
                    return true;
                }
            }
            return false;
        }

        [Restores(MP, "IsValidActor")]
        public static bool MP_IsValidActor(Move_Prop self, int a_actorId, out ActorType a_type) {
            a_type = null;
            if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_actorId, out Actor actor)) return false;
            a_type = Actor.__f_m_actorType(actor);
            if (a_type == null) return false;
            if (!(a_type is PropActorType) && !(a_type is ConstructionActorType)) return false;
            if (a_type is ZonedPropActorType) return false;
            if (Actor.__f_m_parentId(actor) > 0) return false;
            int owner = self.Parent.Inventory.OwnerActorId;
            if (!DisabledActors.CanSelectInBuildMode(a_actorId, owner, true)) return false;
            if (ZoneBlockerModule.IsBlocked(a_actorId)) return false;
            owner = self.Parent.Inventory.OwnerActorId;
            return PropModifyUtils.CanMove(owner, a_actorId) || PropModifyUtils.CanPickUp(owner, a_actorId)
                   || PropModifyUtils.CanRotate(owner, a_actorId) || PropModifyUtils.CanDelete(owner, a_actorId);
        }

        [Restores(MP, "OnPickUp")]
        public static void MP_OnPickUp(Move_Prop self) => self.ApplyPickUpOffset(true);

        [Restores(MP, "UpdatePosition")]
        public static void MP_UpdatePosition(Move_Prop self, bool a_isPlace) { }

        [Restores(MP, "ApplyPickUpOffset")]
        public static void MP_ApplyPickUpOffset(Move_Prop self, bool a_isPickup) {
            if (!PositionModule.Component.Components.TryGet(self.TargetId, out PositionModule.Component posC)) {
                ResetVisualOffsets(self.Parent.Inventory.ValidVisual);
                return;
            }
            Vector3 grid = self.Parent.Inventory.ValidVisual.RawGridPosition;
            Vector3 world = PositionModule.Component.__f_m_levelPosition(ref posC).WorldPosition;
            float x = grid.x - world.x;
            float z = grid.z - world.z;
            int rotation = 0;
            if (FootprintModule.Component.Components.TryGet(self.TargetId, out FootprintModule.Component footC))
                rotation = footC.LocalRotation;
            PlacementVisual visual = self.Parent.Inventory.ValidVisual;
            visual.m_rawRotation = rotation;
            visual.m_rawPosOffset = new Vector3(x, 0f, z);
            visual.m_posOffset = new Vector3(x, 0f, z);
        }

        [Restores(MP, "OnPlace")]
        public static bool MP_OnPlace(Move_Prop self) {
            if (self.Parent.TryDisplayInUse(self.TargetId)) return false;
            if (!PositionModule.Component.Components.TryGet(self.TargetId, out PositionModule.Component posC)) return false;
            GridManager.Grid grid = SingletonManager<GridManager>.Instance.m_indexToGrid[PositionModule.Component.__f_m_levelPosition(ref posC).Level.LevelIndex];
            if (grid == null) return false;
            Vector2Int coords = self.Parent.Inventory.ValidVisual.GridCoordinates;
            if (!GridHelper.GetIndexForCoordinates(grid, coords, out int index)) return false;
            GridCell cell = Grid2D<GridCell>.__f_m_cells(grid)[index];
            int rotation = 0;
            if (self.Parent.Inventory.ValidVisual.m_activePlacementValidation is PlacementValidation.IRotateable rotateable)
                rotation = rotateable.Rotation;
            int variation = 0;
            if (self.Parent.Inventory.ValidVisual.m_activePlacementValidation is PlacementValidation.IVariation variationMode)
                variation = variationMode.VariationIndex;
            CMD_Build_Move.Run(self.Parent.Inventory.OwnerActorId, self.TargetId, cell.Index, rotation, variation);
            return true;
        }

        [Restores(MP, "ShowStorePrompt")]
        public static bool MP_ShowStorePrompt(Move_Prop self) =>
            self.TargetType is PropActorType prop && prop.m_appearsInInventory;

        [Restores(MP, "OnCancel")]
        public static void MP_OnCancel(Move_Prop self) { }

        [Restores(MP, "TryRaycastProp")]
        public static bool MP_TryRaycastProp(Move_Prop self, out int a_targetId) {
            using (ThreadSafeHashSetPool<int>.Get(out HashSet<int> visible)) {
                VisualRaycastHelper.TryGetVisibleActorsWithModule<ActorBoundsModule>(self.Parent.Inventory.OwnerActorId, ref visible);
                Camera camera = self.Parent.Inventory.OwnerPlayer.m_cameraModule.Camera;
                Vector2 cursor = (self.Parent.Inventory.m_parent as UIMenu_PlaceStructure).m_cursorScreenPos;
                a_targetId = 0;
                if (!VisualRaycastHelper.DoRaycast(camera, new Vector3(cursor.x, cursor.y, 0f), visible, out int target, out string _))
                    return false;
                a_targetId = target;
                return true;
            }
        }

        // ================================================================ Move_Dockable

        [Restores(MD, ".ctor")]
        public static void MD_Ctor(Move_Dockable self, InventoryMode_Move a_parent) => MoveModeInit(self, a_parent);

        [Restores(MD, ".cctor")]
        public static void MD_Cctor() {
            Move_Dockable.s_getTargets = new ProfilerMarker("Move_Dockable.GetTargets");
        }

        [Restores(MD, "get_ClampToGrid")]
        public static bool MD_get_ClampToGrid(Move_Dockable self) => false;

        [Restores(MD, "get_DockParent")]
        public static int MD_get_DockParent(Move_Dockable self) {
            if (self.Parent.Inventory.ValidVisual.TryGetValidationMode<PlacementValidation_Dockable>(out PlacementValidation_Dockable dockMode))
                return dockMode.m_currentDock;
            return -1;
        }

        [Restores(MD, "SetValidationMode")]
        public static void MD_SetValidationMode(Move_Dockable self, InventoryMode_Move.EMoveState a_state) {
            if (self.TargetId <= 0) {
                self.Parent.Inventory.ValidVisual.ClearValidationMode();
                return;
            }
            self.OnNewTarget();
            if (a_state == InventoryMode_Move.EMoveState.STATIONARY) {
                self.Parent.Inventory.ValidVisual.SetValidationMode<PlacementValidation_Dockable>().Set(self.TargetId, self.TargetType, true);
                return;
            }
            if (a_state == InventoryMode_Move.EMoveState.PICKED_UP) {
                self.Parent.Inventory.ValidVisual.SetValidationMode<PlacementValidation_Dockable>().Set(self.TargetId, self.TargetType, false);
                return;
            }
            throw new ArgumentOutOfRangeException("a_state", a_state, null);
        }

        [Restores(MD, "GetTargets")]
        public static bool MD_GetTargets(Move_Dockable self, Vector3 a_position, ref LevelData.Level a_level, ref List<int> a_targets) {
            using (Move_Dockable.s_getTargets.Auto()) {
                if (!self.TryRaycastDockable(out int dockableId)) return false;
                a_targets.Add(dockableId);
                return true;
            }
        }

        [Restores(MD, "HasTarget")]
        public static bool MD_HasTarget(Move_Dockable self, Vector3 a_position, ref LevelData.Level a_level, out int a_actorId, out ActorType a_type) {
            a_actorId = -1;
            a_type = null;
            if (!self.TryRaycastDockable(out int dockableId)) return false;
            a_actorId = dockableId;
            a_type = SingletonManager<ActorManager>.Instance.GetActorType(dockableId);
            return true;
        }

        [Restores(MD, "UpdatePosition")]
        public static void MD_UpdatePosition(Move_Dockable self, bool a_isPlace) { }

        [Restores(MD, "OnNewTarget")]
        public static void MD_OnNewTarget(Move_Dockable self) {
            if (!self.Parent.Inventory.ValidVisual.TryGetValidationMode<PlacementValidation_Dockable>(out PlacementValidation_Dockable dockMode)) {
                self.SetDockParent(-1);
                return;
            }
            if (dockMode.m_existingId == self.TargetId) return;
            SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(self.TargetId, out Actor actor);
            if (Actor.__f_m_parentId(actor) > 0 && DockModule.Component.Components.TryGet(Actor.__f_m_parentId(actor), out DockModule.Component _))
                self.SetDockParent(Actor.__f_m_parentId(actor));
            else
                self.SetDockParent(-1);
        }

        [Restores(MD, "SetDockParent")]
        public static void MD_SetDockParent(Move_Dockable self, int a_dockParent) {
            _ = self.DockParent;
            if (self.DockParent == a_dockParent) return;
            if (!self.Parent.Inventory.ValidVisual.TryGetValidationMode<PlacementValidation_Dockable>(out PlacementValidation_Dockable dockMode)) return;
            if (DockModule.Component.Components.TryGet(a_dockParent, out DockModule.Component dockC)) {
                DockGrid grid = dockC.Grid;
                int targetId = self.TargetId;
                // Inlined DockGrid.TryGetActorIndex: stored position -> clamped cell index on the 2x grid.
                if (DockGrid.__f_m_storedActorPositions(grid).TryGetValue(targetId, out Vector2Int position)) {
                    int width = DockGrid.__f_m_realWidth(grid) * 2;
                    int x = position.x < 0 ? 0 : Math.Min(position.x, width - 1);
                    int y = position.y < 0 ? 0 : Math.Min(position.y, DockGrid.__f_m_realHeight(grid) * 2 - 1);
                    dockMode.SetDock(a_dockParent, x + y * DockGrid.__f_m_realWidth(grid) * 2);
                    return;
                }
            }
            dockMode.ClearDock();
        }

        [Restores(MD, "OnPickUp")]
        public static void MD_OnPickUp(Move_Dockable self) => self.OnNewTarget();

        [Restores(MD, "GetPrevDock")]
        public static int MD_GetPrevDock(Move_Dockable self, int a_target) {
            if (a_target > 0 && SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(a_target, out Actor actor)
                && Actor.__f_m_parentId(actor) > 0 && DockModule.Component.Components.Has(Actor.__f_m_parentId(actor)))
                return Actor.__f_m_parentId(actor);
            return -1;
        }

        static Vector3 DockPlacePosition(PlacementVisual a_visual) {
            int offsetX = Mathf.FloorToInt(a_visual.PosOffset.x);
            int offsetZ = Mathf.FloorToInt(a_visual.PosOffset.z);
            Vector3 raw = a_visual.RawGridPosition;
            return new Vector3(raw.x - offsetX, 0f, raw.z - offsetZ);
        }

        [Restores(MD, "OnPlace")]
        public static bool MD_OnPlace(Move_Dockable self) {
            UIV_Inventory inventory = self.Parent.Inventory;
            if (!inventory.ValidVisual.TryGetValidationMode<PlacementValidation_Dockable>(out PlacementValidation_Dockable dockMode)) return false;
            int owner = inventory.OwnerActorId;
            ActorType targetType = self.TargetType;
            int rotation = dockMode.m_rotation;
            Vector3 position = DockPlacePosition(inventory.ValidVisual);
            if (!CMD_Build_PlaceDockable.CanPlace(owner, (DockableActorType)targetType, rotation, position, self.TargetId,
                                                  dockMode.m_currentDock, dockMode.m_targetIndex)) return false;
            owner = inventory.OwnerActorId;
            targetType = self.TargetType;
            int existingId = self.TargetId;
            int prevDock = -1;
            if (existingId > 0 && SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(existingId, out Actor actor)
                && Actor.__f_m_parentId(actor) > 0 && DockModule.Component.Components.Has(Actor.__f_m_parentId(actor)))
                prevDock = Actor.__f_m_parentId(actor);
            int targetDock = dockMode.m_currentDock;
            int targetIndex = dockMode.m_targetIndex;
            position = DockPlacePosition(inventory.ValidVisual);
            CMD_Build_PlaceDockable.Run(owner, existingId, (DockableActorType)targetType, prevDock, targetDock, targetIndex, position,
                                        dockMode.m_rotation, 0, null);
            self.SetDockParent(-1);
            return true;
        }

        [Restores(MD, "OnCancel")]
        public static void MD_OnCancel(Move_Dockable self) => self.SetDockParent(-1);

        [Restores(MD, "TryRaycastDockable")]
        public static bool MD_TryRaycastDockable(Move_Dockable self, out int a_dockableId) {
            a_dockableId = -1;
            UIV_Inventory inventory = self.Parent.Inventory;
            using (ThreadSafeHashSetPool<int>.Get(out HashSet<int> visible)) {
                VisualRaycastHelper.TryGetVisibleActorsWithModule<DockableModule>(inventory.OwnerActorId, ref visible);
                Camera camera = inventory.OwnerPlayer.m_cameraModule.Camera;
                float best = float.PositiveInfinity;
                Vector3 screen = camera.WorldToScreenPoint(inventory.ValidVisual.RawUnityPosition);
                Ray ray = camera.ScreenPointToRay(new Vector2(screen.x, screen.y));
                Vector3 cameraPos = camera.transform.position;
                Vector3 perspective = (cameraPos - ray.origin).normalized;
                foreach (int actorId in visible) {
                    if (!SingletonManager<ActorManager>.Instance.m_actors.TryGetValue(actorId, out Actor actor)) continue;
                    Bounds bounds = DockHelper.GetRaycastBoundsInUnitySpace(actorId);
                    if (Actor.__f_m_parentId(actor) > 0 && DockModule.Component.Components.TryGet(Actor.__f_m_parentId(actor), out DockModule.Component dockC)) {
                        if (!PlacementValidation_Dockable.IsDockFacing(ref dockC, perspective, 0f)) continue;
                    }
                    if (bounds.IntersectRay(ray, out float distance) && distance < best) {
                        a_dockableId = actorId;
                        best = distance;
                    }
                }
                return a_dockableId > 0;
            }
        }
    }
}
