using Core.UI.Menus.LoadSave;

namespace GGT.Recovery.States
{
    public static class RestoredLoadSaveRowDeleteCodex
    {
        [Restores("Core.UI.Menus.LoadSave.UIV_LoadSaveItem", "EVENT_OnDeleted")]
        public static void Delete(UIV_LoadSaveItem self)
        {
            if (self.BindTarget.Panel)
            {
                self.BindTarget.Panel.TryDeleteSlot(self);
            }
        }
    }
}
