using Core.Managers;
using Core.Managers.Common;
using Core.Sim;
using Core.States;

namespace GGT.Recovery.Common {
    // The per-frame manager/module loop: GameManager.Update/LateUpdate drive every MonoManager, and
    // MonoManager.DoUpdate/DoUnscaledUpdate/DoLateUpdate drive its modules. Translated from native code
    // (Recovery/isil-annotated/GameManager.txt, native-analysis/IsilDump/.../MonoManager.txt).
    // Without it no module ticks (e.g. MouseModule never refreshes the cursor lock).
    public static class RestoredGameLoop {
        // First registered module assignable to T.
        [Restores("Core.Managers.MonoManager", "TryGetModule")]
        public static bool TryGetModule<T>(MonoManager self, out T a_module) where T : IManager {
            foreach (var module in self.m_modules) {
                if (module is T match) { a_module = match; return true; }
            }
            a_module = default;
            return false;
        }

        // Game start notifications: GameManager fans them out to every MonoManager, each MonoManager to its modules.
        [Restores("Core.Managers.MonoManager", "OnGameStart")]
        public static void OnGameStart(MonoManager self, bool a_isNewGame) {
            foreach (var module in self.m_modules) module.OnGameStart(a_isNewGame);
        }

        [Restores("Core.Managers.MonoManager", "OnGamePreStart")]
        public static void OnGamePreStart(MonoManager self, bool a_isNewGame) {
            foreach (var module in self.m_modules) module.OnGamePreStart(a_isNewGame);
        }

        [Restores("Core.Managers.Common.GameManager", "OnGameStart")]
        public static void GameOnGameStart(GameManager self, bool a_isNewGame) {
            self.__base_OnGameStart(a_isNewGame);
            foreach (var manager in self.m_managers) manager.OnGameStart(a_isNewGame);
        }

        [Restores("Core.Managers.Common.GameManager", "OnGamePreStart")]
        public static void GameOnGamePreStart(GameManager self, bool a_isNewGame) {
            self.__base_OnGamePreStart(a_isNewGame);
            foreach (var manager in self.m_managers) manager.OnGamePreStart(a_isNewGame);
        }

        [Restores("Core.Managers.MonoManager", "DoUpdate")]
        public static void DoUpdate(MonoManager self, float a_deltaTime) {
            var modules = self.m_modules;
            for (int i = 0; i < modules.Count; i++) {
                using (self.m_profileMarkersDoUpdates[i].Auto()) modules[i].DoUpdate(a_deltaTime);
            }
        }

        [Restores("Core.Managers.MonoManager", "DoUnscaledUpdate")]
        public static void DoUnscaledUpdate(MonoManager self, float a_deltaTime, float a_unscaledDeltaTime) {
            var modules = self.m_modules;
            for (int i = 0; i < modules.Count; i++) {
                using (self.m_profileMarkersDoUnscaledUpdates[i].Auto()) modules[i].DoUnscaledUpdate(a_deltaTime, a_unscaledDeltaTime);
            }
        }

        [Restores("Core.Managers.MonoManager", "DoLateUpdate")]
        public static void DoLateUpdate(MonoManager self, float a_deltaTime) {
            var modules = self.m_modules;
            for (int i = 0; i < modules.Count; i++) {
                using (self.m_profileMarkersDoLateUpdates[i].Auto()) modules[i].DoLateUpdate(a_deltaTime);
            }
        }

