using Core.Managers;
using Core.Managers.Common;
using Core.Saving;
using Core.Serialization;
using Core.States;

namespace GGT.Recovery.States
{
    public static class RestoredSaveLoadEntryCodex
    {
        private const string ManagerType = "Core.Saving.LoadSaveManager";
        private const string StateType = "Core.States.GameState_Load";

        [Restores(ManagerType, "BeginLoadLatest")]
        public static bool BeginLoadLatest(LoadSaveManager self)
        {
            bool found = self.TryGetLatestSlotRef(out LoadSaveManager.SlotRef slot);
            // Native 0x1808e8fc8 also enters BeginLoad for the -1 sentinel.
            if (!found && slot.Index != -1)
            {
                return false;
            }

            self.BeginLoad(slot);
            return true;
        }

        [Restores(ManagerType, "BeginLoad")]
        public static void BeginLoad(LoadSaveManager self, LoadSaveManager.SlotRef slot)
        {
            self.m_pendingLoad = slot;
            self.m_loading = true;
            if (SingletonManager<RuntimeManager>.Instance.RuntimeState == RuntimeManager.ERuntimeState.Ready)
            {
                SingletonManager<GameManager>.Instance.StateMachine.SetState<GameState_Run_Out>();
            }
            else
            {
                SingletonManager<GameManager>.Instance.StateMachine.SetState<GameState_Load>();
            }
        }

        [Restores(ManagerType, "ExecutePendingLoad")]
        public static void ExecutePendingLoad(LoadSaveManager self)
        {
            SerializationManager serialization = SerializationManager.Instance;
            string filename = self.GetFileName(self.m_pendingLoad);
            serialization.LoadAsync(filename, self.ActiveTownProfile, self.OnLoadFailed, self.OnLoadSuccess);
        }

        [Restores(StateType, "OnEnterState")]
        public static void OnEnterState(GameState_Load self, IState previous)
        {
            self.m_failed = false;
            SingletonManager<LoadSaveManager>.Instance.ExecutePendingLoad();
        }

        [Restores(StateType, "ClearLoadData")]
        public static void ClearLoadData(GameState_Load self)
        {
            self.LoadData = null;
        }

        [Restores(StateType, "OnLoadFailed")]
        public static void OnLoadFailed(GameState_Load self)
        {
            self.m_failed = true;
        }
    }
}
