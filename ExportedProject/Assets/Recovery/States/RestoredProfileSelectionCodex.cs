using System;
using Core.Platform;
using Core.Saving;
using Core.Serialization;

namespace GGT.Recovery.States
{
    public static class RestoredProfileSelectionCodex
    {
        [Restores("Core.Platform.TownProfileInfo", "Equals")]
        public static bool EqualsProfile(TownProfileInfo self, TownProfileInfo other)
        {
            if (ReferenceEquals(other, null))
            {
                return false;
            }
            if (ReferenceEquals(self, other))
            {
                return true;
            }
            return string.Equals(self.DirName, other.DirName, StringComparison.Ordinal);
        }

        [Restores("Core.Platform.TownProfileInfo", "Equals")]
        public static bool EqualsObject(TownProfileInfo self, object other)
        {
            if (ReferenceEquals(other, null))
            {
                return false;
            }
            if (ReferenceEquals(self, other))
            {
                return true;
            }
            if (other.GetType() != self.GetType())
            {
                return false;
            }
            return string.Equals(self.DirName, ((TownProfileInfo)other).DirName, StringComparison.Ordinal);
        }

        [Restores("Core.Platform.TownProfileInfo", "GetHashCode")]
        public static int Hash(TownProfileInfo self)
        {
            return self.DirName == null ? 0 : self.DirName.GetHashCode();
        }

        [Restores("Core.Saving.LoadSaveManager", "SetActiveTownProfile")]
        public static void Select(LoadSaveManager self, TownProfileInfo profile,
            Action<bool> failed, Action succeeded)
        {
            if (!self.m_townProfiles.Contains(profile))
            {
                self.m_townProfiles.Add(profile);
            }
            self.ActiveTownProfile = profile;
            self.LoadSaveMetaData();
            SerializationManager.Instance.SaveOptionsAsync("active.txt", profile.DirName, failed, succeeded);
        }
    }
}
