// Native reference field getters only; exact field offset proof in native-generic-reference-audit/verified-fields.json.
// Reference identity is preserved, including null and destroyed Unity objects. No lifetime or loading behavior is added.
namespace GGT.Recovery.States {
    public static class RestoredNativeGenericReferenceFieldsCodex {
        // mov rax,[rcx+58h]; ret; Core.ResearchTree.ResearchTreeSO/TreeEntry.m_contentsList
        [Restores("Core.ResearchTree.ResearchTreeSO/TreeEntry","get_Contents")]
        public static global::System.Collections.Generic.List<Core.TechTree.Package.PackageContents> Read000(global::Core.ResearchTree.ResearchTreeSO.TreeEntry self)=>global::Core.ResearchTree.ResearchTreeSO.TreeEntry.__f_m_contentsList(self);
        // mov rax,[rcx+40h]; ret; Core.Guide.GuideCollection.m_defaultUnlocks
        [Restores("Core.Guide.GuideCollection","get_DefaultUnlocks")]
        public static global::Core.Common.UIDCollectionBase<Core.Guide.GuideCollection.GuideEntry>.Ref[] Read001(global::Core.Guide.GuideCollection self)=>self.@m_defaultUnlocks;
        // mov rax,[rcx+0B8h]; ret; Core.UI.UIManager.m_playerStacks
        [Restores("Core.UI.UIManager","get_PlayerStacks")]
        public static global::System.Collections.Generic.Dictionary<Core.Input.Wrapper.ELocalPlayerId,Core.UI.UIStack> Read002(global::Core.UI.UIManager self)=>self.@m_playerStacks;
        // mov rax,[rcx+4D8h]; ret; Core.UI.Inventory.UIV_Inventory.m_currentZones
        [Restores("Core.UI.Inventory.UIV_Inventory","get_CurrentZones")]
        public static global::System.Collections.Generic.HashSet<System.Int32> Read003(global::Core.UI.Inventory.UIV_Inventory self)=>self.@m_currentZones;
        // mov rax,[rcx+4E8h]; ret; Core.UI.Inventory.UIV_Inventory.m_currentZoneCells
        [Restores("Core.UI.Inventory.UIV_Inventory","get_CurrentZoneCells")]
        public static global::System.Collections.Generic.HashSet<UnityEngine.Vector2Int> Read004(global::Core.UI.Inventory.UIV_Inventory self)=>self.@m_currentZoneCells;
        // mov rax,[rcx+18h]; ret; Core.UI.Menus.Phone.AppMenus.Collections.DiscoveryCacheSO/Instance.m_categories
        [Restores("Core.UI.Menus.Phone.AppMenus.Collections.DiscoveryCacheSO/Instance","get_Categories")]
        public static global::System.Collections.Generic.List<Core.UI.Menus.Phone.AppMenus.Collections.CollectionsData.Category> Read005(global::Core.UI.Menus.Phone.AppMenus.Collections.DiscoveryCacheSO.Instance self)=>self.@m_categories;
        // mov rax,[rcx+18h]; ret; Core.UI.Transitions.TransitionManager.m_newTransitions
        [Restores("Core.UI.Transitions.TransitionManager","get_NewTransitions")]
        public static global::System.Collections.Generic.HashSet<Core.UI.Transitions.UITransition> Read006(global::Core.UI.Transitions.TransitionManager self)=>self.@m_newTransitions;
        // mov rax,[rcx+20h]; ret; Core.UI.Transitions.TransitionManager.m_completedTransitions
        [Restores("Core.UI.Transitions.TransitionManager","get_CompletedTransitions")]
        public static global::System.Collections.Generic.HashSet<Core.UI.Transitions.UITransition> Read007(global::Core.UI.Transitions.TransitionManager self)=>self.@m_completedTransitions;
        // mov rax,[rcx+28h]; ret; Core.UI.Transitions.TransitionManager.m_activeTransitions
        [Restores("Core.UI.Transitions.TransitionManager","get_ActiveTransitions")]
        public static global::System.Collections.Generic.HashSet<Core.UI.Transitions.UITransition> Read008(global::Core.UI.Transitions.TransitionManager self)=>self.@m_activeTransitions;
        // mov rax,[rcx+40h]; ret; Core.Options.OptionParamGroup.m_params
        [Restores("Core.Options.OptionParamGroup","get_Params")]
        public static global::System.Collections.Generic.List<Core.Options.ParamTypes.OptionParamBase> Read009(global::Core.Options.OptionParamGroup self)=>global::Core.Options.OptionParamGroup.__f_m_params(self);
        // mov rax,[rcx+48h]; ret; Core.Options.OptionParamGroup.m_subSections
        [Restores("Core.Options.OptionParamGroup","get_SubSections")]
        public static global::System.Collections.Generic.List<Core.Options.OptionParamGroup.SubSection> Read010(global::Core.Options.OptionParamGroup self)=>global::Core.Options.OptionParamGroup.__f_m_subSections(self);
        // mov rax,[rcx+30h]; ret; Core.Equations.Elements.Groups.EquationGroup.m_elements
        [Restores("Core.Equations.Elements.Groups.EquationGroup","get_Elements")]
        public static global::System.Collections.Generic.List<Core.Equations.Elements.EquationElementBase> Read011(global::Core.Equations.Elements.Groups.EquationGroup self)=>global::Core.Equations.Elements.Groups.EquationGroup.__f_m_elements(self);
        // mov rax,[rcx+60h]; ret; Core.Managers.Common.EnviroManager.m_weatherStack
        [Restores("Core.Managers.Common.EnviroManager","get_ActiveWeatherStates")]
        public static global::System.Collections.Generic.List<Core.Managers.Common.EnviroManager.WeatherState> Read012(global::Core.Managers.Common.EnviroManager self)=>self.@m_weatherStack;
        // mov rax,[rcx+50h]; ret; Core.Managers.Common.TimeManager.m_timePauseOverrides
        [Restores("Core.Managers.Common.TimeManager","get_TimePauseOverrides")]
        public static global::Core.Common.StateHandler<System.Boolean> Read013(global::Core.Managers.Common.TimeManager self)=>self.@m_timePauseOverrides;
        // mov rax,[rcx+58h]; ret; Core.Managers.Common.TimeManager.m_timeScaleOverrides
        [Restores("Core.Managers.Common.TimeManager","get_TimeScaleOverrides")]
        public static global::Core.Common.StateHandler<System.Single> Read014(global::Core.Managers.Common.TimeManager self)=>self.@m_timeScaleOverrides;
        // mov rax,[rcx+18h]; ret; Core.Grids.GridCell/CollisionDef.m_footprintColliders
        [Restores("Core.Grids.GridCell/CollisionDef","get_FootprintColliders")]
        public static global::System.Collections.Generic.Dictionary<System.Int32,System.Collections.Generic.List<Core.Grids.GridColliderShape>> Read015(global::Core.Grids.GridCell.CollisionDef self)=>global::Core.Grids.GridCell.CollisionDef.__f_m_footprintColliders(self);
        // mov rax,[rcx+78h]; ret; Core.Grids.GridManager.m_grids
        [Restores("Core.Grids.GridManager","get_Grids")]
        public static global::System.Collections.Generic.Dictionary<Core.Level.LevelData.Level,Core.Grids.GridManager.Grid> Read016(global::Core.Grids.GridManager self)=>self.@m_grids;
        // mov rax,[rcx+80h]; ret; Core.Grids.GridManager.m_newGrids
        [Restores("Core.Grids.GridManager","get_NewGrids")]
        public static global::System.Collections.Generic.Dictionary<Core.Level.LevelData.Level,Core.Grids.GridManager.Grid> Read017(global::Core.Grids.GridManager self)=>self.@m_newGrids;
        // mov rax,[rcx+60h]; ret; Core.Grids.GridManager.m_activeGrids
        [Restores("Core.Grids.GridManager","get_ActiveGrids")]
        public static global::System.Collections.Generic.Dictionary<Core.Input.Wrapper.ELocalPlayerId,Core.Grids.GridManager.Grid> Read018(global::Core.Grids.GridManager self)=>self.@m_activeGrids;
        // mov rax,[rcx+60h]; ret; Core.Grids.GridManager/Grid.m_terrainOverrides
        [Restores("Core.Grids.GridManager/Grid","get_TerrainOverrides")]
        public static global::System.Collections.Generic.Dictionary<System.Int32,Core.Level.TerrainType> Read019(global::Core.Grids.GridManager.Grid self)=>global::Core.Grids.GridManager.Grid.__f_m_terrainOverrides(self);
        // mov rax,[rcx+58h]; ret; Core.Alerts.AlertManager.m_activeAlerts
        [Restores("Core.Alerts.AlertManager","get_AlertGroups")]
        public static global::System.Collections.Generic.Dictionary<System.Int32,Core.Alerts.AlertTypes.AlertGroup> Read020(global::Core.Alerts.AlertManager self)=>self.@m_activeAlerts;
        // mov rax,[rcx+28h]; ret; Core.Alerts.AlertVisuals.m_subscribedAlerts
        [Restores("Core.Alerts.AlertVisuals","get_VisibleAlerts")]
        public static global::System.Collections.Generic.HashSet<System.Int32> Read021(global::Core.Alerts.AlertVisuals self)=>self.@m_subscribedAlerts;
        // mov rax,[rcx+30h]; ret; Core.Common.UIDValidation.UIDValidationReport.m_typeList
        [Restores("Core.Common.UIDValidation.UIDValidationReport","get_TypeList")]
        public static global::System.Collections.Generic.List<System.Type> Read022(global::Core.Common.UIDValidation.UIDValidationReport self)=>global::Core.Common.UIDValidation.UIDValidationReport.__f_m_typeList(self);
        // mov rax,[rcx+10h]; ret; Core.Common.UIDValidation.UIDValidationReport.m_sourceObjects
        [Restores("Core.Common.UIDValidation.UIDValidationReport","get_SourceObjects")]
        public static global::System.Collections.Generic.HashSet<Core.Common.ScriptableObjectWithGUID> Read023(global::Core.Common.UIDValidation.UIDValidationReport self)=>global::Core.Common.UIDValidation.UIDValidationReport.__f_m_sourceObjects(self);
        // mov rax,[rcx+18h]; ret; Core.TechTree.TechTreeRebuySO/Instance.m_purchasedEntries
        [Restores("Core.TechTree.TechTreeRebuySO/Instance","get_PurchasedEntries")]
        public static global::System.Collections.Generic.Dictionary<Core.Utils.UID,System.Int32> Read024(global::Core.TechTree.TechTreeRebuySO.Instance self)=>global::Core.TechTree.TechTreeRebuySO.Instance.__f_m_purchasedEntries(self);
        // mov rax,[rcx+18h]; ret; Core.TechTree.TechTreeSO/Instance.m_purchasedPackages
        [Restores("Core.TechTree.TechTreeSO/Instance","get_PurchasedPackages")]
        public static global::System.Collections.Generic.List<Core.Utils.UID> Read025(global::Core.TechTree.TechTreeSO.Instance self)=>global::Core.TechTree.TechTreeSO.Instance.__f_m_purchasedPackages(self);
        // mov rax,[rcx+58h]; ret; Core.TechTree.Package.PackageContents_CycleGroup.m_contentsList
        [Restores("Core.TechTree.Package.PackageContents_CycleGroup","get_Contents")]
        public static global::System.Collections.Generic.List<Core.TechTree.Package.PackageContents> Read026(global::Core.TechTree.Package.PackageContents_CycleGroup self)=>global::Core.TechTree.Package.PackageContents_CycleGroup.__f_m_contentsList(self);
        // mov rax,[rcx+58h]; ret; Core.TechTree.Package.PackageContents_Group.m_contentsList
        [Restores("Core.TechTree.Package.PackageContents_Group","get_Contents")]
        public static global::System.Collections.Generic.List<Core.TechTree.Package.PackageContents> Read027(global::Core.TechTree.Package.PackageContents_Group self)=>global::Core.TechTree.Package.PackageContents_Group.__f_m_contentsList(self);
        // mov rax,[rcx+10h]; ret; Core.Rumble.RumbleController.m_rumbleOps
        [Restores("Core.Rumble.RumbleController","get_Operations")]
        public static global::System.Collections.Generic.List<Core.Rumble.RumbleController.RumbleOperation> Read028(global::Core.Rumble.RumbleController self)=>global::Core.Rumble.RumbleController.__f_m_rumbleOps(self);
        // mov rax,[rcx+18h]; ret; Core.Unlockables.UnlockTreeSO/Data.m_unlockedList
        [Restores("Core.Unlockables.UnlockTreeSO/Data","get_UnlockedList")]
        public static global::System.Collections.Generic.List<Core.Utils.UID> Read029(global::Core.Unlockables.UnlockTreeSO.Data self)=>global::Core.Unlockables.UnlockTreeSO.Data.__f_m_unlockedList(self);
        // mov rax,[rcx+30h]; ret; Core.GameLogic.Logic.Elements.Groups.LogicElementGroup_Parallel.m_elements
        [Restores("Core.GameLogic.Logic.Elements.Groups.LogicElementGroup_Parallel","get_Elements")]
        public static global::System.Collections.Generic.List<Core.GameLogic.Logic.Elements.LogicElementBase> Read030(global::Core.GameLogic.Logic.Elements.Groups.LogicElementGroup_Parallel self)=>global::Core.GameLogic.Logic.Elements.Groups.LogicElementGroup_Parallel.__f_m_elements(self);
        // mov rax,[rcx+30h]; ret; Core.GameLogic.Logic.Conditions.LogicConditionGroup.m_elements
        [Restores("Core.GameLogic.Logic.Conditions.LogicConditionGroup","get_Elements")]
        public static global::System.Collections.Generic.List<Core.GameLogic.Logic.Conditions.LogicConditionElement> Read031(global::Core.GameLogic.Logic.Conditions.LogicConditionGroup self)=>global::Core.GameLogic.Logic.Conditions.LogicConditionGroup.__f_m_elements(self);
        // mov rax,[rcx+30h]; ret; Core.GameLogic.Queries.LogicQueryGroup.m_elements
        [Restores("Core.GameLogic.Queries.LogicQueryGroup","get_Elements")]
        public static global::System.Collections.Generic.List<Core.GameLogic.Queries.LogicQueryElement> Read032(global::Core.GameLogic.Queries.LogicQueryGroup self)=>global::Core.GameLogic.Queries.LogicQueryGroup.__f_m_elements(self);
        // mov rax,[rcx+0F0h]; ret; Core.Saving.LoadSaveManager.m_townProfiles
        [Restores("Core.Saving.LoadSaveManager","get_TownProfiles")]
        public static global::System.Collections.Generic.List<Core.Platform.TownProfileInfo> Read033(global::Core.Saving.LoadSaveManager self)=>self.@m_townProfiles;
        // mov rax,[rcx+80h]; ret; Core.Level.LevelData.m_zoneData
        [Restores("Core.Level.LevelData","get_Zones")]
        public static global::System.Collections.Generic.List<Core.Level.LevelData.ZoneData> Read034(global::Core.Level.LevelData self)=>self.@m_zoneData;
        // mov rax,[rcx+88h]; ret; Core.Level.LevelData.m_permissionsData
        [Restores("Core.Level.LevelData","get_Permissions")]
        public static global::System.Collections.Generic.List<Core.Level.LevelData.PermissionsData> Read035(global::Core.Level.LevelData self)=>self.@m_permissionsData;
        // mov rax,[rcx+98h]; ret; Core.Level.LevelData.m_fitoutData
        [Restores("Core.Level.LevelData","get_Fitouts")]
        public static global::System.Collections.Generic.List<Core.Level.LevelData.FitoutData> Read036(global::Core.Level.LevelData self)=>self.@m_fitoutData;
        // mov rax,[rcx+90h]; ret; Core.Level.LevelData.m_townies
        [Restores("Core.Level.LevelData","get_Townies")]
        public static global::System.Collections.Generic.List<Core.Level.LevelData.TownieData> Read037(global::Core.Level.LevelData self)=>self.@m_townies;
        // mov rax,[rcx+0A0h]; ret; Core.Level.LevelData.m_storage
        [Restores("Core.Level.LevelData","get_Storage")]
        public static global::System.Collections.Generic.List<Core.Level.LevelData.StorageData> Read038(global::Core.Level.LevelData self)=>self.@m_storage;
        // mov rax,[rcx+0A8h]; ret; Core.Level.LevelData.m_levelInitData
        [Restores("Core.Level.LevelData","get_InitData")]
        public static global::System.Collections.Generic.List<Core.Level.InitData.LevelInitData.Group> Read039(global::Core.Level.LevelData self)=>self.@m_levelInitData;
        // mov rax,[rcx+0B0h]; ret; Core.Level.LevelData.m_world
        [Restores("Core.Level.LevelData","get_World")]
        public static global::Core.Grids.Expandable.ExpandableGrid<Core.Level.TerrainType> Read040(global::Core.Level.LevelData self)=>self.@m_world;
        // mov rax,[rcx+18h]; ret; Core.TownInfo.DataViewer.m_filterRules
        [Restores("Core.TownInfo.DataViewer","get_FilterRules")]
        public static global::System.Collections.Generic.List<Core.TownInfo.TownInfoFilters.ISectionFilter> Read041(global::Core.TownInfo.DataViewer self)=>global::Core.TownInfo.DataViewer.__f_m_filterRules(self);
        // mov rax,[rcx+20h]; ret; Core.TownInfo.DataViewer.m_sortRules
        [Restores("Core.TownInfo.DataViewer","get_SortRules")]
        public static global::System.Collections.Generic.List<Core.TownInfo.TownInfoSorting.ISectionSort> Read042(global::Core.TownInfo.DataViewer self)=>global::Core.TownInfo.DataViewer.__f_m_sortRules(self);
        // mov rax,[rcx+28h]; ret; Core.TownInfo.DataViewer.m_activeFilters
        [Restores("Core.TownInfo.DataViewer","get_ActiveFilters")]
        public static global::System.Collections.Generic.List<Core.TownInfo.TownInfoFilters.ISectionFilter> Read043(global::Core.TownInfo.DataViewer self)=>global::Core.TownInfo.DataViewer.__f_m_activeFilters(self);
        // mov rax,[rcx+50h]; ret; Core.GFX.GFXManager.m_featureCache
        [Restores("Core.GFX.GFXManager","get_AllRenderFeatures")]
        public static global::System.Collections.Generic.Dictionary<System.Type,UnityEngine.Rendering.Universal.ScriptableRendererFeature> Read044(global::Core.GFX.GFXManager self)=>self.@m_featureCache;
        // mov rax,[rcx+20h]; ret; Core.RNG.RandoGameData/History.m_lastSpawn
        [Restores("Core.RNG.RandoGameData/History","get_LastSpawn")]
        public static global::System.Collections.Generic.Dictionary<Core.Utils.UID,System.Int32> Read045(global::Core.RNG.RandoGameData.History self)=>global::Core.RNG.RandoGameData.History.__f_m_lastSpawn(self);
        // mov rax,[rcx+18h]; ret; Core.Localization.Data.LocalizedData.m_languageData
        [Restores("Core.Localization.Data.LocalizedData","get_LanguageData")]
        public static global::System.Collections.Generic.List<Core.Localization.Data.LocalizedData.LanguageDef> Read046(global::Core.Localization.Data.LocalizedData self)=>self.@m_languageData;
    }
}
