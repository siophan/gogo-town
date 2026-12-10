using Core.Data;
using Core.Managers;
using Core.Managers.Common;

namespace GGT.Recovery.States
{
    public static class RestoredTownExitManagersCodex
    {
        [Restores("Core.Data.GlobalVariableManager", "OnGameExit")]
        public static void ExitVariables()
        {
            foreach (var entry in GlobalVariableManager.__f_m_globalVarList()) entry.Value.OnGameExit();
        }

        [Restores("Core.Managers.MonoManager", "OnGameExit")]
        public static void ExitManager(MonoManager self)
        {
            foreach (var module in self.m_modules) module.OnGameExit();
            self.OnGameExitInternal();
        }

        [Restores("Core.Managers.MonoManager", "OnPostGameExit")]
        public static void PostExitManager(MonoManager self)
        {
            foreach (var module in self.m_modules) module.OnPostGameExit();
            self.OnPostGameExitInternal();
        }

        [Restores("Core.Managers.Common.GameManager", "OnGameExitInternal")]
        public static void ExitGame(GameManager self)
        {
            try
            {
                self.Exiting = true;
                foreach (var manager in self.m_managers) manager.OnGameExit();
                self.OnPostGameExit();
            }
            finally
            {
                self.Exiting = false;
            }
        }

        [Restores("Core.Managers.Common.GameManager", "OnPostGameExitInternal")]
        public static void PostExitGame(GameManager self)
        {
            foreach (var manager in self.m_managers) manager.OnPostGameExit();
        }
    }
}
