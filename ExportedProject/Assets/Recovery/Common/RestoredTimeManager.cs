using System.Collections.Generic;
using Core.Common;
using Core.Managers;
using Core.Managers.Common;
using UnityEngine;

namespace GGT.Recovery.Common {
    // Core.Managers.Common.TimeManager, translated from native code (Recovery/isil-annotated/TimeManager.txt).
    // DoUpdate lives in RestoredGameLoop.cs with the rest of the per-frame loop.
    public static class RestoredTimeManager {
        [Restores("Core.Managers.Common.TimeManager", ".ctor")]
        public static void Ctor(TimeManager self) => TimeManager.__bf_AppTime_CurrentScale(self) = 1f;

        [Restores("Core.Managers.Common.TimeManager", "get_AppTime_Paused")]
        public static bool get_AppTime_Paused(TimeManager self) => self.m_appTime_Paused && GameManager.Instance.CanPauseTime;

        [Restores("Core.Managers.Common.TimeManager", "InitInternal")]
        public static void InitInternal(TimeManager self) {
            SingletonManager<TimeManager>.Instance = self;   // base.InitInternal()
            self.m_timePauseOverrides = new StateHandler<bool>(false, self.GetTimePauseValue);
            self.m_timePauseOverrides.OnChanged.AddListener(self.OnTimePauseChanged);
            self.m_timeScaleOverrides = new StateHandler<float>(1f, self.GetTimeScaleValue);
            self.m_timeScaleOverrides.OnChanged.AddListener(self.OnTimeScaleChanged);
        }

        [Restores("Core.Managers.Common.TimeManager", "DisposeInternal")]
        public static void DisposeInternal(TimeManager self) {
            SingletonManager<TimeManager>.Instance = null;   // base.DisposeInternal()
            if (self.m_timePauseOverrides != null) self.m_timePauseOverrides.OnChanged.RemoveListener(self.OnTimePauseChanged);
            if (self.m_timeScaleOverrides != null) self.m_timeScaleOverrides.OnChanged.RemoveListener(self.OnTimeScaleChanged);
        }

        [Restores("Core.Managers.Common.TimeManager", "ResetTime")]
        public static void ResetTime(TimeManager self) {
            TimeManager.__bf_AppTime_CurrentScale(self) = 1f;
            TimeManager.__bf_AppTime_UnscaledSinceStart(self) = 0f;
            TimeManager.__bf_AppTime_SinceStart(self) = 0f;
            TimeManager.__bf_AppTime_LastUnscaledDelta(self) = 0f;
            self.m_timePauseOverrides.Clear();
            self.m_timeScaleOverrides.Clear();
            self.m_appTime_Paused = false;
            self.RefreshTimeScale();
            self.ResetTimeScale();
        }

        [Restores("Core.Managers.Common.TimeManager", "OnTimeScaleChanged")]
        public static void OnTimeScaleChanged(TimeManager self, float value) => self.RefreshTimeScale();

        [Restores("Core.Managers.Common.TimeManager", "GetTimeScaleValue")]
        public static float GetTimeScaleValue(TimeManager self, List<float> values) {
            float scale = 1f;
            foreach (var value in values) scale *= value;
            return scale;
        }

        [Restores("Core.Managers.Common.TimeManager", "OnTimePauseChanged")]
        public static void OnTimePauseChanged(TimeManager self, bool paused) {
            self.m_appTime_Paused = paused;
            self.RefreshTimeScale();
        }

        [Restores("Core.Managers.Common.TimeManager", "GetTimePauseValue")]
        public static bool GetTimePauseValue(TimeManager self, List<bool> values) {
            foreach (var value in values) if (value) return true;
            return false;
        }

        [Restores("Core.Managers.Common.TimeManager", "RefreshTimeScale")]
        public static void RefreshTimeScale(TimeManager self) {
            if (self.m_appTime_Paused && GameManager.Instance.CanPauseTime) { Time.timeScale = 0f; return; }
            float scale = self.m_timeScaleOverrides.GetValue();
            TimeManager.__bf_AppTime_CurrentScale(self) = scale;
            Time.timeScale = scale;
        }

        [Restores("Core.Managers.Common.TimeManager", "ResetTimeScale")]
        public static void ResetTimeScale(TimeManager self) {
            TimeManager.__bf_AppTime_CurrentScale(self) = 1f;
            self.m_timeScaleOverrides.Clear();
            self.RefreshTimeScale();
        }
    }
}
