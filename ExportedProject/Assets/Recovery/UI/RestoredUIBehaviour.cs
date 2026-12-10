using System.Collections.Generic;
using Core.Cameras;
using Core.Grids;
using Core.Input.Wrapper;
using Core.Managers.Common;
using Core.Player;
using Core.UI;
using Core.Visuals;
using Core.Actors.Modules;
using UnityEngine;
using UIB = Core.UI.UIBehaviour;
using TState = Core.UI.UIBehaviour.ETransitioningState;

namespace GGT.Recovery.UI {
    // Core.UI.UIBehaviour, translated from native IL2CPP code
    // (Recovery/isil-annotated/UIBehaviour.txt; vtable offsets = 0x138 + 16*slot).
    // Virtual calls in the native code are callvirt here, so subclass overrides still dispatch.
    public static class RestoredUIBehaviour {
        // --- state queries -------------------------------------------------------------
        [Restores("Core.UI.UIBehaviour", "get_Active")]
        public static bool get_Active(UIB self) => self.m_active == TState.True;

        [Restores("Core.UI.UIBehaviour", "get_IsTransitioning")]
        public static bool get_IsTransitioning(UIB self) => self.m_active == TState.FalseToTrue || self.m_active == TState.TrueToFalse;

        [Restores("Core.UI.UIBehaviour", "get_IsActiveOrTransitioningIn")]
        public static bool get_IsActiveOrTransitioningIn(UIB self) => self.m_active == TState.FalseToTrue || self.m_active == TState.True;

        [Restores("Core.UI.UIBehaviour", "get_IsActiveOrTransitioning")]
        public static bool get_IsActiveOrTransitioning(UIB self) => self.m_active == TState.FalseToTrue || self.m_active == TState.TrueToFalse || self.m_active == TState.True;

        [Restores("Core.UI.UIBehaviour", "get_EventRegistration")]
        public static bool get_EventRegistration(UIB self) => self.m_eventRegistration;

        [Restores("Core.UI.UIBehaviour", "get_Parent")]
        public static UIMenuController get_Parent(UIB self) => self.m_parent;

        // --- ownership -----------------------------------------------------------------
        [Restores("Core.UI.UIBehaviour", "UnityEngine.EventSystems.IPlayerOwnedUIBehaviour.get_PlayerId")]
        public static int get_PlayerId(UIB self) => self.OwnerActorId;

        [Restores("Core.UI.UIBehaviour", "get_OwnerActorId")]
        public static int get_OwnerActorId(UIB self) {
            var player = self.OwnerPlayer;
            if (player) player = self.OwnerPlayer;
            else player = PlayerManager.__bf_LocalPrimaryPlayerWrapper(PlayerManager.Instance);
            return PlayerWrapperBase.__bf_ActorId(player);
        }

        [Restores("Core.UI.UIBehaviour", "get_OwnerPlayerId")]
        public static ELocalPlayerId get_OwnerPlayerId(UIB self) => self.m_parent ? self.m_parent.OwnerPlayerId : (ELocalPlayerId)0;

        [Restores("Core.UI.UIBehaviour", "get_OwnerPlayer")]
        public static PlayerWrapper_Local get_OwnerPlayer(UIB self) =>
            self.m_parent ? self.m_parent.OwnerPlayer : PlayerManager.__bf_LocalPrimaryPlayerWrapper(PlayerManager.Instance);

        [Restores("Core.UI.UIBehaviour", "get_Stack")]
        public static UIStack get_Stack(UIB self) => self.m_parent.Stack;

        [Restores("Core.UI.UIBehaviour", "get_RectTransform")]
        public static RectTransform get_RectTransform(UIB self) {
            if (!self.m_rectTransform) self.m_rectTransform = (RectTransform)self.transform;
            return self.m_rectTransform;
        }

        // --- Unity / pool lifecycle wrappers -------------------------------------------
        [Restores("Core.UI.UIBehaviour", "OnEnable")]
        public static void OnEnable(UIB self) => self.OnEnableInternal();

        [Restores("Core.UI.UIBehaviour", "OnDisable")]
        public static void OnDisable(UIB self) => self.OnDisableInternal();

