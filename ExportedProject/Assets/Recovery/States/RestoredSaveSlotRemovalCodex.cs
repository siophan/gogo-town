using Core.Platform;
using Core.Saving;
using Core.Serialization;

namespace GGT.Recovery.States
{
    public static class RestoredSaveSlotRemovalCodex
    {
        [Restores("Core.Serialization.SerializationManager", "Delete")]
        public static void Delete(SerializationManager self, string filename, TownProfileInfo profile)
        {
            SerializationManager.__f_m_saveLoad(self)?.DeleteFile(filename, profile);
        }

        [Restores("Core.Saving.LoadSaveManager", "Delete")]
        public static void Delete(LoadSaveManager self, LoadSaveManager.SlotRef slot)
        {
            if (slot.Index == -1) return;
            var serialization = SerializationManager.Instance;
            string filename = self.GetFileName(slot.Index, slot.IsAutoSave);
            serialization.Delete(filename, self.ActiveTownProfile);
            var slots = slot.IsAutoSave ? self.m_autoSaveSlots : self.m_saveSlots;
            slots[slot.Index].ErrorCode = (SaveErrorCode)3;
        }
    }
}
