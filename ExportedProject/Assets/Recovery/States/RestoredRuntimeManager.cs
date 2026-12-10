using Core.Grids;
using Core.Input.Wrapper;
using Core.Level;
using Core.Localization;
using Core.Managers;
using Core.Managers.Common;
using Core.Networking;
using Core.Saving;
using Core.UI;
using Core.UI.Menus.OverlayFX;
using Core.UI.PlayerModules;
using UnityEngine;

namespace GGT.Recovery.States {
    // Native RuntimeManager lifecycle plus the small getters GameState_Run_In needs on its critical path.
    public static class RestoredRuntimeManager {
        // base.InitInternal() (binds the singleton) then registers every child manager as a module,
        // so MonoManager.Init initialises ActorManager/GridManager/SimManager/GameDataManager/... in turn.
        [Restores("Core.Managers.Common.RuntimeManager", "InitInternal")]
        public static void InitInternal(RuntimeManager self) {
            self.__base_InitInternal();
            var container = self.m_managerContainer;
            for (int i = 0; i < container.childCount; i++) {
                var manager = container.GetChild(i).GetComponent<MonoManager>();
                if (manager == null || manager == self) continue;
                BindIfUnbound(manager);
                self.AddModule(manager);
            }
        }

        // Safety net: several child managers still have stub InitInternal overrides that never reach
        // SingletonManager<T>.InitInternal, so bind their singleton here when nothing has bound it yet.
        static void BindIfUnbound(MonoManager manager) {
            for (var t = manager.GetType(); t != null; t = t.BaseType) {
                if (!t.IsGenericType || t.GetGenericTypeDefinition() != typeof(SingletonManager<>)) continue;
                var field = t.GetField("s_instance", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
                if (field != null && field.GetValue(null) == null) GGT.Recovery.BootManagers.BindSingleton(manager);
                return;
            }
        }

        [Restores("Core.Managers.Common.RuntimeManager", "OnGamePreStart")]
        public static void OnGamePreStart(RuntimeManager self, bool a_isNewGame) {
            self.__base_OnGamePreStart(a_isNewGame);
            if (NetworkState.IsHostMachine) {
                var profile = SingletonManager<LoadSaveManager>.Instance.ActiveTownProfile;
                self.m_townName = profile == null ? "Go-Go Town!" : profile.DisplayName;
            }
            RuntimeManager.__bf_LoadingWorld(self) = null;
            RuntimeManager.__bf_RuntimeState(self) = (RuntimeManager.ERuntimeState)1;
        }

        [Restores("Core.Managers.Common.RuntimeManager", "SetRuntimeStateReady")]
        public static void SetRuntimeStateReady(RuntimeManager self) {
            RuntimeManager.__bf_RuntimeState(self) = (RuntimeManager.ERuntimeState)2;
            self.OnRuntimeStateReady?.Invoke();
        }

        [Restores("Core.Managers.Common.RuntimeManager", "get_IsReady")]
        public static bool get_IsReady(RuntimeManager self) => (int)RuntimeManager.__bf_RuntimeState(self) == 2;

        [Restores("Core.Managers.Common.RuntimeManager", "get_IsReadyOrPreload")]
        public static bool get_IsReadyOrPreload(RuntimeManager self) {
            var s = (int)RuntimeManager.__bf_RuntimeState(self);
            return s == 2 || s == 1;
        }

        [Restores("Core.Managers.Common.RuntimeManager", "get_TownName")]
        public static string get_TownName(RuntimeManager self) {
            if (self.m_townName == null) self.m_townName = RuntimeManager.s_townNameDefault;
            return self.m_townName;
        }

        [Restores("Core.Managers.Common.RuntimeManager", "set_TownName")]
        public static void set_TownName(RuntimeManager self, string value) => self.m_townName = value;

        [Restores("Core.Managers.Common.RuntimeManager", "get_LocalizedTownName")]
        public static LocalizedString get_LocalizedTownName(RuntimeManager self) {
            var s = new LocalizedString("Common/Value");
            s.SetParameter("VALUE", self.TownName);
            return s;
        }

        // NetworkState.CurrentState: 0 offline, 1 online host, 2 online client.
        [Restores("Core.Networking.NetworkState", "get_IsHostMachine")]
        public static bool get_IsHostMachine() => (int)NetworkState.CurrentState != 2;

        [Restores("Core.Networking.NetworkState", "get_IsOnlineCoop")]
        public static bool get_IsOnlineCoop() => (uint)NetworkState.CurrentState > 0;

        [Restores("Core.Networking.NetworkState", "get_IsOnlineCoopHost")]
        public static bool get_IsOnlineCoopHost() => (int)NetworkState.CurrentState == 1;

        [Restores("Core.Networking.NetworkState", "get_IsOnlineCoopClient")]
        public static bool get_IsOnlineCoopClient() => (int)NetworkState.CurrentState == 2;

        [Restores("Core.UI.UIManager", "ShowCurtain")]
        public static void ShowCurtain(UIManager self, float duration) {
            var curtain = self.m_curtain;
            DG.Tweening.ShortcutExtensions.DOKill(curtain, false);
            if (duration <= 0f) {
                FinishShowingCurtain(self);
                curtain.alpha = 1f;
                return;
            }
            var tween = DG.Tweening.DOTweenModuleUI.DOFade(curtain, 1f, duration);
            DG.Tweening.TweenSettingsExtensions.OnComplete(tween, () => FinishShowingCurtain(self));
        }

        [Restores("Core.UI.UIManager", "<ShowCurtain>b__94_0")]
        public static void FinishShowingCurtain(UIManager self) {
            self.m_curtain.interactable = true;
            self.m_curtain.blocksRaycasts = true;
        }

        [Restores("Core.UI.UIManager", "HideCurtain")]
        public static void HideCurtain(UIManager self, float a_time) {
            DG.Tweening.ShortcutExtensions.DOKill(self.m_curtain, false);
            if (a_time <= 0f) {
                self.m_curtain.alpha = 0f;
                self.m_curtain.interactable = false;
                self.m_curtain.blocksRaycasts = false;
            } else {
                var tween = DG.Tweening.DOTweenModuleUI.DOFade(self.m_curtain, 0f, a_time);
                DG.Tweening.TweenSettingsExtensions.OnComplete(tween,
                    () => RestoredSaveLoadFailureReturnCodex.HideCurtainComplete(self));
            }
        }

        [Restores("Core.UI.Menus.OverlayFX.UIMenu_OverlayFX", "get_Instance")]
        public static UIMenu_OverlayFX get_Instance() {
            if (UIMenu_OverlayFX.s_instance == null) UIMenu_OverlayFX.s_instance = IUIStack.OpenPrimary<UIMenu_OverlayFX>(null);
            return UIMenu_OverlayFX.s_instance;
        }

        [Restores("Core.Level.GameModeData", "get_ExpectedPrimaryLevel")]
        public static LevelData get_ExpectedPrimaryLevel() {
            var level = GameModeData.Instance.__f_m_primaryLevelData(Core.States.GameState_Run_In.GetActiveGameMode());
            if (level == null) throw new System.Exception("Null Primary Level");
            return level;
        }

        [Restores("Core.Grids.GridManager", "HasActiveLevel")]
        public static bool HasActiveLevel(GridManager self, ELocalPlayerId a_player) => self.m_activeLevels.ContainsKey(a_player);

        // Global vars are looked up once by type from the single loaded asset of that type, then cached.
        [Restores("Core.Data.GlobalVariableManager", "TryGet")]
        public static bool GlobalVars_TryGet<T>(out T a_vars) where T : Core.Data.GlobalVars {
            ref var cache = ref Core.Data.GlobalVariableManager.__f_m_globalVarList();
            cache ??= new System.Collections.Generic.Dictionary<System.Type, Core.Data.GlobalVars>();
            if (cache.TryGetValue(typeof(T), out var cached) && cached is T hit) { a_vars = hit; return true; }
            var assets = SingletonManager<Core.Assets.AssetManager>.Instance.GetAssetsOfType<T>();
            if (assets == null || assets.Count != 1) {
                Core.Debugging.Log.Error(string.Format("Unable to find global var type {0}", typeof(T)), null, null);
                a_vars = null;
                return false;
            }
            a_vars = assets[0];
            cache[typeof(T)] = a_vars;
            return true;
        }

        [Restores("Core.Data.GlobalVariableManager", "Get")]
        public static T GlobalVars_Get<T>() where T : Core.Data.GlobalVars {
            if (GlobalVars_TryGet<T>(out var vars)) return vars;
            throw new System.Exception(string.Format("Unable to find global var of type {0}", typeof(T)));
        }

        [Restores("Core.Visuals.VisualManager", ".ctor")]
        public static void VisualManager_Ctor(Core.Visuals.VisualManager self) =>
            self.m_playerLevelChanges = new System.Collections.Generic.HashSet<ELocalPlayerId>();

        [Restores("Core.Grids.GridManager", "SetActiveLevel")]
        public static void SetActiveLevel(GridManager self, ELocalPlayerId a_playerId, Core.Level.LevelData.Level a_level) {
            if (!self.m_grids.TryGetValue(a_level, out var grid)) return;
            if (self.m_activeLevels.TryGetValue(a_playerId, out var current) && current.LevelIndex == a_level.LevelIndex
                && self.m_activeGrids.TryGetValue(a_playerId, out var currentGrid) && ReferenceEquals(currentGrid, grid)) return;
            self.m_activeLevels[a_playerId] = a_level;
            self.m_activeGrids[a_playerId] = grid;
            var levelData = SingletonManager<Core.Assets.AssetManager>.Instance.GetLevelSOByLevelIndex(a_level.LevelIndex, null);
            if (levelData == null) return;
            self.m_canEditLevel[a_playerId] = levelData.m_canEdit;
            if (SingletonManager<Core.Player.PlayerManager>.Instance.m_localPlayers.TryGetValue(a_playerId, out var local))
                local.m_enviroModule.SetEnviro(levelData.m_enviro);
            self.OnLevelChanged.Invoke(a_playerId, a_level);
        }
    }
}