        [Restores("Core.UI.UIBehaviour", "OnTakenFromPool")]
        public static void OnTakenFromPool(UIB self) => self.OnTakenFromPoolInternal();

        [Restores("Core.UI.UIBehaviour", "OnReturnToPool")]
        public static void OnReturnToPool(UIB self) => self.OnReturnToPoolInternal();

        [Restores("Core.UI.UIBehaviour", "OnDestroy")]
        public static void OnDestroy(UIB self) {
            self.m_isDestroyed = true;
            if (self.m_active == TState.True && !GameManager.__bf_IsQuitting()) {
                self.DeregisterEvents();
                self.OnDeactivateInternal(false);
            }
            self.DisposeInternal();
        }

        [Restores("Core.UI.UIBehaviour", "Dispose")]
        public static void Dispose(UIB self) {
            if (self.m_active == TState.True && !GameManager.__bf_IsQuitting()) {
                self.DeregisterEvents();
                self.OnDeactivateInternal(false);
            }
            self.DisposeInternal();
        }

        [Restores("Core.UI.UIBehaviour", "Core.Pooling.IPoolItem.get_Owner")]
        public static Core.Pooling.IPrefabPool get_Owner(UIB self) => UIB.__bf_Core_Pooling_IPoolItem_Owner(self);

        [Restores("Core.UI.UIBehaviour", "Core.Pooling.IPoolItem.set_Owner")]
        public static void set_Owner(UIB self, Core.Pooling.IPrefabPool value) => UIB.__bf_Core_Pooling_IPoolItem_Owner(self) = value;

        // --- menu hierarchy ------------------------------------------------------------
        [Restores("Core.UI.UIBehaviour", "Create")]
        public static void Create(UIB self, UIMenuController parent) { self.m_parent = parent; self.CreateInternal(); }

        [Restores("Core.UI.UIBehaviour", "ClearParent")]
        public static void ClearParent(UIB self) { self.ClearingParentInternal(); self.m_parent = null; }

        [Restores("Core.UI.UIBehaviour", "OnOpenMenu")]
        public static void OnOpenMenu(UIB self) => self.OnOpenMenuInternal();

        [Restores("Core.UI.UIBehaviour", "OnCloseMenu")]
        public static void OnCloseMenu(UIB self) => self.OnCloseMenuInternal();

        [Restores("Core.UI.UIBehaviour", "OnGameExit")]
        public static void OnGameExit(UIB self) => self.OnGameExitInternal();

        // --- activation state machine --------------------------------------------------
        [Restores("Core.UI.UIBehaviour", "Activate")]
        public static void Activate(UIB self, bool saveDesiredState) {
            if (self.m_active == TState.True || self.m_active == TState.FalseToTrue) { self.AlreadyActive(saveDesiredState); return; }
            self.m_active = TState.FalseToTrue;
            self.OnActivateInternal(saveDesiredState);
            self.OnActivateAction();
        }

        [Restores("Core.UI.UIBehaviour", "AlreadyActive")]
        public static void AlreadyActive(UIB self, bool saveDesiredState) => RegisterEvents(self);

        [Restores("Core.UI.UIBehaviour", "OnActivateAction")]
        public static void OnActivateAction(UIB self) => self.OnActivateComplete();

        [Restores("Core.UI.UIBehaviour", "OnActivateComplete")]
        public static void OnActivateComplete(UIB self) {
            self.m_active = TState.True;
            if (!self.m_eventRegistration) { self.m_eventRegistration = true; self.RegisterEventsInternal(); }
        }

        [Restores("Core.UI.UIBehaviour", "Deactivate")]
        public static void Deactivate(UIB self, bool saveDesiredState) {
            if (self.m_active == TState.False || self.m_active == TState.TrueToFalse) { self.AlreadyDisabled(saveDesiredState); return; }
            self.m_active = TState.TrueToFalse;
            self.DeregisterEvents();
            self.OnDeactivateInternal(saveDesiredState);
            self.OnDeactivateAction();
        }

        [Restores("Core.UI.UIBehaviour", "AlreadyDisabled")]
        public static void AlreadyDisabled(UIB self, bool saveDesiredState) => self.DeregisterEvents();

