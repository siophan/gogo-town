using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Dockable;
using Core.Actors.Modules;
using Core.Actors.Types;
using Core.Colours;
using Core.Managers;
using Core.UI.Inventory;
using Core.UI.Inventory.Modes;
using Core.Utils;
using UnityEngine;

namespace GGT.Recovery.Menus {
    // ActorRaycastTargets (ISIL ActorRaycastTargets.txt): target picking helper of the action inventory modes.
    // Fields: +0x10 m_targetPosition, +0x1C m_cameraPosition, +0x28 m_activeTargetIndex, +0x30 m_activeTargets,
    // +0x38 m_raycastTarget, +0x40 m_raycastTargetName, +0x48 m_raycastMapping, +0x50 m_potentialTargets,
    // +0x58 m_cameraTransform, +0x60 Inventory, +0x68 ValidationFunction, +0x70 SortFunction, +0x78 Level,
    // +0x7C ShowHighlights, +0x80 OnActiveTargetsChanged, +0x88 OnPotentialTargetsChanged.
    // Virtual slots: 4 RefreshTarget, 5 RefreshPotentialTargets (both abstract).
    public static class R7InvARaycast {
        const string RT = "Core.UI.Inventory.Modes.ActorRaycastTargets";

        // Inlined |a - b| > 0.01f per component (0x184807D90 = 0.01f).
        static bool Moved(Vector3 a_old, Vector3 a_new) {
            return Mathf.Abs(a_old.x - a_new.x) > 0.01f
                || Mathf.Abs(a_old.y - a_new.y) > 0.01f
                || Mathf.Abs(a_old.z - a_new.z) > 0.01f;
        }

        [Restores(RT, "get_CanCycleTargets")]
        public static bool get_CanCycleTargets(ActorRaycastTargets self) => self.m_activeTargets.Count > 1;

        [Restores(RT, "get_HasTarget")]
        public static bool get_HasTarget(ActorRaycastTargets self) => self.m_activeTargets.Count > 0;

        [Restores(RT, "get_NoTargets")]
        public static bool get_NoTargets(ActorRaycastTargets self) {
            if (self.m_activeTargets.Count != 0) return false;
            return self.m_potentialTargets.Count == 0;
        }

        [Restores(RT, "get_RaycastMapping")]
        public static VisualSpiceBind.SpiceBindMapping get_RaycastMapping(ActorRaycastTargets self) => self.m_raycastMapping;

        [Restores(RT, "Init")]
        public static void Init(ActorRaycastTargets self, Func<int, bool> a_validationFunction, Comparison<int> a_sortFunction) {
            self.ValidationFunction = a_validationFunction;
            self.SortFunction = a_sortFunction;
        }

        [Restores(RT, "Clear")]
        public static void Clear(ActorRaycastTargets self) {
            self.m_potentialTargets.Clear();
            self.m_activeTargetIndex = -1;
            self.m_activeTargets.Clear();
            self.m_targetPosition = Vector3.zero;
            self.m_cameraPosition = Vector3.zero;
        }

        [Restores(RT, "Activate")]
        public static void Activate(ActorRaycastTargets self, UIV_Inventory a_inventory, bool a_showHighlights) {
            self.Inventory = a_inventory;
            self.ShowHighlights = a_showHighlights;
            self.m_cameraTransform = self.Inventory.OwnerPlayer.m_cameraModule.Camera.transform;
            PositionModule.Component positionC = PositionModule.Component.Components.Get(self.Inventory.OwnerActorId);
            self.Level = PositionModule.Component.LevelPosition.__f_m_level(ref PositionModule.Component.__f_m_levelPosition(ref positionC));
        }

        [Restores(RT, "SetRaycastTarget")]
        public static bool SetRaycastTarget(ActorRaycastTargets self, int a_targetId, string a_raycastTargetName) {
            if (self.m_raycastTarget == a_targetId && self.m_raycastTargetName == a_raycastTargetName) return false;
            self.m_raycastTarget = a_targetId;
            self.m_raycastTargetName = a_raycastTargetName;
            if (self.m_raycastTarget > 0)
                self.m_raycastMapping = CustomisationHelper.GetMapping(self.m_raycastTarget, self.m_raycastTargetName);
            return true;
        }

