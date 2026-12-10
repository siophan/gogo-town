namespace GGT.Recovery.States
{
    public static class RestoredNativeStructQueriesCodex
    {
        [Restores("Core.Options.ParamTypes.OptionParam_RebindControl", "get_Bind")]
        public static global::Core.Actors.InputActions.InputActionBindingReference ReadBind(global::Core.Options.ParamTypes.OptionParam_RebindControl self) => global::Core.Options.ParamTypes.OptionParam_RebindControl.__f_m_bind(self);

        [Restores("Core.Actors.ActorType", "get_DisplayDescription")]
        public static global::Core.Localization.LocalizedString ReadDisplayDescription(global::Core.Actors.ActorType self) => self.@m_displayDescription;

        [Restores("Core.Actors.ActorType", "get_DisplayName")]
        public static global::Core.Localization.LocalizedString ReadDisplayName(global::Core.Actors.ActorType self) => self.@m_displayName;

        [Restores("Core.Actors.Managed.OutputSO", "GetString")]
        public static global::Core.Localization.LocalizedString GetString(global::Core.Actors.Managed.OutputSO self) => self.@EntryString;

        [Restores("Core.Colours.WallpaperSO", "GetDisplayName")]
        public static global::Core.Localization.LocalizedString GetDisplayName(global::Core.Colours.WallpaperSO self) => self.@m_displayName;

        [Restores("Core.Colours.WallpaperSO", "get_DisplayName")]
        public static global::Core.Localization.LocalizedString ReadDisplayName(global::Core.Colours.WallpaperSO self) => self.@m_displayName;

        [Restores("Core.Emotes.LocateEmergencyEmote", "get_DisplayName")]
        public static global::Core.Localization.LocalizedString ReadDisplayName(global::Core.Emotes.LocateEmergencyEmote self) => self.@m_name;

        [Restores("Core.Emotes.PlayerEmoteSO", "get_DisplayName")]
        public static global::Core.Localization.LocalizedString ReadDisplayName(global::Core.Emotes.PlayerEmoteSO self) => self.@Name;

        [Restores("Core.Emotes.PlayerPingEmote", "get_DisplayName")]
        public static global::Core.Localization.LocalizedString ReadDisplayName(global::Core.Emotes.PlayerPingEmote self) => self.@m_name;

        [Restores("Core.KeyItems.KeyItem", "GetDisplayName")]
        public static global::Core.Localization.LocalizedString GetDisplayName(global::Core.KeyItems.KeyItem self) => self.@DisplayName;

        [Restores("Core.NPC.NPCArchetypeTraitSO", "get_Description")]
        public static global::Core.Localization.LocalizedString ReadDescription(global::Core.NPC.NPCArchetypeTraitSO self) => self.@m_description;

        [Restores("Core.NPC.NPCArchetypeTraitSO", "get_DisplayName")]
        public static global::Core.Localization.LocalizedString ReadDisplayName(global::Core.NPC.NPCArchetypeTraitSO self) => self.@m_displayName;

        [Restores("Core.NPC.NPCDefSO", "GetDisplayName")]
        public static global::Core.Localization.LocalizedString GetDisplayName(global::Core.NPC.NPCDefSO self) => self.@m_entityName;

        [Restores("Core.NPC.NPCDefSO", "get_DisplayName")]
        public static global::Core.Localization.LocalizedString ReadDisplayName(global::Core.NPC.NPCDefSO self) => self.@m_entityName;

        [Restores("Core.Networking.PlayerPermissionSO", "get_DisplayName")]
        public static global::Core.Localization.LocalizedString ReadDisplayName(global::Core.Networking.PlayerPermissionSO self) => self.@PermissionGroupName;

        [Restores("Core.Recipes.Recipe", "GetDisplayName")]
        public static global::Core.Localization.LocalizedString GetDisplayName(global::Core.Recipes.Recipe self) => self.@m_displayName;

        [Restores("Core.Recipes.Recipe", "get_DisplayName")]
        public static global::Core.Localization.LocalizedString ReadDisplayName(global::Core.Recipes.Recipe self) => self.@m_displayName;

        [Restores("Core.Seeds.GrowDefSO", "get_DisplayName")]
        public static global::Core.Localization.LocalizedString ReadDisplayName(global::Core.Seeds.GrowDefSO self) => self.@m_displayName;

        [Restores("Core.Seeds.SeedType", "GetDisplayName")]
        public static global::Core.Localization.LocalizedString GetDisplayName(global::Core.Seeds.SeedType self) => self.@m_displayName;

        [Restores("Core.Spawning.Request_Condition", "get_DisplayText")]
        public static global::Core.Localization.LocalizedString ReadDisplayText(global::Core.Spawning.Request_Condition self) => self.@Text;

        [Restores("Core.TechTree.Package.PackageContents_Runtime", "GetDescriptionInternal")]
        public static global::Core.Localization.LocalizedString GetDescriptionInternal(global::Core.TechTree.Package.PackageContents_Runtime self) => global::Core.TechTree.Package.PackageContents_Runtime.__f_m_description(self);

        [Restores("Core.TechTree.Package.PackageContents_Runtime", "GetNameInternal")]
        public static global::Core.Localization.LocalizedString GetNameInternal(global::Core.TechTree.Package.PackageContents_Runtime self) => global::Core.TechTree.Package.PackageContents_Runtime.__f_m_name(self);

        [Restores("Core.Todo.Elements.TodoElement_ClaimLeaderboardRewards/Runtime", "GetText")]
        public static global::Core.Localization.LocalizedString GetText(global::Core.Todo.Elements.TodoElement_ClaimLeaderboardRewards.Runtime self) => self.@Title;

        [Restores("Core.Todo.Elements.TodoElement_Stub/Runtime", "GetText")]
        public static global::Core.Localization.LocalizedString GetText(global::Core.Todo.Elements.TodoElement_Stub.Runtime self) => self.@Title;

        [Restores("Core.Todo.Tasks.RuntimeTodoTask", "GetText")]
        public static global::Core.Localization.LocalizedString GetText(global::Core.Todo.Tasks.RuntimeTodoTask self) => self.@Title;

        [Restores("Core.TownSettings.TownSettingElementCollection/TownSettingElement", "get_DisplayName")]
        public static global::Core.Localization.LocalizedString ReadDisplayName(global::Core.TownSettings.TownSettingElementCollection.TownSettingElement self) => global::Core.TownSettings.TownSettingElementCollection.TownSettingElement.__f_m_displayName(self);

        [Restores("Core.UI.Multiplayer.Modes.UIV_JoinGameMode", "get_FullLabel")]
        public static global::Core.Localization.LocalizedString ReadFullLabel(global::Core.UI.Multiplayer.Modes.UIV_JoinGameMode self) => self.@m_fullLabel;

        [Restores("Core.UI.Multiplayer.Modes.UIV_JoinGameMode", "get_Label")]
        public static global::Core.Localization.LocalizedString ReadLabel(global::Core.UI.Multiplayer.Modes.UIV_JoinGameMode self) => self.@m_tabLabel;

        [Restores("Core.Unlockables.Unlockable", "get_Description")]
        public static global::Core.Localization.LocalizedString ReadDescription(global::Core.Unlockables.Unlockable self) => self.@m_description;

        [Restores("Core.Unlockables.Unlockable", "get_Title")]
        public static global::Core.Localization.LocalizedString ReadTitle(global::Core.Unlockables.Unlockable self) => self.@m_title;

        [Restores("Core.UI.Inventory.UIV_Inventory", "get_AddZoneCellPrompt")]
        public static global::Core.UI.Visuals.Prompts.UIV_Prompt.Data ReadAddZoneCellPrompt(global::Core.UI.Inventory.UIV_Inventory self) => self.@m_addZoneCellPrompt;

        [Restores("Core.UI.Inventory.UIV_Inventory", "get_CloneDefPrompt")]
        public static global::Core.UI.Visuals.Prompts.UIV_Prompt.Data ReadCloneDefPrompt(global::Core.UI.Inventory.UIV_Inventory self) => self.@m_cloneDef;

        [Restores("Core.UI.Inventory.UIV_Inventory", "get_ColourEyeDropPrompt")]
        public static global::Core.UI.Visuals.Prompts.UIV_Prompt.Data ReadColourEyeDropPrompt(global::Core.UI.Inventory.UIV_Inventory self) => self.@m_colourDropDef;

        [Restores("Core.UI.Inventory.UIV_Inventory", "get_ColourPickerNoTargetPrompt")]
        public static global::Core.UI.Visuals.Prompts.UIV_Prompt.Data ReadColourPickerNoTargetPrompt(global::Core.UI.Inventory.UIV_Inventory self) => self.@m_colourPickerNoTargetPrompt;

        [Restores("Core.UI.Inventory.UIV_Inventory", "get_ColourPickerPrompt")]
        public static global::Core.UI.Visuals.Prompts.UIV_Prompt.Data ReadColourPickerPrompt(global::Core.UI.Inventory.UIV_Inventory self) => self.@m_colourPickerPrompt;

        [Restores("Core.UI.Inventory.UIV_Inventory", "get_CycleColourPrompt")]
        public static global::Core.UI.Visuals.Prompts.UIV_Prompt.Data ReadCycleColourPrompt(global::Core.UI.Inventory.UIV_Inventory self) => self.@m_cycleColourDef;

        [Restores("Core.UI.Inventory.UIV_Inventory", "get_CycleTargetPrompt")]
        public static global::Core.UI.Visuals.Prompts.UIV_Prompt.Data ReadCycleTargetPrompt(global::Core.UI.Inventory.UIV_Inventory self) => self.@m_cycleTargetDef;

        [Restores("Core.UI.Inventory.UIV_Inventory", "get_CycleVariantsPrompt")]
        public static global::Core.UI.Visuals.Prompts.UIV_Prompt.Data ReadCycleVariantsPrompt(global::Core.UI.Inventory.UIV_Inventory self) => self.@m_cycleVariantsDef;

        [Restores("Core.UI.Inventory.UIV_Inventory", "get_DeletePrompt")]
        public static global::Core.UI.Visuals.Prompts.UIV_Prompt.Data ReadDeletePrompt(global::Core.UI.Inventory.UIV_Inventory self) => self.@m_deleteDef;

        [Restores("Core.UI.Inventory.UIV_Inventory", "get_EyeDropPrompt")]
        public static global::Core.UI.Visuals.Prompts.UIV_Prompt.Data ReadEyeDropPrompt(global::Core.UI.Inventory.UIV_Inventory self) => self.@m_eyeDropDef;

        [Restores("Core.UI.Inventory.UIV_Inventory", "get_MovePrompt")]
        public static global::Core.UI.Visuals.Prompts.UIV_Prompt.Data ReadMovePrompt(global::Core.UI.Inventory.UIV_Inventory self) => self.@m_moveDef;

        [Restores("Core.UI.Inventory.UIV_Inventory", "get_PickUpPrompt")]
        public static global::Core.UI.Visuals.Prompts.UIV_Prompt.Data ReadPickUpPrompt(global::Core.UI.Inventory.UIV_Inventory self) => self.@m_pickUpDef;

        [Restores("Core.UI.Inventory.UIV_Inventory", "get_PlacePrompt")]
        public static global::Core.UI.Visuals.Prompts.UIV_Prompt.Data ReadPlacePrompt(global::Core.UI.Inventory.UIV_Inventory self) => self.@m_placeDef;

        [Restores("Core.UI.Inventory.UIV_Inventory", "get_RemoveZoneCellPrompt")]
        public static global::Core.UI.Visuals.Prompts.UIV_Prompt.Data ReadRemoveZoneCellPrompt(global::Core.UI.Inventory.UIV_Inventory self) => self.@m_removeZoneCellPrompt;

        [Restores("Core.UI.Inventory.UIV_Inventory", "get_RotatePrompt")]
        public static global::Core.UI.Visuals.Prompts.UIV_Prompt.Data ReadRotatePrompt(global::Core.UI.Inventory.UIV_Inventory self) => self.@m_rotateDef;

        [Restores("Core.UI.Inventory.UIV_Inventory", "get_StorePrompt")]
        public static global::Core.UI.Visuals.Prompts.UIV_Prompt.Data ReadStorePrompt(global::Core.UI.Inventory.UIV_Inventory self) => self.@m_storePrompt;

        [Restores("Core.UI.Inventory.UIV_Inventory", "get_TerraformDef")]
        public static global::Core.UI.Visuals.Prompts.UIV_Prompt.Data ReadTerraformDef(global::Core.UI.Inventory.UIV_Inventory self) => self.@m_terraformDef;

        [Restores("Core.UI.Inventory.UIV_Inventory", "get_ToggleHighlightPrompt")]
        public static global::Core.UI.Visuals.Prompts.UIV_Prompt.Data ReadToggleHighlightPrompt(global::Core.UI.Inventory.UIV_Inventory self) => self.@m_toggleHighlightPrompt;

        [Restores("Core.UI.Inventory.UIV_Inventory", "get_UnlockInternalZonePrompt")]
        public static global::Core.UI.Visuals.Prompts.UIV_Prompt.Data ReadUnlockInternalZonePrompt(global::Core.UI.Inventory.UIV_Inventory self) => self.@m_unlockInternalZonePrompt;

        [Restores("Core.UI.Inventory.UIV_Inventory", "get_WallpaperEyeDropPrompt")]
        public static global::Core.UI.Visuals.Prompts.UIV_Prompt.Data ReadWallpaperEyeDropPrompt(global::Core.UI.Inventory.UIV_Inventory self) => self.@m_wallpaperDropDef;

        [Restores("Core.Managers.Common.GameManager", "get_SessionId")]
        public static global::System.Guid ReadSessionId(global::Core.Managers.Common.GameManager self) => self.@m_sessionId;

        [Restores("Core.UI.WorldSpace.Validation.PlacementValidation_Dockable", "get_LastPosition")]
        public static global::UnityEngine.Vector3 ReadLastPosition(global::Core.UI.WorldSpace.Validation.PlacementValidation_Dockable self) => self.@m_lastPosition;

        [Restores("SODSolverV3", "get_EvaluatedPosition")]
        public static global::UnityEngine.Vector3 ReadEvaluatedPosition(global::SODSolverV3 self) => global::SODSolverV3.__f_stateEval(self);

        [Restores("SODSolverV3", "get_Velocity")]
        public static global::UnityEngine.Vector3 ReadVelocity(global::SODSolverV3 self) => global::SODSolverV3.__f_stateVel(self);

    }
}