        [Restores("Core.UI.UIBehaviour", "OnDeactivateAction")]
        public static void OnDeactivateAction(UIB self) => self.m_active = TState.False;

        [Restores("Core.UI.UIBehaviour", "OnDeactivateComplete")]
        public static void OnDeactivateComplete(UIB self) => self.m_active = TState.False;

        [Restores("Core.UI.UIBehaviour", "ActivateThisAndChildren")]
        public static void ActivateThisAndChildren(UIB self) {
            self.Activate(true);
            var list = new List<UIB>();
            self.gameObject.GetComponentsInChildren(true, list);
            foreach (var child in list) { if (child == self) continue; child.Activate(true); }
        }

        [Restores("Core.UI.UIBehaviour", "DeactivateThisAndChildren")]
        public static void DeactivateThisAndChildren(UIB self) {
            self.Deactivate(true);
            var list = new List<UIB>();
            self.gameObject.GetComponentsInChildren(true, list);
            foreach (var child in list) { if (child == self) continue; child.Deactivate(true); }
        }

        // --- event registration --------------------------------------------------------
        [Restores("Core.UI.UIBehaviour", "RegisterEvents")]
        public static void RegisterEvents(UIB self) {
            if (self.m_eventRegistration) return;
            self.m_eventRegistration = true;
            self.RegisterEventsInternal();
        }

        [Restores("Core.UI.UIBehaviour", "DeregisterEvents")]
        public static void DeregisterEvents(UIB self) {
            if (!self.m_eventRegistration) return;
            self.m_eventRegistration = false;
            if (!GameManager.__bf_IsQuitting()) self.DeregisterEventsInternal();
        }

        // --- per-frame -----------------------------------------------------------------
        [Restores("Core.UI.UIBehaviour", "DoUpdate")]
        public static void DoUpdate(UIB self, float deltaTime) => self.DoUpdateInternal(deltaTime);

        [Restores("Core.UI.UIBehaviour", "DoLateUpdate")]
        public static void DoLateUpdate(UIB self, float deltaTime) => self.DoLateUpdateInternal(deltaTime);

        // --- world/screen helpers ------------------------------------------------------
        [Restores("Core.UI.UIBehaviour", "GetPlayerCamera")]
        public static PlayerCamera GetPlayerCamera(UIB self) {
            var players = PlayerManager.Instance;
            var id = self.OwnerPlayerId;
            if (players.m_localPlayers.TryGetValue(id, out var wrapper)) return wrapper.m_cameraModule;
            return CameraManager.__bf_PrimaryCamera(CameraManager.Instance);
        }

        [Restores("Core.UI.UIBehaviour", "TryGetVisualToScreenPoint")]
        public static bool TryGetVisualToScreenPoint(UIB self, Vector3 worldPosition, out Vector2 position) {
            var camera = self.GetPlayerCamera().Camera;
            var screen = camera.WorldToScreenPoint(worldPosition, Camera.MonoOrStereoscopicEye.Mono);
            position = new Vector2(screen.x, screen.y);
            return screen.z >= 0f;
        }

        [Restores("Core.UI.UIBehaviour", "TryGetWorldToScreenPoint")]
        public static bool TryGetWorldToScreenPoint(UIB self, Vector3 worldPosition, out Vector2 position) {
            var grid = GridManager.Instance[self.OwnerPlayerId];
            var unityWorld = GridHelper.GridToUnityWorldSpace(grid, worldPosition);
            return self.TryGetVisualToScreenPoint(unityWorld, out position);
        }

        [Restores("Core.UI.UIBehaviour", "TryGetActorVisualUnityPosition")]
        public static bool TryGetActorVisualUnityPosition(UIB self, int actorId, bool fallbackToGridPosition, out Vector3 pos) {
            if (VisualManager.Instance.TryGetModule<ActorVisuals>(out var visuals)) {
                if (visuals.TryGetVisualForActor(actorId, out var visual)) { pos = visual.m_transformCache.position; return true; }
                if (!fallbackToGridPosition) { pos = Vector3.zero; return false; }
            }
            if (PositionModule.Component.Components.TryGet(actorId, out var component)) { pos = component.UnityWorldPosition; return true; }
            pos = Vector3.zero;
            return false;
        }
    }
}
