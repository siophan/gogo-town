namespace GGT.Recovery.States
{
    public static class RestoredNativeFieldQueriesCodex
    {
        [Restores("Core.Seeds.GrowDefSO", "get_StatUnlock")]
        public static global::Core.Achievements.AchievementStatSO GetStatUnlock(global::Core.Seeds.GrowDefSO self) => self.@m_produceStatUnlock;

        [Restores("Core.Actors.Actions.Scheduling.TouristScheduleManager", "get_TouristHandsMap")]
        public static global::Core.Actors.Actions.ActionMap GetTouristHandsMap(global::Core.Actors.Actions.Scheduling.TouristScheduleManager self) => self.@m_touristHandsMap;

        [Restores("Core.UI.ActionMapBindableMenu", "get_ActionMap")]
        public static global::Core.Actors.Actions.ActionMap GetActionMap(global::Core.UI.ActionMapBindableMenu self) => self.@m_actionMap;

        [Restores("Core.UI.Menus.StockItems.UIMenu_StockItems", "get_ActionMap")]
        public static global::Core.Actors.Actions.ActionMap GetActionMap(global::Core.UI.Menus.StockItems.UIMenu_StockItems self) => self.@m_actionMap;

        [Restores("Core.Actors.ActorType", "get_Modules")]
        public static global::Core.Actors.ActorModule[] GetModules(global::Core.Actors.ActorType self) => self.@m_modules;

        [Restores("Core.Actors.ActorProxy", "get_ActorType")]
        public static global::Core.Actors.ActorType GetActorType(ref global::Core.Actors.ActorProxy self) => global::Core.Actors.ActorProxy.__f_m_type(ref self);

        [Restores("Core.Actors.ActorProxy", "get_TargetType")]
        public static global::Core.Actors.ActorType GetTargetType(ref global::Core.Actors.ActorProxy self) => global::Core.Actors.ActorProxy.__f_m_targetType(ref self);

        [Restores("Core.Actors.PotentialActorProxy", "get_ActorType")]
        public static global::Core.Actors.ActorType GetActorType(ref global::Core.Actors.PotentialActorProxy self) => global::Core.Actors.PotentialActorProxy.__f_m_type(ref self);

        [Restores("Core.Recipes.Recipe", "get_Output")]
        public static global::Core.Actors.ActorType GetOutput(global::Core.Recipes.Recipe self) => self.@m_output;

        [Restores("Core.TechTree.TechTreeRebuySO/Entry", "get_Item")]
        public static global::Core.Actors.ActorType GetItem(global::Core.TechTree.TechTreeRebuySO.Entry self) => global::Core.TechTree.TechTreeRebuySO.Entry.__f_m_item(self);

        [Restores("Core.Actors.ActorManager", "get_Components")]
        public static global::Core.Actors.ComponentManager GetComponents(global::Core.Actors.ActorManager self) => self.@m_components;

        [Restores("Core.UI.WorldSpace.Validation.PlacementValidation_Dockable", "get_Type")]
        public static global::Core.Actors.Dockable.DockableActorType GetType(global::Core.UI.WorldSpace.Validation.PlacementValidation_Dockable self) => self.@m_type;

        [Restores("Core.UI.Menus.Manage.UIV_ManageItem", "get_ManageGroup")]
        public static global::Core.Actors.ManageGroup GetManageGroup(global::Core.UI.Menus.Manage.UIV_ManageItem self) => self.@m_group;

        [Restores("Core.Actors.Treasure.TreasureSpawnRulesSO", "get_Triggers")]
        public static global::Core.Actors.Treasure.TreasureSpawnRulesSO.LogicSpawnTrigger[] GetTriggers(global::Core.Actors.Treasure.TreasureSpawnRulesSO self) => self.@m_triggers;

        [Restores("Core.Actors.Treasure.TreasureSystem", "get_TreasureData")]
        public static global::Core.Actors.Treasure.TreasureSystemData GetTreasureData(global::Core.Actors.Treasure.TreasureSystem self) => global::Core.Actors.Treasure.TreasureSystem.__f_m_data(self);

        [Restores("Core.Alerts.DynamicDynamicAlert", "get_ItemActorType")]
        public static global::Core.Actors.Types.ItemActorType GetItemActorType(global::Core.Alerts.DynamicDynamicAlert self) => global::Core.Alerts.DynamicDynamicAlert.__f_m_type(self);

        [Restores("Core.UI.Components.UIV_SelectableItemCount", "get_Type")]
        public static global::Core.Actors.Types.ItemActorType GetType(global::Core.UI.Components.UIV_SelectableItemCount self) => self.@m_itemActorType;

        [Restores("Core.UI.Menus.Recipes.UIV_RecipeItem", "get_Item")]
        public static global::Core.Actors.Types.ItemActorType GetItem(global::Core.UI.Menus.Recipes.UIV_RecipeItem self) => self.@m_item;

        [Restores("Core.UI.Menus.Storage.UIV_StorageListItem", "get_Type")]
        public static global::Core.Actors.Types.ItemActorType GetType(global::Core.UI.Menus.Storage.UIV_StorageListItem self) => self.@m_itemActorType;

        [Restores("Core.Actors.Types.ConstructionActorType", "get_ConstructionBenchActorType")]
        public static global::Core.Actors.Types.PropActorType GetConstructionBenchActorType(global::Core.Actors.Types.ConstructionActorType self) => self.@m_constructionBenchActorType;

        [Restores("Core.Actors.Types.ConstructionActorType", "get_DefaultActorType")]
        public static global::Core.Actors.Types.PropActorType GetDefaultActorType(global::Core.Actors.Types.ConstructionActorType self) => self.@m_defaultActorType;

        [Restores("Core.Alerts.AlertDef", "get_Binds")]
        public static global::Core.Alerts.Binds.AlertBind[] GetBinds(ref global::Core.Alerts.AlertDef self) => global::Core.Alerts.AlertDef.__f_m_binds(ref self);

        [Restores("Core.UI.Menus.Phone.AppMenus.Music.UIV_MusicAppItem", "get_Data")]
        public static global::Core.Audio.MusicData GetData(global::Core.UI.Menus.Phone.AppMenus.Music.UIV_MusicAppItem self) => self.@m_data;

        [Restores("Core.Sim.Systems.MaintenanceClientSystem", "get_DataCleanSFX")]
        public static global::Core.Audio.SoundData GetDataCleanSFX(global::Core.Sim.Systems.MaintenanceClientSystem self) => self.@CleanSFX;

        [Restores("Core.Sim.Systems.MaintenanceClientSystem", "get_DataRepairSFX")]
        public static global::Core.Audio.SoundData GetDataRepairSFX(global::Core.Sim.Systems.MaintenanceClientSystem self) => self.@RepairSFX;

        [Restores("Core.NPC.NPCDefSO", "get_Bags")]
        public static global::Core.Bags.BagModule.BagSlot[] GetBags(global::Core.NPC.NPCDefSO self) => self.@m_bags;

        [Restores("Core.Level.WorldData", "get_Agenda")]
        public static global::Core.Calendar.Agenda.AgendaSO GetAgenda(global::Core.Level.WorldData self) => self.@m_agenda;

        [Restores("Core.Calendar.Agenda.Events.AgendaEvent_CreateSpawnable", "get_Spawnable")]
        public static global::Core.Common.ScriptableObjectWithGUID GetSpawnable(global::Core.Calendar.Agenda.Events.AgendaEvent_CreateSpawnable self) => self.@m_spawnable;

        [Restores("Jailbreak.JailbreakOperation/InjectSpawnable", "get_SpawnPool")]
        public static global::Core.Common.ScriptableObjectWithGUID GetSpawnPool(global::Jailbreak.JailbreakOperation.InjectSpawnable self) => global::Jailbreak.JailbreakOperation.InjectSpawnable.__f_m_spawnPool(self);

        [Restores("Core.Networking.ClientNetworking", "get_SendEverything")]
        public static global::Core.Common.StateHandler<System.Boolean> GetSendEverything(global::Core.Networking.ClientNetworking self) => self.@m_sendEverything;

        [Restores("Core.Alerts.AlertDef", "get_Conditions")]
        public static global::Core.Conditions.ConditionSO[] GetConditions(ref global::Core.Alerts.AlertDef self) => global::Core.Alerts.AlertDef.__f_m_conditions(ref self);

        [Restores("Core.Actors.ComponentGroup", "get_Components")]
        public static global::Core.Data.TypeRef[] GetComponents(global::Core.Actors.ComponentGroup self) => self.@m_components;

        [Restores("Core.UI.Menus.Phone.AppMenus.Collections.UIV_CollectionItem", "get_Discoverable")]
        public static global::Core.GameData.Data.IDiscoverable GetDiscoverable(global::Core.UI.Menus.Phone.AppMenus.Collections.UIV_CollectionItem self) => self.@m_discoverable;

        [Restores("Core.Story.Story", "get_Blackboard")]
        public static global::Core.GameLogic.Blackboard GetBlackboard(global::Core.Story.Story self) => self.@m_blackboard;

        [Restores("Core.ImportExport.UI.UIVisual_ExportItem", "get_Slot")]
        public static global::Core.ImportExport.ExportSlot GetSlot(global::Core.ImportExport.UI.UIVisual_ExportItem self) => self.@m_slot;

        [Restores("Core.InputOutput.InputOutputSO/Instance", "get_DesirePropData")]
        public static global::Core.InputOutput.DesirePropInfoData GetDesirePropData(global::Core.InputOutput.InputOutputSO.Instance self) => global::Core.InputOutput.InputOutputSO.Instance.__f_m_desirePropData(self);

        [Restores("Core.Mascot.MascotElementSO", "GetFaceItemTemplate")]
        public static global::Core.Items.ItemTemplateClothing GetFaceItemTemplate(global::Core.Mascot.MascotElementSO self) => self.@m_npcForcedFacialFeature;

        [Restores("Core.Mascot.MascotElementSO", "GetOutfitItemTemplate")]
        public static global::Core.Items.ItemTemplateClothing GetOutfitItemTemplate(global::Core.Mascot.MascotElementSO self) => self.@m_npcOutfit;

        [Restores("Core.UI.Alerts.UIV_AlertItem", "get_Text")]
        public static global::Core.Localization.Components.LocalizedTextComponent GetText(global::Core.UI.Alerts.UIV_AlertItem self) => self.@m_text;

        [Restores("Core.Feelings.FeelingsDataSource/Feeling", "get_ExpressStrings")]
        public static global::Core.Localization.LocalizedString[] GetExpressStrings(global::Core.Feelings.FeelingsDataSource.Feeling self) => global::Core.Feelings.FeelingsDataSource.Feeling.__f_m_expressString(self);

        [Restores("Core.ContentLibrary.ContentLibrarySO_NPCVisuals", "GetDefaultNPCAnimDef")]
        public static global::Core.NPC.NPCAnimationDefinitionSO GetDefaultNPCAnimDef(global::Core.ContentLibrary.ContentLibrarySO_NPCVisuals self) => self.@m_defaultNPCAnimDef;

        [Restores("Core.ContentLibrary.ContentLibrarySO_NPCVisuals", "GetDefaultNPCVisDef")]
        public static global::Core.NPC.NPCVisualDefinition_Outfit_BaseSO GetDefaultNPCVisDef(global::Core.ContentLibrary.ContentLibrarySO_NPCVisuals self) => self.@m_defaultNPCVisDef;

        [Restores("Core.Networking.ClientNetworking", "get_CurrentConnection")]
        public static global::Core.Networking.IConnection GetCurrentConnection(global::Core.Networking.ClientNetworking self) => self.@m_connection;

        [Restores("Core.Networking.ClientNetworking", "get_CurrentNetwork")]
        public static global::Core.Networking.INetwork GetCurrentNetwork(global::Core.Networking.ClientNetworking self) => self.@m_network;

        [Restores("Core.Networking.ClientNetworking", "get_Latency")]
        public static global::Core.Networking.NetworkLatency GetLatency(global::Core.Networking.ClientNetworking self) => self.@m_latency;

        [Restores("Core.UI.Menus.TownSelect.UIV_TownSelectItem_Vertical", "get_TownProfile")]
        public static global::Core.Platform.TownProfileInfo GetTownProfile(global::Core.UI.Menus.TownSelect.UIV_TownSelectItem_Vertical self) => self.@m_profileInfo;

        [Restores("Core.Actors.Modules.ForageModule", "get_Produce")]
        public static global::Core.Produce.ProduceBase GetProduce(global::Core.Actors.Modules.ForageModule self) => global::Core.Actors.Modules.ForageModule.__f_m_forageProduce(self);

        [Restores("Core.Actors.Modules.ProducerModule", "get_Produce")]
        public static global::Core.Produce.ProduceBase GetProduce(global::Core.Actors.Modules.ProducerModule self) => global::Core.Actors.Modules.ProducerModule.__f_m_produce(self);

        [Restores("Core.Seeds.GrowDefSO", "get_Produce")]
        public static global::Core.Produce.ProduceBase GetProduce(global::Core.Seeds.GrowDefSO self) => self.@m_produce;

        [Restores("Core.Seeds.SeedType", "get_OnHarvestProduce")]
        public static global::Core.Produce.ProduceBase GetOnHarvestProduce(global::Core.Seeds.SeedType self) => self.@m_onHarvestProduce;

        [Restores("Core.NPC.NPCDefSO", "get_JoinReward")]
        public static global::Core.Produce.ProduceGroup[] GetJoinReward(global::Core.NPC.NPCDefSO self) => self.@m_joinReward;

        [Restores("Core.UI.Menus.MiniGames.Radial.UIV_RadialAttemptItem", "get_Recipe")]
        public static global::Core.Recipes.Recipe GetRecipe(global::Core.UI.Menus.MiniGames.Radial.UIV_RadialAttemptItem self) => self.@m_recipe;

        [Restores("Core.Recipes.Recipe", "get_Inputs")]
        public static global::Core.Recipes.Recipe.Ingredient[] GetInputs(global::Core.Recipes.Recipe self) => self.@m_inputs;

        [Restores("Core.UI.Menus.Phone.AppMenus.Research.UIS_ResearchEntryItem", "get_Entry")]
        public static global::Core.ResearchTree.ResearchTreeSO.TreeEntry GetEntry(global::Core.UI.Menus.Phone.AppMenus.Research.UIS_ResearchEntryItem self) => self.@m_entry;

        [Restores("Core.UI.Menus.Phone.AppMenus.ResearchTree.UIV_ResearchStreamItem", "get_Entry")]
        public static global::Core.ResearchTree.ResearchTreeSO.TreeEntry GetEntry(global::Core.UI.Menus.Phone.AppMenus.ResearchTree.UIV_ResearchStreamItem self) => self.@m_entry;

        [Restores("Core.Actors.Modules.GrowModule", "get_DefaultDef")]
        public static global::Core.Seeds.GrowDefSO GetDefaultDef(global::Core.Actors.Modules.GrowModule self) => global::Core.Actors.Modules.GrowModule.__f_m_defaultDef(self);

        [Restores("Core.Level.WorldData", "get_SimConfig")]
        public static global::Core.Sim.SimConfig GetSimConfig(global::Core.Level.WorldData self) => self.@m_simConfig;

        [Restores("Core.Level.WorldData", "get_SimConfigClientNetwork")]
        public static global::Core.Sim.SimConfig GetSimConfigClientNetwork(global::Core.Level.WorldData self) => self.@m_simConfigClientNetwork;

        [Restores("Core.NPC.NPCDefSO", "get_JoinRequest")]
        public static global::Core.Spawning.NPCJoinRequest GetJoinRequest(global::Core.NPC.NPCDefSO self) => self.@m_joinRequest;

        [Restores("Core.Level.WorldData", "get_OverrideJoinRequest")]
        public static global::Core.Spawning.NPCJoinRequest.Request GetOverrideJoinRequest(global::Core.Level.WorldData self) => self.@m_overrideJoinRequest;

        [Restores("Core.NPC.NPCBodyModSO", "get_Stat")]
        public static global::Core.Stats.StatType GetStat(global::Core.NPC.NPCBodyModSO self) => self.@m_stat;

        [Restores("Core.Stats.StatValueCollection/Value", "get_Stat")]
        public static global::Core.Stats.StatType GetStat(ref global::Core.Stats.StatValueCollection.Value self) => global::Core.Stats.StatValueCollection.Value.__f_m_stat(ref self);

        [Restores("Core.UI.Menus.StockItems.UIV_StockItemDisplay", "get_StockItem")]
        public static global::Core.Stock.StockItem GetStockItem(global::Core.UI.Menus.StockItems.UIV_StockItemDisplay self) => self.@m_stockItem;

        [Restores("Core.UI.Menus.StockItems.UIV_StockListItem", "get_Data")]
        public static global::Core.Stock.StockItem GetData(global::Core.UI.Menus.StockItems.UIV_StockListItem self) => self.@m_data;

        [Restores("Core.UI.Menus.StockItems.UIMenu_StockItems", "get_SourceRef")]
        public static global::Core.Stock.StockItem.SourceRef GetSourceRef(global::Core.UI.Menus.StockItems.UIMenu_StockItems self) => self.@m_sourceRef;

        [Restores("Core.Story.StoryCollection", "get_GameFlagCollection")]
        public static global::Core.Story.GameFlagCollection GetGameFlagCollection(global::Core.Story.StoryCollection self) => self.@m_gameFlagCollection;

        [Restores("Core.Level.LevelData", "get_TriggerStoryOnEnter")]
        public static global::Core.Story.Story GetTriggerStoryOnEnter(global::Core.Level.LevelData self) => self.@m_triggerStoryOnEnter;

        [Restores("Core.Level.WorldData", "get_MainStory")]
        public static global::Core.Story.Story GetMainStory(global::Core.Level.WorldData self) => self.@m_startingLevelStory;

        [Restores("Core.Story.Elements.Triggers.StoryElement_Trigger_Story", "get_Story")]
        public static global::Core.Story.Story GetStory(global::Core.Story.Elements.Triggers.StoryElement_Trigger_Story self) => global::Core.Story.Elements.Triggers.StoryElement_Trigger_Story.__f_m_story(self);

        [Restores("Core.Level.WorldData", "get_StoryCollection")]
        public static global::Core.Story.StoryCollection GetStoryCollection(global::Core.Level.WorldData self) => self.@m_storyCollection;

        [Restores("Core.UI.Visuals.Todo.UIV_TodoListItem", "get_Task")]
        public static global::Core.Todo.Tasks.RuntimeTodoTask GetTask(global::Core.UI.Visuals.Todo.UIV_TodoListItem self) => self.@m_task;

        [Restores("Core.Todo.Tasks.RuntimeTodoTask", "get_Group")]
        public static global::Core.Todo.Tasks.RuntimeTodoTask_Group GetGroup(global::Core.Todo.Tasks.RuntimeTodoTask self) => global::Core.Todo.Tasks.RuntimeTodoTask.__f_m_group(self);

        [Restores("Core.Todo.TodoList/Instance", "get_RootGroup")]
        public static global::Core.Todo.Tasks.RuntimeTodoTask_RootGroup GetRootGroup(global::Core.Todo.TodoList.Instance self) => global::Core.Todo.TodoList.Instance.__f_m_rootGroup(self);

        [Restores("Core.Todo.Tasks.RuntimeTodoTask", "get_SourceElement")]
        public static global::Core.Todo.TodoElementBase GetSourceElement(global::Core.Todo.Tasks.RuntimeTodoTask self) => global::Core.Todo.Tasks.RuntimeTodoTask.__f_m_sourceElement(self);

        [Restores("Core.Todo.Tasks.RuntimeTodoTask", "get_Source")]
        public static global::Core.Todo.TodoList.Instance GetSource(global::Core.Todo.Tasks.RuntimeTodoTask self) => global::Core.Todo.Tasks.RuntimeTodoTask.__f_m_source(self);

        [Restores("Core.UI.Menus.Phone.AppMenus.TownInfo.UIV_TownInfoItem", "get_Data")]
        public static global::Core.TownInfo.TownInfoRuntimeData.SectionData GetData(global::Core.UI.Menus.Phone.AppMenus.TownInfo.UIV_TownInfoItem self) => self.@m_data;

        [Restores("Core.Twitch.TwitchSDKManager", "get_NameCache")]
        public static global::Core.Twitch.TwitchActorNameCache GetNameCache(global::Core.Twitch.TwitchSDKManager self) => self.@m_actorNameCache;

        [Restores("Core.UI.Menus.ActorDisposal.UIV_ActorDisposalItem", "get_Target")]
        public static global::Core.UI.Menus.ActorDisposal.UIMenu_ActorDisposal.ActorData GetTarget(global::Core.UI.Menus.ActorDisposal.UIV_ActorDisposalItem self) => self.@m_target;

        [Restores("Core.UI.Menus.ManageV2.Custom.UIV_ManageSection_Courier", "get_Button")]
        public static global::Core.UI.Menus.ManageV2.Types.UIV_ManageSection_Enum_Item GetButton(global::Core.UI.Menus.ManageV2.Custom.UIV_ManageSection_Courier self) => self.@m_enum;

        [Restores("Core.UI.Menus.ManageV2.Custom.UIV_ManageSection_Output", "get_Button")]
        public static global::Core.UI.Menus.ManageV2.Types.UIV_ManageSection_Enum_Item GetButton(global::Core.UI.Menus.ManageV2.Custom.UIV_ManageSection_Output self) => self.@m_enum;

        [Restores("Core.UI.Menus.ManageV2.Custom.UIV_ManageSection_Rename", "get_Button")]
        public static global::Core.UI.Menus.ManageV2.Types.UIV_ManageSection_TextEntry_Item GetButton(global::Core.UI.Menus.ManageV2.Custom.UIV_ManageSection_Rename self) => self.@m_item;

        [Restores("Core.Alerts.FloaterDef", "get_Prefab")]
        public static global::Core.UI.Menus.Storage.UIV_UIFloater GetPrefab(ref global::Core.Alerts.FloaterDef self) => global::Core.Alerts.FloaterDef.__f_m_floaterPrefab(ref self);

        [Restores("Core.UI.Menus.Manage.UIV_ManageItem", "get_Button")]
        public static global::Core.UI.Selectables.UIS_Button GetButton(global::Core.UI.Menus.Manage.UIV_ManageItem self) => self.@m_button;

        [Restores("Core.ImportExport.UI.UIVisual_ExportItem", "get_Button")]
        public static global::Core.UI.Visuals.Buttons.UIV_ButtonWrapper GetButton(global::Core.ImportExport.UI.UIVisual_ExportItem self) => self.@m_buttonWrapper;

        [Restores("Core.UI.Alerts.UIV_AlertItem", "get_Image")]
        public static global::Core.UI.Visuals.UIV_CommonIcon GetImage(global::Core.UI.Alerts.UIV_AlertItem self) => self.@m_image;

        [Restores("Core.UI.Menus.MiniGames.Radial.UIV_RadialAttemptItem", "get_Icon")]
        public static global::Core.UI.Visuals.UIV_CommonIcon GetIcon(global::Core.UI.Menus.MiniGames.Radial.UIV_RadialAttemptItem self) => self.@m_icon;

        [Restores("Core.UI.Menus.Phone.AppMenus.ResearchTree.UIV_ResearchHoverItem", "get_Icon")]
        public static global::Core.UI.Visuals.UIV_CommonIcon GetIcon(global::Core.UI.Menus.Phone.AppMenus.ResearchTree.UIV_ResearchHoverItem self) => self.@m_icon;

        [Restores("Core.UI.Menus.Phone.AppMenus.ResearchTree.UIV_ResearchHoverItem", "get_Count")]
        public static global::Core.UI.Visuals.UIV_NotifyCount GetCount(global::Core.UI.Menus.Phone.AppMenus.ResearchTree.UIV_ResearchHoverItem self) => self.@m_count;

        [Restores("Core.Seeds.SeedType", "get_UnlockText")]
        public static global::DialogueSO GetUnlockText(global::Core.Seeds.SeedType self) => self.@m_unlockText;

        [Restores("Core.Networking.ServerManager", "get_Interpolator")]
        public static global::Interpolator GetInterpolator(global::Core.Networking.ServerManager self) => self.@m_interpolator;

        [Restores("Jailbreak.JailbreakSO", "get_Collections")]
        public static global::Jailbreak.JailbreakElementCollection[] GetCollections(global::Jailbreak.JailbreakSO self) => self.@m_collections;

        [Restores("Core.Networking.SteamRelayNetwork", "get_LobbyId")]
        public static global::Steamworks.CSteamID GetLobbyId(global::Core.Networking.SteamRelayNetwork self) => global::Core.Networking.SteamRelayNetwork.__f_m_lobbyId(self);

        [Restores("Core.Actors.Actions.Scheduling.TouristTaskCache", "get_AllDesiresMet")]
        public static global::System.Boolean GetAllDesiresMet(global::Core.Actors.Actions.Scheduling.TouristTaskCache self) => global::Core.Actors.Actions.Scheduling.TouristTaskCache.__f_m_allDesiresMet(self);

        [Restores("Core.Actors.Actor", "get_HasParent")]
        public static global::System.Boolean GetHasParent(global::Core.Actors.Actor self) => global::Core.Actors.Actor.__f_m_parentId(self) > 0;

        [Restores("Core.Actors.ActorType", "get_IsHiddenContent")]
        public static global::System.Boolean GetIsHiddenContent(global::Core.Actors.ActorType self) => self.@m_isHiddenContent;

        [Restores("Core.Actors.Modules.ActorDisposalModule", "get_OnlyAcceptItemsInFootprint")]
        public static global::System.Boolean GetOnlyAcceptItemsInFootprint(global::Core.Actors.Modules.ActorDisposalModule self) => global::Core.Actors.Modules.ActorDisposalModule.__f_m_onlyAcceptItemsInFootprint(self);

        [Restores("Core.Actors.Modules.DialogueModule/Component", "get_IsInDialogue")]
        public static global::System.Boolean GetIsInDialogue(ref global::Core.Actors.Modules.DialogueModule.Component self) => self.@OwnerId > 0;

        [Restores("Core.Actors.Modules.HoldModule/Component", "get_HasHeldActor")]
        public static global::System.Boolean GetHasHeldActor(ref global::Core.Actors.Modules.HoldModule.Component self) => self.@HeldActorId > 0;

        [Restores("Core.Actors.Modules.PipeTechModule/Component", "IsSpooling")]
        public static global::System.Boolean IsSpooling(ref global::Core.Actors.Modules.PipeTechModule.Component self) => global::Core.Actors.Modules.PipeTechModule.Component.__f_m_spoolIn(ref self);

        [Restores("Core.Actors.Modules.PipeTechModule/Component", "get_Engaged")]
        public static global::System.Boolean GetEngaged(ref global::Core.Actors.Modules.PipeTechModule.Component self) => global::Core.Actors.Modules.PipeTechModule.Component.__f_m_isEngaged(ref self);

        [Restores("Core.Actors.Modules.PipeTechModule/Component", "get_IsPiping")]
        public static global::System.Boolean GetIsPiping(ref global::Core.Actors.Modules.PipeTechModule.Component self) => global::Core.Actors.Modules.PipeTechModule.Component.__f_m_IsPiping(ref self);

        [Restores("Core.Actors.Modules.StinkReceiverModule/Component", "get_HasMinimumStink")]
        public static global::System.Boolean GetHasMinimumStink(ref global::Core.Actors.Modules.StinkReceiverModule.Component self) => global::Core.Actors.Modules.StinkReceiverModule.Component.__f_m_minStinkAmount(ref self) > 0;

        [Restores("Core.Actors.Modules.VehicleDriverModule/Component", "get_HasAssignedVehicle")]
        public static global::System.Boolean GetHasAssignedVehicle(ref global::Core.Actors.Modules.VehicleDriverModule.Component self) => self.@VehicleActorId > 0;

        [Restores("Core.Actors.Modules.VehicleDriverModule/Component", "get_HasReservedVehicle")]
        public static global::System.Boolean GetHasReservedVehicle(ref global::Core.Actors.Modules.VehicleDriverModule.Component self) => self.@ReservedVehicleId > 0;

        [Restores("Core.Actors.Modules.VehicleDriverModule/Component", "get_IsDriving")]
        public static global::System.Boolean GetIsDriving(ref global::Core.Actors.Modules.VehicleDriverModule.Component self) => global::Core.Actors.Modules.VehicleDriverModule.Component.__f_m_isDriving(ref self);

        [Restores("Core.Actors.Modules.VehicleDriverModule/Component", "get_IsPassenger")]
        public static global::System.Boolean GetIsPassenger(ref global::Core.Actors.Modules.VehicleDriverModule.Component self) => global::Core.Actors.Modules.VehicleDriverModule.Component.__f_m_isPassenger(ref self);

        [Restores("Core.Actors.Types.ConstructionActorType", "get_BuildWithActionsDisabled")]
        public static global::System.Boolean GetBuildWithActionsDisabled(global::Core.Actors.Types.ConstructionActorType self) => self.@m_buildWithActionsDisabled;

        [Restores("Core.Actors.Types.ConstructionActorType", "get_CanDelete")]
        public static global::System.Boolean GetCanDelete(global::Core.Actors.Types.ConstructionActorType self) => self.@m_CanDelete;

        [Restores("Core.Alerts.AlertDef", "get_ApplyToRoot")]
        public static global::System.Boolean GetApplyToRoot(ref global::Core.Alerts.AlertDef self) => global::Core.Alerts.AlertDef.__f_m_applyToRoot(ref self);

        [Restores("Core.Alerts.AlertDef", "get_Disable")]
        public static global::System.Boolean GetDisable(ref global::Core.Alerts.AlertDef self) => global::Core.Alerts.AlertDef.__f_m_disable(ref self);

        [Restores("Core.Commands.CMD_Dialogue_Begin", "ValidateInternal")]
        public static global::System.Boolean ValidateInternal(global::Core.Commands.CMD_Dialogue_Begin self) => self.@OwnerId > 0;

        [Restores("Core.Commands.CMD_Dialogue_End", "ValidateInternal")]
        public static global::System.Boolean ValidateInternal(global::Core.Commands.CMD_Dialogue_End self) => self.@OwnerId > 0;

        [Restores("Core.Commands.CMD_LookAt", "ValidateInternal")]
        public static global::System.Boolean ValidateInternal(global::Core.Commands.CMD_LookAt self) => self.@Agent > 0;

        [Restores("Core.Couriers.CourierComponent", "get_HasActiveOrder")]
        public static global::System.Boolean GetHasActiveOrder(ref global::Core.Couriers.CourierComponent self) => self.@ActiveOrderClient > 0;

        [Restores("Core.Feelings.ExitChecks.ExitCheckOverride", "get_CheckExitValue")]
        public static global::System.Boolean GetCheckExitValue(global::Core.Feelings.ExitChecks.ExitCheckOverride self) => global::Core.Feelings.ExitChecks.ExitCheckOverride.__f_m_checkExitValue(self);

        [Restores("Core.Feelings.ExitChecks.ExitCheckOverride", "get_IsEarlyExitValue")]
        public static global::System.Boolean GetIsEarlyExitValue(global::Core.Feelings.ExitChecks.ExitCheckOverride self) => global::Core.Feelings.ExitChecks.ExitCheckOverride.__f_m_isEarlyExitValue(self);

        [Restores("Core.Feelings.FeelingsModule/Component", "get_IsLeaving")]
        public static global::System.Boolean GetIsLeaving(ref global::Core.Feelings.FeelingsModule.Component self) => global::Core.Feelings.FeelingsModule.Component.__f_m_isLeaving(ref self);

        [Restores("Core.ImportExport.ExportSlot", "get_HasExpireTime")]
        public static global::System.Boolean GetHasExpireTime(global::Core.ImportExport.ExportSlot self) => global::Core.ImportExport.ExportSlot.__f_m_hasExpireTime(self);

        [Restores("Core.ImportExport.UI.UIVisual_ExportItem", "get_IsActiveSlot")]
        public static global::System.Boolean GetIsActiveSlot(global::Core.ImportExport.UI.UIVisual_ExportItem self) => self.@m_isActive;

        [Restores("Core.NPC.NPCArchetypeTraitSO", "get_IsHidden")]
        public static global::System.Boolean GetIsHidden(global::Core.NPC.NPCArchetypeTraitSO self) => self.@m_isHidden;

        [Restores("Core.Seeds.GrowDefSO", "get_HideProduce")]
        public static global::System.Boolean GetHideProduce(global::Core.Seeds.GrowDefSO self) => self.@m_hideProduce;

        [Restores("Core.Seeds.GrowDefSO", "get_Immortal")]
        public static global::System.Boolean GetImmortal(global::Core.Seeds.GrowDefSO self) => self.@m_immortal;

        [Restores("Core.Seeds.GrowDefSO", "get_RequiresWater")]
        public static global::System.Boolean GetRequiresWater(global::Core.Seeds.GrowDefSO self) => self.@m_requiresWater;

        [Restores("Core.Stats.StatMod/Runtime", "get_Modified")]
        public static global::System.Boolean GetModified(ref global::Core.Stats.StatMod.Runtime self) => global::Core.Stats.StatMod.Runtime.__f_m_modified(ref self);

        [Restores("Core.Stats.StatType_Desire", "get_CheckExitValue")]
        public static global::System.Boolean GetCheckExitValue(global::Core.Stats.StatType_Desire self) => self.@m_checkExitValue;

        [Restores("Core.Stats.StatType_Desire", "get_InformPlayerOfUnmet")]
        public static global::System.Boolean GetInformPlayerOfUnmet(global::Core.Stats.StatType_Desire self) => self.@m_informPlayerOfUnmet;

        [Restores("Core.Stats.StatType_Desire", "get_IsEarlyExitValue")]
        public static global::System.Boolean GetIsEarlyExitValue(global::Core.Stats.StatType_Desire self) => self.@m_earlyExitOnMet;

        [Restores("Core.Todo.Elements.TodoElement_GameEvent/Runtime", "get_IsComplete")]
        public static global::System.Boolean GetIsComplete(global::Core.Todo.Elements.TodoElement_GameEvent.Runtime self) => global::Core.Todo.Elements.TodoElement_GameEvent.Runtime.__f_m_isComplete(self);

        [Restores("Core.Todo.TodoList", "get_CanHide")]
        public static global::System.Boolean GetCanHide(global::Core.Todo.TodoList self) => self.@m_canHide;

        [Restores("Core.Todo.TodoList", "get_HideItemsOnComplete")]
        public static global::System.Boolean GetHideItemsOnComplete(global::Core.Todo.TodoList self) => self.@m_hideItemsOnComplete;

        [Restores("Core.UI.Inventory.Modes.ActorRaycastTargets", "get_HasRaycastTarget")]
        public static global::System.Boolean GetHasRaycastTarget(global::Core.UI.Inventory.Modes.ActorRaycastTargets self) => self.@m_raycastTarget > 0;

        [Restores("Core.UI.Menus.Splash.SplashScreenData/SplashMember", "get_CanSkip")]
        public static global::System.Boolean GetCanSkip(ref global::Core.UI.Menus.Splash.SplashScreenData.SplashMember self) => self.@m_canSkip;

        [Restores("Core.UI.Menus.Splash.SplashScreenData/SplashMember", "get_WaitForLoad")]
        public static global::System.Boolean GetWaitForLoad(ref global::Core.UI.Menus.Splash.SplashScreenData.SplashMember self) => self.@m_waitForLoad;

        [Restores("Core.UI.Menus.Splash.SplashScreenData/TextMember", "get_CanSkip")]
        public static global::System.Boolean GetCanSkip(ref global::Core.UI.Menus.Splash.SplashScreenData.TextMember self) => self.@m_canSkip;

        [Restores("Core.UI.Menus.Splash.SplashScreenData/TextMember", "get_WaitForLoad")]
        public static global::System.Boolean GetWaitForLoad(ref global::Core.UI.Menus.Splash.SplashScreenData.TextMember self) => self.@m_waitForLoad;

        [Restores("EnviroDataSO", "get_DisableWeather")]
        public static global::System.Boolean GetDisableWeather(global::EnviroDataSO self) => self.@m_DisableGlobalWeather;

        [Restores("EnviroDataSO", "get_IsInterior")]
        public static global::System.Boolean GetIsInterior(global::EnviroDataSO self) => self.@m_isInterior;

        [Restores("Core.Actors.Actions.Scheduling.IndustryWorkScheduleManager/Instance", "get_GroundItems")]
        public static global::System.Collections.Generic.HashSet<System.Int32> GetGroundItems(global::Core.Actors.Actions.Scheduling.IndustryWorkScheduleManager.Instance self) => global::Core.Actors.Actions.Scheduling.IndustryWorkScheduleManager.Instance.__f_m_groundItems(self);

        [Restores("Core.UI.Inventory.Modes.ActorRaycastTargets", "get_PotentialTargets")]
        public static global::System.Collections.Generic.HashSet<System.Int32> GetPotentialTargets(global::Core.UI.Inventory.Modes.ActorRaycastTargets self) => self.@m_potentialTargets;

        [Restores("Core.Feelings.FeelingsModule/Component", "get_Current")]
        public static global::System.Collections.Generic.List<Core.Feelings.FeelingHistory> GetCurrent(ref global::Core.Feelings.FeelingsModule.Component self) => global::Core.Feelings.FeelingsModule.Component.__f_m_currentFeelings(ref self);

        [Restores("Core.Stats.StatConditionSO/StatConditionGroup", "get_Elements")]
        public static global::System.Collections.Generic.List<Core.GameLogic.Logic.Conditions.LogicConditionElement_Owner> GetElements(global::Core.Stats.StatConditionSO.StatConditionGroup self) => global::Core.Stats.StatConditionSO.StatConditionGroup.__f_m_elements(self);

        [Restores("Core.Actors.ActionStage.Logic.LogicElementGroup_Stage", "get_Elements")]
        public static global::System.Collections.Generic.List<Core.GameLogic.Logic.Elements.LogicElementBase> GetElements(global::Core.Actors.ActionStage.Logic.LogicElementGroup_Stage self) => global::Core.Actors.ActionStage.Logic.LogicElementGroup_Stage.__f_m_elements(self);

        [Restores("Core.Level.LevelData", "get_Actors")]
        public static global::System.Collections.Generic.List<Core.Level.LevelData.ActorData> GetActors(global::Core.Level.LevelData self) => self.@m_actorData;

        [Restores("Core.Networking.Chat.ChatHistory", "get_Entries")]
        public static global::System.Collections.Generic.List<Core.Networking.Chat.ChatHistory.Entry> GetEntries(global::Core.Networking.Chat.ChatHistory self) => global::Core.Networking.Chat.ChatHistory.__f_m_entries(self);

        [Restores("Core.Networking.ServerManager", "get_Connections")]
        public static global::System.Collections.Generic.List<Core.Networking.ServerManager.ConnectionInfo> GetConnections(global::Core.Networking.ServerManager self) => self.@m_connections;

        [Restores("Core.Seeds.GrowDefSO", "get_AttachPoints")]
        public static global::System.Collections.Generic.List<Core.Seeds.GrowDefSO.Node> GetAttachPoints(global::Core.Seeds.GrowDefSO self) => self.@m_attachPoints;

        [Restores("Core.Actors.Actions.Scheduling.TouristTaskCache", "get_RemainingDesires")]
        public static global::System.Collections.Generic.List<Core.Stats.StatType> GetRemainingDesires(global::Core.Actors.Actions.Scheduling.TouristTaskCache self) => global::Core.Actors.Actions.Scheduling.TouristTaskCache.__f_m_remainingDesires(self);

        [Restores("Core.Actors.Modules.StatModule/Component", "get_KnownStats")]
        public static global::System.Collections.Generic.List<Core.Stats.StatType> GetKnownStats(ref global::Core.Actors.Modules.StatModule.Component self) => global::Core.Actors.Modules.StatModule.Component.__f_m_knownStatsList(ref self);

        [Restores("Core.Todo.Tasks.RuntimeTodoTask_Group", "get_Tasks")]
        public static global::System.Collections.Generic.List<Core.Todo.Tasks.RuntimeTodoTask> GetTasks(global::Core.Todo.Tasks.RuntimeTodoTask_Group self) => global::Core.Todo.Tasks.RuntimeTodoTask_Group.__f_m_tasks(self);

        [Restores("Core.Todo.TodoGroup", "get_Elements")]
        public static global::System.Collections.Generic.List<Core.Todo.TodoElementBase> GetElements(global::Core.Todo.TodoGroup self) => global::Core.Todo.TodoGroup.__f_m_elements(self);

        [Restores("Core.Todo.TodoManager", "get_ActiveLists")]
        public static global::System.Collections.Generic.List<Core.Todo.TodoList.Instance> GetActiveLists(global::Core.Todo.TodoManager self) => self.@m_activeTodoLists;

        [Restores("Core.UI.Menus.Manage.UIV_ManageItem", "GetItems")]
        public static global::System.Collections.Generic.List<Core.UI.Menus.Manage.IManageItem> GetItems(global::Core.UI.Menus.Manage.UIV_ManageItem self) => self.@m_displayItems;

        [Restores("Core.UI.Menus.Phone.AppMenus.ResearchTree.UIV_ResearchStream", "get_Entries")]
        public static global::System.Collections.Generic.List<Core.UI.Menus.Phone.AppMenus.ResearchTree.UIV_ResearchStreamItem> GetEntries(global::Core.UI.Menus.Phone.AppMenus.ResearchTree.UIV_ResearchStream self) => self.@m_entryVisuals;

        [Restores("Core.Actors.ActorManager", "get_DeletedSourceActors")]
        public static global::System.Collections.Generic.List<Core.Utils.UID> GetDeletedSourceActors(global::Core.Actors.ActorManager self) => self.@m_deletedSourceActors;

        [Restores("Core.Actors.ActorManager", "get_TouchedSourceActors")]
        public static global::System.Collections.Generic.List<Core.Utils.UID> GetTouchedSourceActors(global::Core.Actors.ActorManager self) => self.@m_touchedSourceActors;

        [Restores("Core.Actors.Modules.DialogueModule/Component", "get_Dialogues")]
        public static global::System.Collections.Generic.List<DialogueSO> GetDialogues(ref global::Core.Actors.Modules.DialogueModule.Component self) => global::Core.Actors.Modules.DialogueModule.Component.__f_m_dialogues(ref self);

        [Restores("Core.Actors.ActorManager", "get_ActorsToDestroy")]
        public static global::System.Collections.Generic.List<System.Int32> GetActorsToDestroy(global::Core.Actors.ActorManager self) => self.@m_actorsToDestroy;

        [Restores("Core.Actors.Actions.Scheduling.GarbirdScheduleManager", "get_SortOrder")]
        public static global::System.Int32 GetSortOrder(global::Core.Actors.Actions.Scheduling.GarbirdScheduleManager self) => self.@m_sortOrder;

        [Restores("Core.Actors.Actions.Scheduling.IndustryWorkScheduleManager", "get_SortOrder")]
        public static global::System.Int32 GetSortOrder(global::Core.Actors.Actions.Scheduling.IndustryWorkScheduleManager self) => self.@m_sortOrder;

        [Restores("Core.Actors.Actions.Scheduling.MaintWorkerScheduleManager", "get_SortOrder")]
        public static global::System.Int32 GetSortOrder(global::Core.Actors.Actions.Scheduling.MaintWorkerScheduleManager self) => self.@m_sortOrder;

        [Restores("Core.Actors.Actions.Scheduling.MascotScheduleManager", "get_SortOrder")]
        public static global::System.Int32 GetSortOrder(global::Core.Actors.Actions.Scheduling.MascotScheduleManager self) => self.@m_sortOrder;

        [Restores("Core.Actors.Actions.Scheduling.TouristScheduleManager", "get_SortOrder")]
        public static global::System.Int32 GetSortOrder(global::Core.Actors.Actions.Scheduling.TouristScheduleManager self) => self.@m_sortOrder;

        [Restores("Core.Actors.Dockable.DockGrid", "get_RealHeight")]
        public static global::System.Int32 GetRealHeight(global::Core.Actors.Dockable.DockGrid self) => global::Core.Actors.Dockable.DockGrid.__f_m_realHeight(self);

        [Restores("Core.Actors.Dockable.DockGrid", "get_RealWidth")]
        public static global::System.Int32 GetRealWidth(global::Core.Actors.Dockable.DockGrid self) => global::Core.Actors.Dockable.DockGrid.__f_m_realWidth(self);

        [Restores("Core.Actors.PotentialActorProxy", "get_Rotation")]
        public static global::System.Int32 GetRotation(ref global::Core.Actors.PotentialActorProxy self) => global::Core.Actors.PotentialActorProxy.__f_m_rotation(ref self);

        [Restores("Core.ImportExport.ImportExportSO/Instance", "get_NextRefreshHour")]
        public static global::System.Int32 GetNextRefreshHour(global::Core.ImportExport.ImportExportSO.Instance self) => global::Core.ImportExport.ImportExportSO.Instance.__f_m_nextRefreshHour(self);

        [Restores("Core.ImportExport.ImportExportSO/Instance", "get_PendingTickets")]
        public static global::System.Int32 GetPendingTickets(global::Core.ImportExport.ImportExportSO.Instance self) => global::Core.ImportExport.ImportExportSO.Instance.__f_m_pendingTickets(self);

        [Restores("Core.ImportExport.UI.UIVisual_ExportItem", "get_Index")]
        public static global::System.Int32 GetIndex(global::Core.ImportExport.UI.UIVisual_ExportItem self) => self.@m_index;

        [Restores("Core.Networking.ClientNetworking", "get_ClientPacketId")]
        public static global::System.Int32 GetClientPacketId(global::Core.Networking.ClientNetworking self) => self.@m_clientPacketId;

        [Restores("Core.Networking.PacketFragmentAssembler", "get_NumFragments")]
        public static global::System.Int32 GetNumFragments(global::Core.Networking.PacketFragmentAssembler self) => global::Core.Networking.PacketFragmentAssembler.__f_m_numFragments(self);

        [Restores("Core.Recipes.Recipe", "get_BaseTime")]
        public static global::System.Int32 GetBaseTime(global::Core.Recipes.Recipe self) => self.@m_baseTime;

        [Restores("Core.Recipes.Recipe", "get_Quantity")]
        public static global::System.Int32 GetQuantity(global::Core.Recipes.Recipe self) => self.@m_quantity;

        [Restores("Core.Seeds.GrowDefSO", "get_Charges")]
        public static global::System.Int32 GetCharges(global::Core.Seeds.GrowDefSO self) => self.@m_charges;

        [Restores("Core.Seeds.GrowDefSO", "get_Quantity")]
        public static global::System.Int32 GetQuantity(global::Core.Seeds.GrowDefSO self) => self.@m_quantity;

        [Restores("Core.Sim.Systems.SimSystem", "get_GroupUpdateIndex")]
        public static global::System.Int32 GetGroupUpdateIndex(global::Core.Sim.Systems.SimSystem self) => self.@m_tickRateGroupIndex;

        [Restores("Core.Spawning.AgendaSpawnData", "get_SpawnInAttemptFrequency")]
        public static global::System.Int32 GetSpawnInAttemptFrequency(global::Core.Spawning.AgendaSpawnData self) => self.@m_spawnAttemptFrequency;

        [Restores("Core.Spawning.NPCSpawnData", "get_SpawnInAttemptFrequency")]
        public static global::System.Int32 GetSpawnInAttemptFrequency(global::Core.Spawning.NPCSpawnData self) => self.@m_spawnAttemptFrequency;

        [Restores("LXDraw/CustomRenderPass/LXDrawResources", "get_LoxelGridRefHeight")]
        public static global::System.Int32 GetLoxelGridRefHeight(global::LXDraw.CustomRenderPass.LXDrawResources self) => global::LXDraw.CustomRenderPass.LXDrawResources.__f_m_gridHeightLX(self);

        [Restores("LXDraw/CustomRenderPass/LXDrawResources", "get_LoxelGridRefWidth")]
        public static global::System.Int32 GetLoxelGridRefWidth(global::LXDraw.CustomRenderPass.LXDrawResources self) => global::LXDraw.CustomRenderPass.LXDrawResources.__f_m_gridWidthLX(self);

        [Restores("ToolInteractionBind", "GetLastActiveInteractID")]
        public static global::System.Int32 GetLastActiveInteractID(global::ToolInteractionBind self) => self.@m_lastInteractorToolID;

        [Restores("Core.Actors.Actions.Scheduling.TouristScheduleManager", "get_DesireUnmetThreshold")]
        public static global::System.Single GetDesireUnmetThreshold(global::Core.Actors.Actions.Scheduling.TouristScheduleManager self) => self.@m_desireUnmetThreshold;

        [Restores("Core.Actors.Modules.PipeTechModule/Component", "GetPipeEngagedAmount")]
        public static global::System.Single GetPipeEngagedAmount(ref global::Core.Actors.Modules.PipeTechModule.Component self) => global::Core.Actors.Modules.PipeTechModule.Component.__f_m_engagedTimer(ref self);

        [Restores("Core.Debugging.UI.Window.DebugProperty_Interval", "get_Max")]
        public static global::System.Single GetMax(global::Core.Debugging.UI.Window.DebugProperty_Interval self) => global::Core.Debugging.UI.Window.DebugProperty_Interval.__f_m_max(self);

        [Restores("Core.Debugging.UI.Window.DebugProperty_Interval", "get_Min")]
        public static global::System.Single GetMin(global::Core.Debugging.UI.Window.DebugProperty_Interval self) => global::Core.Debugging.UI.Window.DebugProperty_Interval.__f_m_min(self);

        [Restores("Core.Feelings.FeelingsModule/Component", "get_mood")]
        public static global::System.Single GetMood(ref global::Core.Feelings.FeelingsModule.Component self) => global::Core.Feelings.FeelingsModule.Component.__f_m_mood(ref self);

        [Restores("Core.ImportExport.ImportExportSO/Instance", "get_MinutesUntilMiniExport")]
        public static global::System.Single GetMinutesUntilMiniExport(global::Core.ImportExport.ImportExportSO.Instance self) => global::Core.ImportExport.ImportExportSO.Instance.__f_m_minutesUntilMiniExport(self);

        [Restores("Core.UI.Menus.Splash.SplashScreenData/SplashMember", "get_FadeInTime")]
        public static global::System.Single GetFadeInTime(ref global::Core.UI.Menus.Splash.SplashScreenData.SplashMember self) => self.@m_fadeInTime;

        [Restores("Core.UI.Menus.Splash.SplashScreenData/SplashMember", "get_FadeOutTime")]
        public static global::System.Single GetFadeOutTime(ref global::Core.UI.Menus.Splash.SplashScreenData.SplashMember self) => self.@m_fadeOutTime;

        [Restores("Core.UI.Menus.Splash.SplashScreenData/SplashMember", "get_HoldTime")]
        public static global::System.Single GetHoldTime(ref global::Core.UI.Menus.Splash.SplashScreenData.SplashMember self) => self.@m_holdTime;

        [Restores("Core.UI.Menus.Splash.SplashScreenData/TextMember", "get_FadeInTime")]
        public static global::System.Single GetFadeInTime(ref global::Core.UI.Menus.Splash.SplashScreenData.TextMember self) => self.@m_fadeInTime;

        [Restores("Core.UI.Menus.Splash.SplashScreenData/TextMember", "get_FadeOutTime")]
        public static global::System.Single GetFadeOutTime(ref global::Core.UI.Menus.Splash.SplashScreenData.TextMember self) => self.@m_fadeOutTime;

        [Restores("Core.UI.Menus.Splash.SplashScreenData/TextMember", "get_HoldTime")]
        public static global::System.Single GetHoldTime(ref global::Core.UI.Menus.Splash.SplashScreenData.TextMember self) => self.@m_holdTime;

        [Restores("LightTransitionCurveSO", "GetTransitionTimeframe")]
        public static global::System.Single GetTransitionTimeframe(global::LightTransitionCurveSO self) => self.@m_transitionLifeTime;

        [Restores("Core.Actors.ActionStage.ActionStageActorType", "get_ChatMessage")]
        public static global::System.String GetChatMessage(global::Core.Actors.ActionStage.ActionStageActorType self) => self.@m_chatMessage;

        [Restores("Core.Actors.ActorType", "get_Id")]
        public static global::System.String GetId(global::Core.Actors.ActorType self) => self.@m_threadSafeName;

        [Restores("Core.Actors.Managed.ManagedOutputModule", "get_Id")]
        public static global::System.String GetId(global::Core.Actors.Managed.ManagedOutputModule self) => self.@Name;

        [Restores("Core.Actors.Modules.ActorBoundsModule", "get_Id")]
        public static global::System.String GetId(global::Core.Actors.Modules.ActorBoundsModule self) => self.@Name;

        [Restores("Core.Actors.Modules.ActorDisposalModule", "get_Id")]
        public static global::System.String GetId(global::Core.Actors.Modules.ActorDisposalModule self) => self.@Name;

        [Restores("Core.Actors.Modules.CollectableModule", "get_Id")]
        public static global::System.String GetId(global::Core.Actors.Modules.CollectableModule self) => self.@Name;

        [Restores("Core.Actors.Modules.CustomFallbackPositionModule", "get_Id")]
        public static global::System.String GetId(global::Core.Actors.Modules.CustomFallbackPositionModule self) => self.@Name;

        [Restores("Core.Actors.Modules.ExposedDesireModule", "get_Id")]
        public static global::System.String GetId(global::Core.Actors.Modules.ExposedDesireModule self) => self.@Name;

        [Restores("Core.Actors.Modules.FishingModule", "get_Id")]
        public static global::System.String GetId(global::Core.Actors.Modules.FishingModule self) => self.@Name;

        [Restores("Core.Actors.Modules.GrowModule", "get_Id")]
        public static global::System.String GetId(global::Core.Actors.Modules.GrowModule self) => self.@Name;

        [Restores("Core.Actors.Modules.PlanterModule", "get_Id")]
        public static global::System.String GetId(global::Core.Actors.Modules.PlanterModule self) => global::Core.Actors.Modules.PlanterModule.__f_m_name(self);

        [Restores("Core.Actors.Modules.PositionModule", "get_Id")]
        public static global::System.String GetId(global::Core.Actors.Modules.PositionModule self) => self.@Name;

        [Restores("Core.Actors.Modules.RPSStageModule", "get_Id")]
        public static global::System.String GetId(global::Core.Actors.Modules.RPSStageModule self) => self.@Name;

        [Restores("Core.Actors.Modules.SprinklerModule", "get_Id")]
        public static global::System.String GetId(global::Core.Actors.Modules.SprinklerModule self) => self.@Name;

        [Restores("Core.Actors.Modules.ToolInteractionModule", "get_Id")]
        public static global::System.String GetId(global::Core.Actors.Modules.ToolInteractionModule self) => self.@Name;

        [Restores("Core.Actors.Modules.ToolInteractorModule", "get_Id")]
        public static global::System.String GetId(global::Core.Actors.Modules.ToolInteractorModule self) => self.@Name;

        [Restores("Core.Actors.Modules.ToolModule", "get_Id")]
        public static global::System.String GetId(global::Core.Actors.Modules.ToolModule self) => self.@Name;

        [Restores("Core.Actors.Modules.ToolStationModule", "get_Id")]
        public static global::System.String GetId(global::Core.Actors.Modules.ToolStationModule self) => self.@Name;

        [Restores("Core.Alerts.AlertDef", "ToString")]
        public static global::System.String ToString(ref global::Core.Alerts.AlertDef self) => global::Core.Alerts.AlertDef.__f_m_description(ref self);

        [Restores("Core.Couriers.CourierClientModule", "get_Id")]
        public static global::System.String GetId(global::Core.Couriers.CourierClientModule self) => self.@Name;

        [Restores("Core.ImportExport.ImportDroneModule", "get_Id")]
        public static global::System.String GetId(global::Core.ImportExport.ImportDroneModule self) => self.@Name;

        [Restores("Core.Story.Elements.Triggers.StoryElement_Trigger_Log", "get_ElementEditorDescription")]
        public static global::System.String GetElementEditorDescription(global::Core.Story.Elements.Triggers.StoryElement_Trigger_Log self) => global::Core.Story.Elements.Triggers.StoryElement_Trigger_Log.__f_m_log(self);

        [Restores("Core.Story.Elements.Triggers.StoryElement_Trigger_Stub", "get_ElementEditorDescription")]
        public static global::System.String GetElementEditorDescription(global::Core.Story.Elements.Triggers.StoryElement_Trigger_Stub self) => global::Core.Story.Elements.Triggers.StoryElement_Trigger_Stub.__f_m_description(self);

        [Restores("Jailbreak.JailbreakElementCollection/JailbreakElement", "get_DebugName")]
        public static global::System.String GetDebugName(global::Jailbreak.JailbreakElementCollection.JailbreakElement self) => global::Jailbreak.JailbreakElementCollection.JailbreakElement.__f_m_name(self);

        [Restores("Core.Story.Elements.Triggers.StoryElement_Trigger_UnlockGuideEntry", "get_GuideEntries")]
        public static global::System.String[] GetGuideEntries(global::Core.Story.Elements.Triggers.StoryElement_Trigger_UnlockGuideEntry self) => global::Core.Story.Elements.Triggers.StoryElement_Trigger_UnlockGuideEntry.__f_m_guideEntries(self);

        [Restores("Core.Sim.Systems.MaintenanceClientSystem", "get_DataCleanFX")]
        public static global::UnityEngine.AddressableAssets.AssetReference GetDataCleanFX(global::Core.Sim.Systems.MaintenanceClientSystem self) => self.@CleanFX;

        [Restores("Core.Sim.Systems.MaintenanceClientSystem", "get_DataRepairFX")]
        public static global::UnityEngine.AddressableAssets.AssetReference GetDataRepairFX(global::Core.Sim.Systems.MaintenanceClientSystem self) => self.@RepairFX;

        [Restores("Core.Seeds.GrowDefSO", "get_VisualOverride")]
        public static global::UnityEngine.AddressableAssets.AssetReferenceGameObject GetVisualOverride(global::Core.Seeds.GrowDefSO self) => self.@m_visualOverride;

        [Restores("Core.NPC.NPCDefSO", "GetSpriteRef")]
        public static global::UnityEngine.AddressableAssets.AssetReferenceSprite GetSpriteRef(global::Core.NPC.NPCDefSO self) => self.@Icon;

        [Restores("Core.Seeds.SeedType", "get_Icon")]
        public static global::UnityEngine.AddressableAssets.AssetReferenceSprite GetIcon(global::Core.Seeds.SeedType self) => self.@m_icon;

        [Restores("Core.Stats.StatType_Desire", "get_StatIcon")]
        public static global::UnityEngine.AddressableAssets.AssetReferenceSprite GetStatIcon(global::Core.Stats.StatType_Desire self) => self.@Icon;

        [Restores("Core.UI.Menus.Splash.SplashScreenData/SplashMember", "get_SplashObject")]
        public static global::UnityEngine.GameObject GetSplashObject(ref global::Core.UI.Menus.Splash.SplashScreenData.SplashMember self) => self.@m_splashObject;

        [Restores("Core.ContentLibrary.ContentLibrarySO_NPCVisuals", "GetDefaultBodyMaterial")]
        public static global::UnityEngine.Material GetDefaultBodyMaterial(global::Core.ContentLibrary.ContentLibrarySO_NPCVisuals self) => self.@m_defaultBodyMaterial;

        [Restores("Core.ContentLibrary.ContentLibrarySO_NPCVisuals", "GetDefaultHeadMaterial")]
        public static global::UnityEngine.Material GetDefaultHeadMaterial(global::Core.ContentLibrary.ContentLibrarySO_NPCVisuals self) => self.@m_defaultHeadMaterial;

        [Restores("UIV_ChatEntryTable", "get_ScrollRect")]
        public static global::UnityEngine.UI.ScrollRect GetScrollRect(global::UIV_ChatEntryTable self) => self.@m_scrollRect;

        [Restores("Core.Actors.ActorPosition", "get_CellOffset")]
        public static global::UnityEngine.Vector2Int GetCellOffset(ref global::Core.Actors.ActorPosition self) => global::Core.Actors.ActorPosition.__f_m_cellOffset(ref self);

    }
}
