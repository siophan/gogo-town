namespace GGT.Recovery.States {
    // Pass par5, area "uiB" (part T): methods whose native body is a bare `ret` or returns a zero constant
    // (virtual hooks, empty event handlers, constant getters). Each one was read from its ISIL dump.
    public static class P5UiBT {
        // Native: bare return.
        [Restores("Core.UI.Anims.CharAnimInfo", ".cctor")]
        public static void CharAnimInfo_cctor() { }

        // Native: returns 0f.
        [Restores("Core.UI.Menus.Credits.CreditsSO/Entry", "get_SpacingMultiplier")]
        public static float CreditsSO_Entry_get_SpacingMultiplier(global::Core.UI.Menus.Credits.CreditsSO.Entry self) { return default; }

        // Native: bare return.
        [Restores("Core.UI.Menus.Feedback.FeedbackManager", "OnGameExitInternal")]
        public static void FeedbackManager_OnGameExitInternal(global::Core.UI.Menus.Feedback.FeedbackManager self) { }

        // Native: bare return.
        [Restores("Core.Widgets.GameData_WidgetData", "SetDefaultValues")]
        public static void GameData_WidgetData_SetDefaultValues(global::Core.Widgets.GameData_WidgetData self) { }

        // Native: bare return.
        [Restores("Core.Widgets.GameData_WidgetData", "OnNewGame")]
        public static void GameData_WidgetData_OnNewGame(global::Core.Widgets.GameData_WidgetData self, global::Core.Level.WorldData a_data) { }

        // Native: bare return.
        [Restores("Core.Widgets.GameData_WidgetData/Def", "SetDefaultValues")]
        public static void GameData_WidgetData_Def_SetDefaultValues(global::Core.Widgets.GameData_WidgetData.Def self) { }

        // Native: bare return.
        [Restores("Core.Options.GameOptions", "Log")]
        public static void GameOptions_Log(string a_log) { }

        // Native: bare return.
        [Restores("Core.UI.Menus.RPS.LogicElement_RPSResults/LogicStateData", "SetDefaultValues")]
        public static void LogicElement_RPSResults_LogicStateData_SetDefaultValues(ref global::Core.UI.Menus.RPS.LogicElement_RPSResults.LogicStateData self) { }

        // Native: returns 0 / false / null.
        [Restores("Core.UI.Map.IconFilters.MaintenanceFilter", "MatchesInternal")]
        public static bool MaintenanceFilter_MatchesInternal(global::Core.UI.Map.IconFilters.MaintenanceFilter self, global::Core.Actors.Actor a_actor) { return default; }

        // Native: returns 0 / false / null.
        [Restores("Core.UI.Map.MapFiltersSO/Filter", "get_MapFilterType")]
        public static global::Core.UI.Map.MapFiltersSO.Filter.EMapFilterType MapFiltersSO_Filter_get_MapFilterType(global::Core.UI.Map.MapFiltersSO.Filter self) { return default; }

        // Native: bare return.
        [Restores("Core.Options.ParamTypes.OptionParam_Action", "StoreDefaultValue")]
        public static void OptionParam_Action_StoreDefaultValue(global::Core.Options.ParamTypes.OptionParam_Action self, global::Core.Options.PlatformOptions a_options) { }

        // Native: bare return.
        [Restores("Core.Options.ParamTypes.OptionParam_Action", "OnLoadComplete")]
        public static void OptionParam_Action_OnLoadComplete(global::Core.Options.ParamTypes.OptionParam_Action self, global::Core.Options.PlatformOptions a_options) { }

        // Native: returns 0 / false / null.
        [Restores("Core.Options.ParamTypes.OptionParam_Action", "IsHiddenInternal")]
        public static bool OptionParam_Action_IsHiddenInternal(global::Core.Options.ParamTypes.OptionParam_Action self) { return default; }

        // Native: returns 0 / false / null.
        [Restores("Core.Options.ParamTypes.OptionParam_Action", "IsReadOnly")]
        public static bool OptionParam_Action_IsReadOnly(global::Core.Options.ParamTypes.OptionParam_Action self) { return default; }

        // Native: returns 0 / false / null.
        [Restores("Core.Options.ParamTypes.OptionParam_Bool", "get_ControlType")]
        public static global::Core.Options.ParamTypes.OptionParamBase.EControlType OptionParam_Bool_get_ControlType(global::Core.Options.ParamTypes.OptionParam_Bool self) { return default; }

        // Native: bare return.
        [Restores("Core.Options.ParamTypes.OptionParam_Bool", "OnLoadComplete")]
        public static void OptionParam_Bool_OnLoadComplete(global::Core.Options.ParamTypes.OptionParam_Bool self, global::Core.Options.PlatformOptions options) { }

        // Native: bare return.
        [Restores("Core.Options.ParamTypes.OptionParam_Float", "OnLoadComplete")]
        public static void OptionParam_Float_OnLoadComplete(global::Core.Options.ParamTypes.OptionParam_Float self, global::Core.Options.PlatformOptions options) { }

        // Native: bare return.
        [Restores("Core.Options.ParamTypes.OptionParam_Int", "OnLoadComplete")]
        public static void OptionParam_Int_OnLoadComplete(global::Core.Options.ParamTypes.OptionParam_Int self, global::Core.Options.PlatformOptions options) { }

        // Native: bare return.
        [Restores("Core.Options.ParamTypes.OptionParam_IntLabels", "OnLoadComplete")]
        public static void OptionParam_IntLabels_OnLoadComplete(global::Core.Options.ParamTypes.OptionParam_IntLabels self, global::Core.Options.PlatformOptions options) { }

        // Native: bare return.
        [Restores("Core.Options.ParamTypes.OptionParam_RebindBase", "OnLoadComplete")]
        public static void OptionParam_RebindBase_OnLoadComplete(global::Core.Options.ParamTypes.OptionParam_RebindBase self, global::Core.Options.PlatformOptions a_options) { }

        // Native: bare return.
        [Restores("Core.Options.ParamTypes.OptionParam_RebindBase", "DrawGUI")]
        public static void OptionParam_RebindBase_DrawGUI(global::Core.Options.ParamTypes.OptionParam_RebindBase self, global::Core.Options.ParamTypes.OptionParamBase.BoolDelegate a_joystickTest) { }

        // Native: bare return.
        [Restores("Core.Options.OptionsDebugWindow", "Init")]
        public static void OptionsDebugWindow_Init(global::Core.Options.OptionsDebugWindow self) { }

        // Native: returns 0 / false / null.
        [Restores("Core.Options.OptionsDebugWindow", "JoystickTest")]
        public static bool OptionsDebugWindow_JoystickTest(global::Core.Options.OptionsDebugWindow self) { return default; }

        // Native: bare return.
        [Restores("Core.Options.OptionTypes.PlatformOptions_PlainText", "OnSaveSuccess")]
        public static void PlatformOptions_PlainText_OnSaveSuccess(global::Core.Options.OptionTypes.PlatformOptions_PlainText self) { }

        // Native: bare return.
        [Restores("Core.Options.OptionTypes.PlatformOptions_PlainText", "OnSaveFailed")]
        public static void PlatformOptions_PlainText_OnSaveFailed(global::Core.Options.OptionTypes.PlatformOptions_PlainText self, bool a_obj) { }

        // Native: returns 0 / false / null.
        [Restores("Core.UI.Menus.Splash.SplashScreenData/TextMember", "get_SplashObject")]
        public static global::UnityEngine.GameObject SplashScreenData_TextMember_get_SplashObject(ref global::Core.UI.Menus.Splash.SplashScreenData.TextMember self) { return default; }

        // Native: bare return.
        [Restores("Core.UI.Notifiables.TypingSoundPlayer", "OnTypingBegin")]
        public static void TypingSoundPlayer_OnTypingBegin(global::Core.UI.Notifiables.TypingSoundPlayer self) { }

        // Native: bare return.
        [Restores("Core.UI.Notifiables.TypingSoundPlayer", "OnTypingEnd")]
        public static void TypingSoundPlayer_OnTypingEnd(global::Core.UI.Notifiables.TypingSoundPlayer self) { }

        // Native: bare return.
        [Restores("Core.UI.UIBehaviour", "OnEnableInternal")]
        public static void UIBehaviour_OnEnableInternal(global::Core.UI.UIBehaviour self) { }

        // Native: bare return.
        [Restores("Core.UI.UIBehaviour", "OnDisableInternal")]
        public static void UIBehaviour_OnDisableInternal(global::Core.UI.UIBehaviour self) { }

        // Native: bare return.
        [Restores("Core.UI.UIBehaviour", "OnTakenFromPoolInternal")]
        public static void UIBehaviour_OnTakenFromPoolInternal(global::Core.UI.UIBehaviour self) { }

        // Native: bare return.
        [Restores("Core.UI.UIBehaviour", "OnReturnToPoolInternal")]
        public static void UIBehaviour_OnReturnToPoolInternal(global::Core.UI.UIBehaviour self) { }

        // Native: bare return.
        [Restores("Core.UI.UIBehaviour", "PrintLog")]
        public static void UIBehaviour_PrintLog(global::Core.UI.UIBehaviour self, string a_details) { }

        // Native: bare return.
        [Restores("Core.UI.UIBehaviour", "CreateInternal")]
        public static void UIBehaviour_CreateInternal(global::Core.UI.UIBehaviour self) { }

        // Native: bare return.
        [Restores("Core.UI.UIBehaviour", "DisposeInternal")]
        public static void UIBehaviour_DisposeInternal(global::Core.UI.UIBehaviour self) { }

        // Native: bare return.
        [Restores("Core.UI.UIBehaviour", "OnOpenMenuInternal")]
        public static void UIBehaviour_OnOpenMenuInternal(global::Core.UI.UIBehaviour self) { }

        // Native: bare return.
        [Restores("Core.UI.UIBehaviour", "ClearingParentInternal")]
        public static void UIBehaviour_ClearingParentInternal(global::Core.UI.UIBehaviour self) { }

        // Native: bare return.
        [Restores("Core.UI.UIBehaviour", "OnCloseMenuInternal")]
        public static void UIBehaviour_OnCloseMenuInternal(global::Core.UI.UIBehaviour self) { }

        // Native: bare return.
        [Restores("Core.UI.UIBehaviour", "OnActivateInternal")]
        public static void UIBehaviour_OnActivateInternal(global::Core.UI.UIBehaviour self, bool a_saveDesiredState) { }

        // Native: bare return.
        [Restores("Core.UI.UIBehaviour", "OnDeactivateInternal")]
        public static void UIBehaviour_OnDeactivateInternal(global::Core.UI.UIBehaviour self, bool a_saveDesiredState) { }

        // Native: bare return.
        [Restores("Core.UI.UIBehaviour", "OnGameExitInternal")]
        public static void UIBehaviour_OnGameExitInternal(global::Core.UI.UIBehaviour self) { }

        // Native: bare return.
        [Restores("Core.UI.UIBehaviour", "RegisterEventsInternal")]
        public static void UIBehaviour_RegisterEventsInternal(global::Core.UI.UIBehaviour self) { }

        // Native: bare return.
        [Restores("Core.UI.UIBehaviour", "DeregisterEventsInternal")]
        public static void UIBehaviour_DeregisterEventsInternal(global::Core.UI.UIBehaviour self) { }

        // Native: bare return.
        [Restores("Core.UI.UIBehaviour", "DoUpdateInternal")]
        public static void UIBehaviour_DoUpdateInternal(global::Core.UI.UIBehaviour self, float a_deltaTime) { }

        // Native: bare return.
        [Restores("Core.UI.UIBehaviour", "DoLateUpdateInternal")]
        public static void UIBehaviour_DoLateUpdateInternal(global::Core.UI.UIBehaviour self, float a_deltaTime) { }

        // Native: bare return.
        [Restores("Core.UI.UILayer", "DoUpdate")]
        public static void UILayer_DoUpdate(global::Core.UI.UILayer self, float a_delta) { }

        // Native: returns 0 / false / null.
        [Restores("Core.UI.UIMenuController", "get_AddCancelAction")]
        public static bool UIMenuController_get_AddCancelAction(global::Core.UI.UIMenuController self) { return default; }

        // Native: returns 0 / false / null.
        [Restores("Core.UI.UIMenuController", "get_CallOnGameExitOnChildren")]
        public static bool UIMenuController_get_CallOnGameExitOnChildren(global::Core.UI.UIMenuController self) { return default; }

        // Native: bare return.
        [Restores("Core.UI.UIMenuController", "OnHideForScreenshot")]
        public static void UIMenuController_OnHideForScreenshot(global::Core.UI.UIMenuController self, bool a_isHidden) { }

        // Native: bare return.
        [Restores("Core.UI.UIMenuController", "OnFocusSetInternal")]
        public static void UIMenuController_OnFocusSetInternal(global::Core.UI.UIMenuController self) { }

        // Native: bare return.
        [Restores("Core.UI.Menus.ActorDisposal.UIMenu_ActorDisposal", "Pool_OnGet")]
        public static void UIMenu_ActorDisposal_Pool_OnGet(global::Core.UI.Menus.ActorDisposal.UIMenu_ActorDisposal.ActorData a_data) { }

        // Native: returns 0 / false / null.
        [Restores("Core.UI.Menus.Chat.UIMenu_Chat", "get_CanPause")]
        public static bool UIMenu_Chat_get_CanPause(global::Core.UI.Menus.Chat.UIMenu_Chat self) { return default; }

        // Native: bare return.
        [Restores("Core.UI.Menus.SeedBank.UIMenu_Dialogue", "AddBinds")]
        public static void UIMenu_Dialogue_AddBinds(global::Core.UI.Menus.SeedBank.UIMenu_Dialogue self) { }

        // Native: bare return.
        [Restores("Core.UI.Menus.SeedBank.UIMenu_Dialogue", "RemoveBinds")]
        public static void UIMenu_Dialogue_RemoveBinds(global::Core.UI.Menus.SeedBank.UIMenu_Dialogue self) { }

        // Native: returns 0 / false / null.
        [Restores("Core.UI.Menus.EmoteWheel.UIMenu_EmoteWheel", "get_CanPause")]
        public static bool UIMenu_EmoteWheel_get_CanPause(global::Core.UI.Menus.EmoteWheel.UIMenu_EmoteWheel self) { return default; }

        // Native: bare return.
        [Restores("Core.UI.Menus.EmoteWheel.UIMenu_EmoteWheel", "Save")]
        public static void UIMenu_EmoteWheel_Save(global::Core.UI.Menus.EmoteWheel.UIMenu_EmoteWheel self, global::Core.UI.Menus.EmoteWheel.UIV_EmoteItem a_item) { }

        // Native: returns 0 / false / null.
        [Restores("Core.UI.Menus.Pause.UIMenu_Pause", "GetGameMenuSelectionMode")]
        public static global::Core.UI.GameMenu.UIV_GameMenu.EMode UIMenu_Pause_GetGameMenuSelectionMode(global::Core.UI.Menus.Pause.UIMenu_Pause self) { return default; }

        // Native: returns 0 / false / null.
        [Restores("Core.UI.Menus.Pause.UIMenu_PauseMP", "get_CanPause")]
        public static bool UIMenu_PauseMP_get_CanPause(global::Core.UI.Menus.Pause.UIMenu_PauseMP self) { return default; }

        // Native: bare return.
        [Restores("Core.UI.Menus.Prompt.UIMenu_Prompt", "OnPromptClosed")]
        public static void UIMenu_Prompt_OnPromptClosed(int a_index) { }

        // Native: bare return.
        [Restores("Core.UI.Menus.RPS.UIMenu_RPS", "Results_End")]
        public static void UIMenu_RPS_Results_End(global::Core.UI.Menus.RPS.UIMenu_RPS self) { }

        // Native: bare return.
        [Restores("Core.UI.Menus.SeedBank.UIMenu_SeedBank", "AddBinds")]
        public static void UIMenu_SeedBank_AddBinds(global::Core.UI.Menus.SeedBank.UIMenu_SeedBank self) { }

        // Native: bare return.
        [Restores("Core.UI.Menus.SeedBank.UIMenu_SeedBank", "RemoveBinds")]
        public static void UIMenu_SeedBank_RemoveBinds(global::Core.UI.Menus.SeedBank.UIMenu_SeedBank self) { }

        // Native: bare return.
        [Restores("Core.UI.Menus.StockItems.UIMenu_StockItems", "LookAt")]
        public static void UIMenu_StockItems_LookAt(global::Core.UI.Menus.StockItems.UIMenu_StockItems self, int a_target) { }

        // Native: bare return.
        [Restores("Core.UI.Menus.StockItems.UIMenu_StockItems", "ClearLookAt")]
        public static void UIMenu_StockItems_ClearLookAt(global::Core.UI.Menus.StockItems.UIMenu_StockItems self) { }

        // Native: bare return.
        [Restores("Core.UI.Menus.Treasure.UIMenu_Treasure", "RemoveBinds")]
        public static void UIMenu_Treasure_RemoveBinds(global::Core.UI.Menus.Treasure.UIMenu_Treasure self) { }

        // Native: bare return.
        [Restores("Core.UI.Prompts.UIPromptManager", "OnGameExitInternal")]
        public static void UIPromptManager_OnGameExitInternal(global::Core.UI.Prompts.UIPromptManager self) { }

        // Native: bare return.
        [Restores("Core.UI.Selectables.UIS_Button", "OnSubmitInternal")]
        public static void UIS_Button_OnSubmitInternal(global::Core.UI.Selectables.UIS_Button self) { }

        // Native: bare return.
        [Restores("Core.UI.UIS_TextInput", "EVENT_OnSelect")]
        public static void UIS_TextInput_EVENT_OnSelect(global::Core.UI.UIS_TextInput self, string a_value) { }

        // Native: bare return.
        [Restores("Core.UI.PlayerModules.UIStackPlayerModule_Local", "OnCleanInternal")]
        public static void UIStackPlayerModule_Local_OnCleanInternal(global::Core.UI.PlayerModules.UIStackPlayerModule_Local self) { }

        // Native: bare return.
        [Restores("Core.UI.PlayerModules.UIStackPlayerModule_Remote", "OnCleanInternal")]
        public static void UIStackPlayerModule_Remote_OnCleanInternal(global::Core.UI.PlayerModules.UIStackPlayerModule_Remote self) { }

        // Native: bare return.
        [Restores("Core.UI.Menus.Chat.UIV_Chat", "EVENT_OnSelect")]
        public static void UIV_Chat_EVENT_OnSelect(global::Core.UI.Menus.Chat.UIV_Chat self, string a_arg0) { }

        // Native: bare return.
        [Restores("Core.UI.Interaction.UIV_InteractionItem", "RemoveBinds")]
        public static void UIV_InteractionItem_RemoveBinds(global::Core.UI.Interaction.UIV_InteractionItem self) { }

        // Native: bare return.
        [Restores("Core.UI.Interaction.UIV_Interactions", "DisposeInternal")]
        public static void UIV_Interactions_DisposeInternal(global::Core.UI.Interaction.UIV_Interactions self) { }

        // Native: bare return.
        [Restores("Core.UI.Menus.LoadSave.UIV_LoadSaveItem", "RemoveBinds")]
        public static void UIV_LoadSaveItem_RemoveBinds(global::Core.UI.Menus.LoadSave.UIV_LoadSaveItem self) { }

        // Native: returns 0 / false / null.
        [Restores("Core.UI.Menus.LoadSave.UIV_LoadSavePanel", "get_UseProvider")]
        public static bool UIV_LoadSavePanel_get_UseProvider(global::Core.UI.Menus.LoadSave.UIV_LoadSavePanel self) { return default; }

        // Native: bare return.
        [Restores("Core.UI.Menus.LoadSave.UIV_LoadSavePanel", "SetGameMenuButtons")]
        public static void UIV_LoadSavePanel_SetGameMenuButtons(global::Core.UI.Menus.LoadSave.UIV_LoadSavePanel self, global::Core.UI.GameMenu.UIV_GameMenu a_gameMenu) { }

        // Native: bare return.
        [Restores("Core.UI.Menus.LoadSave.UIV_LoadSavePanel", "EVENT_OnPopupClosedFailed")]
        public static void UIV_LoadSavePanel_EVENT_OnPopupClosedFailed(global::Core.UI.Menus.LoadSave.UIV_LoadSavePanel self, int a_result) { }

        // Native: bare return.
        [Restores("Core.Options.UI.Controls.UIV_OptionsControl", "RegisterEventsInternal")]
        public static void UIV_OptionsControl_RegisterEventsInternal(global::Core.Options.UI.Controls.UIV_OptionsControl self) { }

        // Native: bare return.
        [Restores("Core.Options.UI.Controls.UIV_OptionsControl", "OnChanged")]
        public static void UIV_OptionsControl_OnChanged(global::Core.Options.UI.Controls.UIV_OptionsControl self) { }

        // Native: bare return.
        [Restores("Core.Options.UI.Controls.UIV_OptionsControl", "Refresh")]
        public static void UIV_OptionsControl_Refresh(global::Core.Options.UI.Controls.UIV_OptionsControl self) { }

        // Native: bare return.
        [Restores("Core.Options.UI.Controls.UIV_OptionsControl_Button", "SetInternal")]
        public static void UIV_OptionsControl_Button_SetInternal(global::Core.Options.UI.Controls.UIV_OptionsControl_Button self) { }

        // Native: bare return.
        [Restores("Core.Options.UI.Controls.UIV_OptionsControl_Rebind", "ReturnAll")]
        public static void UIV_OptionsControl_Rebind_ReturnAll(global::Core.Options.UI.Controls.UIV_OptionsControl_Rebind self) { }

        // Native: bare return.
        [Restores("Core.Options.UI.Controls.UIV_OptionsControl_Rebind", "AddControlListeners")]
        public static void UIV_OptionsControl_Rebind_AddControlListeners(global::Core.Options.UI.Controls.UIV_OptionsControl_Rebind self) { }

        // Native: bare return.
        [Restores("Core.Options.UI.Controls.UIV_OptionsControl_Rebind", "RemoveControlListeners")]
        public static void UIV_OptionsControl_Rebind_RemoveControlListeners(global::Core.Options.UI.Controls.UIV_OptionsControl_Rebind self) { }

        // Native: bare return.
        [Restores("Core.Options.UI.Controls.UIV_OptionsControl_Rebind/DebugWindow", "Init")]
        public static void UIV_OptionsControl_Rebind_DebugWindow_Init(global::Core.Options.UI.Controls.UIV_OptionsControl_Rebind.DebugWindow self) { }

        // Native: bare return.
        [Restores("Core.Options.UI.UIV_OptionsPanel", "Select")]
        public static void UIV_OptionsPanel_Select(global::Core.Options.UI.UIV_OptionsPanel self) { }

        // Native: bare return.
        [Restores("Core.Options.UI.UIV_OptionsPanel", "RefreshAllOptions")]
        public static void UIV_OptionsPanel_RefreshAllOptions(global::Core.Options.UI.UIV_OptionsPanel self) { }

        // Native: bare return.
        [Restores("Core.UI.Menus.MP.UIV_PlayerChatBubble", "AddBinds")]
        public static void UIV_PlayerChatBubble_AddBinds(global::Core.UI.Menus.MP.UIV_PlayerChatBubble self) { }

        // Native: bare return.
        [Restores("Core.UI.Menus.MP.UIV_PlayerChatBubble", "RemoveBinds")]
        public static void UIV_PlayerChatBubble_RemoveBinds(global::Core.UI.Menus.MP.UIV_PlayerChatBubble self) { }

        // Native: bare return.
        [Restores("Core.UI.Menus.SeedBank.UIV_SeedBankItem", "RemoveBinds")]
        public static void UIV_SeedBankItem_RemoveBinds(global::Core.UI.Menus.SeedBank.UIV_SeedBankItem self) { }

        // Native: bare return.
        [Restores("Core.UI.Menus.StockItems.UIV_StockItemDisplay", "EVENT_OnCancel")]
        public static void UIV_StockItemDisplay_EVENT_OnCancel(global::Core.UI.Menus.StockItems.UIV_StockItemDisplay self, global::Core.UI.Visuals.Buttons.UIV_ButtonWrapper a_obj) { }

        // Native: bare return.
        [Restores("Core.UI.Menus.TownSelect.UIV_TownSelectItem_Vertical", "EVENT_OnDeleteFailed")]
        public static void UIV_TownSelectItem_Vertical_EVENT_OnDeleteFailed(global::Core.UI.Menus.TownSelect.UIV_TownSelectItem_Vertical self) { }

        // Native: returns 0 / false / null.
        [Restores("Core.UI.Menus.TownSelect.UIV_TownSelectPanel", "get_UseProvider")]
        public static bool UIV_TownSelectPanel_get_UseProvider(global::Core.UI.Menus.TownSelect.UIV_TownSelectPanel self) { return default; }

        // Native: returns 0 / false / null.
        [Restores("Core.UI.Menus.TownSelect.UIV_TownSelectPanel", "get_CloseOnGameMenuDeactivated")]
        public static bool UIV_TownSelectPanel_get_CloseOnGameMenuDeactivated(global::Core.UI.Menus.TownSelect.UIV_TownSelectPanel self) { return default; }

        // Native: bare return.
        [Restores("Core.UI.Menus.TownSelect.UIV_TownSelectPanel", "EVENT_OnSelectionChanged")]
        public static void UIV_TownSelectPanel_EVENT_OnSelectionChanged(global::Core.UI.Menus.TownSelect.UIV_TownSelectPanel self, global::Core.Input.Wrapper.ELocalPlayerId a_arg1, global::UnityEngine.GameObject a_arg2, global::UnityEngine.GameObject a_arg3) { }

        // Native: bare return.
        [Restores("Core.UI.Menus.TownSelect.UIV_TownSelectPanel", "EVENT_OnDeleteFailed")]
        public static void UIV_TownSelectPanel_EVENT_OnDeleteFailed(global::Core.UI.Menus.TownSelect.UIV_TownSelectPanel self) { }

        // Native: bare return.
        [Restores("Core.UI.UIVisualButton", "INPUT_OnSubmitInternal")]
        public static void UIVisualButton_INPUT_OnSubmitInternal(global::Core.UI.UIVisualButton self) { }

        // Native: bare return.
        [Restores("Core.UI.UIVisualButton", "OnHoveredInternal")]
        public static void UIVisualButton_OnHoveredInternal(global::Core.UI.UIVisualButton self, bool a_isHovered) { }

        // Native: bare return.
        [Restores("Core.UI.UIVisualButton", "OnSelectedInternal")]
        public static void UIVisualButton_OnSelectedInternal(global::Core.UI.UIVisualButton self, bool a_isSelected) { }
    }
}