        [Restores("Core.Managers.Common.TimeManager", "DoUpdate")]
        public static void TimeDoUpdate(TimeManager self, float a_deltaTime) {
            float delta = UnityEngine.Time.deltaTime;
            bool prevPaused = self.m_prevPausedState;
            if (prevPaused != self.AppTime_Paused) self.RefreshTimeScale();
            TimeManager.__bf_AppTime_LastUnscaledDelta(self) = UnityEngine.Time.unscaledDeltaTime;
            TimeManager.__bf_AppTime_UnscaledSinceStart(self) = UnityEngine.Time.realtimeSinceStartup;
            if (self.AppTime_Paused) {
                TimeManager.__bf_AppTime_LastDelta(self) = 0f;
                TimeManager.__bf_AppTime_LastSmoothDelta(self) = 0f;
            } else {
                TimeManager.__bf_AppTime_Last(self) = UnityEngine.Time.time;
                TimeManager.__bf_AppTime_LastDelta(self) = delta;
                TimeManager.__bf_AppTime_SinceStart(self) += delta;
                TimeManager.__bf_AppTime_LastSmoothDelta(self) = UnityEngine.Time.smoothDeltaTime * self.AppTime_CurrentScale;
                TimeManager.__bf_AppTime_CurrentTick(self) = UnityEngine.Time.frameCount;
            }
            self.m_prevPausedState = self.AppTime_Paused;
            self.__base_DoUpdate(self.AppTime_LastDelta);
        }

        // Each state carries a serialized "run the manager updates" flag (true for Run / Cinematic / WhatsNew).
        [Restores("Core.States.MonoState", "get_ShouldRunUpdate")]
        public static bool State_get_ShouldRunUpdate(MonoState self) => self.m_runUpdate;

        [Restores("Core.States.GameState_Pause", "get_ShouldRunUpdate")]
        public static bool Pause_get_ShouldRunUpdate(GameState_Pause self) => !GameManager.Instance.CanPauseTime;

        // Time cannot be paused while an online co-op session is running.
        [Restores("Core.Managers.Common.GameManager", "get_CanPauseTime")]
        public static bool get_CanPauseTime(GameManager self) {
            if (!SingletonManager<Core.Player.PlayerManager>.Instance || !Core.Networking.NetworkState.IsOnlineCoop) return true;
            var runtime = SingletonManager<RuntimeManager>.Instance;
            if (!runtime) return true;
            return RuntimeManager.__bf_RuntimeState(runtime) != RuntimeManager.ERuntimeState.Ready;
        }

        [Restores("Core.Managers.Common.GameManager", "get_ShouldRunUpdate")]
        public static bool get_ShouldRunUpdate(GameManager self) {
            var machine = self.StateMachine;
            if (!machine || machine.CurrentState == null) return false;
            return machine.CurrentState.ShouldRunUpdate;
        }

        [Restores("Core.Managers.Common.GameManager", "Update")]
        public static void Update(GameManager self) {
            SimThreadSafeVars.SetVars();
            if (self.m_quitPhase == GameManager.EQuitPhase.QuitNextFrame) {
                self.m_quitPhase = GameManager.EQuitPhase.PerformedQuit;
                GameManager.Instance.StateMachine.SetState<GameState_Run_Out>();
            }
            bool run = self.ShouldRunUpdate;
            self.m_timeManager.DoUpdate(0f);
            float delta = self.m_timeManager.AppTime_LastDelta;
            var state = self.StateMachine.CurrentState;
            if (state != null) state.DoUpdate(delta);
            if (run) self.DoUpdate(delta);
            foreach (var manager in self.m_managers) {
                if (manager is TimeManager) continue;
                if (run || manager.m_alwaysUpdate) manager.DoUpdate(delta);
                manager.DoUnscaledUpdate(delta, SingletonManager<TimeManager>.Instance.AppTime_LastUnscaledDelta);
            }
        }

        [Restores("Core.Managers.Common.GameManager", "LateUpdate")]
        public static void LateUpdate(GameManager self) {
            bool run = self.ShouldRunUpdate;
            self.m_timeManager.DoLateUpdate(0f);
            float delta = SingletonManager<TimeManager>.Instance.AppTime_LastDelta;
            if (run) self.DoLateUpdate(delta);
            foreach (var manager in self.m_managers) {
                if (manager is TimeManager) continue;
                if (run || manager.m_alwaysUpdate) manager.DoLateUpdate(delta);
            }
        }
    }
}
