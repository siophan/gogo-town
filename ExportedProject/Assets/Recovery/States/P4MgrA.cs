using System;
using System.Collections;
using System.Collections.Generic;
using Core.Cameras;
using Core.Managers;
using Core.Managers.Common;
using Core.Sim;
using Core.States;
using Core.Utils;
using Unity.Profiling;
using UnityEngine;

namespace GGT.Recovery.States {
    // Pass par4, area "mgr": manager / state base types (MonoManager, MonoManagerModule, MonoState, MonoStateMachine,
    // SingletonManager<T>, GlobalCoroutineManager, Updatable*), the remaining GameManager members and the natively empty
    // overrides of the common managers. Translated from native code (Recovery/isil-annotated/<Type>.txt + Ghidra).
    public static class P4MgrA {
        // ==== Core.Managers.MonoManager ===========================================================
        // Field initialisers (native .ctor @ 0x180B1D140): four lists, then MonoBehaviour..ctor.
        [Restores("Core.Managers.MonoManager", ".ctor")]
        public static void MonoManager_ctor(MonoManager self) {
            self.m_modules = new List<IManager>();
            self.m_profileMarkersDoUpdates = new List<ProfilerMarker>();
            self.m_profileMarkersDoLateUpdates = new List<ProfilerMarker>();
            self.m_profileMarkersDoUnscaledUpdates = new List<ProfilerMarker>();
        }

        [Restores("Core.Managers.MonoManager", "get_AutoDisposeOnQuit")]
        public static bool MonoManager_get_AutoDisposeOnQuit(MonoManager self) => false;

        [Restores("Core.Managers.MonoManager", "OnDisable")]
        public static void MonoManager_OnDisable(MonoManager self) { }

        [Restores("Core.Managers.MonoManager", "OnDestroy")]
        public static void MonoManager_OnDestroy(MonoManager self) { }

        // DisposeInternal (virtual), then every module's IManager.Dispose.
        [Restores("Core.Managers.MonoManager", "Dispose")]
        public static void MonoManager_Dispose(MonoManager self) {
            self.DisposeInternal();
            foreach (IManager module in self.m_modules) module.Dispose();
        }

        [Restores("Core.Managers.MonoManager", "DisposeInternal")]
        public static void MonoManager_DisposeInternal(MonoManager self) { }

        [Restores("Core.Managers.MonoManager", "DisposeOnQuitInternal")]
        public static void MonoManager_DisposeOnQuitInternal(MonoManager self) { }

        [Restores("Core.Managers.MonoManager", "InitInternal")]
        public static void MonoManager_InitInternal(MonoManager self) { }

        [Restores("Core.Managers.MonoManager", "OnPreloadComplete")]
        public static void MonoManager_OnPreloadComplete(MonoManager self) { }

        [Restores("Core.Managers.MonoManager", "PostInitInternal")]
        public static void MonoManager_PostInitInternal(MonoManager self) { }

        [Restores("Core.Managers.MonoManager", "OnPostGameExitInternal")]
        public static void MonoManager_OnPostGameExitInternal(MonoManager self) { }

        // Serialized sub managers first, then the virtual hook.
        [Restores("Core.Managers.MonoManager", "AddModules")]
        public static void MonoManager_AddModules(MonoManager self) {
            if (self.m_subManagers != null) {
                MonoManagerModule[] subs = self.m_subManagers;
                for (int i = 0; i < subs.Length; i++) self.AddModule(subs[i]);
            }
            self.AddModulesInternal();
        }

        [Restores("Core.Managers.MonoManager", "AddModulesInternal")]
        public static void MonoManager_AddModulesInternal(MonoManager self) { }

        // ==== Core.Managers.MonoManagerModule (every hook is empty natively) =======================
        [Restores("Core.Managers.MonoManagerModule", "Dispose")]
        public static void Module_Dispose(MonoManagerModule self) { }

        [Restores("Core.Managers.MonoManagerModule", "DisposeOnQuit")]
        public static void Module_DisposeOnQuit(MonoManagerModule self, bool a_force) { }

        [Restores("Core.Managers.MonoManagerModule", "Init")]
        public static void Module_Init(MonoManagerModule self) { }

        [Restores("Core.Managers.MonoManagerModule", "PostInit")]
        public static void Module_PostInit(MonoManagerModule self) { }

        [Restores("Core.Managers.MonoManagerModule", "OnGameStart")]
        public static void Module_OnGameStart(MonoManagerModule self, bool a_isNewGame) { }

