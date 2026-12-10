namespace GGT.Recovery.States
{
    public static class RestoredNativeParameterConstantsCodex
    {
        [Restores("Core.Actors.Actions.ActionArchetype_SelfOnTarget", "ShowSelfActionOnTarget")]
        public static bool ShowSelfActionOnTarget(global::Core.Actors.Actions.ActionArchetype_SelfOnTarget self, int @a_target, int @a_agent) => true;

        [Restores("Core.Alerts.AlertTypes.AlertEvent", "CheckConditions")]
        public static bool CheckConditions(global::Core.Alerts.AlertTypes.AlertEvent self, int @a_target) => true;

        [Restores("Core.Alerts.AlertTypes.AlertEvent", "IsHighPriority")]
        public static bool IsHighPriority(global::Core.Alerts.AlertTypes.AlertEvent self, int @a_target) => true;

        [Restores("Core.Calendar.Agenda.AgendaEventSO", "CanBegin")]
        public static bool CanBegin(global::Core.Calendar.Agenda.AgendaEventSO self, global::Core.Calendar.CalendarTime @a_time, global::Core.Calendar.CalendarData @a_data) => true;

        [Restores("Core.Calendar.Agenda.AgendaEventSO", "HasEndedInternal")]
        public static bool HasEndedInternal(global::Core.Calendar.Agenda.AgendaEventSO self, global::Core.Calendar.Agenda.AgendaItem @a_event) => true;

        [Restores("Core.Calendar.Agenda.AgendaEventSO", "OnBeginEventInternal")]
        public static bool OnBeginEventInternal(global::Core.Calendar.Agenda.AgendaEventSO self, int @a_logicId) => true;

        [Restores("Core.Cinematics.CinematicEvent_ForceIdle", "Tick")]
        public static bool Tick(global::Core.Cinematics.CinematicEvent_ForceIdle self, float @a_deltaTime) => true;

        [Restores("Core.Cinematics.CinematicEvent_PositionActor", "Tick")]
        public static bool Tick(global::Core.Cinematics.CinematicEvent_PositionActor self, float @a_deltaTime) => true;

        [Restores("Core.Cinematics.Events.CE_SetActorLookAt/Instance", "TickInternal")]
        public static bool TickInternal(global::Core.Cinematics.Events.CE_SetActorLookAt.Instance self, float @a_deltaTime) => true;

        [Restores("Core.Emotes.PlayerPingEmote", "CanPerform")]
        public static bool CanPerform(global::Core.Emotes.PlayerPingEmote self, int @a_agent) => true;

        [Restores("Core.Spawning.Request_None", "CanMeetRequest")]
        public static bool CanMeetRequest(global::Core.Spawning.Request_None self, int @a_playerId, int @a_ownerId, global::Core.Calendar.CalendarTime @a_time) => true;

        [Restores("Core.Story.Elements.Conditions.StoryElement_Condition_BuildProp", "Apply")]
        public static bool Apply(global::Core.Story.Elements.Conditions.StoryElement_Condition_BuildProp self, global::Core.Story.StoryExecutor @a_executor) => true;

        [Restores("Core.Story.Elements.Get.StoryElement_Get_ChildWithComponent", "Apply")]
        public static bool Apply(global::Core.Story.Elements.Get.StoryElement_Get_ChildWithComponent self, global::Core.Story.StoryExecutor @a_executor) => true;

        [Restores("Core.Story.Elements.Get.StoryElement_Get_GetActorWithTag", "Apply")]
        public static bool Apply(global::Core.Story.Elements.Get.StoryElement_Get_GetActorWithTag self, global::Core.Story.StoryExecutor @a_executor) => true;

        [Restores("Core.Story.Elements.Triggers.StoryElement_Trigger_InjectSpawnable/SpawnParams", "IsValid")]
        public static bool IsValid(global::Core.Story.Elements.Triggers.StoryElement_Trigger_InjectSpawnable.SpawnParams self, global::Core.Calendar.Agenda.Events.AgendaEvent_Spawn @a_spawnEvent, global::Core.Calendar.CalendarTime @a_time) => true;

        [Restores("Core.UI.Inventory.Modes.ActionInventoryMode", "MeetsPlacementRequirements")]
        public static bool MeetsPlacementRequirements(global::Core.UI.Inventory.Modes.ActionInventoryMode self, int @a_index) => true;

        [Restores("Core.UI.Inventory.Modes.InventoryMode", "CanSubmit")]
        public static bool CanSubmit(global::Core.UI.Inventory.Modes.InventoryMode self, int @a_index) => true;

        [Restores("Core.UI.Inventory.Modes.InventoryMode", "IsSeen")]
        public static bool IsSeen(global::Core.UI.Inventory.Modes.InventoryMode self, int @a_index) => true;

        [Restores("Core.UI.Inventory.Modes.InventoryMode_Blockers", "IsInRange")]
        public static bool IsInRange(global::Core.UI.Inventory.Modes.InventoryMode_Blockers self, int @a_index) => true;

        [Restores("Core.UI.Inventory.Modes.InventoryMode_Generic_Dockables", "CanAdd")]
        public static bool CanAdd(global::Core.UI.Inventory.Modes.InventoryMode_Generic_Dockables self, global::Core.Actors.Dockable.DockableActorType @a_data) => true;

        [Restores("Core.UI.Inventory.Modes.InventoryMode_Paint", "MeetsPlacementRequirements")]
        public static bool MeetsPlacementRequirements(global::Core.UI.Inventory.Modes.InventoryMode_Paint self, int @a_index) => true;

        [Restores("Core.UserIcons.UserIconModule/Component", "IsSlotManaged")]
        public static bool IsSlotManaged(ref global::Core.UserIcons.UserIconModule.Component self, int @a_guid) => true;

        [Restores("Core.Alerts.AlertDef", "GetQuantity")]
        public static int GetQuantity(ref global::Core.Alerts.AlertDef self, int @a_targetItem) => -1;

        [Restores("Core.GameLogic.GlobalVars_Logic", "UIDSourceCount")]
        public static int UIDSourceCount(global::Core.GameLogic.GlobalVars_Logic self, int @a_validatorIndex) => 41;

        [Restores("Core.GameLogic.StandaloneActionSO", "UIDSourceCount")]
        public static int UIDSourceCount(global::Core.GameLogic.StandaloneActionSO self, int @a_validatorIndex) => 2;

        [Restores("Core.UI.Inventory.Modes.ActionInventoryMode", "GetQuantity")]
        public static int GetQuantity(global::Core.UI.Inventory.Modes.ActionInventoryMode self, int @a_index) => -1;

        [Restores("Core.UI.Inventory.Modes.InventoryMode_Blockers", "GetQuantity")]
        public static int GetQuantity(global::Core.UI.Inventory.Modes.InventoryMode_Blockers self, int @a_index) => -1;

        [Restores("Core.UI.Inventory.Modes.InventoryMode_Paint", "GetQuantity")]
        public static int GetQuantity(global::Core.UI.Inventory.Modes.InventoryMode_Paint self, int @a_index) => -1;

    }
}
