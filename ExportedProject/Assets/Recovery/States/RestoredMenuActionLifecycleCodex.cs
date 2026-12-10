using Core.UI;
using GGT.Recovery.UI;
namespace GGT.Recovery.States
{
    public static class RestoredMenuActionLifecycleCodex
    {
        [Restores("Core.UI.ActionMapMenu", "OnActivateInternal")]
        public static void Activate(ActionMapMenu self, bool saveDesiredState)
        {
            RestoredUIMenuController.OnActivateInternal(self, saveDesiredState);
            ActionMapMenu.IActionMapMenu.PushMap(self.OwnerActorId, self);
        }
        [Restores("Core.UI.ActionMapMenu", "OnDeactivateInternal")]
        public static void Deactivate(ActionMapMenu self, bool saveDesiredState)
        {
            RestoredUIMenuController.OnDeactivateInternal(self, saveDesiredState);
            ActionMapMenu.IActionMapMenu.PopMap(self.OwnerActorId, self);
        }
    }
}