        [Restores("Core.Managers.MonoManagerModule", "OnGamePreStart")]
        public static void Module_OnGamePreStart(MonoManagerModule self, bool a_isNewGame) { }

        [Restores("Core.Managers.MonoManagerModule", "OnPostGameExitInternal")]
        public static void Module_OnPostGameExitInternal(MonoManagerModule self) { }

        [Restores("Core.Managers.MonoManagerModule", "DoPreUpdate")]
        public static void Module_DoPreUpdate(MonoManagerModule self, float a_deltaTime) { }

        [Restores("Core.Managers.MonoManagerModule", "DoUpdate")]
        public static void Module_DoUpdate(MonoManagerModule self, float a_deltaTime) { }

        [Restores("Core.Managers.MonoManagerModule", "DoUnscaledUpdate")]
        public static void Module_DoUnscaledUpdate(MonoManagerModule self, float a_deltaTime, float a_unscaledDeltaTime) { }

        [Restores("Core.Managers.MonoManagerModule", "DoLateUpdate")]
        public static void Module_DoLateUpdate(MonoManagerModule self, float a_deltaTime) { }

        // ==== Core.Managers.SingletonManager<T> ====================================================
        // Instance = null (the base DisposeInternal is empty and was folded away).
        [Restores("Core.Managers.SingletonManager`1", "DisposeInternal")]
        public static void SingletonManager_DisposeInternal<T>(SingletonManager<T> self) where T : class {
            SingletonManager<T>.Instance = null;
        }

        // ==== Core.Managers.GlobalCoroutineManager =================================================
        [Restores("Core.Managers.GlobalCoroutineManager", "OnGameExitInternal")]
        public static void GlobalCoroutine_OnGameExitInternal(GlobalCoroutineManager self) { }

        [Restores("Core.Managers.GlobalCoroutineManager", "StartChildCoroutine")]
        public static Coroutine GlobalCoroutine_StartChildCoroutine(GlobalCoroutineManager self, IEnumerator coroutineMethod) =>
            self.StartCoroutine(coroutineMethod);

        [Restores("Core.Managers.GlobalCoroutineManager", "StopChildCoroutine")]
        public static void GlobalCoroutine_StopChildCoroutine(GlobalCoroutineManager self, IEnumerator coroutineMethod) =>
            self.StopCoroutine(coroutineMethod);

        [Restores("Core.Managers.GlobalCoroutineManager", "StopChildCoroutine")]
        public static void GlobalCoroutine_StopChildCoroutine(GlobalCoroutineManager self, Coroutine coroutine) =>
            self.StopCoroutine(coroutine);

        // ==== natively empty overrides of the common managers ======================================
        [Restores("Core.Managers.Common.LXManager", "OnGameExitInternal")]
        public static void LX_OnGameExitInternal(LXManager self) { }

        [Restores("Core.Managers.Common.RenderManager", "OnGameExitInternal")]
        public static void Render_OnGameExitInternal(RenderManager self) { }

        [Restores("Core.Managers.Common.RenderManager", "DisposeAllData")]
        public static void Render_DisposeAllData(RenderManager self) { }

        [Restores("Core.Managers.Common.RenderManager", "NotifyCameraEndRender")]
        public static void Render_NotifyCameraEndRender(RenderManager self, PlayerCamera a_playerCamera) { }

        [Restores("Core.Managers.Common.TimeManager", "OnGameExitInternal")]
        public static void Time_OnGameExitInternal(TimeManager self) { }

        [Restores("Core.Managers.Common.TimeOfDayManager", "OnGameExitInternal")]
        public static void TimeOfDay_OnGameExitInternal(TimeOfDayManager self) { }

        [Restores("Core.Managers.Common.UpdateManager", "OnGameExitInternal")]
        public static void Update_OnGameExitInternal(UpdateManager self) { }

        // ==== Core.Managers.Common.TimeManager.LocalTimeTicker =====================================
        [Restores("Core.Managers.Common.TimeManager/LocalTimeTicker", ".ctor")]
        public static void Ticker_ctor(TimeManager.LocalTimeTicker self) {
            TimeManager.LocalTimeTicker.__f_m_calendarTime(self) = default;
        }

        [Restores("Core.Managers.Common.TimeManager/LocalTimeTicker", "SetDefaultValues")]
        public static void Ticker_SetDefaultValues(TimeManager.LocalTimeTicker self) { }

        [Restores("Core.Managers.Common.TimeManager/LocalTimeTicker", "get_CalendarTime")]
        public static Core.Calendar.CalendarTime Ticker_get_CalendarTime(TimeManager.LocalTimeTicker self) => TimeManager.LocalTimeTicker.__f_m_calendarTime(self);