        [Restores(RT, "GetActiveTarget")]
        public static bool GetActiveTarget(ActorRaycastTargets self, out int a_targetId, out string a_raycastName, out VisualSpiceBind.SpiceBindMapping a_raycastMapping) {
            a_targetId = -1;
            a_raycastName = string.Empty;
            a_raycastMapping = VisualSpiceBind.SpiceBindMapping.NONE;
            if (self.m_activeTargetIndex < 0 || self.m_activeTargetIndex >= self.m_activeTargets.Count) return false;
            a_targetId = self.m_activeTargets[self.m_activeTargetIndex];
            if (a_targetId == self.m_raycastTarget) {
                a_raycastName = self.m_raycastTargetName;
                a_raycastMapping = self.m_raycastMapping;
            }
            return true;
        }

        [Restores(RT, "OnPositionChanged")]
        public static bool OnPositionChanged(ActorRaycastTargets self, Vector3 a_cursorWorldPosition) {
            self.m_cameraPosition = self.m_cameraTransform.position;
            bool potentialChanged;
            if (!self.RefreshPotentialTargets()) {
                potentialChanged = false;
            } else {
                self.OnPotentialTargetsChanged?.Invoke();
                potentialChanged = true;
            }
            Vector3 previous = self.m_targetPosition;
            self.m_targetPosition = a_cursorWorldPosition;
            bool targetChanged;
            if (!Moved(previous, a_cursorWorldPosition) || !self.RefreshTarget()) {
                targetChanged = false;
            } else {
                self.m_activeTargetIndex = self.m_activeTargets.Count != 0 ? 0 : -1;
                self.OnActiveTargetsChanged?.Invoke();
                targetChanged = true;
            }
            return targetChanged | potentialChanged;
        }

        [Restores(RT, "OnTargetPositionChanged")]
        public static bool OnTargetPositionChanged(ActorRaycastTargets self, Vector3 a_targetPosition) {
            Vector3 previous = self.m_targetPosition;
            self.m_targetPosition = a_targetPosition;
            if (!Moved(previous, a_targetPosition) || !self.RefreshTarget()) return false;
            self.m_activeTargetIndex = self.m_activeTargets.Count != 0 ? 0 : -1;
            self.OnActiveTargetsChanged?.Invoke();
            return true;
        }

        [Restores(RT, "OnCameraPositionChanged")]
        public static bool OnCameraPositionChanged(ActorRaycastTargets self, Vector3 a_cameraPosition) {
            self.m_cameraPosition = a_cameraPosition;
            if (!self.RefreshPotentialTargets()) return false;
            self.OnPotentialTargetsChanged?.Invoke();
            return true;
        }

        [Restores(RT, "TryCycleTarget")]
        public static bool TryCycleTarget(ActorRaycastTargets self) {
            if (self.m_activeTargets.Count <= 1) return false;
            self.m_activeTargetIndex = MathsHelper.Wrap(self.m_activeTargetIndex + 1, 0, self.m_activeTargets.Count - 1);
            return true;
        }

        [Restores(RT, "OnlyShowRaycastTarget")]
        public static bool OnlyShowRaycastTarget(ActorRaycastTargets self, int a_targetId) {
            ActorManager actorManager = SingletonManager<ActorManager>.Instance;
            if (actorManager.m_actors.TryGetValue(a_targetId, out Actor actor)) {
                ActorType type = Actor.__f_m_actorType(actor);
                if (type is DockableActorType) return true;
                if (type is PropActorType prop && prop.AdditivePropTag == EAdditivePropTag.Wall) return true;
            }
            return false;
        }

        [Restores(RT, ".ctor")]
        public static void Ctor(ActorRaycastTargets self) {
            self.m_activeTargets = new List<int>();
            self.m_potentialTargets = new HashSet<int>();
            self.OnActiveTargetsChanged = new Callback();
            self.OnPotentialTargetsChanged = new Callback();
        }
    }
}
