using Core.Managers;
using Core.Managers.Common;
using UnityEngine;
using UnityEngine.CrashReportHandler;

namespace GGT.Recovery.States
{
    public static class RestoredGameQuittingCodex
    {
        [Restores("Core.Managers.MonoManager", "OnApplicationQuit")]
        public static void OnApplicationQuit(MonoManager self)
        {
            self.DisposeOnQuit(false);
        }

        [Restores("Core.Managers.MonoManager", "DisposeOnQuit")]
        public static void DisposeManagerOnQuit(MonoManager self, bool force)
        {
            if (!self.AutoDisposeOnQuit && !force)
            {
                return;
            }
            self.DisposeOnQuitInternal();
            foreach (IManager module in self.m_modules)
            {
                module.DisposeOnQuit(force);
            }
        }

        [Restores("Core.Managers.Common.GameManager", "DisposeOnQuitInternal")]
        public static void DisposeGameOnQuit(GameManager self)
        {
            GameManager.IsQuitting = true;
            foreach (MonoManager manager in self.m_managers)
            {
                manager.DisposeOnQuit(true);
            }
        }

        [Restores("Core.Managers.Common.GameManager", "EVENT_OnQuitting")]
        public static void OnQuitting(GameManager self)
        {
            GameManager.IsQuitting = true;
            CrashReportHandler.enableCaptureExceptions = false;
        }

        [Restores("Core.Managers.Common.GameManager", "DisposeInternal")]
        public static void Dispose(GameManager self)
        {
            SingletonManager<GameManager>.Instance = null;
            if (ReferenceEquals(self, null))
            {
                throw new System.NullReferenceException();
            }
            Application.quitting -= self.EVENT_OnQuitting;
            foreach (MonoManager manager in self.m_managers)
            {
                manager.Dispose();
            }
        }
    }
}
