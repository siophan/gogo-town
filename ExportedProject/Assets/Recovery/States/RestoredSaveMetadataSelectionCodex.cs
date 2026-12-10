using System;
using Core.Saving;

namespace GGT.Recovery.States
{
    public static class RestoredSaveMetadataSelectionCodex
    {
        const string T = "Core.Saving.LoadSaveManager";

        [Restores(T, "HasValidSave")]
        public static bool HasValid(LoadSaveManager self)
        {
            var autos = self.m_autoSaveSlots;
            for (int i = 0; i < autos.Length; i++)
                if (autos[i].ErrorCode == 0) return true;
            var manual = self.m_saveSlots;
            for (int i = 0; i < manual.Length; i++)
                if (manual[i].ErrorCode == 0) return true;
            return false;
        }

        [Restores(T, "GetSaveMeta")]
        public static SaveMetaData Get(LoadSaveManager self, LoadSaveManager.SlotRef slot)
            => (slot.IsAutoSave ? self.m_autoSaveSlots : self.m_saveSlots)[slot.Index];

        [Restores(T, "GetNextAutosaveSlot")]
        public static int NextAuto(LoadSaveManager self)
        {
            int selected = -1;
            DateTime oldest = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            bool first = true;
            for (int i = 0; i < self.m_autoSaveSlots.Length; i++)
            {
                if (self.m_autoSaveSlots[i].ErrorCode != 0) return i;
                var date = self.m_autoSaveSlots[i].DateTime;
                if (first || date < oldest)
                {
                    selected = i;
                    oldest = date;
                    first = false;
                }
            }
            return selected;
        }

        [Restores(T, "TryGetLatestSlotRef")]
        public static bool Latest(LoadSaveManager self, out LoadSaveManager.SlotRef slot)
        {
            int selected = -1;
            bool automatic = false;
            // Native DateTime static offset +0x20 is UnixEpoch, not MinValue (+0x10).
            var latest = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            for (int i = 0; i < self.m_saveSlots.Length; i++)
            {
                var meta = self.m_saveSlots[i];
                if (meta.ErrorCode == 0 && DateTime.FromFileTime(meta.Date) > latest)
                {
                    selected = i;
                    latest = DateTime.FromFileTime(meta.Date);
                }
            }
            for (int i = 0; i < self.m_autoSaveSlots.Length; i++)
            {
                var meta = self.m_autoSaveSlots[i];
                if (meta.ErrorCode == 0 && DateTime.FromFileTime(meta.Date) > latest)
                {
                    selected = i;
                    automatic = true;
                    latest = DateTime.FromFileTime(meta.Date);
                }
            }
            // The native out value is written only after both scans, including failure.
            slot = selected < 0 ? default : new LoadSaveManager.SlotRef(selected, automatic);
            return selected >= 0;
        }
    }
}
