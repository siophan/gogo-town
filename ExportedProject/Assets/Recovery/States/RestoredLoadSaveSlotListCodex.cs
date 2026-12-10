using System;
using System.Collections.Generic;
using Core.Saving;
using Core.UI.Menus.LoadSave;

namespace GGT.Recovery.States
{
    public static class RestoredLoadSaveSlotListCodex
    {
        [Restores("Core.UI.Menus.LoadSave.UIV_LoadSaveItem/Data", ".ctor")]
        public static void Construct(UIV_LoadSaveItem.Data self, UIV_LoadSavePanel panel,
            LoadSaveManager.SlotRef slot, SaveMetaData save)
        {
            self.Ref = slot;
            self.SaveData = save;
            self.Panel = panel;
        }

        [Restores("Core.UI.Menus.LoadSave.UIV_LoadSaveItem/Data", "get_DisplayName")]
        public static string DisplayName(UIV_LoadSaveItem.Data self) =>
            self.Ref.Index == -1 ? string.Empty : self.SaveData.DateTime.ToString("G");

        [Restores("Core.UI.Menus.LoadSave.UIMenu_LoadSave", "CollateData")]
        public static List<UIV_LoadSaveItem.Data> Collate(UIMenu_LoadSave self) =>
            Collect((int)self.m_mode, null, false);

        [Restores("Core.UI.Menus.LoadSave.UIV_LoadSavePanel", "CollateData")]
        public static List<UIV_LoadSaveItem.Data> Collate(UIV_LoadSavePanel self) =>
            Collect((int)self.m_mode, self, true);

        private static List<UIV_LoadSaveItem.Data> Collect(int mode, UIV_LoadSavePanel panel, bool insertNewSlotAtStart)
        {
            var result = new List<UIV_LoadSaveItem.Data>();
            switch (mode)
            {
                case 0:
                    break;
                case 1:
                    AddVisible(result, panel, LoadSaveManager.Instance.m_saveSlots, false);
                    break;
                case 2:
                    AddVisible(result, panel, LoadSaveManager.Instance.m_saveSlots, false);
                    AddVisible(result, panel, LoadSaveManager.Instance.m_autoSaveSlots, true);
                    break;
                default:
                    throw new ArgumentOutOfRangeException();
            }

            result.Sort((a, b) => b.SaveData.Date.CompareTo(a.SaveData.Date));
            if (mode == 1)
            {
                var empty = new UIV_LoadSaveItem.Data(panel, LoadSaveManager.EmptySlotRef, default);
                if (insertNewSlotAtStart) result.Insert(0, empty);
                else result.Add(empty);
            }
            return result;
        }

        private static void AddVisible(List<UIV_LoadSaveItem.Data> rows, UIV_LoadSavePanel panel, SaveMetaData[] slots, bool autosave)
        {
            for (int i = 0; i < slots.Length; i++)
                if (slots[i].CanDisplay)
                    rows.Add(new UIV_LoadSaveItem.Data(panel, new LoadSaveManager.SlotRef(i, autosave), slots[i]));
        }
    }
}
