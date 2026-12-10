using System;
using System.Collections.Generic;
using Core.Tools.Extensions;
using Core.UI.Inventory.Modes;
using Core.UI.WorldSpace;
using Core.UI.WorldSpace.Modules;
using Core.UI.WorldSpace.Validation;
using UnityEngine;

namespace GGT.Recovery.Menus {
    // PlacementValidation_BoundsSelect (bounds picking in the build menu). Translated from objdis of the type.
    public static class R8PlaceValBounds {
        const string BS = "Core.UI.WorldSpace.Validation.PlacementValidation_BoundsSelect";

        [Restores(BS, "get_UpdateZoneCells")]
        public static bool BS_get_UpdateZoneCells(PlacementValidation_BoundsSelect self) => false;

        [Restores(BS, "get_ShowZoneContainer")]
        public static bool BS_get_ShowZoneContainer(PlacementValidation_BoundsSelect self) => false;

        [Restores(BS, "Set")]
        public static bool BS_Set(PlacementValidation_BoundsSelect self, ActorRaycastTargets a_targets) {
            if (a_targets.m_activeTargets.Count == 0 && a_targets.m_potentialTargets.Count == 0) {
                self.ClearTarget(true);
                return true;
            }
            bool targetChanged = self.TrySetTarget(a_targets);
            // inlined TrySetPotential
            bool potentialChanged;
            if (a_targets.ShowHighlights) {
                if (self.m_potentialTargets.SetEquals(a_targets.m_potentialTargets)) {
                    potentialChanged = false;
                } else {
                    self.m_potentialTargets.Clear();
                    ListExtensions.AddAll(self.m_potentialTargets, a_targets.m_potentialTargets);
                    potentialChanged = true;
                }
            } else {
                int count = self.m_potentialTargets.Count;
                self.m_potentialTargets.Clear();
                potentialChanged = count > 0;
            }
            if (potentialChanged) {
                self.m_potentialTargetsDirty = true;
            } else if (!targetChanged) {
                return false;
            }
            self.OnSet();
            return true;
        }

        [Restores(BS, "TrySetTarget")]
        public static bool BS_TrySetTarget(PlacementValidation_BoundsSelect self, ActorRaycastTargets a_targets) {
            string boundsId = string.Empty;
            VisualSpiceBind.SpiceBindMapping mapping = (VisualSpiceBind.SpiceBindMapping)0;
            if (a_targets.m_activeTargetIndex >= 0 && a_targets.m_activeTargetIndex < a_targets.m_activeTargets.Count) {
                int target = a_targets.m_activeTargets[a_targets.m_activeTargetIndex];
                if (target == a_targets.m_raycastTarget) {
                    boundsId = a_targets.m_raycastTargetName;
                    mapping = a_targets.m_raycastMapping;
                }
                if (self.m_actorId == target && self.m_boundsId == boundsId && self.m_mapping == mapping) return false;
                self.m_isActiveSelection = false;
                self.m_actorId = target;
                self.m_boundsId = boundsId;
                self.m_mapping = mapping;
                return true;
            }
            if (self.m_actorId > 0 && a_targets.m_activeTargets.Count <= 0) {
                self.m_actorId = -1;
                self.m_boundsId = "";
                self.m_mapping = (VisualSpiceBind.SpiceBindMapping)0;
                self.m_isActiveSelection = false;
                return true;
            }
            return false;
        }

        [Restores(BS, "TrySetPotential")]
        public static bool BS_TrySetPotential(PlacementValidation_BoundsSelect self, ActorRaycastTargets a_targets) {
            if (a_targets.ShowHighlights) {
                if (self.m_potentialTargets.SetEquals(a_targets.m_potentialTargets)) return false;
                self.m_potentialTargets.Clear();
                ListExtensions.AddAll(self.m_potentialTargets, a_targets.m_potentialTargets);
            } else {
                int count = self.m_potentialTargets.Count;
                self.m_potentialTargets.Clear();
                if (count <= 0) return false;
            }
            self.m_potentialTargetsDirty = true;
            return true;
        }

        [Restores(BS, "ToggleActiveSelection")]
        public static void BS_ToggleActiveSelection(PlacementValidation_BoundsSelect self, bool a_isActive) {
            self.m_isActiveSelection = a_isActive;
            self.SetBounds();
        }

        [Restores(BS, "ClearTargetInternal")]
        public static void BS_ClearTargetInternal(PlacementValidation_BoundsSelect self) {
            self.ClearTarget(true);
        }

        [Restores(BS, "ClearTarget")]
        public static bool BS_ClearTarget(PlacementValidation_BoundsSelect self, bool a_clearPotential) {
            bool changed = false;
            if (self.m_actorId != -1) {
                self.m_actorId = -1;
                self.m_boundsId = "";
                self.m_isActiveSelection = false;
                changed = true;
            }
            if (a_clearPotential && self.m_potentialTargets.Count > 0) {
                self.m_potentialTargetsDirty = true;
                self.m_potentialTargets.Clear();
                self.OnSet();
                return true;
            }
            if (!changed) return false;
            self.OnSet();
            return true;
        }

        [Restores(BS, "OnSetInternal")]
        public static void BS_OnSetInternal(PlacementValidation_BoundsSelect self) {
            self.SetBounds();
        }

        [Restores(BS, "SetBounds")]
        public static void BS_SetBounds(PlacementValidation_BoundsSelect self) {
            PlacementVisual parent = self.Parent;
            Type type = typeof(BoundsVisualisationModule);
            parent.TryGetModule(type, out PlacementVisualModuleBase module);
            BoundsVisualisationModule bounds = module as BoundsVisualisationModule;
            if ((object)bounds == null) return;
            bounds.ClearAllBounds();
            if (!self.m_isActiveSelection && self.m_potentialTargetsDirty)
                bounds.ShowBounds(self.m_potentialTargets, BoundsVisualisationModule.EBoundsTintMode.POTENTIAL, self.m_actorId, self.m_boundsId);
            if (self.m_actorId > 0)
                bounds.ShowBounds(self.m_actorId, self.m_boundsId,
                    self.m_isActiveSelection ? BoundsVisualisationModule.EBoundsTintMode.ACTIVE : BoundsVisualisationModule.EBoundsTintMode.SELECTED);
        }

        [Restores(BS, ".ctor")]
        public static void BS_Ctor(PlacementValidation_BoundsSelect self) {
            self.m_potentialTargets = new HashSet<int>();
        }
    }
}
