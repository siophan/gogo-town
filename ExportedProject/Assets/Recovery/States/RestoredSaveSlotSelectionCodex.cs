using Core.Saving;

namespace GGT.Recovery.States
{
    public static class RestoredSaveSlotSelectionCodex
    {
        // Native 0x1808E6170: scan actual array length, accepting Autosave or error 3.
        [Restores("Core.Saving.LoadSaveManager", "GetNextValidSaveSlot")]
        public static int Next(LoadSaveManager self)
        {
            var slots = self.m_saveSlots;
            int length = slots.Length;
            for (int i = 0; i < length; i++)
                if ((int)slots[i].SlotType == 1 || (int)slots[i].ErrorCode == 3)
                    return i;
            return -1;
        }

        // Native Dictionary.Clear is inlined before the save-on-exit flag write.
        [Restores("Core.Saving.LoadSaveManager", "ClearCanDoOnExitAutoSave")]
        public static void ClearExit(LoadSaveManager self)
        {
            self.m_cachedStartPlayerPositions.Clear();
            self.m_saveOnExit = false;
        }

        [Restores("Core.Saving.LoadSaveManager", "ClearAllAutosaveFlags")]
        public static void ClearAll(LoadSaveManager self)
        {
            self.m_startAutosave = false;
            self.ClearCanDoOnExitAutoSave();
        }
    }
}
