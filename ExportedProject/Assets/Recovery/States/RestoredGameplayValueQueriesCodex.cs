namespace GGT.Recovery.States
{
    public static class RestoredGameplayValueQueriesCodex
    {
        [Restores("Core.Actors.Actions.Scheduling.TouristTaskCache", "get_State")]
        public static global::Core.Actors.Actions.Scheduling.TouristTaskCache.EState ReadState(global::Core.Actors.Actions.Scheduling.TouristTaskCache self) => global::Core.Actors.Actions.Scheduling.TouristTaskCache.__f_m_state(self);

        [Restores("Core.Actors.Modules.ToolModule/Component", "get_GetBatteryState")]
        public static global::Core.Actors.Modules.ToolModule.BatteryState ReadGetBatteryState(ref global::Core.Actors.Modules.ToolModule.Component self) => self.@BatteryState;

        [Restores("Core.Alerts.AlertDef", "get_DistanceToDisplay")]
        public static global::Core.Alerts.AlertDef.EDistance ReadDistanceToDisplay(ref global::Core.Alerts.AlertDef self) => global::Core.Alerts.AlertDef.__f_m_distanceToDisplay(ref self);

        [Restores("Core.Conditions.LogicConditionElement", "get_TargetAgent")]
        public static global::Core.Conditions.LogicConditionElement_Base.EAgentType ReadTargetAgent(global::Core.Conditions.LogicConditionElement self) => self.@Target;

        [Restores("Core.Feelings.FeelingsDataSource/Feeling", "get_ExpressionMode")]
        public static global::Core.Feelings.FeelingsDataSource.EExpressionMode ReadExpressionMode(global::Core.Feelings.FeelingsDataSource.Feeling self) => global::Core.Feelings.FeelingsDataSource.Feeling.__f_m_expressionMode(self);

        [Restores("Core.Alerts.FloaterDef", "get_GenericEvent")]
        public static global::Core.GameEvents.EGenericEventTypes ReadGenericEvent(ref global::Core.Alerts.FloaterDef self) => global::Core.Alerts.FloaterDef.__f_m_genericEventType(ref self);

        [Restores("Core.NPC.NPCBodyModSO", "get_EventType")]
        public static global::Core.NPC.NPCBodyModSO.BodyModEventType ReadEventType(global::Core.NPC.NPCBodyModSO self) => self.@m_eventType;

        [Restores("Core.Seeds.GrowDefSO", "get_OnHarvested")]
        public static global::Core.Seeds.GrowDefSO.EHarvestBehaviour ReadOnHarvested(global::Core.Seeds.GrowDefSO self) => self.@m_onHarvested;

        [Restores("Core.Stats.StatType_Desire/Desire", "get_Mode")]
        public static global::Core.Stats.StatType_Desire.Desire.EMode ReadMode(ref global::Core.Stats.StatType_Desire.Desire self) => global::Core.Stats.StatType_Desire.Desire.__f_m_mode(ref self);

        [Restores("Core.Stats.StatMod/Runtime", "get_Value")]
        public static global::Core.Types.DecimalInt ReadValue(ref global::Core.Stats.StatMod.Runtime self) => global::Core.Stats.StatMod.Runtime.__f_m_value(ref self);

        [Restores("Core.Actors.Modules.ForageModule", "get_AmountPerForage")]
        public static global::Core.Types.IntRange ReadAmountPerForage(global::Core.Actors.Modules.ForageModule self) => global::Core.Actors.Modules.ForageModule.__f_m_amountPerForage(self);

        [Restores("Core.Options.ParamTypes.OptionParam_Int", "get_Range")]
        public static global::Core.Types.IntRange ReadRange(global::Core.Options.ParamTypes.OptionParam_Int self) => global::Core.Options.ParamTypes.OptionParam_Int.__f_m_range(self);

        [Restores("Core.Actors.ActorManager", "get_SerializationId")]
        public static global::Core.Utils.UID ReadSerializationId(global::Core.Actors.ActorManager self) => self.@m_serializationGUID;

        [Restores("Core.Actors.Types.VehicleActorType", "get_SOSourceId")]
        public static global::Core.Utils.UID ReadSOSourceId(global::Core.Actors.Types.VehicleActorType self) => self.@GUID;

        [Restores("Core.Bags.BagModule/BagSlot", "get_ID")]
        public static global::Core.Utils.UID ReadID(ref global::Core.Bags.BagModule.BagSlot self) => global::Core.Bags.BagModule.BagSlot.__f_m_id(ref self);

        [Restores("Core.Conditions.ConditionElement", "get_ID")]
        public static global::Core.Utils.UID ReadID(global::Core.Conditions.ConditionElement self) => global::Core.Conditions.ConditionElement.__f_m_id(self);

        [Restores("Core.GameLogic.Logic.Conditions.LogicConditionElement", "get_ID")]
        public static global::Core.Utils.UID ReadID(global::Core.GameLogic.Logic.Conditions.LogicConditionElement self) => global::Core.GameLogic.Logic.Conditions.LogicConditionElement.__f_m_id(self);

        [Restores("Core.GameLogic.Queries.LogicQueryElement", "get_ID")]
        public static global::Core.Utils.UID ReadID(global::Core.GameLogic.Queries.LogicQueryElement self) => global::Core.GameLogic.Queries.LogicQueryElement.__f_m_id(self);

        [Restores("Core.ImportExport.ExportCatalogueSO/ExportItem", "get_ID")]
        public static global::Core.Utils.UID ReadID(ref global::Core.ImportExport.ExportCatalogueSO.ExportItem self) => global::Core.ImportExport.ExportCatalogueSO.ExportItem.__f_m_id(ref self);

        [Restores("Core.ImportExport.ExportSlot", "get_ActiveExport")]
        public static global::Core.Utils.UID ReadActiveExport(global::Core.ImportExport.ExportSlot self) => global::Core.ImportExport.ExportSlot.__f_m_activeExport(self);

        [Restores("Core.ImportExport.ImportCatalogueSO/ImportItem", "get_ID")]
        public static global::Core.Utils.UID ReadID(global::Core.ImportExport.ImportCatalogueSO.ImportItem self) => global::Core.ImportExport.ImportCatalogueSO.ImportItem.__f_m_id(self);

        [Restores("Core.ImportExport.ImportExportSO/Instance", "get_CurrentImportSaleItem")]
        public static global::Core.Utils.UID ReadCurrentImportSaleItem(global::Core.ImportExport.ImportExportSO.Instance self) => global::Core.ImportExport.ImportExportSO.Instance.__f_m_currentImportSaleItem(self);

        [Restores("Core.Reactions.ReactionSO/Ref", "get_ID")]
        public static global::Core.Utils.UID ReadID(ref global::Core.Reactions.ReactionSO.Ref self) => global::Core.Reactions.ReactionSO.Ref.__f_m_id(ref self);

        [Restores("Core.Sim.SimManager", "get_SerializationId")]
        public static global::Core.Utils.UID ReadSerializationId(global::Core.Sim.SimManager self) => self.@m_serializationGUID;

        [Restores("Core.Spawning.NPCJoinRequestManager", "get_SerializationId")]
        public static global::Core.Utils.UID ReadSerializationId(global::Core.Spawning.NPCJoinRequestManager self) => self.@m_serializationID;

        [Restores("Core.Story.StoryElementBase", "get_ID")]
        public static global::Core.Utils.UID ReadID(global::Core.Story.StoryElementBase self) => global::Core.Story.StoryElementBase.__f_m_id(self);

        [Restores("Core.Story.StoryManager", "get_SerializationId")]
        public static global::Core.Utils.UID ReadSerializationId(global::Core.Story.StoryManager self) => self.@m_serializationID;

        [Restores("Core.Todo.TodoElementBase", "get_ID")]
        public static global::Core.Utils.UID ReadID(global::Core.Todo.TodoElementBase self) => global::Core.Todo.TodoElementBase.__f_m_id(self);

        [Restores("Core.Todo.TodoManager", "get_SerializationId")]
        public static global::Core.Utils.UID ReadSerializationId(global::Core.Todo.TodoManager self) => self.@m_serializationID;

        [Restores("Jailbreak.JailbreakElementCollection/JailbreakElement", "get_ID")]
        public static global::Core.Utils.UID ReadID(global::Jailbreak.JailbreakElementCollection.JailbreakElement self) => global::Jailbreak.JailbreakElementCollection.JailbreakElement.__f_m_id(self);

    }
}
