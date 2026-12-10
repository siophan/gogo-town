using Core.Managers.Common;
using Core.Platform;
using Core.Player;
using Core.Saving;
using Core.Serialization;

namespace GGT.Recovery.States
{
    public static class RestoredLiveAutosaveCodex
    {
        private const string Target = "Core.Saving.LoadSaveManager";

        [Restores("Core.Saving.LoadSaveManager", "OnGamePreStart")]
        public static void PreStart(LoadSaveManager self, bool newGame)
        {
            self.__base_OnGamePreStart(newGame);
            self.m_lastAutosaveTime = TimeManager.Instance.AppTime_Last;
        }

        [Restores("Core.Player.PlayerManager", "IsPlayer1Local")]
        public static bool HasPlayerOne(PlayerManager players)
        {
            foreach (var player in players.ActiveLocalActors)
                if (player.ActorId == 1) return true;
            return false;
        }

        [Restores(Target, "DoUpdate")]
        public static void Update(LoadSaveManager self, float deltaTime)
        {
            self.__base_DoUpdate(deltaTime);
            if (RuntimeManager.Instance.RuntimeState != RuntimeManager.ERuntimeState.Ready) return;
            self.TryDispatchPendingSaveCommit();
            if (!self.IsSaveEnabled) return;
            self.UpdateCanDoOnExitAutoSave();
            if (!self.m_startAutosave)
            {
                if (self.AutoSavePassesTimerMetric()) self.m_startAutosave = true;
                return;
            }
            if (self.CanAutoSave()) self.AutosaveInternal(false);
        }

        [Restores(Target, "AutosaveInternal")]
        public static int Autosave(LoadSaveManager self, bool forceSave)
        {
            self.m_startAutosave = false;
            self.m_lastAutosaveTime = TimeManager.Instance.AppTime_Last;
            self.OnSaveBegin();
            var profile = self.ActiveTownProfile;
            if (profile != null && profile.IsPendingProfile)
            {
                self.m_pendingSaveType = LoadSaveManager.EPendingSave.Auto;
                self.m_pendingAutosaveIsForced = forceSave;
                SerializationManager.__f_m_saveLoad(SerializationManager.Instance).CreateTownProfile(profile, self.OnTownProfileCreate_Failed, self.OnTownProfileCreate_Success);
                return 0;
            }
            var slot = self.GetNextAutosaveSlot();
            var name = self.GetFileName(slot, true);
            self.OnAutoSaveStart?.Invoke();
            self.SaveInternal(name, self.OnAutosaveFail, self.OnAutosaveSuccess);
            return slot;
        }

        [Restores(Target, "Save")]
        public static void ManualSave(LoadSaveManager self, LoadSaveManager.SlotRef slot)
        {
            if (slot.IsAutoSave) throw new System.Exception("Can not save over autosave slots");
            var profile = self.ActiveTownProfile;
            if (profile != null && profile.IsPendingProfile)
            {
                self.OnSaveBegin();
                self.m_pendingSaveType = LoadSaveManager.EPendingSave.Manual;
                self.m_pendingSaveRef = slot;
                SerializationManager.__f_m_saveLoad(SerializationManager.Instance).CreateTownProfile(profile, self.OnTownProfileCreate_Failed, self.OnTownProfileCreate_Success);
                return;
            }
            int index = slot.Index;
            if (index == -1)
            {
                index = self.GetNextValidSaveSlot();
                if (index == -1) throw new System.Exception("No empty save slots");
            }
            self.OnSaveBegin();
            self.SaveInternal(self.GetFileName(index, false), self.OnSaveFail, self.OnSaveSuccess);
        }

        [Restores(Target, "OnSaveSuccess")]
        public static void ManualSaved(LoadSaveManager self)
        {
            self.m_saving = false;
            self.LoadSaveMetaData();
            self.RefreshActiveProfileMeta();
            self.SaveComplete?.Invoke(true);
        }

        [Restores(Target, "OnAutosaveSuccess")]
        public static void Saved(LoadSaveManager self)
        {
            self.m_saving = false;
            self.LoadSaveMetaData();
            self.RefreshActiveProfileMeta();
            self.SaveComplete?.Invoke(true);
            self.OnAutoSaveEnd?.Invoke();
        }

        [Restores(Target, "OnTownProfileCreate_Success")]
        public static void Created(LoadSaveManager self, TownProfileInfo profile)
        {
            TownProfileInfo.__f_m_isPendingProfile(profile) = false;
            LoadSaveManager.Instance.SetActiveTownProfile(profile, self.OnSetActiveTownProfile_Failed, self.OnSetActiveTownProfile_Success);
        }

        [Restores(Target, "OnSetActiveTownProfile_Success")]
        public static void Resume(LoadSaveManager self)
        {
            if (self.m_pendingSaveType == LoadSaveManager.EPendingSave.Auto)
                self.AutosaveInternal(self.m_pendingAutosaveIsForced);
            else if (self.m_pendingSaveType == LoadSaveManager.EPendingSave.Manual)
                self.Save(self.m_pendingSaveRef);
        }

        [Restores(Target, "OnTownProfileCreate_Failed")]
        public static void CreateFailed(LoadSaveManager self) => FailPendingSave(self);

        [Restores(Target, "OnSetActiveTownProfile_Failed")]
        public static void SelectFailed(LoadSaveManager self, bool displayMessage) => FailPendingSave(self);

        private static void FailPendingSave(LoadSaveManager self)
        {
            if (self.m_pendingSaveType == LoadSaveManager.EPendingSave.Auto) self.OnAutosaveFail(false);
            else if (self.m_pendingSaveType == LoadSaveManager.EPendingSave.Manual) self.OnSaveFail(false);
        }
    }
}
