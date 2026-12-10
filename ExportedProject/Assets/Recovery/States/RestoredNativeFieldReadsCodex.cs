// Generated only from exact two-instruction native field getters plus metadata offsets.
// Manifest: Recovery/codex-validation/native-field-audit/verified-fields.json
// Existing original IL bodies, already-bound methods, active agent domains and NPC work are excluded.
namespace GGT.Recovery.States {
    public static class RestoredNativeFieldReadsCodex {
        // Native mov eax,[rcx+0B4h]; ret; Core.UI.ColourPicker.Visuals.UIV_ColourPickerGroup.m_targetActor
        [Restores("Core.UI.ColourPicker.Visuals.UIV_ColourPickerGroup","get_Target")]
        public static int Read000(global::Core.UI.ColourPicker.Visuals.UIV_ColourPickerGroup self)=>self.@m_targetActor;
        // Native mov eax,[rcx+10h]; ret; Core.UI.Groups.UI_ToggleGroup.m_currentIndex
        [Restores("Core.UI.Groups.UI_ToggleGroup","get_CurrentIndex")]
        public static int Read001(global::Core.UI.Groups.UI_ToggleGroup self)=>self.@m_currentIndex;
        // Native movzx eax,byte ptr [rcx+98h]; ret; Core.UI.Alerts.UIV_AlertItem.m_isAlertVisible
        [Restores("Core.UI.Alerts.UIV_AlertItem","get_IsAlertVisible")]
        public static bool Read002(global::Core.UI.Alerts.UIV_AlertItem self)=>self.@m_isAlertVisible;
        // Native movzx eax,byte ptr [rcx+85h]; ret; Core.UI.Alerts.UIV_AlertGroup.m_inRange
        [Restores("Core.UI.Alerts.UIV_AlertGroup","get_IsInRange")]
        public static bool Read003(global::Core.UI.Alerts.UIV_AlertGroup self)=>self.@m_inRange;
        // Native mov rax,[rcx+40h]; ret; Core.UI.Inventory.Modes.ActorRaycastTargets.m_raycastTargetName
        [Restores("Core.UI.Inventory.Modes.ActorRaycastTargets","get_RaycastTargetName")]
        public static string Read004(global::Core.UI.Inventory.Modes.ActorRaycastTargets self)=>self.@m_raycastTargetName;
        // Native movzx eax,byte ptr [rcx+78h]; ret; Core.UI.Alignment.UIV_Alignable.m_alignHorizontally
        [Restores("Core.UI.Alignment.UIV_Alignable","get_AlignHorizontally")]
        public static bool Read005(global::Core.UI.Alignment.UIV_Alignable self)=>self.@m_alignHorizontally;
        // Native movzx eax,byte ptr [rcx+79h]; ret; Core.UI.Alignment.UIV_Alignable.m_alignVertically
        [Restores("Core.UI.Alignment.UIV_Alignable","get_AlignVertically")]
        public static bool Read006(global::Core.UI.Alignment.UIV_Alignable self)=>self.@m_alignVertically;
        // Native movzx eax,byte ptr [rcx+20h]; ret; Core.UI.Alignment.UI_AlignableText.m_alignHorizontally
        [Restores("Core.UI.Alignment.UI_AlignableText","get_AlignHorizontally")]
        public static bool Read007(global::Core.UI.Alignment.UI_AlignableText self)=>self.@m_alignHorizontally;
        // Native movzx eax,byte ptr [rcx+21h]; ret; Core.UI.Alignment.UI_AlignableText.m_alignVertically
        [Restores("Core.UI.Alignment.UI_AlignableText","get_AlignVertically")]
        public static bool Read008(global::Core.UI.Alignment.UI_AlignableText self)=>self.@m_alignVertically;
        // Native movss xmm0,dword ptr [rcx+14Ch]; ret; Core.UI.Menus.MiniGames.Radial.UIV_RadialMiniGame.m_currentAngle
        [Restores("Core.UI.Menus.MiniGames.Radial.UIV_RadialMiniGame","get_CurrentAngle")]
        public static float Read009(global::Core.UI.Menus.MiniGames.Radial.UIV_RadialMiniGame self)=>self.@m_currentAngle;
        // Native movzx eax,byte ptr [rcx+79h]; ret; Core.UI.Menus.WhatsNew.WhatsNewSO.m_showForClientPlayers
        [Restores("Core.UI.Menus.WhatsNew.WhatsNewSO","get_ShowForClientPlayers")]
        public static bool Read010(global::Core.UI.Menus.WhatsNew.WhatsNewSO self)=>self.@m_showForClientPlayers;
        // Native movzx eax,byte ptr [rcx+78h]; ret; Core.UI.Menus.WhatsNew.WhatsNewSO.m_showEveryNewGame
        [Restores("Core.UI.Menus.WhatsNew.WhatsNewSO","get_ShowEveryNewGame")]
        public static bool Read011(global::Core.UI.Menus.WhatsNew.WhatsNewSO self)=>self.@m_showEveryNewGame;
        // Native mov eax,[rcx+90h]; ret; Core.UI.Menus.Storage.UIV_UIFloater.m_targetId
        [Restores("Core.UI.Menus.Storage.UIV_UIFloater","get_Target")]
        public static int Read012(global::Core.UI.Menus.Storage.UIV_UIFloater self)=>self.@m_targetId;
        // Native mov eax,[rcx+1E0h]; ret; Core.UI.Menus.Storage.UIV_StorageList.m_storageId
        [Restores("Core.UI.Menus.Storage.UIV_StorageList","get_StorageId")]
        public static int Read013(global::Core.UI.Menus.Storage.UIV_StorageList self)=>self.@m_storageId;
        // Native mov eax,[rcx+1DCh]; ret; Core.UI.Menus.Storage.UIV_StorageList.m_actorId
        [Restores("Core.UI.Menus.Storage.UIV_StorageList","get_ActorId")]
        public static int Read014(global::Core.UI.Menus.Storage.UIV_StorageList self)=>self.@m_actorId;
        // Native mov eax,[rcx+160h]; ret; Core.UI.Menus.Storage.UIV_StorageListItem.m_quantity
        [Restores("Core.UI.Menus.Storage.UIV_StorageListItem","get_Quantity")]
        public static int Read015(global::Core.UI.Menus.Storage.UIV_StorageListItem self)=>self.@m_quantity;
        // Native mov eax,[rcx+120h]; ret; Core.UI.Menus.ManageV2.Types.UIV_ManageSection_Enum_Item.m_currentIndex
        [Restores("Core.UI.Menus.ManageV2.Types.UIV_ManageSection_Enum_Item","get_CurrentIndex")]
        public static int Read016(global::Core.UI.Menus.ManageV2.Types.UIV_ManageSection_Enum_Item self)=>self.@m_currentIndex;
        // Native mov eax,[rcx+0A4h]; ret; Core.UI.Menus.Phone.AppMenus.Coop.UIV_CoopTile.m_target
        [Restores("Core.UI.Menus.Phone.AppMenus.Coop.UIV_CoopTile","get_Target")]
        public static int Read017(global::Core.UI.Menus.Phone.AppMenus.Coop.UIV_CoopTile self)=>self.@m_target;
        // Native mov eax,[rcx+0C0h]; ret; Core.UI.Menus.Phone.AppMenus.Leaderboards.UIV_LeaderboardCheckpointElement.m_bracket
        [Restores("Core.UI.Menus.Phone.AppMenus.Leaderboards.UIV_LeaderboardCheckpointElement","get_Bracket")]
        public static int Read018(global::Core.UI.Menus.Phone.AppMenus.Leaderboards.UIV_LeaderboardCheckpointElement self)=>self.@m_bracket;
        // Native movss xmm0,dword ptr [rcx+78h]; ret; Core.UI.Menus.Phone.AppMenus.TownInfo.Widgets.TownInfoWidgetBase.m_defaultSpacingAfter
        [Restores("Core.UI.Menus.Phone.AppMenus.TownInfo.Widgets.TownInfoWidgetBase","get_Spacing")]
        public static float Read019(global::Core.UI.Menus.Phone.AppMenus.TownInfo.Widgets.TownInfoWidgetBase self)=>self.@m_defaultSpacingAfter;
        // Native movzx eax,byte ptr [rcx+151h]; ret; Core.UI.Menus.Phone.AppMenus.Widgets.UIV_WidgetHUDEditor.m_controllerEditMode
        [Restores("Core.UI.Menus.Phone.AppMenus.Widgets.UIV_WidgetHUDEditor","get_ControllerEditMode")]
        public static bool Read020(global::Core.UI.Menus.Phone.AppMenus.Widgets.UIV_WidgetHUDEditor self)=>self.@m_controllerEditMode;
        // Native mov eax,[rcx+9Ch]; ret; Core.UI.Visuals.UIV_NotifyTally.m_count
        [Restores("Core.UI.Visuals.UIV_NotifyTally","get_Count")]
        public static int Read021(global::Core.UI.Visuals.UIV_NotifyTally self)=>self.@m_count;
        // Native mov eax,[rcx+0A0h]; ret; Core.UI.Visuals.UIV_NotifyTally.m_total
        [Restores("Core.UI.Visuals.UIV_NotifyTally","get_Total")]
        public static int Read022(global::Core.UI.Visuals.UIV_NotifyTally self)=>self.@m_total;
        // Native movzx eax,byte ptr [rcx+110h]; ret; Core.UI.Visuals.Buttons.UIV_ToggleButton.m_isOn
        [Restores("Core.UI.Visuals.Buttons.UIV_ToggleButton","get_IsOn")]
        public static bool Read023(global::Core.UI.Visuals.Buttons.UIV_ToggleButton self)=>self.@m_isOn;
        // Native mov eax,[rcx+0C0h]; ret; Core.UI.Visuals.Actions.UIV_Action_PromptGroup.m_target
        [Restores("Core.UI.Visuals.Actions.UIV_Action_PromptGroup","get_Target")]
        public static int Read024(global::Core.UI.Visuals.Actions.UIV_Action_PromptGroup self)=>self.@m_target;
        // Native movss xmm0,dword ptr [rcx+34h]; ret; Core.UI.Transitions.UITransition.m_currentDelay
        [Restores("Core.UI.Transitions.UITransition","get_CurrentDelay")]
        public static float Read025(global::Core.UI.Transitions.UITransition self)=>self.@m_currentDelay;
        // Native movss xmm0,dword ptr [rcx+30h]; ret; Core.UI.Transitions.UITransition.m_currentTime
        [Restores("Core.UI.Transitions.UITransition","get_CurrentTime")]
        public static float Read026(global::Core.UI.Transitions.UITransition self)=>self.@m_currentTime;
        // Native movss xmm0,dword ptr [rcx+38h]; ret; Core.UI.Transitions.UITransition.m_timeDuration
        [Restores("Core.UI.Transitions.UITransition","get_TimeDuration")]
        public static float Read027(global::Core.UI.Transitions.UITransition self)=>self.@m_timeDuration;
        // Native movss xmm0,dword ptr [rcx+3Ch]; ret; Core.UI.Transitions.UITransition.m_delayDuration
        [Restores("Core.UI.Transitions.UITransition","get_DelayDuration")]
        public static float Read028(global::Core.UI.Transitions.UITransition self)=>self.@m_delayDuration;
        // Native mov eax,[rcx+0B8h]; ret; Core.UI.WorldSpace.PlacementVisual.m_boundPlayerID
        [Restores("Core.UI.WorldSpace.PlacementVisual","get_BoundPlayerId")]
        public static int Read029(global::Core.UI.WorldSpace.PlacementVisual self)=>self.@m_boundPlayerID;
        // Native mov eax,[rcx+28h]; ret; Core.UI.WorldSpace.Validation.PlacementValidation_Dockable.m_currentDock
        [Restores("Core.UI.WorldSpace.Validation.PlacementValidation_Dockable","get_CurrentDock")]
        public static int Read030(global::Core.UI.WorldSpace.Validation.PlacementValidation_Dockable self)=>self.@m_currentDock;
        // Native mov eax,[rcx+2Ch]; ret; Core.UI.WorldSpace.Validation.PlacementValidation_Dockable.m_targetIndex
        [Restores("Core.UI.WorldSpace.Validation.PlacementValidation_Dockable","get_TargetIndex")]
        public static int Read031(global::Core.UI.WorldSpace.Validation.PlacementValidation_Dockable self)=>self.@m_targetIndex;
        // Native mov eax,[rcx+30h]; ret; Core.UI.WorldSpace.Validation.PlacementValidation_Dockable.m_existingId
        [Restores("Core.UI.WorldSpace.Validation.PlacementValidation_Dockable","get_ExistingId")]
        public static int Read032(global::Core.UI.WorldSpace.Validation.PlacementValidation_Dockable self)=>self.@m_existingId;
        // Native mov eax,[rcx+50h]; ret; Core.UI.WorldSpace.Validation.PlacementValidation_Dockable.m_rotation
        [Restores("Core.UI.WorldSpace.Validation.PlacementValidation_Dockable","get_Rotation")]
        public static int Read033(global::Core.UI.WorldSpace.Validation.PlacementValidation_Dockable self)=>self.@m_rotation;
        // Native mov eax,[rcx+28h]; ret; Core.UI.WorldSpace.Validation.PlacementValidation_Dockable.m_currentDock
        [Restores("Core.UI.WorldSpace.Validation.PlacementValidation_Dockable","get_RootGridTarget")]
        public static int Read034(global::Core.UI.WorldSpace.Validation.PlacementValidation_Dockable self)=>self.@m_currentDock;
        // Native mov eax,[rcx+28h]; ret; Core.UI.WorldSpace.Validation.PlacementValidation_BoundsSelect.m_actorId
        [Restores("Core.UI.WorldSpace.Validation.PlacementValidation_BoundsSelect","get_TargetId")]
        public static int Read035(global::Core.UI.WorldSpace.Validation.PlacementValidation_BoundsSelect self)=>self.@m_actorId;
        // Native mov eax,[rcx+48h]; ret; Core.UI.WorldSpace.Validation.PlacementValidation_ActorInspect.m_variationIndex
        [Restores("Core.UI.WorldSpace.Validation.PlacementValidation_ActorInspect","get_VariationIndex")]
        public static int Read036(global::Core.UI.WorldSpace.Validation.PlacementValidation_ActorInspect self)=>self.@m_variationIndex;
        // Native mov eax,[rcx+4Ch]; ret; Core.UI.WorldSpace.Validation.PlacementValidation_ActorMove.m_rotation
        [Restores("Core.UI.WorldSpace.Validation.PlacementValidation_ActorMove","get_Rotation")]
        public static int Read037(global::Core.UI.WorldSpace.Validation.PlacementValidation_ActorMove self)=>self.@m_rotation;
        // Native movzx eax,byte ptr [rcx+18h]; ret; Core.Calendar.Attributes.CalendarMinutesAttribute.m_showDays
        [Restores("Core.Calendar.Attributes.CalendarMinutesAttribute","get_ShowDays")]
        public static bool Read038(global::Core.Calendar.Attributes.CalendarMinutesAttribute self)=>global::Core.Calendar.Attributes.CalendarMinutesAttribute.__f_m_showDays(self);
        // Native mov rax,[rcx+38h]; ret; Core.Input.MouseGlyphDef.m_layout
        [Restores("Core.Input.MouseGlyphDef","get_Layout")]
        public static string Read039(global::Core.Input.MouseGlyphDef self)=>self.@m_layout;
        // Native mov rax,[rcx+38h]; ret; Core.Input.GamepadGlyphDef.m_layout
        [Restores("Core.Input.GamepadGlyphDef","get_Layout")]
        public static string Read040(global::Core.Input.GamepadGlyphDef self)=>self.@m_layout;
        // Native mov rax,[rcx+28h]; ret; Core.Cameras.CameraSolverManager.m_playerCameraId
        [Restores("Core.Cameras.CameraSolverManager","get_PlayerCameraId")]
        public static string Read041(global::Core.Cameras.CameraSolverManager self)=>self.@m_playerCameraId;
        // Native mov rax,[rcx+28h]; ret; Core.Common.ScriptableObjectWithGUID.m_threadSafeName
        [Restores("Core.Common.ScriptableObjectWithGUID","get_Name")]
        public static string Read042(global::Core.Common.ScriptableObjectWithGUID self)=>self.@m_threadSafeName;
    }
}
