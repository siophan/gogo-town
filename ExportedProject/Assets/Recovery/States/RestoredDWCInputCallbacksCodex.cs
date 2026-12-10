namespace GGT.Recovery.States
{
    public static class RestoredDWCInputCallbacksCodex
    {

        [Restores("DWC_Input/PlayerActions", "AddCallbacks")]
        public static void PlayerAdd(ref DWC_Input.PlayerActions self, DWC_Input.IPlayerActions instance)
        {
            if (instance == null || DWC_Input.__f_m_PlayerActionsCallbackInterfaces(DWC_Input.PlayerActions.__f_m_Wrapper(ref self)).Contains(instance))
            {
                return;
            }

            DWC_Input.__f_m_PlayerActionsCallbackInterfaces(DWC_Input.PlayerActions.__f_m_Wrapper(ref self)).Add(instance);
            self.Interact_1UNUSED.started += instance.OnInteract_1UNUSED;
            self.Interact_1UNUSED.performed += instance.OnInteract_1UNUSED;
            self.Interact_1UNUSED.canceled += instance.OnInteract_1UNUSED;
            self.Interact_2.started += instance.OnInteract_2;
            self.Interact_2.performed += instance.OnInteract_2;
            self.Interact_2.canceled += instance.OnInteract_2;
            self.Interact_3.started += instance.OnInteract_3;
            self.Interact_3.performed += instance.OnInteract_3;
            self.Interact_3.canceled += instance.OnInteract_3;
            self.Interact_4.started += instance.OnInteract_4;
            self.Interact_4.performed += instance.OnInteract_4;
            self.Interact_4.canceled += instance.OnInteract_4;
            self.ToggleInventory.started += instance.OnToggleInventory;
            self.ToggleInventory.performed += instance.OnToggleInventory;
            self.ToggleInventory.canceled += instance.OnToggleInventory;
            self.Emote_Begin.started += instance.OnEmote_Begin;
            self.Emote_Begin.performed += instance.OnEmote_Begin;
            self.Emote_Begin.canceled += instance.OnEmote_Begin;
            self.Emote_Cancel.started += instance.OnEmote_Cancel;
            self.Emote_Cancel.performed += instance.OnEmote_Cancel;
            self.Emote_Cancel.canceled += instance.OnEmote_Cancel;
            self.ActionStage_Begin.started += instance.OnActionStage_Begin;
            self.ActionStage_Begin.performed += instance.OnActionStage_Begin;
            self.ActionStage_Begin.canceled += instance.OnActionStage_Begin;
            self.RadioSkip.started += instance.OnRadioSkip;
            self.RadioSkip.performed += instance.OnRadioSkip;
            self.RadioSkip.canceled += instance.OnRadioSkip;
            self.OpenMap.started += instance.OnOpenMap;
            self.OpenMap.performed += instance.OnOpenMap;
            self.OpenMap.canceled += instance.OnOpenMap;
            self.WithdrawPPV.started += instance.OnWithdrawPPV;
            self.WithdrawPPV.performed += instance.OnWithdrawPPV;
            self.WithdrawPPV.canceled += instance.OnWithdrawPPV;
            self.WithdrawPPT.started += instance.OnWithdrawPPT;
            self.WithdrawPPT.performed += instance.OnWithdrawPPT;
            self.WithdrawPPT.canceled += instance.OnWithdrawPPT;
        }

        [Restores("DWC_Input/PlayerActions", "UnregisterCallbacks")]
        public static void PlayerUnregister(ref DWC_Input.PlayerActions self, DWC_Input.IPlayerActions instance)
        {
            self.Interact_1UNUSED.started -= instance.OnInteract_1UNUSED;
            self.Interact_1UNUSED.performed -= instance.OnInteract_1UNUSED;
            self.Interact_1UNUSED.canceled -= instance.OnInteract_1UNUSED;
            self.Interact_2.started -= instance.OnInteract_2;
            self.Interact_2.performed -= instance.OnInteract_2;
            self.Interact_2.canceled -= instance.OnInteract_2;
            self.Interact_3.started -= instance.OnInteract_3;
            self.Interact_3.performed -= instance.OnInteract_3;
            self.Interact_3.canceled -= instance.OnInteract_3;
            self.Interact_4.started -= instance.OnInteract_4;
            self.Interact_4.performed -= instance.OnInteract_4;
            self.Interact_4.canceled -= instance.OnInteract_4;
            self.ToggleInventory.started -= instance.OnToggleInventory;
            self.ToggleInventory.performed -= instance.OnToggleInventory;
            self.ToggleInventory.canceled -= instance.OnToggleInventory;
            self.Emote_Begin.started -= instance.OnEmote_Begin;
            self.Emote_Begin.performed -= instance.OnEmote_Begin;
            self.Emote_Begin.canceled -= instance.OnEmote_Begin;
            self.Emote_Cancel.started -= instance.OnEmote_Cancel;
            self.Emote_Cancel.performed -= instance.OnEmote_Cancel;
            self.Emote_Cancel.canceled -= instance.OnEmote_Cancel;
            self.ActionStage_Begin.started -= instance.OnActionStage_Begin;
            self.ActionStage_Begin.performed -= instance.OnActionStage_Begin;
            self.ActionStage_Begin.canceled -= instance.OnActionStage_Begin;
            self.RadioSkip.started -= instance.OnRadioSkip;
            self.RadioSkip.performed -= instance.OnRadioSkip;
            self.RadioSkip.canceled -= instance.OnRadioSkip;
            self.OpenMap.started -= instance.OnOpenMap;
            self.OpenMap.performed -= instance.OnOpenMap;
            self.OpenMap.canceled -= instance.OnOpenMap;
            self.WithdrawPPV.started -= instance.OnWithdrawPPV;
            self.WithdrawPPV.performed -= instance.OnWithdrawPPV;
            self.WithdrawPPV.canceled -= instance.OnWithdrawPPV;
            self.WithdrawPPT.started -= instance.OnWithdrawPPT;
            self.WithdrawPPT.performed -= instance.OnWithdrawPPT;
            self.WithdrawPPT.canceled -= instance.OnWithdrawPPT;
        }

        [Restores("DWC_Input/PlayerActions", "RemoveCallbacks")]
        public static void PlayerRemove(ref DWC_Input.PlayerActions self, DWC_Input.IPlayerActions instance)
        {
            if (DWC_Input.__f_m_PlayerActionsCallbackInterfaces(DWC_Input.PlayerActions.__f_m_Wrapper(ref self)).Remove(instance))
            {
                self.UnregisterCallbacks(instance);
            }
        }

        [Restores("DWC_Input/PlayerActions", "SetCallbacks")]
        public static void PlayerSet(ref DWC_Input.PlayerActions self, DWC_Input.IPlayerActions instance)
        {
            foreach (var previous in DWC_Input.__f_m_PlayerActionsCallbackInterfaces(DWC_Input.PlayerActions.__f_m_Wrapper(ref self)))
            {
                self.UnregisterCallbacks(previous);
            }

            DWC_Input.__f_m_PlayerActionsCallbackInterfaces(DWC_Input.PlayerActions.__f_m_Wrapper(ref self)).Clear();
            self.AddCallbacks(instance);
        }

        [Restores("DWC_Input/PlayerVehicleActions", "AddCallbacks")]
        public static void PlayerVehicleAdd(ref DWC_Input.PlayerVehicleActions self, DWC_Input.IPlayerVehicleActions instance)
        {
            if (instance == null || DWC_Input.__f_m_PlayerVehicleActionsCallbackInterfaces(DWC_Input.PlayerVehicleActions.__f_m_Wrapper(ref self)).Contains(instance))
            {
                return;
            }

            DWC_Input.__f_m_PlayerVehicleActionsCallbackInterfaces(DWC_Input.PlayerVehicleActions.__f_m_Wrapper(ref self)).Add(instance);
            self.Interact_2.started += instance.OnInteract_2;
            self.Interact_2.performed += instance.OnInteract_2;
            self.Interact_2.canceled += instance.OnInteract_2;
            self.Horn.started += instance.OnHorn;
            self.Horn.performed += instance.OnHorn;
            self.Horn.canceled += instance.OnHorn;
            self.Action.started += instance.OnAction;
            self.Action.performed += instance.OnAction;
            self.Action.canceled += instance.OnAction;
            self.Brake.started += instance.OnBrake;
            self.Brake.performed += instance.OnBrake;
            self.Brake.canceled += instance.OnBrake;
            self.Drift.started += instance.OnDrift;
            self.Drift.performed += instance.OnDrift;
            self.Drift.canceled += instance.OnDrift;
            self.DockVehicle.started += instance.OnDockVehicle;
            self.DockVehicle.performed += instance.OnDockVehicle;
            self.DockVehicle.canceled += instance.OnDockVehicle;
            self.StorePPV.started += instance.OnStorePPV;
            self.StorePPV.performed += instance.OnStorePPV;
            self.StorePPV.canceled += instance.OnStorePPV;
        }

        [Restores("DWC_Input/PlayerVehicleActions", "UnregisterCallbacks")]
        public static void PlayerVehicleUnregister(ref DWC_Input.PlayerVehicleActions self, DWC_Input.IPlayerVehicleActions instance)
        {
            self.Interact_2.started -= instance.OnInteract_2;
            self.Interact_2.performed -= instance.OnInteract_2;
            self.Interact_2.canceled -= instance.OnInteract_2;
            self.Horn.started -= instance.OnHorn;
            self.Horn.performed -= instance.OnHorn;
            self.Horn.canceled -= instance.OnHorn;
            self.Action.started -= instance.OnAction;
            self.Action.performed -= instance.OnAction;
            self.Action.canceled -= instance.OnAction;
            self.Brake.started -= instance.OnBrake;
            self.Brake.performed -= instance.OnBrake;
            self.Brake.canceled -= instance.OnBrake;
            self.Drift.started -= instance.OnDrift;
            self.Drift.performed -= instance.OnDrift;
            self.Drift.canceled -= instance.OnDrift;
            self.DockVehicle.started -= instance.OnDockVehicle;
            self.DockVehicle.performed -= instance.OnDockVehicle;
            self.DockVehicle.canceled -= instance.OnDockVehicle;
            self.StorePPV.started -= instance.OnStorePPV;
            self.StorePPV.performed -= instance.OnStorePPV;
            self.StorePPV.canceled -= instance.OnStorePPV;
        }

        [Restores("DWC_Input/PlayerVehicleActions", "RemoveCallbacks")]
        public static void PlayerVehicleRemove(ref DWC_Input.PlayerVehicleActions self, DWC_Input.IPlayerVehicleActions instance)
        {
            if (DWC_Input.__f_m_PlayerVehicleActionsCallbackInterfaces(DWC_Input.PlayerVehicleActions.__f_m_Wrapper(ref self)).Remove(instance))
            {
                self.UnregisterCallbacks(instance);
            }
        }

        [Restores("DWC_Input/PlayerVehicleActions", "SetCallbacks")]
        public static void PlayerVehicleSet(ref DWC_Input.PlayerVehicleActions self, DWC_Input.IPlayerVehicleActions instance)
        {
            foreach (var previous in DWC_Input.__f_m_PlayerVehicleActionsCallbackInterfaces(DWC_Input.PlayerVehicleActions.__f_m_Wrapper(ref self)))
            {
                self.UnregisterCallbacks(previous);
            }

            DWC_Input.__f_m_PlayerVehicleActionsCallbackInterfaces(DWC_Input.PlayerVehicleActions.__f_m_Wrapper(ref self)).Clear();
            self.AddCallbacks(instance);
        }

        [Restores("DWC_Input/UIActions", "AddCallbacks")]
        public static void UIAdd(ref DWC_Input.UIActions self, DWC_Input.IUIActions instance)
        {
            if (instance == null || DWC_Input.__f_m_UIActionsCallbackInterfaces(DWC_Input.UIActions.__f_m_Wrapper(ref self)).Contains(instance))
            {
                return;
            }

            DWC_Input.__f_m_UIActionsCallbackInterfaces(DWC_Input.UIActions.__f_m_Wrapper(ref self)).Add(instance);
            self.Navigate.started += instance.OnNavigate;
            self.Navigate.performed += instance.OnNavigate;
            self.Navigate.canceled += instance.OnNavigate;
            self.Delete.started += instance.OnDelete;
            self.Delete.performed += instance.OnDelete;
            self.Delete.canceled += instance.OnDelete;
            self.Navigate_Up.started += instance.OnNavigate_Up;
            self.Navigate_Up.performed += instance.OnNavigate_Up;
            self.Navigate_Up.canceled += instance.OnNavigate_Up;
            self.Navigate_Left.started += instance.OnNavigate_Left;
            self.Navigate_Left.performed += instance.OnNavigate_Left;
            self.Navigate_Left.canceled += instance.OnNavigate_Left;
            self.Navigate_Down.started += instance.OnNavigate_Down;
            self.Navigate_Down.performed += instance.OnNavigate_Down;
            self.Navigate_Down.canceled += instance.OnNavigate_Down;
            self.Navigate_Right.started += instance.OnNavigate_Right;
            self.Navigate_Right.performed += instance.OnNavigate_Right;
            self.Navigate_Right.canceled += instance.OnNavigate_Right;
            self.Submit.started += instance.OnSubmit;
            self.Submit.performed += instance.OnSubmit;
            self.Submit.canceled += instance.OnSubmit;
            self.Cancel.started += instance.OnCancel;
            self.Cancel.performed += instance.OnCancel;
            self.Cancel.canceled += instance.OnCancel;
            self.Point.started += instance.OnPoint;
            self.Point.performed += instance.OnPoint;
            self.Point.canceled += instance.OnPoint;
            self.Click.started += instance.OnClick;
            self.Click.performed += instance.OnClick;
            self.Click.canceled += instance.OnClick;
            self.ScrollWheel.started += instance.OnScrollWheel;
            self.ScrollWheel.performed += instance.OnScrollWheel;
            self.ScrollWheel.canceled += instance.OnScrollWheel;
            self.ControllerScroll.started += instance.OnControllerScroll;
            self.ControllerScroll.performed += instance.OnControllerScroll;
            self.ControllerScroll.canceled += instance.OnControllerScroll;
            self.MiddleClick.started += instance.OnMiddleClick;
            self.MiddleClick.performed += instance.OnMiddleClick;
            self.MiddleClick.canceled += instance.OnMiddleClick;
            self.RightClick.started += instance.OnRightClick;
            self.RightClick.performed += instance.OnRightClick;
            self.RightClick.canceled += instance.OnRightClick;
            self.TrackedDevicePosition.started += instance.OnTrackedDevicePosition;
            self.TrackedDevicePosition.performed += instance.OnTrackedDevicePosition;
            self.TrackedDevicePosition.canceled += instance.OnTrackedDevicePosition;
            self.TrackedDeviceOrientation.started += instance.OnTrackedDeviceOrientation;
            self.TrackedDeviceOrientation.performed += instance.OnTrackedDeviceOrientation;
            self.TrackedDeviceOrientation.canceled += instance.OnTrackedDeviceOrientation;
            self.LeftTab.started += instance.OnLeftTab;
            self.LeftTab.performed += instance.OnLeftTab;
            self.LeftTab.canceled += instance.OnLeftTab;
            self.LeftSubTab.started += instance.OnLeftSubTab;
            self.LeftSubTab.performed += instance.OnLeftSubTab;
            self.LeftSubTab.canceled += instance.OnLeftSubTab;
            self.RightTab.started += instance.OnRightTab;
            self.RightTab.performed += instance.OnRightTab;
            self.RightTab.canceled += instance.OnRightTab;
            self.RightSubTab.started += instance.OnRightSubTab;
            self.RightSubTab.performed += instance.OnRightSubTab;
            self.RightSubTab.canceled += instance.OnRightSubTab;
            self.ControllerScrollL.started += instance.OnControllerScrollL;
            self.ControllerScrollL.performed += instance.OnControllerScrollL;
            self.ControllerScrollL.canceled += instance.OnControllerScrollL;
            self.AltSubmit.started += instance.OnAltSubmit;
            self.AltSubmit.performed += instance.OnAltSubmit;
            self.AltSubmit.canceled += instance.OnAltSubmit;
        }

        [Restores("DWC_Input/UIActions", "UnregisterCallbacks")]
        public static void UIUnregister(ref DWC_Input.UIActions self, DWC_Input.IUIActions instance)
        {
            self.Navigate.started -= instance.OnNavigate;
            self.Navigate.performed -= instance.OnNavigate;
            self.Navigate.canceled -= instance.OnNavigate;
            self.Delete.started -= instance.OnDelete;
            self.Delete.performed -= instance.OnDelete;
            self.Delete.canceled -= instance.OnDelete;
            self.Navigate_Up.started -= instance.OnNavigate_Up;
            self.Navigate_Up.performed -= instance.OnNavigate_Up;
            self.Navigate_Up.canceled -= instance.OnNavigate_Up;
            self.Navigate_Left.started -= instance.OnNavigate_Left;
            self.Navigate_Left.performed -= instance.OnNavigate_Left;
            self.Navigate_Left.canceled -= instance.OnNavigate_Left;
            self.Navigate_Down.started -= instance.OnNavigate_Down;
            self.Navigate_Down.performed -= instance.OnNavigate_Down;
            self.Navigate_Down.canceled -= instance.OnNavigate_Down;
            self.Navigate_Right.started -= instance.OnNavigate_Right;
            self.Navigate_Right.performed -= instance.OnNavigate_Right;
            self.Navigate_Right.canceled -= instance.OnNavigate_Right;
            self.Submit.started -= instance.OnSubmit;
            self.Submit.performed -= instance.OnSubmit;
            self.Submit.canceled -= instance.OnSubmit;
            self.Cancel.started -= instance.OnCancel;
            self.Cancel.performed -= instance.OnCancel;
            self.Cancel.canceled -= instance.OnCancel;
            self.Point.started -= instance.OnPoint;
            self.Point.performed -= instance.OnPoint;
            self.Point.canceled -= instance.OnPoint;
            self.Click.started -= instance.OnClick;
            self.Click.performed -= instance.OnClick;
            self.Click.canceled -= instance.OnClick;
            self.ScrollWheel.started -= instance.OnScrollWheel;
            self.ScrollWheel.performed -= instance.OnScrollWheel;
            self.ScrollWheel.canceled -= instance.OnScrollWheel;
            self.ControllerScroll.started -= instance.OnControllerScroll;
            self.ControllerScroll.performed -= instance.OnControllerScroll;
            self.ControllerScroll.canceled -= instance.OnControllerScroll;
            self.MiddleClick.started -= instance.OnMiddleClick;
            self.MiddleClick.performed -= instance.OnMiddleClick;
            self.MiddleClick.canceled -= instance.OnMiddleClick;
            self.RightClick.started -= instance.OnRightClick;
            self.RightClick.performed -= instance.OnRightClick;
            self.RightClick.canceled -= instance.OnRightClick;
            self.TrackedDevicePosition.started -= instance.OnTrackedDevicePosition;
            self.TrackedDevicePosition.performed -= instance.OnTrackedDevicePosition;
            self.TrackedDevicePosition.canceled -= instance.OnTrackedDevicePosition;
            self.TrackedDeviceOrientation.started -= instance.OnTrackedDeviceOrientation;
            self.TrackedDeviceOrientation.performed -= instance.OnTrackedDeviceOrientation;
            self.TrackedDeviceOrientation.canceled -= instance.OnTrackedDeviceOrientation;
            self.LeftTab.started -= instance.OnLeftTab;
            self.LeftTab.performed -= instance.OnLeftTab;
            self.LeftTab.canceled -= instance.OnLeftTab;
            self.LeftSubTab.started -= instance.OnLeftSubTab;
            self.LeftSubTab.performed -= instance.OnLeftSubTab;
            self.LeftSubTab.canceled -= instance.OnLeftSubTab;
            self.RightTab.started -= instance.OnRightTab;
            self.RightTab.performed -= instance.OnRightTab;
            self.RightTab.canceled -= instance.OnRightTab;
            self.RightSubTab.started -= instance.OnRightSubTab;
            self.RightSubTab.performed -= instance.OnRightSubTab;
            self.RightSubTab.canceled -= instance.OnRightSubTab;
            self.ControllerScrollL.started -= instance.OnControllerScrollL;
            self.ControllerScrollL.performed -= instance.OnControllerScrollL;
            self.ControllerScrollL.canceled -= instance.OnControllerScrollL;
            self.AltSubmit.started -= instance.OnAltSubmit;
            self.AltSubmit.performed -= instance.OnAltSubmit;
            self.AltSubmit.canceled -= instance.OnAltSubmit;
        }

        [Restores("DWC_Input/UIActions", "RemoveCallbacks")]
        public static void UIRemove(ref DWC_Input.UIActions self, DWC_Input.IUIActions instance)
        {
            if (DWC_Input.__f_m_UIActionsCallbackInterfaces(DWC_Input.UIActions.__f_m_Wrapper(ref self)).Remove(instance))
            {
                self.UnregisterCallbacks(instance);
            }
        }

        [Restores("DWC_Input/UIActions", "SetCallbacks")]
        public static void UISet(ref DWC_Input.UIActions self, DWC_Input.IUIActions instance)
        {
            foreach (var previous in DWC_Input.__f_m_UIActionsCallbackInterfaces(DWC_Input.UIActions.__f_m_Wrapper(ref self)))
            {
                self.UnregisterCallbacks(previous);
            }

            DWC_Input.__f_m_UIActionsCallbackInterfaces(DWC_Input.UIActions.__f_m_Wrapper(ref self)).Clear();
            self.AddCallbacks(instance);
        }

        [Restores("DWC_Input/UI_PhoneActions", "AddCallbacks")]
        public static void UI_PhoneAdd(ref DWC_Input.UI_PhoneActions self, DWC_Input.IUI_PhoneActions instance)
        {
            if (instance == null || DWC_Input.__f_m_UI_PhoneActionsCallbackInterfaces(DWC_Input.UI_PhoneActions.__f_m_Wrapper(ref self)).Contains(instance))
            {
                return;
            }

            DWC_Input.__f_m_UI_PhoneActionsCallbackInterfaces(DWC_Input.UI_PhoneActions.__f_m_Wrapper(ref self)).Add(instance);
            self.Cancel.started += instance.OnCancel;
            self.Cancel.performed += instance.OnCancel;
            self.Cancel.canceled += instance.OnCancel;
            self.Submit.started += instance.OnSubmit;
            self.Submit.performed += instance.OnSubmit;
            self.Submit.canceled += instance.OnSubmit;
            self.Point.started += instance.OnPoint;
            self.Point.performed += instance.OnPoint;
            self.Point.canceled += instance.OnPoint;
            self.Previous.started += instance.OnPrevious;
            self.Previous.performed += instance.OnPrevious;
            self.Previous.canceled += instance.OnPrevious;
            self.Next.started += instance.OnNext;
            self.Next.performed += instance.OnNext;
            self.Next.canceled += instance.OnNext;
            self.AltAction.started += instance.OnAltAction;
            self.AltAction.performed += instance.OnAltAction;
            self.AltAction.canceled += instance.OnAltAction;
            self.FeelingsToggle.started += instance.OnFeelingsToggle;
            self.FeelingsToggle.performed += instance.OnFeelingsToggle;
            self.FeelingsToggle.canceled += instance.OnFeelingsToggle;
            self.Close.started += instance.OnClose;
            self.Close.performed += instance.OnClose;
            self.Close.canceled += instance.OnClose;
            self.MapJumpToPlayer.started += instance.OnMapJumpToPlayer;
            self.MapJumpToPlayer.performed += instance.OnMapJumpToPlayer;
            self.MapJumpToPlayer.canceled += instance.OnMapJumpToPlayer;
            self.MusicThumbsDown.started += instance.OnMusicThumbsDown;
            self.MusicThumbsDown.performed += instance.OnMusicThumbsDown;
            self.MusicThumbsDown.canceled += instance.OnMusicThumbsDown;
            self.MusicThumbsUp.started += instance.OnMusicThumbsUp;
            self.MusicThumbsUp.performed += instance.OnMusicThumbsUp;
            self.MusicThumbsUp.canceled += instance.OnMusicThumbsUp;
            self.MusicShuffle.started += instance.OnMusicShuffle;
            self.MusicShuffle.performed += instance.OnMusicShuffle;
            self.MusicShuffle.canceled += instance.OnMusicShuffle;
            self.TownInfoFilter.started += instance.OnTownInfoFilter;
            self.TownInfoFilter.performed += instance.OnTownInfoFilter;
            self.TownInfoFilter.canceled += instance.OnTownInfoFilter;
            self.TownInfoSearch.started += instance.OnTownInfoSearch;
            self.TownInfoSearch.performed += instance.OnTownInfoSearch;
            self.TownInfoSearch.canceled += instance.OnTownInfoSearch;
            self.Next_Alt.started += instance.OnNext_Alt;
            self.Next_Alt.performed += instance.OnNext_Alt;
            self.Next_Alt.canceled += instance.OnNext_Alt;
            self.Previous_Alt.started += instance.OnPrevious_Alt;
            self.Previous_Alt.performed += instance.OnPrevious_Alt;
            self.Previous_Alt.canceled += instance.OnPrevious_Alt;
            self.LeaderboardPin.started += instance.OnLeaderboardPin;
            self.LeaderboardPin.performed += instance.OnLeaderboardPin;
            self.LeaderboardPin.canceled += instance.OnLeaderboardPin;
        }

        [Restores("DWC_Input/UI_PhoneActions", "UnregisterCallbacks")]
        public static void UI_PhoneUnregister(ref DWC_Input.UI_PhoneActions self, DWC_Input.IUI_PhoneActions instance)
        {
            self.Cancel.started -= instance.OnCancel;
            self.Cancel.performed -= instance.OnCancel;
            self.Cancel.canceled -= instance.OnCancel;
            self.Submit.started -= instance.OnSubmit;
            self.Submit.performed -= instance.OnSubmit;
            self.Submit.canceled -= instance.OnSubmit;
            self.Point.started -= instance.OnPoint;
            self.Point.performed -= instance.OnPoint;
            self.Point.canceled -= instance.OnPoint;
            self.Previous.started -= instance.OnPrevious;
            self.Previous.performed -= instance.OnPrevious;
            self.Previous.canceled -= instance.OnPrevious;
            self.Next.started -= instance.OnNext;
            self.Next.performed -= instance.OnNext;
            self.Next.canceled -= instance.OnNext;
            self.AltAction.started -= instance.OnAltAction;
            self.AltAction.performed -= instance.OnAltAction;
            self.AltAction.canceled -= instance.OnAltAction;
            self.FeelingsToggle.started -= instance.OnFeelingsToggle;
            self.FeelingsToggle.performed -= instance.OnFeelingsToggle;
            self.FeelingsToggle.canceled -= instance.OnFeelingsToggle;
            self.Close.started -= instance.OnClose;
            self.Close.performed -= instance.OnClose;
            self.Close.canceled -= instance.OnClose;
            self.MapJumpToPlayer.started -= instance.OnMapJumpToPlayer;
            self.MapJumpToPlayer.performed -= instance.OnMapJumpToPlayer;
            self.MapJumpToPlayer.canceled -= instance.OnMapJumpToPlayer;
            self.MusicThumbsDown.started -= instance.OnMusicThumbsDown;
            self.MusicThumbsDown.performed -= instance.OnMusicThumbsDown;
            self.MusicThumbsDown.canceled -= instance.OnMusicThumbsDown;
            self.MusicThumbsUp.started -= instance.OnMusicThumbsUp;
            self.MusicThumbsUp.performed -= instance.OnMusicThumbsUp;
            self.MusicThumbsUp.canceled -= instance.OnMusicThumbsUp;
            self.MusicShuffle.started -= instance.OnMusicShuffle;
            self.MusicShuffle.performed -= instance.OnMusicShuffle;
            self.MusicShuffle.canceled -= instance.OnMusicShuffle;
            self.TownInfoFilter.started -= instance.OnTownInfoFilter;
            self.TownInfoFilter.performed -= instance.OnTownInfoFilter;
            self.TownInfoFilter.canceled -= instance.OnTownInfoFilter;
            self.TownInfoSearch.started -= instance.OnTownInfoSearch;
            self.TownInfoSearch.performed -= instance.OnTownInfoSearch;
            self.TownInfoSearch.canceled -= instance.OnTownInfoSearch;
            self.Next_Alt.started -= instance.OnNext_Alt;
            self.Next_Alt.performed -= instance.OnNext_Alt;
            self.Next_Alt.canceled -= instance.OnNext_Alt;
            self.Previous_Alt.started -= instance.OnPrevious_Alt;
            self.Previous_Alt.performed -= instance.OnPrevious_Alt;
            self.Previous_Alt.canceled -= instance.OnPrevious_Alt;
            self.LeaderboardPin.started -= instance.OnLeaderboardPin;
            self.LeaderboardPin.performed -= instance.OnLeaderboardPin;
            self.LeaderboardPin.canceled -= instance.OnLeaderboardPin;
        }

        [Restores("DWC_Input/UI_PhoneActions", "RemoveCallbacks")]
        public static void UI_PhoneRemove(ref DWC_Input.UI_PhoneActions self, DWC_Input.IUI_PhoneActions instance)
        {
            if (DWC_Input.__f_m_UI_PhoneActionsCallbackInterfaces(DWC_Input.UI_PhoneActions.__f_m_Wrapper(ref self)).Remove(instance))
            {
                self.UnregisterCallbacks(instance);
            }
        }

        [Restores("DWC_Input/UI_PhoneActions", "SetCallbacks")]
        public static void UI_PhoneSet(ref DWC_Input.UI_PhoneActions self, DWC_Input.IUI_PhoneActions instance)
        {
            foreach (var previous in DWC_Input.__f_m_UI_PhoneActionsCallbackInterfaces(DWC_Input.UI_PhoneActions.__f_m_Wrapper(ref self)))
            {
                self.UnregisterCallbacks(previous);
            }

            DWC_Input.__f_m_UI_PhoneActionsCallbackInterfaces(DWC_Input.UI_PhoneActions.__f_m_Wrapper(ref self)).Clear();
            self.AddCallbacks(instance);
        }

        [Restores("DWC_Input/ToolActions", "AddCallbacks")]
        public static void ToolAdd(ref DWC_Input.ToolActions self, DWC_Input.IToolActions instance)
        {
            if (instance == null || DWC_Input.__f_m_ToolActionsCallbackInterfaces(DWC_Input.ToolActions.__f_m_Wrapper(ref self)).Contains(instance))
            {
                return;
            }

            DWC_Input.__f_m_ToolActionsCallbackInterfaces(DWC_Input.ToolActions.__f_m_Wrapper(ref self)).Add(instance);
            self.Interact_1.started += instance.OnInteract_1;
            self.Interact_1.performed += instance.OnInteract_1;
            self.Interact_1.canceled += instance.OnInteract_1;
            self.Interact_Drop.started += instance.OnInteract_Drop;
            self.Interact_Drop.performed += instance.OnInteract_Drop;
            self.Interact_Drop.canceled += instance.OnInteract_Drop;
            self.Interact_Cancel.started += instance.OnInteract_Cancel;
            self.Interact_Cancel.performed += instance.OnInteract_Cancel;
            self.Interact_Cancel.canceled += instance.OnInteract_Cancel;
            self.Interact_Use.started += instance.OnInteract_Use;
            self.Interact_Use.performed += instance.OnInteract_Use;
            self.Interact_Use.canceled += instance.OnInteract_Use;
            self.StorePPT.started += instance.OnStorePPT;
            self.StorePPT.performed += instance.OnStorePPT;
            self.StorePPT.canceled += instance.OnStorePPT;
        }

        [Restores("DWC_Input/ToolActions", "UnregisterCallbacks")]
        public static void ToolUnregister(ref DWC_Input.ToolActions self, DWC_Input.IToolActions instance)
        {
            self.Interact_1.started -= instance.OnInteract_1;
            self.Interact_1.performed -= instance.OnInteract_1;
            self.Interact_1.canceled -= instance.OnInteract_1;
            self.Interact_Drop.started -= instance.OnInteract_Drop;
            self.Interact_Drop.performed -= instance.OnInteract_Drop;
            self.Interact_Drop.canceled -= instance.OnInteract_Drop;
            self.Interact_Cancel.started -= instance.OnInteract_Cancel;
            self.Interact_Cancel.performed -= instance.OnInteract_Cancel;
            self.Interact_Cancel.canceled -= instance.OnInteract_Cancel;
            self.Interact_Use.started -= instance.OnInteract_Use;
            self.Interact_Use.performed -= instance.OnInteract_Use;
            self.Interact_Use.canceled -= instance.OnInteract_Use;
            self.StorePPT.started -= instance.OnStorePPT;
            self.StorePPT.performed -= instance.OnStorePPT;
            self.StorePPT.canceled -= instance.OnStorePPT;
        }

        [Restores("DWC_Input/ToolActions", "RemoveCallbacks")]
        public static void ToolRemove(ref DWC_Input.ToolActions self, DWC_Input.IToolActions instance)
        {
            if (DWC_Input.__f_m_ToolActionsCallbackInterfaces(DWC_Input.ToolActions.__f_m_Wrapper(ref self)).Remove(instance))
            {
                self.UnregisterCallbacks(instance);
            }
        }

        [Restores("DWC_Input/ToolActions", "SetCallbacks")]
        public static void ToolSet(ref DWC_Input.ToolActions self, DWC_Input.IToolActions instance)
        {
            foreach (var previous in DWC_Input.__f_m_ToolActionsCallbackInterfaces(DWC_Input.ToolActions.__f_m_Wrapper(ref self)))
            {
                self.UnregisterCallbacks(previous);
            }

            DWC_Input.__f_m_ToolActionsCallbackInterfaces(DWC_Input.ToolActions.__f_m_Wrapper(ref self)).Clear();
            self.AddCallbacks(instance);
        }

        [Restores("DWC_Input/UI_PlaceStructureActions", "AddCallbacks")]
        public static void UI_PlaceStructureAdd(ref DWC_Input.UI_PlaceStructureActions self, DWC_Input.IUI_PlaceStructureActions instance)
        {
            if (instance == null || DWC_Input.__f_m_UI_PlaceStructureActionsCallbackInterfaces(DWC_Input.UI_PlaceStructureActions.__f_m_Wrapper(ref self)).Contains(instance))
            {
                return;
            }

            DWC_Input.__f_m_UI_PlaceStructureActionsCallbackInterfaces(DWC_Input.UI_PlaceStructureActions.__f_m_Wrapper(ref self)).Add(instance);
            self.MoveCursor.started += instance.OnMoveCursor;
            self.MoveCursor.performed += instance.OnMoveCursor;
            self.MoveCursor.canceled += instance.OnMoveCursor;
            self.Action.started += instance.OnAction;
            self.Action.performed += instance.OnAction;
            self.Action.canceled += instance.OnAction;
            self.Rotate.started += instance.OnRotate;
            self.Rotate.performed += instance.OnRotate;
            self.Rotate.canceled += instance.OnRotate;
            self.JumpToZone.started += instance.OnJumpToZone;
            self.JumpToZone.performed += instance.OnJumpToZone;
            self.JumpToZone.canceled += instance.OnJumpToZone;
            self.ShowZoneStructures.started += instance.OnShowZoneStructures;
            self.ShowZoneStructures.performed += instance.OnShowZoneStructures;
            self.ShowZoneStructures.canceled += instance.OnShowZoneStructures;
            self.Delete.started += instance.OnDelete;
            self.Delete.performed += instance.OnDelete;
            self.Delete.canceled += instance.OnDelete;
            self.AltNext.started += instance.OnAltNext;
            self.AltNext.performed += instance.OnAltNext;
            self.AltNext.canceled += instance.OnAltNext;
            self.AltPrev.started += instance.OnAltPrev;
            self.AltPrev.performed += instance.OnAltPrev;
            self.AltPrev.canceled += instance.OnAltPrev;
            self.EnterGroup.started += instance.OnEnterGroup;
            self.EnterGroup.performed += instance.OnEnterGroup;
            self.EnterGroup.canceled += instance.OnEnterGroup;
            self.ExitGroup.started += instance.OnExitGroup;
            self.ExitGroup.performed += instance.OnExitGroup;
            self.ExitGroup.canceled += instance.OnExitGroup;
            self.Eyedropper.started += instance.OnEyedropper;
            self.Eyedropper.performed += instance.OnEyedropper;
            self.Eyedropper.canceled += instance.OnEyedropper;
            self.ColourPicker.started += instance.OnColourPicker;
            self.ColourPicker.performed += instance.OnColourPicker;
            self.ColourPicker.canceled += instance.OnColourPicker;
            self.CycleVariants.started += instance.OnCycleVariants;
            self.CycleVariants.performed += instance.OnCycleVariants;
            self.CycleVariants.canceled += instance.OnCycleVariants;
            self.CycleTargets.started += instance.OnCycleTargets;
            self.CycleTargets.performed += instance.OnCycleTargets;
            self.CycleTargets.canceled += instance.OnCycleTargets;
            self.ToggleHighlight.started += instance.OnToggleHighlight;
            self.ToggleHighlight.performed += instance.OnToggleHighlight;
            self.ToggleHighlight.canceled += instance.OnToggleHighlight;
            self.CycleColours.started += instance.OnCycleColours;
            self.CycleColours.performed += instance.OnCycleColours;
            self.CycleColours.canceled += instance.OnCycleColours;
            self.Rebuy.started += instance.OnRebuy;
            self.Rebuy.performed += instance.OnRebuy;
            self.Rebuy.canceled += instance.OnRebuy;
        }

        [Restores("DWC_Input/UI_PlaceStructureActions", "UnregisterCallbacks")]
        public static void UI_PlaceStructureUnregister(ref DWC_Input.UI_PlaceStructureActions self, DWC_Input.IUI_PlaceStructureActions instance)
        {
            self.MoveCursor.started -= instance.OnMoveCursor;
            self.MoveCursor.performed -= instance.OnMoveCursor;
            self.MoveCursor.canceled -= instance.OnMoveCursor;
            self.Action.started -= instance.OnAction;
            self.Action.performed -= instance.OnAction;
            self.Action.canceled -= instance.OnAction;
            self.Rotate.started -= instance.OnRotate;
            self.Rotate.performed -= instance.OnRotate;
            self.Rotate.canceled -= instance.OnRotate;
            self.JumpToZone.started -= instance.OnJumpToZone;
            self.JumpToZone.performed -= instance.OnJumpToZone;
            self.JumpToZone.canceled -= instance.OnJumpToZone;
            self.ShowZoneStructures.started -= instance.OnShowZoneStructures;
            self.ShowZoneStructures.performed -= instance.OnShowZoneStructures;
            self.ShowZoneStructures.canceled -= instance.OnShowZoneStructures;
            self.Delete.started -= instance.OnDelete;
            self.Delete.performed -= instance.OnDelete;
            self.Delete.canceled -= instance.OnDelete;
            self.AltNext.started -= instance.OnAltNext;
            self.AltNext.performed -= instance.OnAltNext;
            self.AltNext.canceled -= instance.OnAltNext;
            self.AltPrev.started -= instance.OnAltPrev;
            self.AltPrev.performed -= instance.OnAltPrev;
            self.AltPrev.canceled -= instance.OnAltPrev;
            self.EnterGroup.started -= instance.OnEnterGroup;
            self.EnterGroup.performed -= instance.OnEnterGroup;
            self.EnterGroup.canceled -= instance.OnEnterGroup;
            self.ExitGroup.started -= instance.OnExitGroup;
            self.ExitGroup.performed -= instance.OnExitGroup;
            self.ExitGroup.canceled -= instance.OnExitGroup;
            self.Eyedropper.started -= instance.OnEyedropper;
            self.Eyedropper.performed -= instance.OnEyedropper;
            self.Eyedropper.canceled -= instance.OnEyedropper;
            self.ColourPicker.started -= instance.OnColourPicker;
            self.ColourPicker.performed -= instance.OnColourPicker;
            self.ColourPicker.canceled -= instance.OnColourPicker;
            self.CycleVariants.started -= instance.OnCycleVariants;
            self.CycleVariants.performed -= instance.OnCycleVariants;
            self.CycleVariants.canceled -= instance.OnCycleVariants;
            self.CycleTargets.started -= instance.OnCycleTargets;
            self.CycleTargets.performed -= instance.OnCycleTargets;
            self.CycleTargets.canceled -= instance.OnCycleTargets;
            self.ToggleHighlight.started -= instance.OnToggleHighlight;
            self.ToggleHighlight.performed -= instance.OnToggleHighlight;
            self.ToggleHighlight.canceled -= instance.OnToggleHighlight;
            self.CycleColours.started -= instance.OnCycleColours;
            self.CycleColours.performed -= instance.OnCycleColours;
            self.CycleColours.canceled -= instance.OnCycleColours;
            self.Rebuy.started -= instance.OnRebuy;
            self.Rebuy.performed -= instance.OnRebuy;
            self.Rebuy.canceled -= instance.OnRebuy;
        }

        [Restores("DWC_Input/UI_PlaceStructureActions", "RemoveCallbacks")]
        public static void UI_PlaceStructureRemove(ref DWC_Input.UI_PlaceStructureActions self, DWC_Input.IUI_PlaceStructureActions instance)
        {
            if (DWC_Input.__f_m_UI_PlaceStructureActionsCallbackInterfaces(DWC_Input.UI_PlaceStructureActions.__f_m_Wrapper(ref self)).Remove(instance))
            {
                self.UnregisterCallbacks(instance);
            }
        }

        [Restores("DWC_Input/UI_PlaceStructureActions", "SetCallbacks")]
        public static void UI_PlaceStructureSet(ref DWC_Input.UI_PlaceStructureActions self, DWC_Input.IUI_PlaceStructureActions instance)
        {
            foreach (var previous in DWC_Input.__f_m_UI_PlaceStructureActionsCallbackInterfaces(DWC_Input.UI_PlaceStructureActions.__f_m_Wrapper(ref self)))
            {
                self.UnregisterCallbacks(previous);
            }

            DWC_Input.__f_m_UI_PlaceStructureActionsCallbackInterfaces(DWC_Input.UI_PlaceStructureActions.__f_m_Wrapper(ref self)).Clear();
            self.AddCallbacks(instance);
        }

        [Restores("DWC_Input/UI_LoadSaveActions", "AddCallbacks")]
        public static void UI_LoadSaveAdd(ref DWC_Input.UI_LoadSaveActions self, DWC_Input.IUI_LoadSaveActions instance)
        {
            if (instance == null || DWC_Input.__f_m_UI_LoadSaveActionsCallbackInterfaces(DWC_Input.UI_LoadSaveActions.__f_m_Wrapper(ref self)).Contains(instance))
            {
                return;
            }

            DWC_Input.__f_m_UI_LoadSaveActionsCallbackInterfaces(DWC_Input.UI_LoadSaveActions.__f_m_Wrapper(ref self)).Add(instance);
            self.Delete.started += instance.OnDelete;
            self.Delete.performed += instance.OnDelete;
            self.Delete.canceled += instance.OnDelete;
        }

        [Restores("DWC_Input/UI_LoadSaveActions", "UnregisterCallbacks")]
        public static void UI_LoadSaveUnregister(ref DWC_Input.UI_LoadSaveActions self, DWC_Input.IUI_LoadSaveActions instance)
        {
            self.Delete.started -= instance.OnDelete;
            self.Delete.performed -= instance.OnDelete;
            self.Delete.canceled -= instance.OnDelete;
        }

        [Restores("DWC_Input/UI_LoadSaveActions", "RemoveCallbacks")]
        public static void UI_LoadSaveRemove(ref DWC_Input.UI_LoadSaveActions self, DWC_Input.IUI_LoadSaveActions instance)
        {
            if (DWC_Input.__f_m_UI_LoadSaveActionsCallbackInterfaces(DWC_Input.UI_LoadSaveActions.__f_m_Wrapper(ref self)).Remove(instance))
            {
                self.UnregisterCallbacks(instance);
            }
        }

        [Restores("DWC_Input/UI_LoadSaveActions", "SetCallbacks")]
        public static void UI_LoadSaveSet(ref DWC_Input.UI_LoadSaveActions self, DWC_Input.IUI_LoadSaveActions instance)
        {
            foreach (var previous in DWC_Input.__f_m_UI_LoadSaveActionsCallbackInterfaces(DWC_Input.UI_LoadSaveActions.__f_m_Wrapper(ref self)))
            {
                self.UnregisterCallbacks(previous);
            }

            DWC_Input.__f_m_UI_LoadSaveActionsCallbackInterfaces(DWC_Input.UI_LoadSaveActions.__f_m_Wrapper(ref self)).Clear();
            self.AddCallbacks(instance);
        }

        [Restores("DWC_Input/GameActions", "AddCallbacks")]
        public static void GameAdd(ref DWC_Input.GameActions self, DWC_Input.IGameActions instance)
        {
            if (instance == null || DWC_Input.__f_m_GameActionsCallbackInterfaces(DWC_Input.GameActions.__f_m_Wrapper(ref self)).Contains(instance))
            {
                return;
            }

            DWC_Input.__f_m_GameActionsCallbackInterfaces(DWC_Input.GameActions.__f_m_Wrapper(ref self)).Add(instance);
            self.TogglePause.started += instance.OnTogglePause;
            self.TogglePause.performed += instance.OnTogglePause;
            self.TogglePause.canceled += instance.OnTogglePause;
            self.TakeScreenshot.started += instance.OnTakeScreenshot;
            self.TakeScreenshot.performed += instance.OnTakeScreenshot;
            self.TakeScreenshot.canceled += instance.OnTakeScreenshot;
        }

        [Restores("DWC_Input/GameActions", "UnregisterCallbacks")]
        public static void GameUnregister(ref DWC_Input.GameActions self, DWC_Input.IGameActions instance)
        {
            self.TogglePause.started -= instance.OnTogglePause;
            self.TogglePause.performed -= instance.OnTogglePause;
            self.TogglePause.canceled -= instance.OnTogglePause;
            self.TakeScreenshot.started -= instance.OnTakeScreenshot;
            self.TakeScreenshot.performed -= instance.OnTakeScreenshot;
            self.TakeScreenshot.canceled -= instance.OnTakeScreenshot;
        }

        [Restores("DWC_Input/GameActions", "RemoveCallbacks")]
        public static void GameRemove(ref DWC_Input.GameActions self, DWC_Input.IGameActions instance)
        {
            if (DWC_Input.__f_m_GameActionsCallbackInterfaces(DWC_Input.GameActions.__f_m_Wrapper(ref self)).Remove(instance))
            {
                self.UnregisterCallbacks(instance);
            }
        }

        [Restores("DWC_Input/GameActions", "SetCallbacks")]
        public static void GameSet(ref DWC_Input.GameActions self, DWC_Input.IGameActions instance)
        {
            foreach (var previous in DWC_Input.__f_m_GameActionsCallbackInterfaces(DWC_Input.GameActions.__f_m_Wrapper(ref self)))
            {
                self.UnregisterCallbacks(previous);
            }

            DWC_Input.__f_m_GameActionsCallbackInterfaces(DWC_Input.GameActions.__f_m_Wrapper(ref self)).Clear();
            self.AddCallbacks(instance);
        }

        [Restores("DWC_Input/CommonActions", "AddCallbacks")]
        public static void CommonAdd(ref DWC_Input.CommonActions self, DWC_Input.ICommonActions instance)
        {
            if (instance == null || DWC_Input.__f_m_CommonActionsCallbackInterfaces(DWC_Input.CommonActions.__f_m_Wrapper(ref self)).Contains(instance))
            {
                return;
            }

            DWC_Input.__f_m_CommonActionsCallbackInterfaces(DWC_Input.CommonActions.__f_m_Wrapper(ref self)).Add(instance);
            self.PickUpItem.started += instance.OnPickUpItem;
            self.PickUpItem.performed += instance.OnPickUpItem;
            self.PickUpItem.canceled += instance.OnPickUpItem;
            self.Move.started += instance.OnMove;
            self.Move.performed += instance.OnMove;
            self.Move.canceled += instance.OnMove;
            self.DropItem.started += instance.OnDropItem;
            self.DropItem.performed += instance.OnDropItem;
            self.DropItem.canceled += instance.OnDropItem;
            self.StorageMenu.started += instance.OnStorageMenu;
            self.StorageMenu.performed += instance.OnStorageMenu;
            self.StorageMenu.canceled += instance.OnStorageMenu;
            self.TogglePhone.started += instance.OnTogglePhone;
            self.TogglePhone.performed += instance.OnTogglePhone;
            self.TogglePhone.canceled += instance.OnTogglePhone;
        }

        [Restores("DWC_Input/CommonActions", "UnregisterCallbacks")]
        public static void CommonUnregister(ref DWC_Input.CommonActions self, DWC_Input.ICommonActions instance)
        {
            self.PickUpItem.started -= instance.OnPickUpItem;
            self.PickUpItem.performed -= instance.OnPickUpItem;
            self.PickUpItem.canceled -= instance.OnPickUpItem;
            self.Move.started -= instance.OnMove;
            self.Move.performed -= instance.OnMove;
            self.Move.canceled -= instance.OnMove;
            self.DropItem.started -= instance.OnDropItem;
            self.DropItem.performed -= instance.OnDropItem;
            self.DropItem.canceled -= instance.OnDropItem;
            self.StorageMenu.started -= instance.OnStorageMenu;
            self.StorageMenu.performed -= instance.OnStorageMenu;
            self.StorageMenu.canceled -= instance.OnStorageMenu;
            self.TogglePhone.started -= instance.OnTogglePhone;
            self.TogglePhone.performed -= instance.OnTogglePhone;
            self.TogglePhone.canceled -= instance.OnTogglePhone;
        }

        [Restores("DWC_Input/CommonActions", "RemoveCallbacks")]
        public static void CommonRemove(ref DWC_Input.CommonActions self, DWC_Input.ICommonActions instance)
        {
            if (DWC_Input.__f_m_CommonActionsCallbackInterfaces(DWC_Input.CommonActions.__f_m_Wrapper(ref self)).Remove(instance))
            {
                self.UnregisterCallbacks(instance);
            }
        }

        [Restores("DWC_Input/CommonActions", "SetCallbacks")]
        public static void CommonSet(ref DWC_Input.CommonActions self, DWC_Input.ICommonActions instance)
        {
            foreach (var previous in DWC_Input.__f_m_CommonActionsCallbackInterfaces(DWC_Input.CommonActions.__f_m_Wrapper(ref self)))
            {
                self.UnregisterCallbacks(previous);
            }

            DWC_Input.__f_m_CommonActionsCallbackInterfaces(DWC_Input.CommonActions.__f_m_Wrapper(ref self)).Clear();
            self.AddCallbacks(instance);
        }

        [Restores("DWC_Input/UI_MinigameActions", "AddCallbacks")]
        public static void UI_MinigameAdd(ref DWC_Input.UI_MinigameActions self, DWC_Input.IUI_MinigameActions instance)
        {
            if (instance == null || DWC_Input.__f_m_UI_MinigameActionsCallbackInterfaces(DWC_Input.UI_MinigameActions.__f_m_Wrapper(ref self)).Contains(instance))
            {
                return;
            }

            DWC_Input.__f_m_UI_MinigameActionsCallbackInterfaces(DWC_Input.UI_MinigameActions.__f_m_Wrapper(ref self)).Add(instance);
            self.Prompt1.started += instance.OnPrompt1;
            self.Prompt1.performed += instance.OnPrompt1;
            self.Prompt1.canceled += instance.OnPrompt1;
            self.Prompt2.started += instance.OnPrompt2;
            self.Prompt2.performed += instance.OnPrompt2;
            self.Prompt2.canceled += instance.OnPrompt2;
            self.Prompt3.started += instance.OnPrompt3;
            self.Prompt3.performed += instance.OnPrompt3;
            self.Prompt3.canceled += instance.OnPrompt3;
        }

        [Restores("DWC_Input/UI_MinigameActions", "UnregisterCallbacks")]
        public static void UI_MinigameUnregister(ref DWC_Input.UI_MinigameActions self, DWC_Input.IUI_MinigameActions instance)
        {
            self.Prompt1.started -= instance.OnPrompt1;
            self.Prompt1.performed -= instance.OnPrompt1;
            self.Prompt1.canceled -= instance.OnPrompt1;
            self.Prompt2.started -= instance.OnPrompt2;
            self.Prompt2.performed -= instance.OnPrompt2;
            self.Prompt2.canceled -= instance.OnPrompt2;
            self.Prompt3.started -= instance.OnPrompt3;
            self.Prompt3.performed -= instance.OnPrompt3;
            self.Prompt3.canceled -= instance.OnPrompt3;
        }

        [Restores("DWC_Input/UI_MinigameActions", "RemoveCallbacks")]
        public static void UI_MinigameRemove(ref DWC_Input.UI_MinigameActions self, DWC_Input.IUI_MinigameActions instance)
        {
            if (DWC_Input.__f_m_UI_MinigameActionsCallbackInterfaces(DWC_Input.UI_MinigameActions.__f_m_Wrapper(ref self)).Remove(instance))
            {
                self.UnregisterCallbacks(instance);
            }
        }

        [Restores("DWC_Input/UI_MinigameActions", "SetCallbacks")]
        public static void UI_MinigameSet(ref DWC_Input.UI_MinigameActions self, DWC_Input.IUI_MinigameActions instance)
        {
            foreach (var previous in DWC_Input.__f_m_UI_MinigameActionsCallbackInterfaces(DWC_Input.UI_MinigameActions.__f_m_Wrapper(ref self)))
            {
                self.UnregisterCallbacks(previous);
            }

            DWC_Input.__f_m_UI_MinigameActionsCallbackInterfaces(DWC_Input.UI_MinigameActions.__f_m_Wrapper(ref self)).Clear();
            self.AddCallbacks(instance);
        }

        [Restores("DWC_Input/UI_InventoryActions", "AddCallbacks")]
        public static void UI_InventoryAdd(ref DWC_Input.UI_InventoryActions self, DWC_Input.IUI_InventoryActions instance)
        {
            if (instance == null || DWC_Input.__f_m_UI_InventoryActionsCallbackInterfaces(DWC_Input.UI_InventoryActions.__f_m_Wrapper(ref self)).Contains(instance))
            {
                return;
            }

            DWC_Input.__f_m_UI_InventoryActionsCallbackInterfaces(DWC_Input.UI_InventoryActions.__f_m_Wrapper(ref self)).Add(instance);
            self.ToggleLock.started += instance.OnToggleLock;
            self.ToggleLock.performed += instance.OnToggleLock;
            self.ToggleLock.canceled += instance.OnToggleLock;
            self.HoldItem.started += instance.OnHoldItem;
            self.HoldItem.performed += instance.OnHoldItem;
            self.HoldItem.canceled += instance.OnHoldItem;
        }

        [Restores("DWC_Input/UI_InventoryActions", "UnregisterCallbacks")]
        public static void UI_InventoryUnregister(ref DWC_Input.UI_InventoryActions self, DWC_Input.IUI_InventoryActions instance)
        {
            self.ToggleLock.started -= instance.OnToggleLock;
            self.ToggleLock.performed -= instance.OnToggleLock;
            self.ToggleLock.canceled -= instance.OnToggleLock;
            self.HoldItem.started -= instance.OnHoldItem;
            self.HoldItem.performed -= instance.OnHoldItem;
            self.HoldItem.canceled -= instance.OnHoldItem;
        }

        [Restores("DWC_Input/UI_InventoryActions", "RemoveCallbacks")]
        public static void UI_InventoryRemove(ref DWC_Input.UI_InventoryActions self, DWC_Input.IUI_InventoryActions instance)
        {
            if (DWC_Input.__f_m_UI_InventoryActionsCallbackInterfaces(DWC_Input.UI_InventoryActions.__f_m_Wrapper(ref self)).Remove(instance))
            {
                self.UnregisterCallbacks(instance);
            }
        }

        [Restores("DWC_Input/UI_InventoryActions", "SetCallbacks")]
        public static void UI_InventorySet(ref DWC_Input.UI_InventoryActions self, DWC_Input.IUI_InventoryActions instance)
        {
            foreach (var previous in DWC_Input.__f_m_UI_InventoryActionsCallbackInterfaces(DWC_Input.UI_InventoryActions.__f_m_Wrapper(ref self)))
            {
                self.UnregisterCallbacks(previous);
            }

            DWC_Input.__f_m_UI_InventoryActionsCallbackInterfaces(DWC_Input.UI_InventoryActions.__f_m_Wrapper(ref self)).Clear();
            self.AddCallbacks(instance);
        }

        [Restores("DWC_Input/CameraActions", "AddCallbacks")]
        public static void CameraAdd(ref DWC_Input.CameraActions self, DWC_Input.ICameraActions instance)
        {
            if (instance == null || DWC_Input.__f_m_CameraActionsCallbackInterfaces(DWC_Input.CameraActions.__f_m_Wrapper(ref self)).Contains(instance))
            {
                return;
            }

            DWC_Input.__f_m_CameraActionsCallbackInterfaces(DWC_Input.CameraActions.__f_m_Wrapper(ref self)).Add(instance);
            self.Look.started += instance.OnLook;
            self.Look.performed += instance.OnLook;
            self.Look.canceled += instance.OnLook;
            self.Zoom.started += instance.OnZoom;
            self.Zoom.performed += instance.OnZoom;
            self.Zoom.canceled += instance.OnZoom;
            self.Reset.started += instance.OnReset;
            self.Reset.performed += instance.OnReset;
            self.Reset.canceled += instance.OnReset;
        }

        [Restores("DWC_Input/CameraActions", "UnregisterCallbacks")]
        public static void CameraUnregister(ref DWC_Input.CameraActions self, DWC_Input.ICameraActions instance)
        {
            self.Look.started -= instance.OnLook;
            self.Look.performed -= instance.OnLook;
            self.Look.canceled -= instance.OnLook;
            self.Zoom.started -= instance.OnZoom;
            self.Zoom.performed -= instance.OnZoom;
            self.Zoom.canceled -= instance.OnZoom;
            self.Reset.started -= instance.OnReset;
            self.Reset.performed -= instance.OnReset;
            self.Reset.canceled -= instance.OnReset;
        }

        [Restores("DWC_Input/CameraActions", "RemoveCallbacks")]
        public static void CameraRemove(ref DWC_Input.CameraActions self, DWC_Input.ICameraActions instance)
        {
            if (DWC_Input.__f_m_CameraActionsCallbackInterfaces(DWC_Input.CameraActions.__f_m_Wrapper(ref self)).Remove(instance))
            {
                self.UnregisterCallbacks(instance);
            }
        }

        [Restores("DWC_Input/CameraActions", "SetCallbacks")]
        public static void CameraSet(ref DWC_Input.CameraActions self, DWC_Input.ICameraActions instance)
        {
            foreach (var previous in DWC_Input.__f_m_CameraActionsCallbackInterfaces(DWC_Input.CameraActions.__f_m_Wrapper(ref self)))
            {
                self.UnregisterCallbacks(previous);
            }

            DWC_Input.__f_m_CameraActionsCallbackInterfaces(DWC_Input.CameraActions.__f_m_Wrapper(ref self)).Clear();
            self.AddCallbacks(instance);
        }

        [Restores("DWC_Input/ChatActions", "AddCallbacks")]
        public static void ChatAdd(ref DWC_Input.ChatActions self, DWC_Input.IChatActions instance)
        {
            if (instance == null || DWC_Input.__f_m_ChatActionsCallbackInterfaces(DWC_Input.ChatActions.__f_m_Wrapper(ref self)).Contains(instance))
            {
                return;
            }

            DWC_Input.__f_m_ChatActionsCallbackInterfaces(DWC_Input.ChatActions.__f_m_Wrapper(ref self)).Add(instance);
            self.Open_Chat.started += instance.OnOpen_Chat;
            self.Open_Chat.performed += instance.OnOpen_Chat;
            self.Open_Chat.canceled += instance.OnOpen_Chat;
            self.Open_Emote.started += instance.OnOpen_Emote;
            self.Open_Emote.performed += instance.OnOpen_Emote;
            self.Open_Emote.canceled += instance.OnOpen_Emote;
            self.Close.started += instance.OnClose;
            self.Close.performed += instance.OnClose;
            self.Close.canceled += instance.OnClose;
            self.Wheel.started += instance.OnWheel;
            self.Wheel.performed += instance.OnWheel;
            self.Wheel.canceled += instance.OnWheel;
        }

        [Restores("DWC_Input/ChatActions", "UnregisterCallbacks")]
        public static void ChatUnregister(ref DWC_Input.ChatActions self, DWC_Input.IChatActions instance)
        {
            self.Open_Chat.started -= instance.OnOpen_Chat;
            self.Open_Chat.performed -= instance.OnOpen_Chat;
            self.Open_Chat.canceled -= instance.OnOpen_Chat;
            self.Open_Emote.started -= instance.OnOpen_Emote;
            self.Open_Emote.performed -= instance.OnOpen_Emote;
            self.Open_Emote.canceled -= instance.OnOpen_Emote;
            self.Close.started -= instance.OnClose;
            self.Close.performed -= instance.OnClose;
            self.Close.canceled -= instance.OnClose;
            self.Wheel.started -= instance.OnWheel;
            self.Wheel.performed -= instance.OnWheel;
            self.Wheel.canceled -= instance.OnWheel;
        }

        [Restores("DWC_Input/ChatActions", "RemoveCallbacks")]
        public static void ChatRemove(ref DWC_Input.ChatActions self, DWC_Input.IChatActions instance)
        {
            if (DWC_Input.__f_m_ChatActionsCallbackInterfaces(DWC_Input.ChatActions.__f_m_Wrapper(ref self)).Remove(instance))
            {
                self.UnregisterCallbacks(instance);
            }
        }

        [Restores("DWC_Input/ChatActions", "SetCallbacks")]
        public static void ChatSet(ref DWC_Input.ChatActions self, DWC_Input.IChatActions instance)
        {
            foreach (var previous in DWC_Input.__f_m_ChatActionsCallbackInterfaces(DWC_Input.ChatActions.__f_m_Wrapper(ref self)))
            {
                self.UnregisterCallbacks(previous);
            }

            DWC_Input.__f_m_ChatActionsCallbackInterfaces(DWC_Input.ChatActions.__f_m_Wrapper(ref self)).Clear();
            self.AddCallbacks(instance);
        }

        [Restores("DWC_Input/HeldItemsActions", "AddCallbacks")]
        public static void HeldItemsAdd(ref DWC_Input.HeldItemsActions self, DWC_Input.IHeldItemsActions instance)
        {
            if (instance == null || DWC_Input.__f_m_HeldItemsActionsCallbackInterfaces(DWC_Input.HeldItemsActions.__f_m_Wrapper(ref self)).Contains(instance))
            {
                return;
            }

            DWC_Input.__f_m_HeldItemsActionsCallbackInterfaces(DWC_Input.HeldItemsActions.__f_m_Wrapper(ref self)).Add(instance);
            self.HeldItem_Hold.started += instance.OnHeldItem_Hold;
            self.HeldItem_Hold.performed += instance.OnHeldItem_Hold;
            self.HeldItem_Hold.canceled += instance.OnHeldItem_Hold;
            self.HeldItem_Throw.started += instance.OnHeldItem_Throw;
            self.HeldItem_Throw.performed += instance.OnHeldItem_Throw;
            self.HeldItem_Throw.canceled += instance.OnHeldItem_Throw;
            self.HeldItem_Store.started += instance.OnHeldItem_Store;
            self.HeldItem_Store.performed += instance.OnHeldItem_Store;
            self.HeldItem_Store.canceled += instance.OnHeldItem_Store;
            self.HeldItem_Consume.started += instance.OnHeldItem_Consume;
            self.HeldItem_Consume.performed += instance.OnHeldItem_Consume;
            self.HeldItem_Consume.canceled += instance.OnHeldItem_Consume;
        }

        [Restores("DWC_Input/HeldItemsActions", "UnregisterCallbacks")]
        public static void HeldItemsUnregister(ref DWC_Input.HeldItemsActions self, DWC_Input.IHeldItemsActions instance)
        {
            self.HeldItem_Hold.started -= instance.OnHeldItem_Hold;
            self.HeldItem_Hold.performed -= instance.OnHeldItem_Hold;
            self.HeldItem_Hold.canceled -= instance.OnHeldItem_Hold;
            self.HeldItem_Throw.started -= instance.OnHeldItem_Throw;
            self.HeldItem_Throw.performed -= instance.OnHeldItem_Throw;
            self.HeldItem_Throw.canceled -= instance.OnHeldItem_Throw;
            self.HeldItem_Store.started -= instance.OnHeldItem_Store;
            self.HeldItem_Store.performed -= instance.OnHeldItem_Store;
            self.HeldItem_Store.canceled -= instance.OnHeldItem_Store;
            self.HeldItem_Consume.started -= instance.OnHeldItem_Consume;
            self.HeldItem_Consume.performed -= instance.OnHeldItem_Consume;
            self.HeldItem_Consume.canceled -= instance.OnHeldItem_Consume;
        }

        [Restores("DWC_Input/HeldItemsActions", "RemoveCallbacks")]
        public static void HeldItemsRemove(ref DWC_Input.HeldItemsActions self, DWC_Input.IHeldItemsActions instance)
        {
            if (DWC_Input.__f_m_HeldItemsActionsCallbackInterfaces(DWC_Input.HeldItemsActions.__f_m_Wrapper(ref self)).Remove(instance))
            {
                self.UnregisterCallbacks(instance);
            }
        }

        [Restores("DWC_Input/HeldItemsActions", "SetCallbacks")]
        public static void HeldItemsSet(ref DWC_Input.HeldItemsActions self, DWC_Input.IHeldItemsActions instance)
        {
            foreach (var previous in DWC_Input.__f_m_HeldItemsActionsCallbackInterfaces(DWC_Input.HeldItemsActions.__f_m_Wrapper(ref self)))
            {
                self.UnregisterCallbacks(previous);
            }

            DWC_Input.__f_m_HeldItemsActionsCallbackInterfaces(DWC_Input.HeldItemsActions.__f_m_Wrapper(ref self)).Clear();
            self.AddCallbacks(instance);
        }
    }
}