        // xorps xmm0,xmm0; maxss xmm0,[m_calendarTime.LastDeltaMinutes]
        [Restores("Core.Managers.Common.TimeManager/LocalTimeTicker", "get_GameTimeDelta")]
        public static float Ticker_get_GameTimeDelta(TimeManager.LocalTimeTicker self) =>
            Mathf.Max(0f, TimeManager.LocalTimeTicker.__f_m_calendarTime(self).LastDeltaMinutes);

        // ==== Core.Managers.Common.Updatable* ======================================================
        // Default interface body: throw new NotImplementedException().
        [Restores("Core.Managers.Common.UpdatableBase", "get_HandleGroup")]
        public static UpdateControllerHandleGroup UpdatableBase_get_HandleGroup(UpdatableBase self) {
            throw new NotImplementedException();
        }

        [Restores("Core.Managers.Common.UpdatableObject", "GetUpdatableState")]
        public static UpdateableState UpdatableObject_GetUpdatableState(UpdatableObject self) => UpdateableState.READY;

        [Restores("Core.Managers.Common.UpdatableObject", "OnUpdate")]
        public static void UpdatableObject_OnUpdate(UpdatableObject self) { }

        [Restores("Core.Managers.Common.UpdatableObject", "OnLateUpdate")]
        public static void UpdatableObject_OnLateUpdate(UpdatableObject self) { }

        [Restores("Core.Managers.Common.UpdatableObject", "OnPerCameraBegin")]
        public static void UpdatableObject_OnPerCameraBegin(UpdatableObject self, PlayerCamera a_playerCamera) { }

        [Restores("Core.Managers.Common.UpdateMonoBehaviour", "OnUpdate")]
        public static void UpdateMono_OnUpdate(UpdateMonoBehaviour self) { }

        [Restores("Core.Managers.Common.UpdateMonoBehaviour", "OnLateUpdate")]
        public static void UpdateMono_OnLateUpdate(UpdateMonoBehaviour self) { }

        [Restores("Core.Managers.Common.UpdateMonoBehaviour", "OnPerCameraBegin")]
        public static void UpdateMono_OnPerCameraBegin(UpdateMonoBehaviour self, PlayerCamera a_playerCamera) { }

        // ==== Core.States.MonoState ================================================================
        [Restores("Core.States.MonoState", "DoUpdate")]
        public static void State_DoUpdate(MonoState self, float a_deltaTime) { }

        [Restores("Core.States.MonoState", "ShouldRedirectState")]
        public static bool State_ShouldRedirectState(MonoState self, IState a_fromState, out IState a_redirectedState) {
            a_redirectedState = null;
            return false;
        }

        [Restores("Core.States.MonoState", "OnEnterState")]
        public static void State_OnEnterState(MonoState self, IState a_fromState) { }

        [Restores("Core.States.MonoState", "OnExitState")]
        public static void State_OnExitState(MonoState self, IState a_toState) { }

        [Restores("Core.States.MonoState", "PauseState")]
        public static void State_PauseState(MonoState self) => self.OnPause();

        [Restores("Core.States.MonoState", "OnPause")]
        public static void State_OnPause(MonoState self) { }

        [Restores("Core.States.MonoState", "ResumeState")]
        public static void State_ResumeState(MonoState self) => self.OnResume();

        [Restores("Core.States.MonoState", "OnResume")]
        public static void State_OnResume(MonoState self) { }

        // ==== Core.States.MonoStateMachine =========================================================
        [Restores("Core.States.MonoStateMachine", ".ctor")]
        public static void Machine_ctor(MonoStateMachine self) {
            self.m_states = new Dictionary<Type, IState>();
            self.OnStateChanged = new Callback<IState>();
        }

        [Restores("Core.States.MonoStateMachine", "get_ShouldRunUpdate")]
        public static bool Machine_get_ShouldRunUpdate(MonoStateMachine self) {
            IState current = self.CurrentState;
            if (current == null) return false;
            return current.ShouldRunUpdate;
        }

        // comisd a_contextStartTime, m_stateEnterTime; setae
        [Restores("Core.States.MonoStateMachine", "StateHasBeenActiveSince")]
        public static bool Machine_StateHasBeenActiveSince(MonoStateMachine self, double a_contextStartTime) =>
            a_contextStartTime >= self.m_stateEnterTime;

        [Restores("Core.States.MonoStateMachine", "CollateStates")]
        public static void Machine_CollateStates(MonoStateMachine self) {
            self.m_states.Clear();
            IState[] states = self.m_stateContainer.GetComponentsInChildren<IState>();
            for (int i = 0; i < states.Length; i++) {
                IState state = states[i];
                self.m_states.Add(state.GetType(), state);
            }
        }

