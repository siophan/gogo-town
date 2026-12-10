using System;
using System.Collections.Generic;
using Core.Actors;
using Core.Grids;
using Core.Input.Wrapper;
using Core.Level;
using Core.Managers;
using Core.Visuals;
using Core.Visuals.Types;
using UnityEngine;

namespace GGT.Recovery.States {
    // VisualManager (fans level changes / visibility ticks / destroys out to its VisualSubModules),
    // the VisualSubModule base and ActorVisibilitySubModule.
    public static class RestoredVisuals {
        // ---- VisualManager ----
        [Restores("Core.Visuals.VisualManager", ".cctor")]
        public static void VisualManager_Cctor() {
            VisualManager.m_defaultLayer = 0;
            VisualManager.m_edgeHighlightLayer = 8;
        }

        [Restores("Core.Visuals.VisualManager", "get_NullAnimAvatarMask")]
        public static AvatarMask get_NullAnimAvatarMask(VisualManager self) => self.m_nullAnimAvatarMask;

        [Restores("Core.Visuals.VisualManager", "get_DefaultLayer")]
        public static int get_DefaultLayer() => VisualManager.m_defaultLayer;

        [Restores("Core.Visuals.VisualManager", "get_EdgeHighlightLayer")]
        public static int get_EdgeHighlightLayer() => VisualManager.m_edgeHighlightLayer;

        [Restores("Core.Visuals.VisualManager", "InitInternal")]
        public static void InitInternal(VisualManager self) {
            self.__base_InitInternal();
            self.m_nullAnimAvatarMask = new AvatarMask();
        }

        [Restores("Core.Visuals.VisualManager", "OnGameStart")]
        public static void OnGameStart(VisualManager self, bool a_isNewGame) {
            self.__base_OnGameStart(a_isNewGame);
            GridManager.Instance.OnLevelChanged.AddListener(new Action<ELocalPlayerId, LevelData.Level>(self.OnLevelChanged));
        }

        [Restores("Core.Visuals.VisualManager", "OnGamePreStart")]
        public static void OnGamePreStart(VisualManager self, bool a_isNewGame) {
            self.__base_OnGamePreStart(a_isNewGame);
            ActorManager.Instance.OnActorDestroying.AddListener(new Action<int>(self.EVENT_OnActorDestroyed));
        }

        [Restores("Core.Visuals.VisualManager", "OnGameExitInternal")]
        public static void OnGameExitInternal(VisualManager self) {
            GridManager.Instance.OnLevelChanged.RemoveListener(new Action<ELocalPlayerId, LevelData.Level>(self.OnLevelChanged));
            ActorManager.Instance.OnActorDestroying.RemoveListener(new Action<int>(self.EVENT_OnActorDestroyed));
            self.m_playerLevelChanges.Clear();
        }

        [Restores("Core.Visuals.VisualManager", "OnLevelChanged")]
        public static void OnLevelChanged(VisualManager self, ELocalPlayerId a_playerId, LevelData.Level a_level) =>
            self.m_playerLevelChanges.Add(a_playerId);

        [Restores("Core.Visuals.VisualManager", "TryProcessLevelChanges")]
        public static void TryProcessLevelChanges(VisualManager self) {
            var changes = self.m_playerLevelChanges;
            if (changes.Count == 0) return;
            foreach (var playerId in changes)
                foreach (var module in self.m_modules)
                    if (module is VisualSubModule sub) sub.OnLevelChangedInternal(playerId);
            changes.Clear();
        }

        [Restores("Core.Visuals.VisualManager", "EVENT_OnActorDestroyed")]
        public static void EVENT_OnActorDestroyed(VisualManager self, int a_obj) {
            foreach (var module in self.m_modules)
                if (module is VisualSubModule sub) sub.OnActorDestroyed(a_obj);
        }

        [Restores("Core.Visuals.VisualManager", "OnVisualSystemTick")]
        public static void OnVisualSystemTick(VisualManager self, List<int> a_visibleActors, List<int> a_createdVisibleActors, List<int> a_hiddenActors) {
            foreach (var module in self.m_modules)
                if (module is VisualSubModule sub) sub.OnVisualSystemTick(a_visibleActors, a_createdVisibleActors, a_hiddenActors);
        }

        [Restores("Core.Visuals.VisualManager", "TryTick")]
        public static void TryTick(VisualManager self, int a_actorId) {
            if (!self.TryGetModule<ActorVisuals>(out var visuals)) return;
            if (!visuals.TryGetVisualForActor(a_actorId, out ActorVisual visual)) return;
            visual.SyncTransformWithMode(visual.m_transformUpdateMode);
        }

        [Restores("Core.Visuals.VisualManager", "DoLateUpdate")]
        public static void DoLateUpdate(VisualManager self, float a_deltaTime) {
            self.__base_DoLateUpdate(a_deltaTime);
            ActorVisibility.RecalculateActiveActors(false);
            self.TryProcessLevelChanges();
        }

        // ---- VisualSubModule ----
        [Restores("Core.Visuals.VisualSubModule", "OnLevelChanged")]
        public static void SubModule_OnLevelChanged(VisualSubModule self, ELocalPlayerId a_playerId) =>
            self.OnLevelChangedInternal(a_playerId);

        // ---- ActorVisibilitySubModule ----
        [Restores("Core.Visuals.ActorVisibilitySubModule", "OnGamePreStart")]
        public static void Visibility_OnGamePreStart(ActorVisibilitySubModule self, bool a_isNewGame) =>
            ActorVisibility.OnGamePreStart();

        [Restores("Core.Visuals.ActorVisibilitySubModule", "OnGameExitInternal")]
        public static void Visibility_OnGameExitInternal(ActorVisibilitySubModule self) =>
            ActorVisibility.OnGameExit();

        [Restores("Core.Visuals.ActorVisibilitySubModule", "OnLevelChangedInternal")]
        public static void Visibility_OnLevelChangedInternal(ActorVisibilitySubModule self, ELocalPlayerId a_playerId) =>
            ActorVisibility.OnLevelChanged();

        [Restores("Core.Visuals.ActorVisibilitySubModule", "OnActorDestroyed")]
        public static void Visibility_OnActorDestroyed(ActorVisibilitySubModule self, int a_actorId) {
            ActorVisibility.__f_s_visibleSet().Remove(a_actorId);
            ActorVisibility.__f_s_pendingVisibleActors().Remove(a_actorId);
            ActorVisibility.__f_s_dirtyActors().Remove(a_actorId);
            ActorVisibility.__f_s_pendingHideActors().Remove(a_actorId);
            ActorVisibility.__f_s_preloadReconcileActors().Remove(a_actorId);
        }
    }
}
