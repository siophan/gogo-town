using System;
using System.Collections.Generic;
using Core.Platform;
using Core.Platform.PC;
using Core.Saving;
using Core.Serialization;

namespace GGT.Recovery.States
{
    public static class RestoredProfileBootstrapCodex
    {
        // The original InitTownProfiles entry already routes through RecoveredProfiles.
        // Keep that mapping and restore its body without counting a second method.
        public static void Initialize(LoadSaveManager self, Action completed)
        {
            self.m_activeTownProfileCallback = completed;
            SerializationManager.__f_m_saveLoad(SerializationManager.Instance).GetTownProfileList(
                self.EVENT_OnTownProfileListFail, self.EVENT_OnTownProfileListSuccess);
        }

        [Restores("Core.Saving.LoadSaveManager", "EVENT_OnTownProfileListSuccess")]
        public static void ListLoaded(LoadSaveManager self, List<TownProfileInfo> profiles)
        {
            self.m_townProfiles.AddRange(profiles);
            self.LoadActiveTownProfile();
        }

        [Restores("Core.Saving.LoadSaveManager", "EVENT_OnTownProfileListFail")]
        public static void ListFailed(LoadSaveManager self)
        {
            self.LoadActiveTownProfile();
        }

        [Restores("Core.Platform.PC.SaveDataPC", "GetTownProfileList")]
        public static void GetList(SaveDataPC self, Action failed, Action<List<TownProfileInfo>> succeeded)
        {
            var profiles = new List<TownProfileInfo>();
            self.GetProfileListInternal(profiles);
            if (profiles.Count > 0)
            {
                succeeded(profiles);
            }
            else
            {
                failed();
            }
        }
    }
}
