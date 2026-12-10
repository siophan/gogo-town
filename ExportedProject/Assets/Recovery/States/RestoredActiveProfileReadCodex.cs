using Core.Platform;
using Core.Saving;
using Core.Serialization;
using Core.Utils;

namespace GGT.Recovery.States
{
    public static class RestoredActiveProfileReadCodex
    {
        [Restores("Core.Platform.TownProfileInfo", ".ctor")]
        public static void Construct(TownProfileInfo self)
        {
            self.OnMetaDataLoaded = new Callback();
        }

        [Restores("Core.Saving.LoadSaveManager", "LoadActiveTownProfile")]
        public static void LoadActive(LoadSaveManager self)
        {
            SerializationManager.Instance.LoadOptionsAsync("active.txt",
                self.EVENT_OnActiveTownProfileFailed, self.EVENT_OnActiveTownProfileSucceed);
        }

        [Restores("Core.Saving.LoadSaveManager", "EVENT_OnActiveTownProfileSucceed")]
        public static void ActiveNameLoaded(LoadSaveManager self, string name)
        {
            SerializationManager.__f_m_saveLoad(SerializationManager.Instance).GetTownProfile(
                name, self.EVENT_OnTownProfileFailed, self.EVENT_OnTownProfileLoaded);
        }

        [Restores("Core.Saving.LoadSaveManager", "EVENT_OnActiveTownProfileFailed")]
        public static void ActiveNameFailed(LoadSaveManager self, bool displayMessage)
        {
            SerializationManager.__f_m_saveLoad(SerializationManager.Instance).GetTownProfile(
                string.Empty, self.EVENT_OnTownProfileFailed, self.EVENT_OnTownProfileLoaded);
        }

        [Restores("Core.Saving.LoadSaveManager", "EVENT_OnTownProfileLoaded")]
        public static void ProfileLoaded(LoadSaveManager self, TownProfileInfo profile)
        {
            self.ActiveTownProfile = profile;
            self.LoadSaveMetaData();
            self.m_activeTownProfileCallback?.Invoke();
        }

        [Restores("Core.Saving.LoadSaveManager", "EVENT_OnTownProfileFailed")]
        public static void ProfileFailed(LoadSaveManager self)
        {
            if (self.m_townProfiles.Count > 0)
            {
                self.ActiveTownProfile = self.m_townProfiles[0];
            }
            self.LoadSaveMetaData();
            self.m_activeTownProfileCallback?.Invoke();
        }

        [Restores("Core.Saving.LoadSaveManager", "OnTownProfileLoadComplete")]
        public static void Complete(LoadSaveManager self)
        {
            self.LoadSaveMetaData();
            self.m_activeTownProfileCallback?.Invoke();
        }
    }
}
