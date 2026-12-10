using Core.Saving;
using UnityEngine;

namespace GGT.Recovery.States
{
    public static class RestoredSaveCompletionCodex
    {
        const string T = "Core.Saving.LoadSaveManager";
        [Restores(T, "OnAutosaveFail")]
        public static void AutosaveFail(LoadSaveManager self, bool displayMessage)
        {
            self.m_saving = false;
            self.SaveComplete?.Invoke(false);
            self.OnAutoSaveEnd?.Invoke();
        }

        [Restores(T, "OnMetaFileProcessed")]
        public static void Processed(LoadSaveManager self)
        {
            self.m_metaLoadTally = unchecked(self.m_metaLoadTally + 1);
            if (self.m_metaLoadTally == unchecked(self.m_saveSlots.Length + self.m_autoSaveSlots.Length))
                self.OnAllMetaLoaded();
        }

        [Restores(T, "OnAllMetaLoaded")]
        public static void AllLoaded(LoadSaveManager self)
        {
            self.OnMetaComplete?.Invoke();
            for (int i = 0; i < self.m_pendingIconDestroy.Count; i++)
                if (self.m_pendingIconDestroy[i]) Object.Destroy(self.m_pendingIconDestroy[i]);
            self.m_pendingIconDestroy.Clear();
        }
    }
}
