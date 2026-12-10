using System.Collections.Generic;
using Core.Input.Wrapper;
using Core.UI.Menus.Phone.AppMenus.TownInfo;
using Core.UI.Visuals.Buttons;
using Core.Utils;

namespace GGT.Recovery.States
{
    public static class RestoredTownSearchBindingsCodex
    {
        private const string Target = "Core.UI.Menus.Phone.AppMenus.TownInfo.UIV_TownInfoSearch";

        [Restores(Target, ".ctor")]
        public static void Initialize(UIV_TownInfoSearch search)
        {
            search.m_activeButtons = new List<UIV_ToggleButton>();
            search.m_sortButtons = new List<UIV_ToggleButton>();
            search.m_filterButtons = new List<UIV_ToggleButton>();
            search.OnOpen = new Callback();
            search.OnClose = new Callback();
            search.OnSearchComplete = new Callback();
        }

        [Restores(Target, "RegisterEventsInternal")]
        public static void Register(UIV_TownInfoSearch search)
        {
            search.m_filterButton.OnSubmitted.AddListener(search.EVENT_OnFilter);
            search.m_searchField.OnTextChanged.AddListener(search.EVENT_OnSearchChanged);
            search.m_searchField.OnEditComplete.AddListener(search.EVENT_OnSearchComplete);
            search.OwnerPlayer.m_actions.AddEventListener(search.m_searchPrompt.m_actionReference.action,
                search.INPUT_OnSearch, (PlayerInputActions.EEventType)4, true);
        }

        [Restores(Target, "DeregisterEventsInternal")]
        public static void Deregister(UIV_TownInfoSearch search)
        {
            search.m_filterButton.OnSubmitted.RemoveListener(search.EVENT_OnFilter);
            search.m_searchField.OnTextChanged.RemoveListener(search.EVENT_OnSearchChanged);
            search.m_searchField.OnEditComplete.RemoveListener(search.EVENT_OnSearchComplete);
            search.OwnerPlayer.m_actions.RemoveEventListener(search.m_searchPrompt.m_actionReference.action,
                search.INPUT_OnSearch, (PlayerInputActions.EEventType)4, true);
        }
    }
}
