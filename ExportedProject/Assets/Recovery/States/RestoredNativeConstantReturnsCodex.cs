namespace GGT.Recovery.States
{
    public static class RestoredNativeConstantReturnsCodex
    {
        [Restores("Core.Actors.Types.VehicleActorType", "get_TypeAchievementCode")]
        public static global::Core.Achievements.AchievementStatUnlock.ECode GetTypeAchievementCode(global::Core.Actors.Types.VehicleActorType self) => global::Core.Achievements.AchievementStatUnlock.ECode.@DISCOVER_VEHICLE;

        [Restores("Core.Actors.ActorType", "get_SampleYPosition")]
        public static global::Core.Actors.ActorType.SampleYPositionType GetSampleYPosition(global::Core.Actors.ActorType self) => global::Core.Actors.ActorType.SampleYPositionType.@PIVOT;

        [Restores("Core.Actors.Treasure.TreasureProxyActorType", "get_SampleYPosition")]
        public static global::Core.Actors.ActorType.SampleYPositionType GetSampleYPosition(global::Core.Actors.Treasure.TreasureProxyActorType self) => global::Core.Actors.ActorType.SampleYPositionType.@PIVOT;

        [Restores("Core.Conditions.Logic.Condition_AutoForagerExhausted", "get_TargetAgent")]
        public static global::Core.Conditions.LogicConditionElement_Base.EAgentType GetTargetAgent(global::Core.Conditions.Logic.Condition_AutoForagerExhausted self) => global::Core.Conditions.LogicConditionElement_Base.EAgentType.@Owner;

        [Restores("Core.Conditions.Logic.Condition_CanForage", "get_TargetAgent")]
        public static global::Core.Conditions.LogicConditionElement_Base.EAgentType GetTargetAgent(global::Core.Conditions.Logic.Condition_CanForage self) => global::Core.Conditions.LogicConditionElement_Base.EAgentType.@Owner;

        [Restores("Core.Conditions.Logic.Condition_IsClean", "get_TargetAgent")]
        public static global::Core.Conditions.LogicConditionElement_Base.EAgentType GetTargetAgent(global::Core.Conditions.Logic.Condition_IsClean self) => global::Core.Conditions.LogicConditionElement_Base.EAgentType.@Owner;

        [Restores("Core.Conditions.Logic.Condition_IsInWorkZone", "get_TargetAgent")]
        public static global::Core.Conditions.LogicConditionElement_Base.EAgentType GetTargetAgent(global::Core.Conditions.Logic.Condition_IsInWorkZone self) => global::Core.Conditions.LogicConditionElement_Base.EAgentType.@Owner;

        [Restores("Core.Conditions.Logic.Condition_IsWet", "get_TargetAgent")]
        public static global::Core.Conditions.LogicConditionElement_Base.EAgentType GetTargetAgent(global::Core.Conditions.Logic.Condition_IsWet self) => global::Core.Conditions.LogicConditionElement_Base.EAgentType.@Owner;

        [Restores("Core.Conditions.Logic.Condition_OwnerHasActiveScheduleGoal", "get_TargetAgent")]
        public static global::Core.Conditions.LogicConditionElement_Base.EAgentType GetTargetAgent(global::Core.Conditions.Logic.Condition_OwnerHasActiveScheduleGoal self) => global::Core.Conditions.LogicConditionElement_Base.EAgentType.@Owner;

        [Restores("Core.Conditions.Logic.Condition_OwnerHasPendingRecipeOrder", "get_TargetAgent")]
        public static global::Core.Conditions.LogicConditionElement_Base.EAgentType GetTargetAgent(global::Core.Conditions.Logic.Condition_OwnerHasPendingRecipeOrder self) => global::Core.Conditions.LogicConditionElement_Base.EAgentType.@Owner;

        [Restores("Core.Conditions.Logic.Condition_OwnerHasSchedule", "get_TargetAgent")]
        public static global::Core.Conditions.LogicConditionElement_Base.EAgentType GetTargetAgent(global::Core.Conditions.Logic.Condition_OwnerHasSchedule self) => global::Core.Conditions.LogicConditionElement_Base.EAgentType.@Owner;

        [Restores("Core.Conditions.Logic.Condition_OwnerStatCapReached", "get_TargetAgent")]
        public static global::Core.Conditions.LogicConditionElement_Base.EAgentType GetTargetAgent(global::Core.Conditions.Logic.Condition_OwnerStatCapReached self) => global::Core.Conditions.LogicConditionElement_Base.EAgentType.@Owner;

        [Restores("Core.Conditions.Logic.Condition_OwnerStatIsEmpty", "get_TargetAgent")]
        public static global::Core.Conditions.LogicConditionElement_Base.EAgentType GetTargetAgent(global::Core.Conditions.Logic.Condition_OwnerStatIsEmpty self) => global::Core.Conditions.LogicConditionElement_Base.EAgentType.@Owner;

        [Restores("Core.Conditions.Logic.Condition_OwnerStatThreshold", "get_TargetAgent")]
        public static global::Core.Conditions.LogicConditionElement_Base.EAgentType GetTargetAgent(global::Core.Conditions.Logic.Condition_OwnerStatThreshold self) => global::Core.Conditions.LogicConditionElement_Base.EAgentType.@Owner;

        [Restores("Core.GameEvents.Collections.GameEventCollection_ActorAction", "get_NetworkEvent")]
        public static global::Core.GameEvents.GameEventManager.ENetworkEvent GetNetworkEvent(global::Core.GameEvents.Collections.GameEventCollection_ActorAction self) => global::Core.GameEvents.GameEventManager.ENetworkEvent.@ActorAction;

        [Restores("Core.GameEvents.Collections.GameEventCollection_SOAction", "get_NetworkEvent")]
        public static global::Core.GameEvents.GameEventManager.ENetworkEvent GetNetworkEvent(global::Core.GameEvents.Collections.GameEventCollection_SOAction self) => global::Core.GameEvents.GameEventManager.ENetworkEvent.@SOAction;

        [Restores("Core.GameEvents.Collections.GameEventCollection_Tally", "get_NetworkEvent")]
        public static global::Core.GameEvents.GameEventManager.ENetworkEvent GetNetworkEvent(global::Core.GameEvents.Collections.GameEventCollection_Tally self) => global::Core.GameEvents.GameEventManager.ENetworkEvent.@Tally;

        [Restores("Core.GameEvents.Collections.GameEventCollection_Trigger", "get_NetworkEvent")]
        public static global::Core.GameEvents.GameEventManager.ENetworkEvent GetNetworkEvent(global::Core.GameEvents.Collections.GameEventCollection_Trigger self) => global::Core.GameEvents.GameEventManager.ENetworkEvent.@Trigger;

        [Restores("Core.GameEvents.Collections.GameEventCollection_UID", "get_NetworkEvent")]
        public static global::Core.GameEvents.GameEventManager.ENetworkEvent GetNetworkEvent(global::Core.GameEvents.Collections.GameEventCollection_UID self) => global::Core.GameEvents.GameEventManager.ENetworkEvent.@UID;

        [Restores("Core.Options.UI.UIV_OptionsPanel", "GetGameMenuSelectionMode")]
        public static global::Core.UI.GameMenu.UIV_GameMenu.EMode GetGameMenuSelectionMode(global::Core.Options.UI.UIV_OptionsPanel self) => global::Core.UI.GameMenu.UIV_GameMenu.EMode.@Toggle;

        [Restores("Core.Commands.CMD_ActionStageRequest", "get_NetworkMessageType")]
        public static global::NetworkMessage.MessageType GetNetworkMessageType(global::Core.Commands.CMD_ActionStageRequest self) => global::NetworkMessage.MessageType.@ACTION_STAGE;

        [Restores("Core.Commands.CMD_AddToStorage", "get_NetworkMessageType")]
        public static global::NetworkMessage.MessageType GetNetworkMessageType(global::Core.Commands.CMD_AddToStorage self) => global::NetworkMessage.MessageType.@STORAGE_ADDITEM;

        [Restores("Core.Commands.CMD_Build_Blockers", "get_NetworkMessageType")]
        public static global::NetworkMessage.MessageType GetNetworkMessageType(global::Core.Commands.CMD_Build_Blockers self) => global::NetworkMessage.MessageType.@BUILD_BLOCKER;

        [Restores("Core.Commands.CMD_Build_Colour", "get_NetworkMessageType")]
        public static global::NetworkMessage.MessageType GetNetworkMessageType(global::Core.Commands.CMD_Build_Colour self) => global::NetworkMessage.MessageType.@BUILD_COLOUR;

        [Restores("Core.Commands.CMD_Build_Delete", "get_NetworkMessageType")]
        public static global::NetworkMessage.MessageType GetNetworkMessageType(global::Core.Commands.CMD_Build_Delete self) => global::NetworkMessage.MessageType.@BUILD_DELETE;

        [Restores("Core.Commands.CMD_Build_EditZone", "get_NetworkMessageType")]
        public static global::NetworkMessage.MessageType GetNetworkMessageType(global::Core.Commands.CMD_Build_EditZone self) => global::NetworkMessage.MessageType.@BUILD_EDITZONE;

        [Restores("Core.Commands.CMD_Build_Move", "get_NetworkMessageType")]
        public static global::NetworkMessage.MessageType GetNetworkMessageType(global::Core.Commands.CMD_Build_Move self) => global::NetworkMessage.MessageType.@BUILD_MOVE;

        [Restores("Core.Commands.CMD_Build_Place", "get_NetworkMessageType")]
        public static global::NetworkMessage.MessageType GetNetworkMessageType(global::Core.Commands.CMD_Build_Place self) => global::NetworkMessage.MessageType.@BUILD_PLACE;

        [Restores("Core.Commands.CMD_Build_PlaceDockable", "get_NetworkMessageType")]
        public static global::NetworkMessage.MessageType GetNetworkMessageType(global::Core.Commands.CMD_Build_PlaceDockable self) => global::NetworkMessage.MessageType.@BUILD_PLACE_DOCKABLE;

        [Restores("Core.Commands.CMD_Build_SetVariation", "get_NetworkMessageType")]
        public static global::NetworkMessage.MessageType GetNetworkMessageType(global::Core.Commands.CMD_Build_SetVariation self) => global::NetworkMessage.MessageType.@BUILD_CYCLEVARIATION;

        [Restores("Core.Commands.CMD_Build_Terrain", "get_NetworkMessageType")]
        public static global::NetworkMessage.MessageType GetNetworkMessageType(global::Core.Commands.CMD_Build_Terrain self) => global::NetworkMessage.MessageType.@BUILD_TERRAIN;

        [Restores("Core.Commands.CMD_Build_Wallpaper", "get_NetworkMessageType")]
        public static global::NetworkMessage.MessageType GetNetworkMessageType(global::Core.Commands.CMD_Build_Wallpaper self) => global::NetworkMessage.MessageType.@BUILD_WALLPAPER;

        [Restores("Core.Commands.CMD_DetachDriver", "get_NetworkMessageType")]
        public static global::NetworkMessage.MessageType GetNetworkMessageType(global::Core.Commands.CMD_DetachDriver self) => global::NetworkMessage.MessageType.@DETACH_DRIVER;

        [Restores("Core.Commands.CMD_Dialogue_Begin", "get_NetworkMessageType")]
        public static global::NetworkMessage.MessageType GetNetworkMessageType(global::Core.Commands.CMD_Dialogue_Begin self) => global::NetworkMessage.MessageType.@DIALOGUE_BEGIN;

        [Restores("Core.Commands.CMD_Dialogue_End", "get_NetworkMessageType")]
        public static global::NetworkMessage.MessageType GetNetworkMessageType(global::Core.Commands.CMD_Dialogue_End self) => global::NetworkMessage.MessageType.@DIALOGUE_END;

        [Restores("Core.Commands.CMD_DisposeActors", "get_NetworkMessageType")]
        public static global::NetworkMessage.MessageType GetNetworkMessageType(global::Core.Commands.CMD_DisposeActors self) => global::NetworkMessage.MessageType.@DISPOSE_ACTORS;

        [Restores("Core.Commands.CMD_DropItem", "get_NetworkMessageType")]
        public static global::NetworkMessage.MessageType GetNetworkMessageType(global::Core.Commands.CMD_DropItem self) => global::NetworkMessage.MessageType.@STORAGE_DROPITEM;

        [Restores("Core.Commands.CMD_DropOrDockTool", "get_NetworkMessageType")]
        public static global::NetworkMessage.MessageType GetNetworkMessageType(global::Core.Commands.CMD_DropOrDockTool self) => global::NetworkMessage.MessageType.@DROP_OR_DOCK_TOOL;

        [Restores("Core.Commands.CMD_EquipManagedItem_Fitout", "get_MsgType")]
        public static global::NetworkMessage.MessageType GetMsgType(global::Core.Commands.CMD_EquipManagedItem_Fitout self) => global::NetworkMessage.MessageType.@MANAGE_EQUIP_FITOUT;

        [Restores("Core.Commands.CMD_EquipManagedItem_Item", "get_MsgType")]
        public static global::NetworkMessage.MessageType GetMsgType(global::Core.Commands.CMD_EquipManagedItem_Item self) => global::NetworkMessage.MessageType.@MANAGE_EQUIP_ITEM;

        [Restores("Core.Commands.CMD_EquipManagedItem_Owner", "get_MsgType")]
        public static global::NetworkMessage.MessageType GetMsgType(global::Core.Commands.CMD_EquipManagedItem_Owner self) => global::NetworkMessage.MessageType.@MANAGE_EQUIP_OWNER;

        [Restores("Core.Commands.CMD_EquipManagedItem_Planter", "get_MsgType")]
        public static global::NetworkMessage.MessageType GetMsgType(global::Core.Commands.CMD_EquipManagedItem_Planter self) => global::NetworkMessage.MessageType.@MANAGE_EQUIP_PLANTER;

        [Restores("Core.Commands.CMD_EquipManagedItem_Recipe", "get_MsgType")]
        public static global::NetworkMessage.MessageType GetMsgType(global::Core.Commands.CMD_EquipManagedItem_Recipe self) => global::NetworkMessage.MessageType.@MANAGE_EQUIP_RECIPE;

        [Restores("Core.Commands.CMD_EquipManagedItem_Treasure", "get_MsgType")]
        public static global::NetworkMessage.MessageType GetMsgType(global::Core.Commands.CMD_EquipManagedItem_Treasure self) => global::NetworkMessage.MessageType.@MANAGE_EQUIP_TREASURE;

        [Restores("Core.Commands.CMD_EquipManagedItem_UserIcon", "get_MsgType")]
        public static global::NetworkMessage.MessageType GetMsgType(global::Core.Commands.CMD_EquipManagedItem_UserIcon self) => global::NetworkMessage.MessageType.@MANAGE_EQUIP_USERICON;

        [Restores("Core.Commands.CMD_Import_Purchase", "get_NetworkMessageType")]
        public static global::NetworkMessage.MessageType GetNetworkMessageType(global::Core.Commands.CMD_Import_Purchase self) => global::NetworkMessage.MessageType.@IMPORT_PURCHASE;

        [Restores("Core.Commands.CMD_Import_TrySpawnDrone", "get_NetworkMessageType")]
        public static global::NetworkMessage.MessageType GetNetworkMessageType(global::Core.Commands.CMD_Import_TrySpawnDrone self) => global::NetworkMessage.MessageType.@IMPORT_TRYSPAWNDRONE;

        [Restores("Core.Commands.CMD_JoinRequest", "get_NetworkMessageType")]
        public static global::NetworkMessage.MessageType GetNetworkMessageType(global::Core.Commands.CMD_JoinRequest self) => global::NetworkMessage.MessageType.@NPC_REQUEST;

        [Restores("Core.Commands.CMD_LookAt", "get_NetworkMessageType")]
        public static global::NetworkMessage.MessageType GetNetworkMessageType(global::Core.Commands.CMD_LookAt self) => global::NetworkMessage.MessageType.@LOOK_AT;

        [Restores("Core.Commands.CMD_Manage_CourierPriority", "get_NetworkMessageType")]
        public static global::NetworkMessage.MessageType GetNetworkMessageType(global::Core.Commands.CMD_Manage_CourierPriority self) => global::NetworkMessage.MessageType.@MANAGE_COURIER_PRIORITY;

        [Restores("Core.Commands.CMD_Manage_SetManagedOutput", "get_NetworkMessageType")]
        public static global::NetworkMessage.MessageType GetNetworkMessageType(global::Core.Commands.CMD_Manage_SetManagedOutput self) => global::NetworkMessage.MessageType.@MANAGE_MANAGED_OUTPUT;

        [Restores("Core.Commands.CMD_Recipe_Begin", "get_NetworkMessageType")]
        public static global::NetworkMessage.MessageType GetNetworkMessageType(global::Core.Commands.CMD_Recipe_Begin self) => global::NetworkMessage.MessageType.@RECIPE_BEGIN;

        [Restores("Core.Commands.CMD_Recipe_Progress", "get_NetworkMessageType")]
        public static global::NetworkMessage.MessageType GetNetworkMessageType(global::Core.Commands.CMD_Recipe_Progress self) => global::NetworkMessage.MessageType.@RECIPE_PROGRESS;

        [Restores("Core.Commands.CMD_Recipe_Suspend", "get_NetworkMessageType")]
        public static global::NetworkMessage.MessageType GetNetworkMessageType(global::Core.Commands.CMD_Recipe_Suspend self) => global::NetworkMessage.MessageType.@RECIPE_SUSPEND;

        [Restores("Core.Commands.CMD_ResearchTree_UnlockPackage", "get_NetworkMessageType")]
        public static global::NetworkMessage.MessageType GetNetworkMessageType(global::Core.Commands.CMD_ResearchTree_UnlockPackage self) => global::NetworkMessage.MessageType.@RESEARCH_TREE_UNLOCK_REQUEST;

        [Restores("Core.Commands.CMD_SetAchievementStat", "get_NetworkMessageType")]
        public static global::NetworkMessage.MessageType GetNetworkMessageType(global::Core.Commands.CMD_SetAchievementStat self) => global::NetworkMessage.MessageType.@ACHIEVEMENT_CLIENT_INFORM_SET;

        [Restores("Core.Commands.CMD_SetCustomName", "get_NetworkMessageType")]
        public static global::NetworkMessage.MessageType GetNetworkMessageType(global::Core.Commands.CMD_SetCustomName self) => global::NetworkMessage.MessageType.@SET_CUSTOM_NAME;

        [Restores("Core.Commands.CMD_SetStagePerformerData", "get_NetworkMessageType")]
        public static global::NetworkMessage.MessageType GetNetworkMessageType(global::Core.Commands.CMD_SetStagePerformerData self) => global::NetworkMessage.MessageType.@ACTION_STAGE_SET_PERFORMER_DATA;

        [Restores("Core.Commands.CMD_SetTodoVisibleState", "get_NetworkMessageType")]
        public static global::NetworkMessage.MessageType GetNetworkMessageType(global::Core.Commands.CMD_SetTodoVisibleState self) => global::NetworkMessage.MessageType.@SET_TODO_VISIBLE_STATE;

        [Restores("Core.Commands.CMD_Storage_DropInvalidStorage", "get_NetworkMessageType")]
        public static global::NetworkMessage.MessageType GetNetworkMessageType(global::Core.Commands.CMD_Storage_DropInvalidStorage self) => global::NetworkMessage.MessageType.@STORAGE_DUMPINVALID;

        [Restores("Core.Commands.CMD_Storage_HoldItem", "get_NetworkMessageType")]
        public static global::NetworkMessage.MessageType GetNetworkMessageType(global::Core.Commands.CMD_Storage_HoldItem self) => global::NetworkMessage.MessageType.@STORAGE_HOLD;

        [Restores("Core.Commands.CMD_Storage_ToggleLock", "get_NetworkMessageType")]
        public static global::NetworkMessage.MessageType GetNetworkMessageType(global::Core.Commands.CMD_Storage_ToggleLock self) => global::NetworkMessage.MessageType.@STORAGE_LOCK;

        [Restores("Core.Commands.CMD_TechMode_Rebuy", "get_NetworkMessageType")]
        public static global::NetworkMessage.MessageType GetNetworkMessageType(global::Core.Commands.CMD_TechMode_Rebuy self) => global::NetworkMessage.MessageType.@TECH_TREE_REBUY_REQUEST;

        [Restores("Core.Commands.CMD_TechTree_UnlockPackage", "get_NetworkMessageType")]
        public static global::NetworkMessage.MessageType GetNetworkMessageType(global::Core.Commands.CMD_TechTree_UnlockPackage self) => global::NetworkMessage.MessageType.@TECH_TREE_UNLOCK_REQUEST;

        [Restores("Core.Commands.CMD_TransferStorage", "get_NetworkMessageType")]
        public static global::NetworkMessage.MessageType GetNetworkMessageType(global::Core.Commands.CMD_TransferStorage self) => global::NetworkMessage.MessageType.@STORAGE_TRANSFERITEM;

        [Restores("Core.Commands.CMD_Trigger_Logic", "get_NetworkMessageType")]
        public static global::NetworkMessage.MessageType GetNetworkMessageType(global::Core.Commands.CMD_Trigger_Logic self) => global::NetworkMessage.MessageType.@TRIGGER_LOGIC;

        [Restores("Core.Commands.CMD_Unstuck", "get_NetworkMessageType")]
        public static global::NetworkMessage.MessageType GetNetworkMessageType(global::Core.Commands.CMD_Unstuck self) => global::NetworkMessage.MessageType.@UNSTUCK;

        [Restores("Core.Commands.CMD_WidgetData_Add", "get_NetworkMessageType")]
        public static global::NetworkMessage.MessageType GetNetworkMessageType(global::Core.Commands.CMD_WidgetData_Add self) => global::NetworkMessage.MessageType.@WIDGET_ADD;

        [Restores("Core.Commands.CMD_WidgetData_Remove", "get_NetworkMessageType")]
        public static global::NetworkMessage.MessageType GetNetworkMessageType(global::Core.Commands.CMD_WidgetData_Remove self) => global::NetworkMessage.MessageType.@WIDGET_REMOVE;

        [Restores("Core.Networking.Messages.CMD_AnimRequest", "get_NetworkMessageType")]
        public static global::NetworkMessage.MessageType GetNetworkMessageType(global::Core.Networking.Messages.CMD_AnimRequest self) => global::NetworkMessage.MessageType.@ANIM_EVENT_REQUEST;

        [Restores("Core.Stock.CMD_PurchaseStockItem", "get_NetworkMessageType")]
        public static global::NetworkMessage.MessageType GetNetworkMessageType(global::Core.Stock.CMD_PurchaseStockItem self) => global::NetworkMessage.MessageType.@TRADER_PURCHASE;

        [Restores("Core.UI.Menus.Feedback.CMD_RequestSaveUpload", "get_NetworkMessageType")]
        public static global::NetworkMessage.MessageType GetNetworkMessageType(global::Core.UI.Menus.Feedback.CMD_RequestSaveUpload self) => global::NetworkMessage.MessageType.@FEEDBACK_REQUEST_SAVE;

        [Restores("Core.UI.WorldSpace.Modules.ActorDrone/CMD_CreateDrone_Request", "get_NetworkMessageType")]
        public static global::NetworkMessage.MessageType GetNetworkMessageType(global::Core.UI.WorldSpace.Modules.ActorDrone.CMD_CreateDrone_Request self) => global::NetworkMessage.MessageType.@DRONE_CREATE;

        [Restores("Core.UI.WorldSpace.Modules.ActorDrone/CMD_DismissDrone", "get_NetworkMessageType")]
        public static global::NetworkMessage.MessageType GetNetworkMessageType(global::Core.UI.WorldSpace.Modules.ActorDrone.CMD_DismissDrone self) => global::NetworkMessage.MessageType.@DRONE_DISMISS;

        [Restores("Core.UI.WorldSpace.Modules.ActorDrone/CMD_SetDronePosition", "get_NetworkMessageType")]
        public static global::NetworkMessage.MessageType GetNetworkMessageType(global::Core.UI.WorldSpace.Modules.ActorDrone.CMD_SetDronePosition self) => global::NetworkMessage.MessageType.@DRONE_POS;

        [Restores("Core.Actors.Actions.ActionPriorityValueCollection", "get_IsUnique")]
        public static bool GetIsUnique(global::Core.Actors.Actions.ActionPriorityValueCollection self) => true;

        [Restores("Core.Actors.Actions.Positions.Collections.TriggerAngleCollection", "get_IsUnique")]
        public static bool GetIsUnique(global::Core.Actors.Actions.Positions.Collections.TriggerAngleCollection self) => true;

        [Restores("Core.Actors.Actions.Positions.Collections.TriggerDistanceCollection", "get_IsUnique")]
        public static bool GetIsUnique(global::Core.Actors.Actions.Positions.Collections.TriggerDistanceCollection self) => true;

        [Restores("Core.Actors.ActorType", "get_CanBoot")]
        public static bool GetCanBoot(global::Core.Actors.ActorType self) => true;

        [Restores("Core.Actors.ActorType", "get_SampleY")]
        public static bool GetSampleY(global::Core.Actors.ActorType self) => true;

        [Restores("Core.Actors.Components.LimboComponent", "IsValidComponent")]
        public static bool IsValidComponent(ref global::Core.Actors.Components.LimboComponent self) => true;

        [Restores("Core.Actors.DestroyedActorPool", "get_UsePool")]
        public static bool GetUsePool(global::Core.Actors.DestroyedActorPool self) => true;

        [Restores("Core.Actors.IActorComponent", "IsValidComponent")]
        public static bool IsValidComponent(global::Core.Actors.IActorComponent self) => true;

        [Restores("Core.Actors.Modules.FitoutModule/Component", "get_CanManage")]
        public static bool GetCanManage(ref global::Core.Actors.Modules.FitoutModule.Component self) => true;

        [Restores("Core.Actors.Modules.FluxOp_ItemAppear", "get_IsRootTransformOperation")]
        public static bool GetIsRootTransformOperation(global::Core.Actors.Modules.FluxOp_ItemAppear self) => true;

        [Restores("Core.Actors.Modules.FluxOp_ItemLaunch", "get_IsRootTransformOperation")]
        public static bool GetIsRootTransformOperation(global::Core.Actors.Modules.FluxOp_ItemLaunch self) => true;

        [Restores("Core.Actors.Modules.FluxOp_TreasureLaunch", "get_IsRootTransformOperation")]
        public static bool GetIsRootTransformOperation(global::Core.Actors.Modules.FluxOp_TreasureLaunch self) => true;

        [Restores("Core.Actors.Modules.FluxOperations.FluxOp_Collectable", "get_IsRootTransformOperation")]
        public static bool GetIsRootTransformOperation(global::Core.Actors.Modules.FluxOperations.FluxOp_Collectable self) => true;

        [Restores("Core.Actors.Modules.FluxOperations.FluxOp_Jump", "get_IsRootTransformOperation")]
        public static bool GetIsRootTransformOperation(global::Core.Actors.Modules.FluxOperations.FluxOp_Jump self) => true;

        [Restores("Core.Actors.Modules.FluxOperations.FluxOp_MultiPointJump", "get_IsRootTransformOperation")]
        public static bool GetIsRootTransformOperation(global::Core.Actors.Modules.FluxOperations.FluxOp_MultiPointJump self) => true;

        [Restores("Core.Actors.Modules.FluxOperations.FluxOp_Throw", "get_IsRootTransformOperation")]
        public static bool GetIsRootTransformOperation(global::Core.Actors.Modules.FluxOperations.FluxOp_Throw self) => true;

        [Restores("Core.Actors.Modules.OwnerModule/Component", "get_CanManage")]
        public static bool GetCanManage(ref global::Core.Actors.Modules.OwnerModule.Component self) => true;

        [Restores("Core.Actors.Modules.PlanterModule/Component", "get_CanChangeAfterSet")]
        public static bool GetCanChangeAfterSet(ref global::Core.Actors.Modules.PlanterModule.Component self) => true;

        [Restores("Core.Actors.Treasure.TreasureDisplayModule/Component", "get_CanChangeAfterSet")]
        public static bool GetCanChangeAfterSet(ref global::Core.Actors.Treasure.TreasureDisplayModule.Component self) => true;

        [Restores("Core.Actors.Treasure.TreasureDisplayModule/Component", "get_CanManage")]
        public static bool GetCanManage(ref global::Core.Actors.Treasure.TreasureDisplayModule.Component self) => true;

        [Restores("Core.Actors.Treasure.TreasureProxyActorType", "get_SampleY")]
        public static bool GetSampleY(global::Core.Actors.Treasure.TreasureProxyActorType self) => true;

        [Restores("Core.Actors.Types.BubbleMoundActorType", "get_DirtyCells")]
        public static bool GetDirtyCells(global::Core.Actors.Types.BubbleMoundActorType self) => true;

        [Restores("Core.Actors.Types.ConstructionActorType", "get_DirtyCells")]
        public static bool GetDirtyCells(global::Core.Actors.Types.ConstructionActorType self) => true;

        [Restores("Core.Actors.Types.ConstructionActorType", "get_IsFootprintRotatable")]
        public static bool GetIsFootprintRotatable(global::Core.Actors.Types.ConstructionActorType self) => true;

        [Restores("Core.Actors.Types.GarageActorType", "get_IsFootprintRotatable")]
        public static bool GetIsFootprintRotatable(global::Core.Actors.Types.GarageActorType self) => true;

        [Restores("Core.Actors.Types.ModuleActorType", "get_IsFootprintRotatable")]
        public static bool GetIsFootprintRotatable(global::Core.Actors.Types.ModuleActorType self) => true;

        [Restores("Core.Commands.CMD_Build_Blockers", "ValidateInternal")]
        public static bool ValidateInternal(global::Core.Commands.CMD_Build_Blockers self) => true;

        [Restores("Core.Commands.CMD_DetachDriver", "ValidateInternal")]
        public static bool ValidateInternal(global::Core.Commands.CMD_DetachDriver self) => true;

        [Restores("Core.Commands.CMD_DisposeActors", "ValidateInternal")]
        public static bool ValidateInternal(global::Core.Commands.CMD_DisposeActors self) => true;

        [Restores("Core.Commands.CMD_DropOrDockTool", "ValidateInternal")]
        public static bool ValidateInternal(global::Core.Commands.CMD_DropOrDockTool self) => true;

        [Restores("Core.Commands.CMD_Import_TrySpawnDrone", "ValidateInternal")]
        public static bool ValidateInternal(global::Core.Commands.CMD_Import_TrySpawnDrone self) => true;

        [Restores("Core.Commands.CMD_SetAchievementStat", "ValidateInternal")]
        public static bool ValidateInternal(global::Core.Commands.CMD_SetAchievementStat self) => true;

        [Restores("Core.Commands.CMD_SetCustomName", "ValidateInternal")]
        public static bool ValidateInternal(global::Core.Commands.CMD_SetCustomName self) => true;

        [Restores("Core.Commands.CMD_SetStagePerformerData", "ValidateInternal")]
        public static bool ValidateInternal(global::Core.Commands.CMD_SetStagePerformerData self) => true;

        [Restores("Core.Commands.CMD_Storage_DropInvalidStorage", "ValidateInternal")]
        public static bool ValidateInternal(global::Core.Commands.CMD_Storage_DropInvalidStorage self) => true;

        [Restores("Core.Commands.CMD_Storage_HoldItem", "ValidateInternal")]
        public static bool ValidateInternal(global::Core.Commands.CMD_Storage_HoldItem self) => true;

        [Restores("Core.Commands.CMD_Unstuck", "ValidateInternal")]
        public static bool ValidateInternal(global::Core.Commands.CMD_Unstuck self) => true;

        [Restores("Core.Feelings.FeelingsDataSource", "get_IsUnique")]
        public static bool GetIsUnique(global::Core.Feelings.FeelingsDataSource self) => true;

        [Restores("Core.ImportExport.ImportExportModule", "get_CreateActor")]
        public static bool GetCreateActor(global::Core.ImportExport.ImportExportModule self) => true;

        [Restores("Core.Networking.Messages.CMD_AnimRequest", "ValidateInternal")]
        public static bool ValidateInternal(global::Core.Networking.Messages.CMD_AnimRequest self) => true;

        [Restores("Core.Networking.Messages.IntMessage", "Validate")]
        public static bool Validate(global::Core.Networking.Messages.IntMessage self) => true;

        [Restores("Core.Networking.Messages.NetworkMessage_AnimEvent_Bind", "Validate")]
        public static bool Validate(global::Core.Networking.Messages.NetworkMessage_AnimEvent_Bind self) => true;

        [Restores("Core.Networking.Messages.NetworkMessage_AnimEvent_BindAtTime", "Validate")]
        public static bool Validate(global::Core.Networking.Messages.NetworkMessage_AnimEvent_BindAtTime self) => true;

        [Restores("Core.Networking.Messages.NetworkMessage_AnimEvent_ClearAll", "Validate")]
        public static bool Validate(global::Core.Networking.Messages.NetworkMessage_AnimEvent_ClearAll self) => true;

        [Restores("Core.Networking.Messages.NetworkMessage_AnimEvent_EndAction", "Validate")]
        public static bool Validate(global::Core.Networking.Messages.NetworkMessage_AnimEvent_EndAction self) => true;

        [Restores("Core.Networking.Messages.NetworkMessage_BeginSyncActorUpdate", "Validate")]
        public static bool Validate(global::Core.Networking.Messages.NetworkMessage_BeginSyncActorUpdate self) => true;

        [Restores("Core.Networking.Messages.NetworkMessage_CreatePlayer", "Validate")]
        public static bool Validate(global::Core.Networking.Messages.NetworkMessage_CreatePlayer self) => true;

        [Restores("Core.Networking.Messages.NetworkMessage_Empty", "Validate")]
        public static bool Validate(global::Core.Networking.Messages.NetworkMessage_Empty self) => true;

        [Restores("Core.Networking.Messages.NetworkMessage_Flux", "Validate")]
        public static bool Validate(global::Core.Networking.Messages.NetworkMessage_Flux self) => true;

        [Restores("Core.Networking.Messages.NetworkMessage_InputAction", "Validate")]
        public static bool Validate(global::Core.Networking.Messages.NetworkMessage_InputAction self) => true;

        [Restores("Core.Networking.Messages.NetworkMessage_InputMovement", "Validate")]
        public static bool Validate(global::Core.Networking.Messages.NetworkMessage_InputMovement self) => true;

        [Restores("Core.Networking.Messages.NetworkMessage_InputTool", "Validate")]
        public static bool Validate(global::Core.Networking.Messages.NetworkMessage_InputTool self) => true;

        [Restores("Core.Networking.Messages.NetworkMessage_LeaderboardUpdate", "Validate")]
        public static bool Validate(global::Core.Networking.Messages.NetworkMessage_LeaderboardUpdate self) => true;

        [Restores("Core.Networking.Messages.NetworkMessage_MaintenanceState", "Validate")]
        public static bool Validate(global::Core.Networking.Messages.NetworkMessage_MaintenanceState self) => true;

        [Restores("Core.Networking.Messages.NetworkMessage_NewActor", "Validate")]
        public static bool Validate(global::Core.Networking.Messages.NetworkMessage_NewActor self) => true;

        [Restores("Core.Networking.Messages.NetworkMessage_NewComp", "Validate")]
        public static bool Validate(global::Core.Networking.Messages.NetworkMessage_NewComp self) => true;

        [Restores("Core.Networking.Messages.NetworkMessage_OpenMenu", "Validate")]
        public static bool Validate(global::Core.Networking.Messages.NetworkMessage_OpenMenu self) => true;

        [Restores("Core.Networking.Messages.NetworkMessage_SetPlayerInputAction", "Validate")]
        public static bool Validate(global::Core.Networking.Messages.NetworkMessage_SetPlayerInputAction self) => true;

        [Restores("Core.Networking.Messages.NetworkMessage_SpawnPFX", "Validate")]
        public static bool Validate(global::Core.Networking.Messages.NetworkMessage_SpawnPFX self) => true;

        [Restores("Core.Networking.Messages.NetworkMessage_UpdateComp", "Validate")]
        public static bool Validate(global::Core.Networking.Messages.NetworkMessage_UpdateComp self) => true;

        [Restores("Core.Networking.Messages.NetworkMessage_VehicleHit", "Validate")]
        public static bool Validate(global::Core.Networking.Messages.NetworkMessage_VehicleHit self) => true;

        [Restores("Core.Networking.Messages.NetworkMessage_VehicleHitComplete_ClientAck", "Validate")]
        public static bool Validate(global::Core.Networking.Messages.NetworkMessage_VehicleHitComplete_ClientAck self) => true;

        [Restores("Core.Networking.Messages.NetworkMessage_VehicleHitComplete_ServerAck", "Validate")]
        public static bool Validate(global::Core.Networking.Messages.NetworkMessage_VehicleHitComplete_ServerAck self) => true;

        [Restores("Core.Networking.Messages.NetworkMessage_Vehicle_Attach", "Validate")]
        public static bool Validate(global::Core.Networking.Messages.NetworkMessage_Vehicle_Attach self) => true;

        [Restores("Core.Networking.Messages.NetworkMessage_Vehicle_DetachDriverRequest", "Validate")]
        public static bool Validate(global::Core.Networking.Messages.NetworkMessage_Vehicle_DetachDriverRequest self) => true;

        [Restores("Core.Networking.Messages.PlayerSourceIntMessage", "Validate")]
        public static bool Validate(global::Core.Networking.Messages.PlayerSourceIntMessage self) => true;

        [Restores("Core.Networking.SteamRelayConnection", "get_SupportsNoPacketReceivedTimeout")]
        public static bool GetSupportsNoPacketReceivedTimeout(global::Core.Networking.SteamRelayConnection self) => true;

        [Restores("Core.Seeds.GrowPhasesSource", "get_IsUnique")]
        public static bool GetIsUnique(global::Core.Seeds.GrowPhasesSource self) => true;

        [Restores("Core.Sim.SimThreadSafeVars", "get_IsPlaying")]
        public static bool GetIsPlaying() => true;

        [Restores("Core.Stats.StatValueCollection", "get_IsUnique")]
        public static bool GetIsUnique(global::Core.Stats.StatValueCollection self) => true;

        [Restores("Core.Stats.StatWeightValueCollection", "get_IsUnique")]
        public static bool GetIsUnique(global::Core.Stats.StatWeightValueCollection self) => true;

        [Restores("Core.Story.GameFlagCollection", "get_IsUnique")]
        public static bool GetIsUnique(global::Core.Story.GameFlagCollection self) => true;

        [Restores("Core.Todo.Elements.TodoElement_Stub/Runtime", "get_IsComplete")]
        public static bool GetIsComplete(global::Core.Todo.Elements.TodoElement_Stub.Runtime self) => true;

        [Restores("Core.UI.Inventory.Modes.InventoryMode_Generic_Zones/Item", "get_IsSeen")]
        public static bool GetIsSeen(global::Core.UI.Inventory.Modes.InventoryMode_Generic_Zones.Item self) => true;

        [Restores("Core.UI.Menus.ActorDisposal.UIMenu_ActorDisposal", "get_AddCancelAction")]
        public static bool GetAddCancelAction(global::Core.UI.Menus.ActorDisposal.UIMenu_ActorDisposal self) => true;

        [Restores("Core.UI.Menus.Floater.UIV_UIFloater_ItemDiscovered", "ShouldSetToPending")]
        public static bool ShouldSetToPending(global::Core.UI.Menus.Floater.UIV_UIFloater_ItemDiscovered self) => true;

        [Restores("Core.UI.Menus.Phone.AppMenus.TownInfo.UIV_ItemStatWidget", "get_ControlVisibilityFromCanvas")]
        public static bool GetControlVisibilityFromCanvas(global::Core.UI.Menus.Phone.AppMenus.TownInfo.UIV_ItemStatWidget self) => true;

        [Restores("Core.UI.Menus.Phone.AppMenus.TownInfo.UIV_TownInfoItem", "get_ControlVisibilityFromCanvas")]
        public static bool GetControlVisibilityFromCanvas(global::Core.UI.Menus.Phone.AppMenus.TownInfo.UIV_TownInfoItem self) => true;

        [Restores("Core.UI.Menus.RPS.NetworkMessage_RPSBegin", "Validate")]
        public static bool Validate(global::Core.UI.Menus.RPS.NetworkMessage_RPSBegin self) => true;

        [Restores("Core.UI.Menus.StockItems.UIMenu_StockItems", "get_AddCancelAction")]
        public static bool GetAddCancelAction(global::Core.UI.Menus.StockItems.UIMenu_StockItems self) => true;

        [Restores("Core.UI.Menus.TownSelect.UIV_TownSelectItem", "get_CanRename")]
        public static bool GetCanRename(global::Core.UI.Menus.TownSelect.UIV_TownSelectItem self) => true;

        [Restores("Core.UI.Menus.TownSelect.UIV_TownSelectItem_Vertical", "get_CanRename")]
        public static bool GetCanRename(global::Core.UI.Menus.TownSelect.UIV_TownSelectItem_Vertical self) => true;

        [Restores("Core.UI.WorldSpace.Modules.ActorDrone/CMD_DismissDrone", "ValidateInternal")]
        public static bool ValidateInternal(global::Core.UI.WorldSpace.Modules.ActorDrone.CMD_DismissDrone self) => true;

        [Restores("Core.UI.WorldSpace.Modules.ActorDrone/CMD_SetDronePosition", "get_OnePerTick")]
        public static bool GetOnePerTick(global::Core.UI.WorldSpace.Modules.ActorDrone.CMD_SetDronePosition self) => true;

        [Restores("Core.UI.WorldSpace.Validation.PlacementValidation_ActorMove", "get_ShowZoneContainer")]
        public static bool GetShowZoneContainer(global::Core.UI.WorldSpace.Validation.PlacementValidation_ActorMove self) => true;

        [Restores("Core.UI.WorldSpace.Validation.PlacementValidation_ActorMove", "get_UpdateZoneCells")]
        public static bool GetUpdateZoneCells(global::Core.UI.WorldSpace.Validation.PlacementValidation_ActorMove self) => true;

        [Restores("Core.UserIcons.UserIconModule/Component", "get_CanChangeAfterSet")]
        public static bool GetCanChangeAfterSet(ref global::Core.UserIcons.UserIconModule.Component self) => true;

        [Restores("Jailbreak.JailbreakOperation/Bespoke_QuickCoop", "CanTrigger")]
        public static bool CanTrigger(global::Jailbreak.JailbreakOperation.Bespoke_QuickCoop self) => true;

        [Restores("Jailbreak.JailbreakOperation/Bespoke_ResetJailbreak", "CanTrigger")]
        public static bool CanTrigger(global::Jailbreak.JailbreakOperation.Bespoke_ResetJailbreak self) => true;

        [Restores("Jailbreak.JailbreakOperation/SpawnCollectable", "CanTrigger")]
        public static bool CanTrigger(global::Jailbreak.JailbreakOperation.SpawnCollectable self) => true;

        [Restores("NetworkMessage_Disconnect", "Validate")]
        public static bool Validate(global::NetworkMessage_Disconnect self) => true;

        [Restores("NetworkMessage_TeleportToInterpSnapshot", "Validate")]
        public static bool Validate(global::NetworkMessage_TeleportToInterpSnapshot self) => true;

        [Restores("NetworkMessage_Terrain", "Validate")]
        public static bool Validate(global::NetworkMessage_Terrain self) => true;

        [Restores("Core.Actors.Actions.ActionDef", "get_UIDValidatorCount")]
        public static int GetUIDValidatorCount(global::Core.Actors.Actions.ActionDef self) => 1;

        [Restores("Core.Actors.ActorManager", "get_m_startingActorId")]
        public static int GetM_startingActorId(global::Core.Actors.ActorManager self) => 6;

        [Restores("Core.Actors.Modules.FitoutModule/Component", "get_NumManagedSlots")]
        public static int GetNumManagedSlots(ref global::Core.Actors.Modules.FitoutModule.Component self) => 1;

        [Restores("Core.Actors.Modules.OwnerModule/Component/DisplayItem", "get_Quantity")]
        public static int GetQuantity(ref global::Core.Actors.Modules.OwnerModule.Component.DisplayItem self) => -1;

        [Restores("Core.Actors.Modules.PlanterModule/Component", "get_NumManagedSlots")]
        public static int GetNumManagedSlots(ref global::Core.Actors.Modules.PlanterModule.Component self) => 1;

        [Restores("Core.Actors.Treasure.TreasureDisplayModule/Component/DisplayItem", "get_Quantity")]
        public static int GetQuantity(ref global::Core.Actors.Treasure.TreasureDisplayModule.Component.DisplayItem self) => -1;

        [Restores("Core.Calendar.Agenda.AgendaSO", "get_UIDValidatorCount")]
        public static int GetUIDValidatorCount(global::Core.Calendar.Agenda.AgendaSO self) => 2;

        [Restores("Core.GameLogic.GlobalVars_Logic", "get_UIDValidatorCount")]
        public static int GetUIDValidatorCount(global::Core.GameLogic.GlobalVars_Logic self) => 1;

        [Restores("Core.GameLogic.StandaloneActionSO", "get_UIDValidatorCount")]
        public static int GetUIDValidatorCount(global::Core.GameLogic.StandaloneActionSO self) => 1;

        [Restores("Core.NPC.NPCDefSO", "get_UIDValidatorCount")]
        public static int GetUIDValidatorCount(global::Core.NPC.NPCDefSO self) => 1;

        [Restores("Core.NPC.Traits.Trait_Reaction", "get_UIDValidatorCount")]
        public static int GetUIDValidatorCount(global::Core.NPC.Traits.Trait_Reaction self) => 1;

        [Restores("Core.TechTree.Package.PackageContents_Dockable", "get_SortOrder")]
        public static int GetSortOrder(global::Core.TechTree.Package.PackageContents_Dockable self) => 999;

        [Restores("Core.TechTree.Package.PackageContents_Recipe", "get_SortOrder")]
        public static int GetSortOrder(global::Core.TechTree.Package.PackageContents_Recipe self) => 70;

        [Restores("Core.Debugging.UI.Window.DebugProperty_Float", "get_fallbackInterval")]
        public static float GetFallbackInterval(global::Core.Debugging.UI.Window.DebugProperty_Float self) => 0.1f;

        [Restores("Core.Debugging.UI.Window.DebugProperty_Int", "get_fallbackInterval")]
        public static float GetFallbackInterval(global::Core.Debugging.UI.Window.DebugProperty_Int self) => 1f;

    }
}
