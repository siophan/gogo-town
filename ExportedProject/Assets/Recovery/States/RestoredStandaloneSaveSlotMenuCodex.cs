using Core.Debugging;
using Core.Managers;
using Core.Saving;
using Core.UI.Menus.LoadSave;
using GGT.Recovery.UI;

namespace GGT.Recovery.States
{
    public static class RestoredStandaloneSaveSlotMenuCodex
    {
        [Restores("Core.UI.Menus.LoadSave.UIMenu_LoadSave", "OnActivateInternal")]
        public static void Activate(UIMenu_LoadSave self, bool saveDesiredState)
        {
            RestoredUIMenuController.OnActivateInternal(self, saveDesiredState);
            self.Refresh();
            if (!SingletonManager<LoadSaveManager>.Instance.CanAutoSave())
                Log.Error((object)"Technically we are unable to save in the current state...", null);
        }
    }
}
