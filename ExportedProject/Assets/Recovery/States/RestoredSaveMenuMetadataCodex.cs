using System.Text;
using Core.Platform;
using Core.Saving;
using Core.Serialization;
using UnityEngine;

namespace GGT.Recovery.States
{
    public static class RestoredSaveMenuMetadataCodex
    {
        private const string ManagerType = "Core.Saving.LoadSaveManager";

        [Restores(ManagerType, "InitInternal")]
        public static void InitInternal(LoadSaveManager self)
        {
            self.__base_InitInternal();
            self.m_saveSlots = new SaveMetaData[LoadSaveManager.MaxSaveSlots];
            self.m_autoSaveSlots = new SaveMetaData[LoadSaveManager.MaxAutoSaveSlots];
        }

        [Restores("Core.Saving.SaveMetaData", "Deserialize")]
        public static SaveMetaData Deserialize(byte[] source, Texture2D icon, SaveErrorCode errorCode)
        {
            SaveMetaData data = default;
            if (source != null)
            {
                try
                {
                    data = JsonUtility.FromJson<SaveMetaData>(Encoding.UTF8.GetString(source));
                }
                catch
                {
                    data = default;
                }
            }

            data.ErrorCode = errorCode;
            data.Icon = icon;
            return data;
        }

        [Restores(ManagerType, "OnMetaResult")]
        public static void OnMetaResult(LoadSaveManager self, int index, SaveErrorCode errorCode, byte[] metadata, Texture2D icon, bool autosave)
        {
            SaveMetaData data = SaveMetaData.Deserialize(metadata, icon, errorCode);
            if (autosave)
            {
                self.m_autoSaveSlots[index] = data;
            }
            else
            {
                self.m_saveSlots[index] = data;
            }

            self.OnMetaFileProcessed();
        }

        [Restores(ManagerType, "LoadSaveMetaData")]
        public static void LoadSaveMetaData(LoadSaveManager self)
        {
            for (int i = 0; i < self.m_autoSaveSlots.Length; i++)
            {
                if (self.m_autoSaveSlots[i].Icon)
                {
                    self.m_pendingIconDestroy.Add(self.m_autoSaveSlots[i].Icon);
                }

                self.m_autoSaveSlots[i] = default;
            }

            for (int i = 0; i < self.m_saveSlots.Length; i++)
            {
                if (self.m_saveSlots[i].Icon)
                {
                    self.m_pendingIconDestroy.Add(self.m_saveSlots[i].Icon);
                }

                self.m_saveSlots[i] = default;
            }

            self.m_metaLoadTally = 0;
            for (int i = 0; i < LoadSaveManager.MaxAutoSaveSlots; i++)
            {
                int slotIndex = i;
                string filename = self.GetFileName(slotIndex, true);
                IPlatformSaveLoad platform = SerializationManager.__f_m_saveLoad(SerializationManager.Instance);
                TownProfileInfo profile = self.ActiveTownProfile;
                platform.LoadMetaDataAsync(filename, profile,
                    (errorCode, metadata) => self.OnMetaResult(slotIndex, errorCode, metadata, null, true),
                    (metadata, icon) => self.OnMetaResult(slotIndex, (SaveErrorCode)0, metadata, icon, true));
            }

            for (int i = 0; i < LoadSaveManager.MaxSaveSlots; i++)
            {
                int slotIndex = i;
                string filename = self.GetFileName(slotIndex, false);
                IPlatformSaveLoad platform = SerializationManager.__f_m_saveLoad(SerializationManager.Instance);
                TownProfileInfo profile = self.ActiveTownProfile;
                platform.LoadMetaDataAsync(filename, profile,
                    (errorCode, metadata) => self.OnMetaResult(slotIndex, errorCode, metadata, null, false),
                    (metadata, icon) => self.OnMetaResult(slotIndex, (SaveErrorCode)0, metadata, icon, false));
            }
        }
    }
}
