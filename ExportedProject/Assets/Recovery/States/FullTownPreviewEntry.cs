using System.Linq;
using Core.Level;
using Core.Managers;
using Core.Managers.Common;
using Core.Player;
using Core.Saving;
using Core.UI;
using Core.UI.Customisation;
using Core.UI.GameMenu;
using Core.UI.Menus.FrontEnd;
using Core.UI.Menus.ModeSelect;
using Core.UI.Menus.Prompt;
using Core.UI.Menus.TownCreate;
using UnityEngine;
using UnityEngine.EventSystems;

namespace GGT.Recovery.Menus
{
    // Called exclusively by the opt-in graphical editor preview.
    public static class FullTownPreviewEntry
    {
        static int step;
        static bool Submit(GameObject button)
        {
            var events = SingletonManager<PlayerManager>.Instance.LocalPrimaryPlayerWrapper.m_eventSystem;
            return button.activeInHierarchy && ExecuteEvents.Execute(button, new BaseEventData(events), ExecuteEvents.submitHandler);
        }

        public static bool Advance()
        {
            var game = SingletonManager<GameManager>.s_instance;
            var ui = SingletonManager<UIManager>.s_instance;
            if (game == null || ui == null || !game.SKU || game.SKU.name != "SKUDataSetup_GGT") return false;
            var stack = ui.m_primaryStack;
            if (stack == null) return false;
            const Core.UI.UIBehaviour.ETransitioningState visible = Core.UI.UIBehaviour.ETransitioningState.True;
            if (step == 0 && stack.GetTopInstance<UIMenu_FrontEnd>() is UIMenu_FrontEnd front && front.HasFocus && front.m_active == visible)
            {
                if (front.m_gameMenu.TryGetActiveButton(UIV_GameMenu.ELabelButtons.New, out var item) && Submit(item.Button.gameObject)) step++;
            }
            else if (step == 1 && stack.GetTopInstance<UIMenu_ModeSelect>() is UIMenu_ModeSelect mode && mode.HasFocus && mode.m_active == visible)
            {
                var card = mode.m_activeItems.FirstOrDefault(x => x.WorldData && x.WorldData.name == "WorldData_GGT");
                if (card && Submit(card.Button.gameObject)) step++;
            }
            else if (step == 2 && stack.GetTopInstance<UIMenu_TownCreate>() is UIMenu_TownCreate create && create.HasFocus && create.m_active == visible)
            {
                create.m_textInput.m_inputField.text = "GGT Preview";
                if (Submit(create.m_submitButton.Button.gameObject)) step++;
            }
            else if (step == 3 && stack.GetTopInstance<UIMenu_Prompt>() is UIMenu_Prompt prompt && prompt.HasFocus && prompt.m_active == visible && prompt.m_buttonList.Count == 2)
            {
                if (Submit(prompt.m_buttonList[1].Button.gameObject)) step++;
            }
            else if (step == 4)
            {
                var player = SingletonManager<PlayerManager>.Instance.LocalPrimaryPlayerWrapper;
                if (player == null || player.ActorId <= 0) return false;
                if (SingletonManager<LoadSaveManager>.Instance.ActiveTownProfile?.Data?.name != "WorldData_GGT") return false;
                var custom = Object.FindObjectsByType<UIMenu_Customisation>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                    .FirstOrDefault(menu => menu.IsOpen && menu.m_active == visible);
                if (custom)
                {
                    if (custom.m_confirmContainer.activeSelf) Submit(custom.m_confirmButton.Button.gameObject);
                    else custom.INPUT_OnCancel(default);
                    return false;
                }
                return !CustomisationSequenceHelper.IsOnCustomisationLevel(player.LocalId) && SingletonManager<RuntimeManager>.Instance.RuntimeState == RuntimeManager.ERuntimeState.Ready;
            }
            return false;
        }
    }
}