        [Restores("Core.States.MonoStateMachine", "DoUpdate")]
        public static void Machine_DoUpdate(MonoStateMachine self, float a_deltaTime) {
            if (self.CurrentState != null) self.CurrentState.DoUpdate(a_deltaTime);
        }

        // ==== Core.Managers.Common.GameManager =====================================================
        [Restores("Core.Managers.Common.GameManager", "set_SKU")]
        public static void Game_set_SKU(GameManager self, Core.SKUData.SKUDataSetup value) {
            self.m_sku = value;
        }

        [Restores("Core.Managers.Common.GameManager", "ClearQuitPhase")]
        public static void Game_ClearQuitPhase(GameManager self) {
            self.m_quitPhase = GameManager.EQuitPhase.None;
        }

        [Restores("Core.Managers.Common.GameManager", "TriggerQuitNextFrame")]
        public static void Game_TriggerQuitNextFrame(GameManager self) {
            self.m_quitPhase = GameManager.EQuitPhase.QuitNextFrame;
        }

        [Restores("Core.Managers.Common.GameManager", "TEST_OnQuit")]
        public static void Game_TEST_OnQuit(GameManager self) {
            GameManager.__bf_IsQuitting() = true;
            self.DisposeOnQuit(true);
        }

        [Restores("Core.Managers.Common.GameManager", "StartupInit")]
        public static void Game_StartupInit(GameManager self) {
            Physics.simulationMode = SimulationMode.Script;
            SimThreadSafeVars.SetVars();
        }

        [Restores("Core.Managers.Common.GameManager", "BeginPreload")]
        public static void Game_BeginPreload(GameManager self) {
            self.StartCoroutine(self.DoPreload());
        }

        [Restores("Core.Managers.Common.GameManager", "ResetLastUnloadTime")]
        public static void Game_ResetLastUnloadTime() {
            GameManager.s_lastUnloadTime = SingletonManager<TimeManager>.Instance.AppTime_UnscaledSinceStart;
        }

        // At most once per CLEAN_INTERVAL (3600 s of unscaled app time), and never while a pass is running.
        [Restores("Core.Managers.Common.GameManager", "UnloadResources")]
        public static void Game_UnloadResources(bool a_andCollect) {
            if (GameManager.IsUnloadingResources) return;
            if (!SingletonManager<GameManager>.Instance) return;
            if (!SingletonManager<TimeManager>.Instance) return;
            if (SingletonManager<TimeManager>.Instance.AppTime_UnscaledSinceStart - GameManager.s_lastUnloadTime < 3600f) return;
            GameManager.s_lastUnloadTime = SingletonManager<TimeManager>.Instance.AppTime_UnscaledSinceStart;
            GameManager game = SingletonManager<GameManager>.Instance;
            game.StartCoroutine(SingletonManager<GameManager>.Instance.PerformUnloadResources(a_andCollect));
        }

        // Native iterator <PerformUnloadResources>d__66 (MoveNext @ 0x180B293C0): flag set, optional full GC, one yield
        // on Resources.UnloadUnusedAssets(), flag cleared in the finally block.
        [Restores("Core.Managers.Common.GameManager", "PerformUnloadResources")]
        public static IEnumerator Game_PerformUnloadResources(GameManager self, bool a_andCollect) {
            // approx: C# iterator instead of the compiler-generated d__66 class
            GameManager.__bf_IsUnloadingResources() = true;
            try {
                if (a_andCollect) {
                    GC.Collect();
                    GC.WaitForPendingFinalizers();
                    GC.Collect();
                }
                yield return Resources.UnloadUnusedAssets();
            } finally {
                GameManager.__bf_IsUnloadingResources() = false;
            }
        }

        [Restores("Core.Managers.Common.GameManager", "StartChildCoroutine")]
        public static Coroutine Game_StartChildCoroutine(GameManager self, IEnumerator coroutineMethod) =>
            self.StartCoroutine(coroutineMethod);

        [Restores("Core.Managers.Common.GameManager", "StopChildCoroutine")]
        public static void Game_StopChildCoroutine(GameManager self, IEnumerator coroutineMethod) =>
            self.StopCoroutine(coroutineMethod);

        [Restores("Core.Managers.Common.GameManager", "StopChildCoroutine")]
        public static void Game_StopChildCoroutine(GameManager self, Coroutine coroutine) =>
            self.StopCoroutine(coroutine);
    }
}
