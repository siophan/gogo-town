using Core.Platform;
using Core.Saving;
using Core.Serialization;
using UnityEngine;

namespace GGT.Recovery.States
{
    public static class RestoredProfileMetadataCodex
    {
        [Restores("Core.Saving.LoadSaveManager", "RefreshActiveProfileMeta")]
        public static void Refresh(LoadSaveManager self)
        {
            if (self.ActiveTownProfile == null || string.IsNullOrEmpty(self.m_lastSaveFileName))
            {
                return;
            }
            SerializationManager.__f_m_saveLoad(SerializationManager.Instance).LoadMetaDataAsync(
                self.m_lastSaveFileName, self.ActiveTownProfile, (error, data) => { },
                (data, icon) => RefreshSuccess(self, data, icon));
        }

        [Restores("Core.Saving.LoadSaveManager", "<RefreshActiveProfileMeta>b__129_1")]
        public static void RefreshSuccess(LoadSaveManager self, byte[] data, Texture2D icon)
        {
            self.ActiveTownProfile.OnMetaLoadSuccess(data, icon);
        }

        [Restores("Core.Platform.TownProfileInfo", "OnMetaLoadSuccess")]
        public static void OnMetaLoadSuccess(TownProfileInfo self, byte[] data, Texture2D icon)
        {
            Texture2D previousIcon = self.LastSaveMeta.Icon;
            self.LastSaveMeta = SaveMetaData.Deserialize(data, icon, 0);
            self.OnMetaDataLoaded?.Invoke();
            if (previousIcon && previousIcon != icon)
            {
                Object.Destroy(previousIcon);
            }
        }

        [Restores("Core.Platform.TownProfileInfo", "OnLoadMetaData")]
        public static void OnLoadMetaData(TownProfileInfo self, byte[] data, Texture2D icon)
        {
            Texture2D previousIcon = self.LastSaveMeta.Icon;
            self.LastSaveMeta = SaveMetaData.Deserialize(data, icon, 0);
            if (previousIcon && previousIcon != icon)
            {
                Object.Destroy(previousIcon);
            }
        }
    }
}
