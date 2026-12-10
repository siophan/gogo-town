using Core.Managers;
using Core.Managers.Common;
using Core.Saving;
using Core.States;
using Core.UI.Menus.FrontEnd;
using Core.UI.Visuals.Buttons;

namespace GGT.Recovery.States
{
    public static class RestoredFrontEndContinueCodex
    {
        [Restores("Core.UI.Menus.FrontEnd.UIMenu_FrontEnd", "INPUT_OnContinue")]
        public static void Continue(UIMenu_FrontEnd self, UIV_ButtonWrapper button)
        {
            var save = SingletonManager<LoadSaveManager>.Instance;
            if (save.TryGetLatestSlotRef(out var slot) || slot.Index == -1)
            {
                save.BeginLoad(slot);
                return;
            }

            if (SingletonManager<LoadSaveManager>.Instance.ActiveTownProfile == null)
            {
                return;
            }
            var world = SingletonManager<LoadSaveManager>.Instance.ActiveTownProfile.Data;
            if (!world)
            {
                return;
            }
            GameState_Run_In.GetActiveGameMode().SetMode(
                SingletonManager<LoadSaveManager>.Instance.ActiveTownProfile.Data);
            SingletonManager<GameManager>.Instance.StateMachine.SetState<GameState_Run_In>();
        }
    }
}
