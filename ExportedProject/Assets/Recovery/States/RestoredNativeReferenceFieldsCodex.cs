// Native reference field getters only; exact field offset proof in native-reference-field-audit/verified-fields.json.
// Reference identity is preserved, including null and destroyed Unity objects. No lifetime or loading behavior is added.
namespace GGT.Recovery.States {
    public static class RestoredNativeReferenceFieldsCodex {
        // mov rax,[rcx+18h]; ret; Core.Cinematics.CinematicController.m_sequence
        [Restores("Core.Cinematics.CinematicController","get_ActiveSequence")]
        public static global::Core.Cinematics.ICinematicSequence Read000(global::Core.Cinematics.CinematicController self)=>global::Core.Cinematics.CinematicController.__f_m_sequence(self);
        // mov rax,[rcx+10h]; ret; Core.Cinematics.CinematicController.m_source
        [Restores("Core.Cinematics.CinematicController","get_Source")]
        public static global::Core.Cinematics.ICinematicSource Read001(global::Core.Cinematics.CinematicController self)=>global::Core.Cinematics.CinematicController.__f_m_source(self);
        // mov rax,[rcx+38h]; ret; Core.Cinematics.DialogueCinematic/Sequence.m_strings
        [Restores("Core.Cinematics.DialogueCinematic/Sequence","get_Strings")]
        public static global::Core.Localization.LocalizedString[] Read002(global::Core.Cinematics.DialogueCinematic.Sequence self)=>global::Core.Cinematics.DialogueCinematic.Sequence.__f_m_strings(self);
        // mov rax,[rcx+30h]; ret; Core.ResearchTree.ResearchStreamCategories/Category.m_sprite
        [Restores("Core.ResearchTree.ResearchStreamCategories/Category","get_Sprite")]
        public static global::UnityEngine.AddressableAssets.AssetReferenceSprite Read003(global::Core.ResearchTree.ResearchStreamCategories.Category self)=>global::Core.ResearchTree.ResearchStreamCategories.Category.__f_m_sprite(self);
        // mov rax,[rcx+0C0h]; ret; Core.UI.UIManager.m_registry
        [Restores("Core.UI.UIManager","get_Registry")]
        public static global::Core.UI.UIRegistry Read004(global::Core.UI.UIManager self)=>self.@m_registry;
        // mov rax,[rcx+58h]; ret; Core.UI.UIManager.m_layerDefinitions
        [Restores("Core.UI.UIManager","get_LayerDefinitions")]
        public static global::Core.UI.UILayerDef[] Read005(global::Core.UI.UIManager self)=>self.@m_layerDefinitions;
        // mov rax,[rcx+50h]; ret; Core.UI.UIManager.m_primaryContainer
        [Restores("Core.UI.UIManager","get_PrimaryContainer")]
        public static global::UnityEngine.Transform Read006(global::Core.UI.UIManager self)=>self.@m_primaryContainer;
        // mov rax,[rcx+60h]; ret; Core.UI.UIManager.m_rootCanvas
        [Restores("Core.UI.UIManager","get_PrimaryCanvas")]
        public static global::UnityEngine.Canvas Read007(global::Core.UI.UIManager self)=>self.@m_rootCanvas;
        // mov rax,[rcx+0B0h]; ret; Core.UI.UIManager.m_primaryStack
        [Restores("Core.UI.UIManager","get_PrimaryStack")]
        public static global::Core.UI.UIStack Read008(global::Core.UI.UIManager self)=>self.@m_primaryStack;
        // mov rax,[rcx+0A8h]; ret; Core.UI.UIManager.m_greyscaleMaterial
        [Restores("Core.UI.UIManager","get_GreyscaleMaterial")]
        public static global::UnityEngine.Material Read009(global::Core.UI.UIManager self)=>self.@m_greyscaleMaterial;
        // mov rax,[rcx+90h]; ret; Core.UI.UIManager.m_hoverAudio
        [Restores("Core.UI.UIManager","get_HoverAudio")]
        public static global::Core.Audio.SoundData Read010(global::Core.UI.UIManager self)=>self.@m_hoverAudio;
        // mov rax,[rcx+98h]; ret; Core.UI.UIManager.m_submitAudio
        [Restores("Core.UI.UIManager","get_SubmitAudio")]
        public static global::Core.Audio.SoundData Read011(global::Core.UI.UIManager self)=>self.@m_submitAudio;
        // mov rax,[rcx+0A0h]; ret; Core.UI.UIManager.m_backAudio
        [Restores("Core.UI.UIManager","get_BackAudio")]
        public static global::Core.Audio.SoundData Read012(global::Core.UI.UIManager self)=>self.@m_backAudio;
        // mov rax,[rcx+170h]; ret; Core.UI.UIS_TextInput.m_inputField
        [Restores("Core.UI.UIS_TextInput","get_InputField")]
        public static global::TMPro.TMP_InputField Read013(global::Core.UI.UIS_TextInput self)=>self.@m_inputField;
        // mov rax,[rcx+50h]; ret; Core.UI.Style.UIStyleManager.m_style
        [Restores("Core.UI.Style.UIStyleManager","get_Style")]
        public static global::Core.UI.Style.UIStyleDef Read014(global::Core.UI.Style.UIStyleManager self)=>self.@m_style;
        // mov rax,[rcx+468h]; ret; Core.UI.Inventory.UIV_Inventory.m_activeMode
        [Restores("Core.UI.Inventory.UIV_Inventory","get_ActiveMode")]
        public static global::Core.UI.Inventory.Modes.InventoryMode Read015(global::Core.UI.Inventory.UIV_Inventory self)=>self.@m_activeMode;
        // mov rax,[rcx+150h]; ret; Core.UI.Inventory.UIV_Inventory.m_promptGroup
        [Restores("Core.UI.Inventory.UIV_Inventory","get_PromptGroup")]
        public static global::Core.UI.Visuals.Prompts.UIV_PromptGroup Read016(global::Core.UI.Inventory.UIV_Inventory self)=>self.@m_promptGroup;
        // mov rax,[rcx+140h]; ret; Core.UI.Inventory.UIV_Inventory.m_colourPicker
        [Restores("Core.UI.Inventory.UIV_Inventory","get_ColourPicker")]
        public static global::Core.UI.ColourPicker.Visuals.UIV_ColourPickerGroup Read017(global::Core.UI.Inventory.UIV_Inventory self)=>self.@m_colourPicker;
        // mov rax,[rcx+20h]; ret; Core.UI.Inventory.Modes.InventoryMode.m_category
        [Restores("Core.UI.Inventory.Modes.InventoryMode","get_Category")]
        public static global::Core.Categories.InventoryCategorySO Read018(global::Core.UI.Inventory.Modes.InventoryMode self)=>self.@m_category;
        // mov rax,[rcx+100h]; ret; Core.UI.Menus.Splash.UISplashScreen.m_image
        [Restores("Core.UI.Menus.Splash.UISplashScreen","get_Image")]
        public static global::UnityEngine.UI.Image Read019(global::Core.UI.Menus.Splash.UISplashScreen self)=>self.@m_image;
        // mov rax,[rcx+0F8h]; ret; Core.UI.Menus.Splash.UISplashScreen.m_label
        [Restores("Core.UI.Menus.Splash.UISplashScreen","get_Label")]
        public static global::Core.Localization.Components.LocalizedTextComponent Read020(global::Core.UI.Menus.Splash.UISplashScreen self)=>self.@m_label;
        // mov rax,[rcx+118h]; ret; Core.UI.Menus.Splash.UISplashScreen.m_ratioFitter
        [Restores("Core.UI.Menus.Splash.UISplashScreen","get_RatioFitter")]
        public static global::UnityEngine.UI.AspectRatioFitter Read021(global::Core.UI.Menus.Splash.UISplashScreen self)=>self.@m_ratioFitter;
        // mov rax,[rcx+0A8h]; ret; Core.UI.Menus.MiniGames.Radial.UIV_RadialMiniGame.m_defaultSettings
        [Restores("Core.UI.Menus.MiniGames.Radial.UIV_RadialMiniGame","get_Settings")]
        public static global::Core.UI.Menus.MiniGames.Radial.RadialMiniGameSO Read022(global::Core.UI.Menus.MiniGames.Radial.UIV_RadialMiniGame self)=>self.@m_defaultSettings;
        // mov rax,[rcx+88h]; ret; Core.UI.Menus.Storage.UIV_UIFloater.m_prefab
        [Restores("Core.UI.Menus.Storage.UIV_UIFloater","get_Prefab")]
        public static global::Core.UI.Menus.Storage.UIV_UIFloater Read023(global::Core.UI.Menus.Storage.UIV_UIFloater self)=>self.@m_prefab;
        // mov rax,[rcx+0D0h]; ret; Core.UI.Menus.Phone.UIMenu_PhoneApp.m_appDefInfo
        [Restores("Core.UI.Menus.Phone.UIMenu_PhoneApp","get_AppDef")]
        public static global::Core.Phone.PhoneAppDef Read024(global::Core.UI.Menus.Phone.UIMenu_PhoneApp self)=>self.@m_appDefInfo;
        // mov rax,[rcx+88h]; ret; Core.UI.Menus.Phone.UIV_PhoneAppIcon.m_appButton
        [Restores("Core.UI.Menus.Phone.UIV_PhoneAppIcon","get_Button")]
        public static global::Core.UI.Selectables.UIS_Button Read025(global::Core.UI.Menus.Phone.UIV_PhoneAppIcon self)=>self.@m_appButton;
        // mov rax,[rcx+120h]; ret; Core.UI.Menus.Phone.UIMenu_Phone.m_hoverElementContainer
        [Restores("Core.UI.Menus.Phone.UIMenu_Phone","get_HoverElementContainer")]
        public static global::UnityEngine.RectTransform Read026(global::Core.UI.Menus.Phone.UIMenu_Phone self)=>self.@m_hoverElementContainer;
        // mov rax,[rcx+128h]; ret; Core.UI.Menus.Phone.UIMenu_Phone.m_portraitContainer
        [Restores("Core.UI.Menus.Phone.UIMenu_Phone","get_PortraitContainer")]
        public static global::UnityEngine.RectTransform Read027(global::Core.UI.Menus.Phone.UIMenu_Phone self)=>self.@m_portraitContainer;
        // mov rax,[rcx+130h]; ret; Core.UI.Menus.Phone.UIMenu_Phone.m_landscapeContainer
        [Restores("Core.UI.Menus.Phone.UIMenu_Phone","get_LandscapeContainer")]
        public static global::UnityEngine.RectTransform Read028(global::Core.UI.Menus.Phone.UIMenu_Phone self)=>self.@m_landscapeContainer;
        // mov rax,[rcx+148h]; ret; Core.UI.Menus.Phone.UIMenu_Phone.m_hoverLabel
        [Restores("Core.UI.Menus.Phone.UIMenu_Phone","get_HoverLabel")]
        public static global::Core.UI.Visuals.UIV_Label Read029(global::Core.UI.Menus.Phone.UIMenu_Phone self)=>self.@m_hoverLabel;
        // mov rax,[rcx+0D8h]; ret; Core.UI.Menus.Phone.UIMenu_Phone.m_stylePrefabManager
        [Restores("Core.UI.Menus.Phone.UIMenu_Phone","get_Style")]
        public static global::Core.UI.Style.UIStylePrefabManager Read030(global::Core.UI.Menus.Phone.UIMenu_Phone self)=>self.@m_stylePrefabManager;
        // mov rax,[rcx+0E0h]; ret; Core.UI.Menus.Phone.UIMenu_Phone.m_cursor
        [Restores("Core.UI.Menus.Phone.UIMenu_Phone","get_Cursor")]
        public static global::Core.UI.Menus.Phone.UIC_PhoneCursor Read031(global::Core.UI.Menus.Phone.UIMenu_Phone self)=>self.@m_cursor;
        // mov rax,[rcx+0E8h]; ret; Core.UI.Menus.Phone.UIMenu_Phone.m_navigation
        [Restores("Core.UI.Menus.Phone.UIMenu_Phone","get_Nav")]
        public static global::Core.UI.Menus.Phone.UIV_PhoneNav Read032(global::Core.UI.Menus.Phone.UIMenu_Phone self)=>self.@m_navigation;
        // mov rax,[rcx+1E0h]; ret; Core.UI.Menus.Phone.UIMenu_Phone.m_appManagement
        [Restores("Core.UI.Menus.Phone.UIMenu_Phone","get_Apps")]
        public static global::Core.UI.Menus.Phone.AppManagement Read033(global::Core.UI.Menus.Phone.UIMenu_Phone self)=>self.@m_appManagement;
        // mov rax,[rcx+110h]; ret; Core.UI.Menus.Phone.AppMenus.UIMenu_PhoneApp_ResearchTree.m_hoverInfo
        [Restores("Core.UI.Menus.Phone.AppMenus.UIMenu_PhoneApp_ResearchTree","get_HoverInfo")]
        public static global::Core.UI.Menus.Phone.AppMenus.ResearchTree.UIV_ResearchHoverInfo Read034(global::Core.UI.Menus.Phone.AppMenus.UIMenu_PhoneApp_ResearchTree self)=>self.@m_hoverInfo;
        // mov rax,[rcx+130h]; ret; Core.UI.Menus.Phone.AppMenus.UIMenu_PhoneApp_TownInfo.m_townInfoDataViewer
        [Restores("Core.UI.Menus.Phone.AppMenus.UIMenu_PhoneApp_TownInfo","get_DataViewer")]
        public static global::Core.TownInfo.DataViewer Read035(global::Core.UI.Menus.Phone.AppMenus.UIMenu_PhoneApp_TownInfo self)=>self.@m_townInfoDataViewer;
        // mov rax,[rcx+18h]; ret; Core.UI.Menus.Phone.AppMenus.UIMenu_PhoneApp_TownInfo/InfoDisplayData.SectionSprite
        [Restores("Core.UI.Menus.Phone.AppMenus.UIMenu_PhoneApp_TownInfo/InfoDisplayData","get_Sprite")]
        public static global::UnityEngine.AddressableAssets.AssetReferenceSprite Read036(global::Core.UI.Menus.Phone.AppMenus.UIMenu_PhoneApp_TownInfo.InfoDisplayData self)=>self.@SectionSprite;
        // mov rax,[rcx+18h]; ret; Core.UI.Menus.Phone.AppMenus.Coop.UIV_CoopTile/TileStateContainer.m_currentState
        [Restores("Core.UI.Menus.Phone.AppMenus.Coop.UIV_CoopTile/TileStateContainer","get_CurrentState")]
        public static global::Core.UI.Menus.Phone.AppMenus.Coop.UIV_CoopTile.TileState Read037(global::Core.UI.Menus.Phone.AppMenus.Coop.UIV_CoopTile.TileStateContainer self)=>self.@m_currentState;
        // mov rax,[rcx+0C0h]; ret; Core.UI.Menus.Phone.AppMenus.Leaderboards.UIV_LeaderboardNavigation.m_currentTab
        [Restores("Core.UI.Menus.Phone.AppMenus.Leaderboards.UIV_LeaderboardNavigation","get_CurrentTab")]
        public static global::Core.UI.Menus.Phone.AppMenus.Leaderboards.UIV_LeaderboardTab Read038(global::Core.UI.Menus.Phone.AppMenus.Leaderboards.UIV_LeaderboardNavigation self)=>self.@m_currentTab;
        // mov rax,[rcx+90h]; ret; Core.UI.Menus.Phone.AppMenus.Tech.Rebuy.UIV_TechMode_Rebuy.m_categories
        [Restores("Core.UI.Menus.Phone.AppMenus.Tech.Rebuy.UIV_TechMode_Rebuy","get_Categories")]
        public static global::Core.UI.Menus.Phone.AppMenus.Tech.Rebuy.UIV_TechRebuyCategories Read039(global::Core.UI.Menus.Phone.AppMenus.Tech.Rebuy.UIV_TechMode_Rebuy self)=>self.@m_categories;
        // mov rax,[rcx+0E8h]; ret; Core.UI.Menus.Manage.UIMenu_Manage.m_hoverInfo
        [Restores("Core.UI.Menus.Manage.UIMenu_Manage","get_HoverInfo")]
        public static global::Core.UI.Menus.Manage.UIV_ManageHoverInfo Read040(global::Core.UI.Menus.Manage.UIMenu_Manage self)=>self.@m_hoverInfo;
        // mov rax,[rcx+30h]; ret; Core.UI.Menus.EmoteWheel.PlayerEmoteCollection.m_collection
        [Restores("Core.UI.Menus.EmoteWheel.PlayerEmoteCollection","get_Collection")]
        public static global::Core.Common.ScriptableObjectWithGUID[] Read041(global::Core.UI.Menus.EmoteWheel.PlayerEmoteCollection self)=>self.@m_collection;
        // mov rax,[rcx+80h]; ret; Core.UI.Visuals.UIV_ContextPrompt.m_actionReference
        [Restores("Core.UI.Visuals.UIV_ContextPrompt","get_ActionReference")]
        public static global::UnityEngine.InputSystem.InputActionReference Read042(global::Core.UI.Visuals.UIV_ContextPrompt self)=>self.@m_actionReference;
        // mov rax,[rcx+0A0h]; ret; Core.UI.Visuals.UIV_DynamicContextPrompt.m_actionReference
        [Restores("Core.UI.Visuals.UIV_DynamicContextPrompt","get_ActionReference")]
        public static global::UnityEngine.InputSystem.InputActionReference Read043(global::Core.UI.Visuals.UIV_DynamicContextPrompt self)=>self.@m_actionReference;
        // mov rax,[rcx+80h]; ret; Core.UI.Visuals.UIV_ExpandableGroup.m_contentContainer
        [Restores("Core.UI.Visuals.UIV_ExpandableGroup","get_ContentContainer")]
        public static global::UnityEngine.RectTransform Read044(global::Core.UI.Visuals.UIV_ExpandableGroup self)=>self.@m_contentContainer;
        // mov rax,[rcx+0C0h]; ret; Core.UI.Visuals.Prompts.UIV_Prompt.m_offsetContainer
        [Restores("Core.UI.Visuals.Prompts.UIV_Prompt","get_Container")]
        public static global::UnityEngine.RectTransform Read045(global::Core.UI.Visuals.Prompts.UIV_Prompt self)=>self.@m_offsetContainer;
        // mov rax,[rcx+90h]; ret; Core.UI.GameMenu.UIV_Newsletter.m_inputField
        [Restores("Core.UI.GameMenu.UIV_Newsletter","get_Input")]
        public static global::Core.UI.UIS_TextInput Read046(global::Core.UI.GameMenu.UIV_Newsletter self)=>self.@m_inputField;
        // mov rax,[rcx+98h]; ret; Core.UI.GameMenu.UIV_Newsletter.m_submitButton
        [Restores("Core.UI.GameMenu.UIV_Newsletter","get_Button")]
        public static global::Core.UI.Visuals.Buttons.UIV_ImageButton Read047(global::Core.UI.GameMenu.UIV_Newsletter self)=>self.@m_submitButton;
        // mov rax,[rcx+0A8h]; ret; Core.UI.Multiplayer.Modes.UIV_JoinGameMode.m_tabSprite
        [Restores("Core.UI.Multiplayer.Modes.UIV_JoinGameMode","get_Sprite")]
        public static global::UnityEngine.AddressableAssets.AssetReferenceSprite Read048(global::Core.UI.Multiplayer.Modes.UIV_JoinGameMode self)=>self.@m_tabSprite;
        // mov rax,[rcx+0A8h]; ret; Core.UI.DataTable.UI_DataTable.m_schema
        [Restores("Core.UI.DataTable.UI_DataTable","get_Schema")]
        public static global::Core.UI.DataTable.IDataTableSchema Read049(global::Core.UI.DataTable.UI_DataTable self)=>self.@m_schema;
        // mov rax,[rcx+0B0h]; ret; Core.UI.DataTable.UI_DataTable.m_contents
        [Restores("Core.UI.DataTable.UI_DataTable","get_Contents")]
        public static global::Core.UI.DataTable.IDataTableContents Read050(global::Core.UI.DataTable.UI_DataTable self)=>self.@m_contents;
        // mov rax,[rcx+0C0h]; ret; Core.UI.WorldSpace.PlacementVisual.m_source
        [Restores("Core.UI.WorldSpace.PlacementVisual","get_Source")]
        public static global::Core.UI.Inventory.UIV_Inventory Read051(global::Core.UI.WorldSpace.PlacementVisual self)=>self.@m_source;
        // mov rax,[rcx+88h]; ret; Core.UI.WorldSpace.PlacementVisual.m_labels
        [Restores("Core.UI.WorldSpace.PlacementVisual","get_Labels")]
        public static global::Core.UI.WorldSpace.PlacementVisualLabels Read052(global::Core.UI.WorldSpace.PlacementVisual self)=>self.@m_labels;
        // mov rax,[rcx+0D8h]; ret; Core.UI.WorldSpace.PlacementVisual.m_activePlacementValidation
        [Restores("Core.UI.WorldSpace.PlacementVisual","get_ActiveValidation")]
        public static global::Core.UI.WorldSpace.Validation.PlacementValidation Read053(global::Core.UI.WorldSpace.PlacementVisual self)=>self.@m_activePlacementValidation;
        // mov rax,[rcx+30h]; ret; Core.Options.OptionParamGroup.Icon
        [Restores("Core.Options.OptionParamGroup","get_Sprite")]
        public static global::UnityEngine.AddressableAssets.AssetReferenceSprite Read054(global::Core.Options.OptionParamGroup self)=>self.@Icon;
        // mov rax,[rcx+10h]; ret; Core.Options.PlatformOptions.m_paramGroups
        [Restores("Core.Options.PlatformOptions","get_Groups")]
        public static global::Core.Options.OptionParamGroup[] Read055(global::Core.Options.PlatformOptions self)=>global::Core.Options.PlatformOptions.__f_m_paramGroups(self);
        // mov rax,[rcx+80h]; ret; Core.Options.UI.Controls.UIV_OptionsControl.m_option
        [Restores("Core.Options.UI.Controls.UIV_OptionsControl","get_Option")]
        public static global::Core.Options.ParamTypes.OptionParamBase Read056(global::Core.Options.UI.Controls.UIV_OptionsControl self)=>self.@m_option;
        // mov rax,[rcx+50h]; ret; Core.Options.ParamTypes.OptionParam_Int_Labels.m_labels
        [Restores("Core.Options.ParamTypes.OptionParam_Int_Labels","get_Labels")]
        public static global::Core.Localization.LocalizedString[] Read057(global::Core.Options.ParamTypes.OptionParam_Int_Labels self)=>global::Core.Options.ParamTypes.OptionParam_Int_Labels.__f_m_labels(self);
        // mov rax,[rcx+48h]; ret; Core.Serialization.SerializationManager.m_saveLoad
        [Restores("Core.Serialization.SerializationManager","get_SaveLoad")]
        public static global::Core.Platform.IPlatformSaveLoad Read058(global::Core.Serialization.SerializationManager self)=>global::Core.Serialization.SerializationManager.__f_m_saveLoad(self);
        // mov rax,[rcx+58h]; ret; Core.Spawning.Pools.SpawnPool_VIP.m_VIPPromptStyle
        [Restores("Core.Spawning.Pools.SpawnPool_VIP","get_CustomPrompt")]
        public static global::Core.UI.Prompts.UIPromptStyle Read059(global::Core.Spawning.Pools.SpawnPool_VIP self)=>self.@m_VIPPromptStyle;
        // mov rax,[rcx+10h]; ret; Core.Platform.PlatformController.m_platform
        [Restores("Core.Platform.PlatformController","get_Platform")]
        public static global::Core.Platform.IPlatform Read060(global::Core.Platform.PlatformController self)=>global::Core.Platform.PlatformController.__f_m_platform(self);
        // mov rax,[rcx+20h]; ret; Core.Managers.Common.UpdateMonoBehaviour.m_handleGroup
        [Restores("Core.Managers.Common.UpdateMonoBehaviour","get_HandleGroup")]
        public static global::Core.Managers.Common.UpdateControllerHandleGroup Read061(global::Core.Managers.Common.UpdateMonoBehaviour self)=>self.@m_handleGroup;
        // mov rax,[rcx+50h]; ret; Core.Managers.Common.EnviroManager.m_allWeatherSO
        [Restores("Core.Managers.Common.EnviroManager","get_AllWeatherDataSO")]
        public static global::Core.Enviro.WeatherDataSO[] Read062(global::Core.Managers.Common.EnviroManager self)=>self.@m_allWeatherSO;
        // mov rax,[rcx+60h]; ret; Core.Managers.Common.TimeOfDayManager.m_sunLightAdditionalDataRef
        [Restores("Core.Managers.Common.TimeOfDayManager","get_SunLightAdditionalData")]
        public static global::UnityEngine.Rendering.Universal.UniversalAdditionalLightData Read063(global::Core.Managers.Common.TimeOfDayManager self)=>self.@m_sunLightAdditionalDataRef;
        // mov rax,[rcx+10h]; ret; Core.Managers.Common.UpdatableObject.m_handleGroup
        [Restores("Core.Managers.Common.UpdatableObject","get_HandleGroup")]
        public static global::Core.Managers.Common.UpdateControllerHandleGroup Read064(global::Core.Managers.Common.UpdatableObject self)=>self.@m_handleGroup;
        // mov rax,[rcx+50h]; ret; Core.Managers.Common.CinematicManager.m_allCinematicSO
        [Restores("Core.Managers.Common.CinematicManager","get_AllCinematicSO")]
        public static global::Core.Cinematics.CinematicSO[] Read065(global::Core.Managers.Common.CinematicManager self)=>self.@m_allCinematicSO;
        // mov rax,[rcx+90h]; ret; Core.Debugging.DebugManager.m_assembliesToProcess
        [Restores("Core.Debugging.DebugManager","get_AssembliesToProcess")]
        public static global::System.Reflection.Assembly[] Read066(global::Core.Debugging.DebugManager self)=>self.@m_assembliesToProcess;
        // mov rax,[rcx+18h]; ret; Core.SpawnZoning.RuntimeSpawnZoneData.m_rules
        [Restores("Core.SpawnZoning.RuntimeSpawnZoneData","get_Rules")]
        public static global::Core.SpawnZoning.Rules.SpawnZoneRuleCollection.Data Read067(global::Core.SpawnZoning.RuntimeSpawnZoneData self)=>global::Core.SpawnZoning.RuntimeSpawnZoneData.__f_m_rules(self);
        // mov rax,[rcx+20h]; ret; Core.Cameras.CameraSolverManager.m_cameraDefinitions
        [Restores("Core.Cameras.CameraSolverManager","get_CameraDefinitions")]
        public static global::Core.Cameras.CameraSolverManager.CameraDef[] Read068(global::Core.Cameras.CameraSolverManager self)=>self.@m_cameraDefinitions;
        // mov rax,[rcx+38h]; ret; Core.Loot.LootableModule.m_defaultLoot
        [Restores("Core.Loot.LootableModule","get_DefaultLootData")]
        public static global::Core.Loot.LootableModule.LootData Read069(global::Core.Loot.LootableModule self)=>global::Core.Loot.LootableModule.__f_m_defaultLoot(self);
        // mov rax,[rcx+58h]; ret; Core.Colours.WallpaperSO.m_iconGenPaletteOverride
        [Restores("Core.Colours.WallpaperSO","get_OverrideIconColors")]
        public static global::PaletteCollectionSO Read070(global::Core.Colours.WallpaperSO self)=>self.@m_iconGenPaletteOverride;
        // mov rax,[rcx+50h]; ret; Core.Colours.WallpaperSO.m_material
        [Restores("Core.Colours.WallpaperSO","get_MaterialRef")]
        public static global::UnityEngine.Material Read071(global::Core.Colours.WallpaperSO self)=>self.@m_material;
        // mov rax,[rcx+48h]; ret; Core.Colours.WallpaperSO.m_icon
        [Restores("Core.Colours.WallpaperSO","get_Icon")]
        public static global::UnityEngine.AddressableAssets.AssetReferenceSprite Read072(global::Core.Colours.WallpaperSO self)=>self.@m_icon;
        // mov rax,[rcx+18h]; ret; Core.Alerts.AlertCollection.m_alerts
        [Restores("Core.Alerts.AlertCollection","get_Values")]
        public static global::Core.Alerts.AlertDef[] Read073(global::Core.Alerts.AlertCollection self)=>self.@m_alerts;
        // mov rax,[rcx+20h]; ret; Core.Alerts.AlertCollection.m_floaters
        [Restores("Core.Alerts.AlertCollection","get_Floaters")]
        public static global::Core.Alerts.FloaterDef[] Read074(global::Core.Alerts.AlertCollection self)=>self.@m_floaters;
        // mov rax,[rcx+48h]; ret; Core.Alerts.DynamicDynamicAlert.m_binds
        [Restores("Core.Alerts.DynamicDynamicAlert","get_Binds")]
        public static global::Core.Alerts.Binds.AlertBind[] Read075(global::Core.Alerts.DynamicDynamicAlert self)=>global::Core.Alerts.DynamicDynamicAlert.__f_m_binds(self);
        // mov rax,[rcx+50h]; ret; Core.Audio.AudioManager/AudioEvent.m_bestListener
        [Restores("Core.Audio.AudioManager/AudioEvent","get_BestListener")]
        public static global::UnityEngine.Transform Read076(global::Core.Audio.AudioManager.AudioEvent self)=>global::Core.Audio.AudioManager.AudioEvent.__f_m_bestListener(self);
        // mov rax,[rcx+18h]; ret; Core.InputOutput.InputOutputSO/Instance.m_inputOutputData
        [Restores("Core.InputOutput.InputOutputSO/Instance","get_InputOutputData")]
        public static global::Core.InputOutput.InputOutputData Read077(global::Core.InputOutput.InputOutputSO.Instance self)=>global::Core.InputOutput.InputOutputSO.Instance.__f_m_inputOutputData(self);
        // mov rax,[rcx+20h]; ret; Core.InputOutput.InputOutputSO/Instance.m_storageData
        [Restores("Core.InputOutput.InputOutputSO/Instance","get_StorageData")]
        public static global::Core.InputOutput.StorageInfoData Read078(global::Core.InputOutput.InputOutputSO.Instance self)=>global::Core.InputOutput.InputOutputSO.Instance.__f_m_storageData(self);
        // mov rax,[rcx+38h]; ret; Core.TechTree.TechTreeSO.m_techTreeRebuy
        [Restores("Core.TechTree.TechTreeSO","get_Rebuy")]
        public static global::Core.TechTree.TechTreeRebuySO Read079(global::Core.TechTree.TechTreeSO self)=>self.@m_techTreeRebuy;
        // mov rax,[rcx+30h]; ret; Core.TechTree.TechTreeSO.m_techTreeApp
        [Restores("Core.TechTree.TechTreeSO","get_TechTreeApp")]
        public static global::Core.Phone.PhoneAppDef Read080(global::Core.TechTree.TechTreeSO self)=>self.@m_techTreeApp;
        // mov rax,[rcx+30h]; ret; Core.TechTree.TechTreeRebuySO.m_entries
        [Restores("Core.TechTree.TechTreeRebuySO","get_Entries")]
        public static global::Core.TechTree.TechTreeRebuySO.Entry[] Read081(global::Core.TechTree.TechTreeRebuySO self)=>self.@m_entries;
        // mov rax,[rcx+30h]; ret; Core.TechTree.TechTreeSO/Instance.m_techTreeRebuy
        [Restores("Core.TechTree.TechTreeSO/Instance","get_TechTreeRebuy")]
        public static global::Core.TechTree.TechTreeRebuySO.Instance Read082(global::Core.TechTree.TechTreeSO.Instance self)=>global::Core.TechTree.TechTreeSO.Instance.__f_m_techTreeRebuy(self);
        // mov rax,[rcx+78h]; ret; Core.Unlockables.Unlockable.m_requirements
        [Restores("Core.Unlockables.Unlockable","get_Requirements")]
        public static global::Core.Unlockables.Unlockable[] Read083(global::Core.Unlockables.Unlockable self)=>self.@m_requirements;
        // mov rax,[rcx+70h]; ret; Core.Unlockables.Unlockable.m_sprite
        [Restores("Core.Unlockables.Unlockable","get_SpriteRef")]
        public static global::UnityEngine.AddressableAssets.AssetReferenceSprite Read084(global::Core.Unlockables.Unlockable self)=>self.@m_sprite;
        // mov rax,[rcx+30h]; ret; Core.Unlockables.UnlockTreeSO.m_trees
        [Restores("Core.Unlockables.UnlockTreeSO","get_Trees")]
        public static global::Core.Unlockables.UnlockTreeSO.UnlockTree[] Read085(global::Core.Unlockables.UnlockTreeSO self)=>self.@m_trees;
        // mov rax,[rcx+40h]; ret; Core.Visuals.Types.Components.GrowPhaseBind.m_persistentElements
        [Restores("Core.Visuals.Types.Components.GrowPhaseBind","get_PersistentElements")]
        public static global::UnityEngine.GameObject Read086(global::Core.Visuals.Types.Components.GrowPhaseBind self)=>self.@m_persistentElements;
        // mov rax,[rcx+48h]; ret; Core.Visuals.Types.Components.GrowPhaseBind.m_plantedElements
        [Restores("Core.Visuals.Types.Components.GrowPhaseBind","get_PlantedElements")]
        public static global::UnityEngine.GameObject Read087(global::Core.Visuals.Types.Components.GrowPhaseBind self)=>self.@m_plantedElements;
        // mov rax,[rcx+50h]; ret; Core.Visuals.Types.Components.GrowPhaseBind.m_phases
        [Restores("Core.Visuals.Types.Components.GrowPhaseBind","get_Phases")]
        public static global::UnityEngine.GameObject[] Read088(global::Core.Visuals.Types.Components.GrowPhaseBind self)=>self.@m_phases;
        // mov rax,[rcx+68h]; ret; Core.Saving.LoadSaveManager.m_saveSlots
        [Restores("Core.Saving.LoadSaveManager","get_SaveSlots")]
        public static global::Core.Saving.SaveMetaData[] Read089(global::Core.Saving.LoadSaveManager self)=>self.@m_saveSlots;
        // mov rax,[rcx+70h]; ret; Core.Saving.LoadSaveManager.m_autoSaveSlots
        [Restores("Core.Saving.LoadSaveManager","get_AutosaveSlots")]
        public static global::Core.Saving.SaveMetaData[] Read090(global::Core.Saving.LoadSaveManager self)=>self.@m_autoSaveSlots;
        // mov rax,[rcx+98h]; ret; Core.Level.WorldData.m_calendarData
        [Restores("Core.Level.WorldData","get_CalendarData")]
        public static global::Core.Calendar.CalendarData Read091(global::Core.Level.WorldData self)=>self.@m_calendarData;
        // mov rax,[rcx+0A0h]; ret; Core.Level.WorldData.m_gameDataSetup
        [Restores("Core.Level.WorldData","get_GameDataSetup")]
        public static global::Core.GameData.GameDataSetup Read092(global::Core.Level.WorldData self)=>self.@m_gameDataSetup;
        // mov rax,[rcx+0D0h]; ret; Core.Level.WorldData.m_spawnPools
        [Restores("Core.Level.WorldData","get_SpawnPools")]
        public static global::Core.Common.ScriptableObjectWithGUID[] Read093(global::Core.Level.WorldData self)=>self.@m_spawnPools;
        // mov rax,[rcx+0C8h]; ret; Core.Level.WorldData.m_spawnProviders
        [Restores("Core.Level.WorldData","get_SpawnProviders")]
        public static global::Core.Common.ScriptableObjectWithGUID[] Read094(global::Core.Level.WorldData self)=>self.@m_spawnProviders;
        // mov rax,[rcx+88h]; ret; Core.Level.WorldData.m_startingLevel
        [Restores("Core.Level.WorldData","get_StartingLevel")]
        public static global::Core.Level.LevelData Read095(global::Core.Level.WorldData self)=>self.@m_startingLevel;
        // mov rax,[rcx+30h]; ret; Core.Level.GameModeData.m_availableWorlds
        [Restores("Core.Level.GameModeData","get_AvailableWorlds")]
        public static global::Core.Level.WorldData[] Read096(global::Core.Level.GameModeData self)=>self.@m_availableWorlds;
        // mov rax,[rcx+10h]; ret; Core.Level.GameModeData/Instance.m_activeWorldData
        [Restores("Core.Level.GameModeData/Instance","get_ActiveWorldData")]
        public static global::Core.Level.WorldData Read097(global::Core.Level.GameModeData.Instance self)=>global::Core.Level.GameModeData.Instance.__f_m_activeWorldData(self);
        // mov rax,[rcx+18h]; ret; Core.Level.GameModeData/Instance.m_primaryLevelData
        [Restores("Core.Level.GameModeData/Instance","get_PrimaryLevelData")]
        public static global::Core.Level.LevelData Read098(global::Core.Level.GameModeData.Instance self)=>global::Core.Level.GameModeData.Instance.__f_m_primaryLevelData(self);
        // mov rax,[rcx+0A8h]; ret; Core.Level.TerrainType.m_ambienceDay
        [Restores("Core.Level.TerrainType","get_AmbientSoundDay")]
        public static global::Core.Audio.SoundData_Ambience Read099(global::Core.Level.TerrainType self)=>self.@m_ambienceDay;
        // mov rax,[rcx+0B0h]; ret; Core.Level.TerrainType.m_ambienceNight
        [Restores("Core.Level.TerrainType","get_AmbientSoundNight")]
        public static global::Core.Audio.SoundData_Ambience Read100(global::Core.Level.TerrainType self)=>self.@m_ambienceNight;
        // mov rax,[rcx+18h]; ret; Core.Level.InitData.LootableInitData.m_lootData
        [Restores("Core.Level.InitData.LootableInitData","get_LootData")]
        public static global::Core.Loot.LootableModule.LootData Read101(global::Core.Level.InitData.LootableInitData self)=>global::Core.Level.InitData.LootableInitData.__f_m_lootData(self);
        // mov rax,[rcx+30h]; ret; Core.TownSettings.TownSettingsSO.m_townSettingElementCollection
        [Restores("Core.TownSettings.TownSettingsSO","get_Collection")]
        public static global::Core.TownSettings.TownSettingElementCollection Read102(global::Core.TownSettings.TownSettingsSO self)=>self.@m_townSettingElementCollection;
        // mov rax,[rcx+88h]; ret; Core.Twitch.TwitchSDKManager.m_chatterList
        [Restores("Core.Twitch.TwitchSDKManager","get_ChatterList")]
        public static global::Core.Twitch.TwitchChatterList Read103(global::Core.Twitch.TwitchSDKManager self)=>self.@m_chatterList;
        // mov rax,[rcx+0B8h]; ret; Core.Twitch.TwitchSDKManager.m_twitchCommands
        [Restores("Core.Twitch.TwitchSDKManager","get_TwitchCommands")]
        public static global::Core.Twitch.Commands.TwitchCommandsSO Read104(global::Core.Twitch.TwitchSDKManager self)=>self.@m_twitchCommands;
        // mov rax,[rcx+90h]; ret; Core.Twitch.TwitchSDKManager.m_commandRouter
        [Restores("Core.Twitch.TwitchSDKManager","get_CommandRouter")]
        public static global::Core.Twitch.TwitchCommandRouter Read105(global::Core.Twitch.TwitchSDKManager self)=>self.@m_commandRouter;
        // mov rax,[rcx+28h]; ret; Core.TownInfo.TownInfoRuntimeData/IndustryData/OutputData.m_headings
        [Restores("Core.TownInfo.TownInfoRuntimeData/IndustryData/OutputData","get_Headings")]
        public static global::Core.Localization.LocalizedString[] Read106(global::Core.TownInfo.TownInfoRuntimeData.IndustryData.OutputData self)=>global::Core.TownInfo.TownInfoRuntimeData.IndustryData.OutputData.__f_m_headings(self);
        // mov rax,[rcx+30h]; ret; Core.TownInfo.DataViewer.m_activeSort
        [Restores("Core.TownInfo.DataViewer","get_ActiveSort")]
        public static global::Core.TownInfo.TownInfoSorting.ISectionSort Read107(global::Core.TownInfo.DataViewer self)=>global::Core.TownInfo.DataViewer.__f_m_activeSort(self);
        // mov rax,[rcx+38h]; ret; Core.Emotes.PlayerEmoteSO.m_feelingsSprite
        [Restores("Core.Emotes.PlayerEmoteSO","get_FeelingsSprite")]
        public static global::UnityEngine.Sprite Read108(global::Core.Emotes.PlayerEmoteSO self)=>self.@m_feelingsSprite;
        // mov rax,[rcx+38h]; ret; Core.Emotes.LocateEmergencyEmote.m_feelingsSprite
        [Restores("Core.Emotes.LocateEmergencyEmote","get_FeelingsSprite")]
        public static global::UnityEngine.Sprite Read109(global::Core.Emotes.LocateEmergencyEmote self)=>self.@m_feelingsSprite;
        // mov rax,[rcx+38h]; ret; Core.Emotes.PlayerPingEmote.m_feelingsSprite
        [Restores("Core.Emotes.PlayerPingEmote","get_FeelingsSprite")]
        public static global::UnityEngine.Sprite Read110(global::Core.Emotes.PlayerPingEmote self)=>self.@m_feelingsSprite;
        // mov rax,[rcx+20h]; ret; Core.Localization.Data.LocalizedData.m_skuData
        [Restores("Core.Localization.Data.LocalizedData","get_SKUDataList")]
        public static global::Core.Localization.Data.LocalizedData.SKUData[] Read111(global::Core.Localization.Data.LocalizedData self)=>self.@m_skuData;
        // mov rax,[rcx+78h]; ret; Core.Player.PlayerManager.m_pauseGameRef
        [Restores("Core.Player.PlayerManager","get_PauseGameRef")]
        public static global::UnityEngine.InputSystem.InputActionReference Read112(global::Core.Player.PlayerManager self)=>self.@m_pauseGameRef;
    }
}
