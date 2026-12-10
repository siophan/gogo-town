namespace GGT.Recovery.States
{
    public static class RestoredIndirectFieldQueriesCodex
    {
        [Restores("Core.Actors.Modules.GrowModule/Component", "get_GetAudioDeath")]
        public static global::Core.Audio.SoundData ReadGetAudioDeath(ref global::Core.Actors.Modules.GrowModule.Component self) => global::Core.Actors.Modules.GrowModule.__f_m_deathSFX(self.@Source);

        [Restores("Core.Actors.Modules.GrowModule/Component", "get_GetAudioFullHarvest")]
        public static global::Core.Audio.SoundData ReadGetAudioFullHarvest(ref global::Core.Actors.Modules.GrowModule.Component self) => global::Core.Actors.Modules.GrowModule.__f_m_fullHarvestSFX(self.@Source);

        [Restores("Core.Actors.Modules.GrowModule/Component", "get_GetAudioGrowPhase")]
        public static global::Core.Audio.SoundData ReadGetAudioGrowPhase(ref global::Core.Actors.Modules.GrowModule.Component self) => global::Core.Actors.Modules.GrowModule.__f_m_growPhaseSFX(self.@Source);

        [Restores("Core.Actors.Modules.GrowModule/Component", "get_GetAudioPlantSeed")]
        public static global::Core.Audio.SoundData ReadGetAudioPlantSeed(ref global::Core.Actors.Modules.GrowModule.Component self) => global::Core.Actors.Modules.GrowModule.__f_m_plantSeedSFX(self.@Source);

        [Restores("Core.Actors.Modules.Interaction.StorageModule/Component", "get_VisualMatchTag")]
        public static global::Core.Common.Tag ReadVisualMatchTag(ref global::Core.Actors.Modules.Interaction.StorageModule.Component self) => global::Core.Actors.Modules.Interaction.StorageModule.__f_m_optionalVisualTagMatch(self.@Source);

        [Restores("Core.Actors.Modules.ForageModule/Component", "get_Produce")]
        public static global::Core.Produce.ProduceBase ReadProduce(ref global::Core.Actors.Modules.ForageModule.Component self) => global::Core.Actors.Modules.ForageModule.__f_m_forageProduce(self.@Source);

        [Restores("Core.UI.Menus.Phone.AppMenus.Coop.UIV_CoopTile/FilledState_Local", "get_Parent")]
        public static global::Core.UI.UIMenuController ReadParent(global::Core.UI.Menus.Phone.AppMenus.Coop.UIV_CoopTile.FilledState_Local self) => self.@m_parent.@m_parent;

        [Restores("Core.Actors.Modules.ForageModule/Component", "get_ReplenishAll")]
        public static global::System.Boolean ReadReplenishAll(ref global::Core.Actors.Modules.ForageModule.Component self) => global::Core.Actors.Modules.ForageModule.__f_m_replenishAll(self.@Source);

        [Restores("Core.Actors.Modules.PlanterModule/Component", "get_CanManage")]
        public static global::System.Boolean ReadCanManage(ref global::Core.Actors.Modules.PlanterModule.Component self) => global::Core.Actors.Modules.PlanterModule.__f_m_canCustomise(self.@Source);

        [Restores("Core.Actors.Modules.ToolModule/Component", "UsesFluxOnDrop")]
        public static global::System.Boolean UsesFluxOnDrop(ref global::Core.Actors.Modules.ToolModule.Component self) => global::Core.Actors.Modules.ToolModule.__f_m_UsesFluxOnDrop(self.@Source);

        [Restores("Core.Actors.Modules.ToolModule/Component", "get_UsesFluxOnDock")]
        public static global::System.Boolean ReadUsesFluxOnDock(ref global::Core.Actors.Modules.ToolModule.Component self) => global::Core.Actors.Modules.ToolModule.__f_m_UsesFluxOnDock(self.@Source);

        [Restores("Core.ImportExport.ImportExportItem_ActorType", "get_IsHidden")]
        public static global::System.Boolean ReadIsHidden(global::Core.ImportExport.ImportExportItem_ActorType self) => self.@Actor.@m_isHiddenContent;

        [Restores("Core.TechTree.Package.PackageContents_Slots", "get_IsHidden")]
        public static global::System.Boolean ReadIsHidden(global::Core.TechTree.Package.PackageContents_Slots self) => self.@Prop.@m_isHiddenContent;

        [Restores("Core.UI.Menus.Manage.UIV_ManageItem", "get_IsLocked")]
        public static global::System.Boolean ReadIsLocked(global::Core.UI.Menus.Manage.UIV_ManageItem self) => global::Core.Actors.ManageGroup.__bf_IsLocked(self.@m_group);

        [Restores("Core.Actors.Modules.PipeTechModule/Component", "GetMaxPoints")]
        public static global::System.Int32 GetMaxPoints(ref global::Core.Actors.Modules.PipeTechModule.Component self) => global::Core.Actors.Modules.PipeTechModule.__f_m_maxSimPoints(global::Core.Actors.Modules.PipeTechModule.Component.__f_m_parentModule(ref self));

        [Restores("Core.UI.Inventory.UIV_Inventory", "get_Index")]
        public static global::System.Int32 ReadIndex(global::Core.UI.Inventory.UIV_Inventory self) => global::Core.UI.Visuals.Carousel.UIV_CarouselMenu.__bf_Index(self.@m_carousel);

        [Restores("Core.UI.Menus.ResolvePlayers.UIV_PlayerResolver", "get_ActorId")]
        public static global::System.Int32 ReadActorId(global::Core.UI.Menus.ResolvePlayers.UIV_PlayerResolver self) => global::Core.Actors.Actor.__f_m_id(self.@m_actor);

        [Restores("Core.Actors.Modules.GrowModule/Component", "get_GetDeathParticlePrefab")]
        public static global::UnityEngine.GameObject ReadGetDeathParticlePrefab(ref global::Core.Actors.Modules.GrowModule.Component self) => global::Core.Actors.Modules.GrowModule.__f_m_deathParticlePrefab(self.@Source);

        [Restores("Core.Actors.Modules.GrowModule/Component", "get_GetFullHarvestParticlePrefab")]
        public static global::UnityEngine.GameObject ReadGetFullHarvestParticlePrefab(ref global::Core.Actors.Modules.GrowModule.Component self) => global::Core.Actors.Modules.GrowModule.__f_m_fullHarvestParticlePrefab(self.@Source);

        [Restores("Core.Actors.Modules.GrowModule/Component", "get_GetGrowthPhaseParticlePrefab")]
        public static global::UnityEngine.GameObject ReadGetGrowthPhaseParticlePrefab(ref global::Core.Actors.Modules.GrowModule.Component self) => global::Core.Actors.Modules.GrowModule.__f_m_growthPhaseParticlePrefab(self.@Source);

        [Restores("Core.Actors.Modules.GrowModule/Component", "get_GetProduceParticlePrefab")]
        public static global::UnityEngine.GameObject ReadGetProduceParticlePrefab(ref global::Core.Actors.Modules.GrowModule.Component self) => global::Core.Actors.Modules.GrowModule.__f_m_produceParticlePrefab(self.@Source);

        [Restores("Core.Actors.Modules.GrowModule/Component", "get_GetSeedParticlePrefab")]
        public static global::UnityEngine.GameObject ReadGetSeedParticlePrefab(ref global::Core.Actors.Modules.GrowModule.Component self) => global::Core.Actors.Modules.GrowModule.__f_m_seedParticlePrefab(self.@Source);

        [Restores("DWC_Input/CameraActions", "get_Look")]
        public static global::UnityEngine.InputSystem.InputAction ReadLook(ref global::DWC_Input.CameraActions self) => global::DWC_Input.__f_m_Camera_Look(global::DWC_Input.CameraActions.__f_m_Wrapper(ref self));

        [Restores("DWC_Input/CameraActions", "get_Reset")]
        public static global::UnityEngine.InputSystem.InputAction ReadReset(ref global::DWC_Input.CameraActions self) => global::DWC_Input.__f_m_Camera_Reset(global::DWC_Input.CameraActions.__f_m_Wrapper(ref self));

        [Restores("DWC_Input/CameraActions", "get_Zoom")]
        public static global::UnityEngine.InputSystem.InputAction ReadZoom(ref global::DWC_Input.CameraActions self) => global::DWC_Input.__f_m_Camera_Zoom(global::DWC_Input.CameraActions.__f_m_Wrapper(ref self));

        [Restores("DWC_Input/ChatActions", "get_Close")]
        public static global::UnityEngine.InputSystem.InputAction ReadClose(ref global::DWC_Input.ChatActions self) => global::DWC_Input.__f_m_Chat_Close(global::DWC_Input.ChatActions.__f_m_Wrapper(ref self));

        [Restores("DWC_Input/ChatActions", "get_Open_Chat")]
        public static global::UnityEngine.InputSystem.InputAction ReadOpen_Chat(ref global::DWC_Input.ChatActions self) => global::DWC_Input.__f_m_Chat_Open_Chat(global::DWC_Input.ChatActions.__f_m_Wrapper(ref self));

        [Restores("DWC_Input/ChatActions", "get_Open_Emote")]
        public static global::UnityEngine.InputSystem.InputAction ReadOpen_Emote(ref global::DWC_Input.ChatActions self) => global::DWC_Input.__f_m_Chat_Open_Emote(global::DWC_Input.ChatActions.__f_m_Wrapper(ref self));

        [Restores("DWC_Input/ChatActions", "get_Wheel")]
        public static global::UnityEngine.InputSystem.InputAction ReadWheel(ref global::DWC_Input.ChatActions self) => global::DWC_Input.__f_m_Chat_Wheel(global::DWC_Input.ChatActions.__f_m_Wrapper(ref self));

        [Restores("DWC_Input/CommonActions", "get_DropItem")]
        public static global::UnityEngine.InputSystem.InputAction ReadDropItem(ref global::DWC_Input.CommonActions self) => global::DWC_Input.__f_m_Common_DropItem(global::DWC_Input.CommonActions.__f_m_Wrapper(ref self));

        [Restores("DWC_Input/CommonActions", "get_Move")]
        public static global::UnityEngine.InputSystem.InputAction ReadMove(ref global::DWC_Input.CommonActions self) => global::DWC_Input.__f_m_Common_Move(global::DWC_Input.CommonActions.__f_m_Wrapper(ref self));

        [Restores("DWC_Input/CommonActions", "get_PickUpItem")]
        public static global::UnityEngine.InputSystem.InputAction ReadPickUpItem(ref global::DWC_Input.CommonActions self) => global::DWC_Input.__f_m_Common_PickUpItem(global::DWC_Input.CommonActions.__f_m_Wrapper(ref self));

        [Restores("DWC_Input/CommonActions", "get_StorageMenu")]
        public static global::UnityEngine.InputSystem.InputAction ReadStorageMenu(ref global::DWC_Input.CommonActions self) => global::DWC_Input.__f_m_Common_StorageMenu(global::DWC_Input.CommonActions.__f_m_Wrapper(ref self));

        [Restores("DWC_Input/CommonActions", "get_TogglePhone")]
        public static global::UnityEngine.InputSystem.InputAction ReadTogglePhone(ref global::DWC_Input.CommonActions self) => global::DWC_Input.__f_m_Common_TogglePhone(global::DWC_Input.CommonActions.__f_m_Wrapper(ref self));

        [Restores("DWC_Input/GameActions", "get_TakeScreenshot")]
        public static global::UnityEngine.InputSystem.InputAction ReadTakeScreenshot(ref global::DWC_Input.GameActions self) => global::DWC_Input.__f_m_Game_TakeScreenshot(global::DWC_Input.GameActions.__f_m_Wrapper(ref self));

        [Restores("DWC_Input/GameActions", "get_TogglePause")]
        public static global::UnityEngine.InputSystem.InputAction ReadTogglePause(ref global::DWC_Input.GameActions self) => global::DWC_Input.__f_m_Game_TogglePause(global::DWC_Input.GameActions.__f_m_Wrapper(ref self));

        [Restores("DWC_Input/HeldItemsActions", "get_HeldItem_Consume")]
        public static global::UnityEngine.InputSystem.InputAction ReadHeldItem_Consume(ref global::DWC_Input.HeldItemsActions self) => global::DWC_Input.__f_m_HeldItems_HeldItem_Consume(global::DWC_Input.HeldItemsActions.__f_m_Wrapper(ref self));

        [Restores("DWC_Input/HeldItemsActions", "get_HeldItem_Hold")]
        public static global::UnityEngine.InputSystem.InputAction ReadHeldItem_Hold(ref global::DWC_Input.HeldItemsActions self) => global::DWC_Input.__f_m_HeldItems_HeldItem_Hold(global::DWC_Input.HeldItemsActions.__f_m_Wrapper(ref self));

        [Restores("DWC_Input/HeldItemsActions", "get_HeldItem_Store")]
        public static global::UnityEngine.InputSystem.InputAction ReadHeldItem_Store(ref global::DWC_Input.HeldItemsActions self) => global::DWC_Input.__f_m_HeldItems_HeldItem_Store(global::DWC_Input.HeldItemsActions.__f_m_Wrapper(ref self));

        [Restores("DWC_Input/HeldItemsActions", "get_HeldItem_Throw")]
        public static global::UnityEngine.InputSystem.InputAction ReadHeldItem_Throw(ref global::DWC_Input.HeldItemsActions self) => global::DWC_Input.__f_m_HeldItems_HeldItem_Throw(global::DWC_Input.HeldItemsActions.__f_m_Wrapper(ref self));

        [Restores("DWC_Input/PlayerActions", "get_ActionStage_Begin")]
        public static global::UnityEngine.InputSystem.InputAction ReadActionStage_Begin(ref global::DWC_Input.PlayerActions self) => global::DWC_Input.__f_m_Player_ActionStage_Begin(global::DWC_Input.PlayerActions.__f_m_Wrapper(ref self));

        [Restores("DWC_Input/PlayerActions", "get_Emote_Begin")]
        public static global::UnityEngine.InputSystem.InputAction ReadEmote_Begin(ref global::DWC_Input.PlayerActions self) => global::DWC_Input.__f_m_Player_Emote_Begin(global::DWC_Input.PlayerActions.__f_m_Wrapper(ref self));

        [Restores("DWC_Input/PlayerActions", "get_Emote_Cancel")]
        public static global::UnityEngine.InputSystem.InputAction ReadEmote_Cancel(ref global::DWC_Input.PlayerActions self) => global::DWC_Input.__f_m_Player_Emote_Cancel(global::DWC_Input.PlayerActions.__f_m_Wrapper(ref self));

        [Restores("DWC_Input/PlayerActions", "get_Interact_1UNUSED")]
        public static global::UnityEngine.InputSystem.InputAction ReadInteract_1UNUSED(ref global::DWC_Input.PlayerActions self) => global::DWC_Input.__f_m_Player_Interact_1UNUSED(global::DWC_Input.PlayerActions.__f_m_Wrapper(ref self));

        [Restores("DWC_Input/PlayerActions", "get_Interact_2")]
        public static global::UnityEngine.InputSystem.InputAction ReadInteract_2(ref global::DWC_Input.PlayerActions self) => global::DWC_Input.__f_m_Player_Interact_2(global::DWC_Input.PlayerActions.__f_m_Wrapper(ref self));

        [Restores("DWC_Input/PlayerActions", "get_Interact_3")]
        public static global::UnityEngine.InputSystem.InputAction ReadInteract_3(ref global::DWC_Input.PlayerActions self) => global::DWC_Input.__f_m_Player_Interact_3(global::DWC_Input.PlayerActions.__f_m_Wrapper(ref self));

        [Restores("DWC_Input/PlayerActions", "get_Interact_4")]
        public static global::UnityEngine.InputSystem.InputAction ReadInteract_4(ref global::DWC_Input.PlayerActions self) => global::DWC_Input.__f_m_Player_Interact_4(global::DWC_Input.PlayerActions.__f_m_Wrapper(ref self));

        [Restores("DWC_Input/PlayerActions", "get_OpenMap")]
        public static global::UnityEngine.InputSystem.InputAction ReadOpenMap(ref global::DWC_Input.PlayerActions self) => global::DWC_Input.__f_m_Player_OpenMap(global::DWC_Input.PlayerActions.__f_m_Wrapper(ref self));

        [Restores("DWC_Input/PlayerActions", "get_RadioSkip")]
        public static global::UnityEngine.InputSystem.InputAction ReadRadioSkip(ref global::DWC_Input.PlayerActions self) => global::DWC_Input.__f_m_Player_RadioSkip(global::DWC_Input.PlayerActions.__f_m_Wrapper(ref self));

        [Restores("DWC_Input/PlayerActions", "get_ToggleInventory")]
        public static global::UnityEngine.InputSystem.InputAction ReadToggleInventory(ref global::DWC_Input.PlayerActions self) => global::DWC_Input.__f_m_Player_ToggleInventory(global::DWC_Input.PlayerActions.__f_m_Wrapper(ref self));

        [Restores("DWC_Input/PlayerActions", "get_WithdrawPPT")]
        public static global::UnityEngine.InputSystem.InputAction ReadWithdrawPPT(ref global::DWC_Input.PlayerActions self) => global::DWC_Input.__f_m_Player_WithdrawPPT(global::DWC_Input.PlayerActions.__f_m_Wrapper(ref self));

        [Restores("DWC_Input/PlayerActions", "get_WithdrawPPV")]
        public static global::UnityEngine.InputSystem.InputAction ReadWithdrawPPV(ref global::DWC_Input.PlayerActions self) => global::DWC_Input.__f_m_Player_WithdrawPPV(global::DWC_Input.PlayerActions.__f_m_Wrapper(ref self));

        [Restores("DWC_Input/PlayerVehicleActions", "get_Action")]
        public static global::UnityEngine.InputSystem.InputAction ReadAction(ref global::DWC_Input.PlayerVehicleActions self) => global::DWC_Input.__f_m_PlayerVehicle_Action(global::DWC_Input.PlayerVehicleActions.__f_m_Wrapper(ref self));

        [Restores("DWC_Input/PlayerVehicleActions", "get_Brake")]
        public static global::UnityEngine.InputSystem.InputAction ReadBrake(ref global::DWC_Input.PlayerVehicleActions self) => global::DWC_Input.__f_m_PlayerVehicle_Brake(global::DWC_Input.PlayerVehicleActions.__f_m_Wrapper(ref self));

        [Restores("DWC_Input/PlayerVehicleActions", "get_DockVehicle")]
        public static global::UnityEngine.InputSystem.InputAction ReadDockVehicle(ref global::DWC_Input.PlayerVehicleActions self) => global::DWC_Input.__f_m_PlayerVehicle_DockVehicle(global::DWC_Input.PlayerVehicleActions.__f_m_Wrapper(ref self));

        [Restores("DWC_Input/PlayerVehicleActions", "get_Drift")]
        public static global::UnityEngine.InputSystem.InputAction ReadDrift(ref global::DWC_Input.PlayerVehicleActions self) => global::DWC_Input.__f_m_PlayerVehicle_Drift(global::DWC_Input.PlayerVehicleActions.__f_m_Wrapper(ref self));

        [Restores("DWC_Input/PlayerVehicleActions", "get_Horn")]
        public static global::UnityEngine.InputSystem.InputAction ReadHorn(ref global::DWC_Input.PlayerVehicleActions self) => global::DWC_Input.__f_m_PlayerVehicle_Horn(global::DWC_Input.PlayerVehicleActions.__f_m_Wrapper(ref self));

        [Restores("DWC_Input/PlayerVehicleActions", "get_Interact_2")]
        public static global::UnityEngine.InputSystem.InputAction ReadInteract_2(ref global::DWC_Input.PlayerVehicleActions self) => global::DWC_Input.__f_m_PlayerVehicle_Interact_2(global::DWC_Input.PlayerVehicleActions.__f_m_Wrapper(ref self));

        [Restores("DWC_Input/PlayerVehicleActions", "get_StorePPV")]
        public static global::UnityEngine.InputSystem.InputAction ReadStorePPV(ref global::DWC_Input.PlayerVehicleActions self) => global::DWC_Input.__f_m_PlayerVehicle_StorePPV(global::DWC_Input.PlayerVehicleActions.__f_m_Wrapper(ref self));

        [Restores("DWC_Input/ToolActions", "get_Interact_1")]
        public static global::UnityEngine.InputSystem.InputAction ReadInteract_1(ref global::DWC_Input.ToolActions self) => global::DWC_Input.__f_m_Tool_Interact_1(global::DWC_Input.ToolActions.__f_m_Wrapper(ref self));

        [Restores("DWC_Input/ToolActions", "get_Interact_Cancel")]
        public static global::UnityEngine.InputSystem.InputAction ReadInteract_Cancel(ref global::DWC_Input.ToolActions self) => global::DWC_Input.__f_m_Tool_Interact_Cancel(global::DWC_Input.ToolActions.__f_m_Wrapper(ref self));

        [Restores("DWC_Input/ToolActions", "get_Interact_Drop")]
        public static global::UnityEngine.InputSystem.InputAction ReadInteract_Drop(ref global::DWC_Input.ToolActions self) => global::DWC_Input.__f_m_Tool_Interact_Drop(global::DWC_Input.ToolActions.__f_m_Wrapper(ref self));

        [Restores("DWC_Input/ToolActions", "get_Interact_Use")]
        public static global::UnityEngine.InputSystem.InputAction ReadInteract_Use(ref global::DWC_Input.ToolActions self) => global::DWC_Input.__f_m_Tool_Interact_Use(global::DWC_Input.ToolActions.__f_m_Wrapper(ref self));

        [Restores("DWC_Input/ToolActions", "get_StorePPT")]
        public static global::UnityEngine.InputSystem.InputAction ReadStorePPT(ref global::DWC_Input.ToolActions self) => global::DWC_Input.__f_m_Tool_StorePPT(global::DWC_Input.ToolActions.__f_m_Wrapper(ref self));

        [Restores("DWC_Input/UIActions", "get_AltSubmit")]
        public static global::UnityEngine.InputSystem.InputAction ReadAltSubmit(ref global::DWC_Input.UIActions self) => global::DWC_Input.__f_m_UI_AltSubmit(global::DWC_Input.UIActions.__f_m_Wrapper(ref self));

        [Restores("DWC_Input/UIActions", "get_Cancel")]
        public static global::UnityEngine.InputSystem.InputAction ReadCancel(ref global::DWC_Input.UIActions self) => global::DWC_Input.__f_m_UI_Cancel(global::DWC_Input.UIActions.__f_m_Wrapper(ref self));

        [Restores("DWC_Input/UIActions", "get_Click")]
        public static global::UnityEngine.InputSystem.InputAction ReadClick(ref global::DWC_Input.UIActions self) => global::DWC_Input.__f_m_UI_Click(global::DWC_Input.UIActions.__f_m_Wrapper(ref self));

        [Restores("DWC_Input/UIActions", "get_ControllerScroll")]
        public static global::UnityEngine.InputSystem.InputAction ReadControllerScroll(ref global::DWC_Input.UIActions self) => global::DWC_Input.__f_m_UI_ControllerScroll(global::DWC_Input.UIActions.__f_m_Wrapper(ref self));

        [Restores("DWC_Input/UIActions", "get_ControllerScrollL")]
        public static global::UnityEngine.InputSystem.InputAction ReadControllerScrollL(ref global::DWC_Input.UIActions self) => global::DWC_Input.__f_m_UI_ControllerScrollL(global::DWC_Input.UIActions.__f_m_Wrapper(ref self));

        [Restores("DWC_Input/UIActions", "get_Delete")]
        public static global::UnityEngine.InputSystem.InputAction ReadDelete(ref global::DWC_Input.UIActions self) => global::DWC_Input.__f_m_UI_Delete(global::DWC_Input.UIActions.__f_m_Wrapper(ref self));

        [Restores("DWC_Input/UIActions", "get_LeftSubTab")]
        public static global::UnityEngine.InputSystem.InputAction ReadLeftSubTab(ref global::DWC_Input.UIActions self) => global::DWC_Input.__f_m_UI_LeftSubTab(global::DWC_Input.UIActions.__f_m_Wrapper(ref self));

        [Restores("DWC_Input/UIActions", "get_LeftTab")]
        public static global::UnityEngine.InputSystem.InputAction ReadLeftTab(ref global::DWC_Input.UIActions self) => global::DWC_Input.__f_m_UI_LeftTab(global::DWC_Input.UIActions.__f_m_Wrapper(ref self));

        [Restores("DWC_Input/UIActions", "get_MiddleClick")]
        public static global::UnityEngine.InputSystem.InputAction ReadMiddleClick(ref global::DWC_Input.UIActions self) => global::DWC_Input.__f_m_UI_MiddleClick(global::DWC_Input.UIActions.__f_m_Wrapper(ref self));

        [Restores("DWC_Input/UIActions", "get_Navigate")]
        public static global::UnityEngine.InputSystem.InputAction ReadNavigate(ref global::DWC_Input.UIActions self) => global::DWC_Input.__f_m_UI_Navigate(global::DWC_Input.UIActions.__f_m_Wrapper(ref self));

        [Restores("DWC_Input/UIActions", "get_Navigate_Down")]
        public static global::UnityEngine.InputSystem.InputAction ReadNavigate_Down(ref global::DWC_Input.UIActions self) => global::DWC_Input.__f_m_UI_Navigate_Down(global::DWC_Input.UIActions.__f_m_Wrapper(ref self));

        [Restores("DWC_Input/UIActions", "get_Navigate_Left")]
        public static global::UnityEngine.InputSystem.InputAction ReadNavigate_Left(ref global::DWC_Input.UIActions self) => global::DWC_Input.__f_m_UI_Navigate_Left(global::DWC_Input.UIActions.__f_m_Wrapper(ref self));

        [Restores("DWC_Input/UIActions", "get_Navigate_Right")]
        public static global::UnityEngine.InputSystem.InputAction ReadNavigate_Right(ref global::DWC_Input.UIActions self) => global::DWC_Input.__f_m_UI_Navigate_Right(global::DWC_Input.UIActions.__f_m_Wrapper(ref self));

        [Restores("DWC_Input/UIActions", "get_Navigate_Up")]
        public static global::UnityEngine.InputSystem.InputAction ReadNavigate_Up(ref global::DWC_Input.UIActions self) => global::DWC_Input.__f_m_UI_Navigate_Up(global::DWC_Input.UIActions.__f_m_Wrapper(ref self));

        [Restores("DWC_Input/UIActions", "get_Point")]
        public static global::UnityEngine.InputSystem.InputAction ReadPoint(ref global::DWC_Input.UIActions self) => global::DWC_Input.__f_m_UI_Point(global::DWC_Input.UIActions.__f_m_Wrapper(ref self));

        [Restores("DWC_Input/UIActions", "get_RightClick")]
        public static global::UnityEngine.InputSystem.InputAction ReadRightClick(ref global::DWC_Input.UIActions self) => global::DWC_Input.__f_m_UI_RightClick(global::DWC_Input.UIActions.__f_m_Wrapper(ref self));

        [Restores("DWC_Input/UIActions", "get_RightSubTab")]
        public static global::UnityEngine.InputSystem.InputAction ReadRightSubTab(ref global::DWC_Input.UIActions self) => global::DWC_Input.__f_m_UI_RightSubTab(global::DWC_Input.UIActions.__f_m_Wrapper(ref self));

        [Restores("DWC_Input/UIActions", "get_RightTab")]
        public static global::UnityEngine.InputSystem.InputAction ReadRightTab(ref global::DWC_Input.UIActions self) => global::DWC_Input.__f_m_UI_RightTab(global::DWC_Input.UIActions.__f_m_Wrapper(ref self));

        [Restores("DWC_Input/UIActions", "get_ScrollWheel")]
        public static global::UnityEngine.InputSystem.InputAction ReadScrollWheel(ref global::DWC_Input.UIActions self) => global::DWC_Input.__f_m_UI_ScrollWheel(global::DWC_Input.UIActions.__f_m_Wrapper(ref self));

        [Restores("DWC_Input/UIActions", "get_Submit")]
        public static global::UnityEngine.InputSystem.InputAction ReadSubmit(ref global::DWC_Input.UIActions self) => global::DWC_Input.__f_m_UI_Submit(global::DWC_Input.UIActions.__f_m_Wrapper(ref self));

        [Restores("DWC_Input/UIActions", "get_TrackedDeviceOrientation")]
        public static global::UnityEngine.InputSystem.InputAction ReadTrackedDeviceOrientation(ref global::DWC_Input.UIActions self) => global::DWC_Input.__f_m_UI_TrackedDeviceOrientation(global::DWC_Input.UIActions.__f_m_Wrapper(ref self));

        [Restores("DWC_Input/UIActions", "get_TrackedDevicePosition")]
        public static global::UnityEngine.InputSystem.InputAction ReadTrackedDevicePosition(ref global::DWC_Input.UIActions self) => global::DWC_Input.__f_m_UI_TrackedDevicePosition(global::DWC_Input.UIActions.__f_m_Wrapper(ref self));

        [Restores("DWC_Input/UI_InventoryActions", "get_HoldItem")]
        public static global::UnityEngine.InputSystem.InputAction ReadHoldItem(ref global::DWC_Input.UI_InventoryActions self) => global::DWC_Input.__f_m_UI_Inventory_HoldItem(global::DWC_Input.UI_InventoryActions.__f_m_Wrapper(ref self));

        [Restores("DWC_Input/UI_InventoryActions", "get_ToggleLock")]
        public static global::UnityEngine.InputSystem.InputAction ReadToggleLock(ref global::DWC_Input.UI_InventoryActions self) => global::DWC_Input.__f_m_UI_Inventory_ToggleLock(global::DWC_Input.UI_InventoryActions.__f_m_Wrapper(ref self));

        [Restores("DWC_Input/UI_LoadSaveActions", "get_Delete")]
        public static global::UnityEngine.InputSystem.InputAction ReadDelete(ref global::DWC_Input.UI_LoadSaveActions self) => global::DWC_Input.__f_m_UI_LoadSave_Delete(global::DWC_Input.UI_LoadSaveActions.__f_m_Wrapper(ref self));

        [Restores("DWC_Input/UI_MinigameActions", "get_Prompt1")]
        public static global::UnityEngine.InputSystem.InputAction ReadPrompt1(ref global::DWC_Input.UI_MinigameActions self) => global::DWC_Input.__f_m_UI_Minigame_Prompt1(global::DWC_Input.UI_MinigameActions.__f_m_Wrapper(ref self));

        [Restores("DWC_Input/UI_MinigameActions", "get_Prompt2")]
        public static global::UnityEngine.InputSystem.InputAction ReadPrompt2(ref global::DWC_Input.UI_MinigameActions self) => global::DWC_Input.__f_m_UI_Minigame_Prompt2(global::DWC_Input.UI_MinigameActions.__f_m_Wrapper(ref self));

        [Restores("DWC_Input/UI_MinigameActions", "get_Prompt3")]
        public static global::UnityEngine.InputSystem.InputAction ReadPrompt3(ref global::DWC_Input.UI_MinigameActions self) => global::DWC_Input.__f_m_UI_Minigame_Prompt3(global::DWC_Input.UI_MinigameActions.__f_m_Wrapper(ref self));

        [Restores("DWC_Input/UI_PhoneActions", "get_AltAction")]
        public static global::UnityEngine.InputSystem.InputAction ReadAltAction(ref global::DWC_Input.UI_PhoneActions self) => global::DWC_Input.__f_m_UI_Phone_AltAction(global::DWC_Input.UI_PhoneActions.__f_m_Wrapper(ref self));

        [Restores("DWC_Input/UI_PhoneActions", "get_Cancel")]
        public static global::UnityEngine.InputSystem.InputAction ReadCancel(ref global::DWC_Input.UI_PhoneActions self) => global::DWC_Input.__f_m_UI_Phone_Cancel(global::DWC_Input.UI_PhoneActions.__f_m_Wrapper(ref self));

        [Restores("DWC_Input/UI_PhoneActions", "get_Close")]
        public static global::UnityEngine.InputSystem.InputAction ReadClose(ref global::DWC_Input.UI_PhoneActions self) => global::DWC_Input.__f_m_UI_Phone_Close(global::DWC_Input.UI_PhoneActions.__f_m_Wrapper(ref self));

        [Restores("DWC_Input/UI_PhoneActions", "get_FeelingsToggle")]
        public static global::UnityEngine.InputSystem.InputAction ReadFeelingsToggle(ref global::DWC_Input.UI_PhoneActions self) => global::DWC_Input.__f_m_UI_Phone_FeelingsToggle(global::DWC_Input.UI_PhoneActions.__f_m_Wrapper(ref self));

        [Restores("DWC_Input/UI_PhoneActions", "get_LeaderboardPin")]
        public static global::UnityEngine.InputSystem.InputAction ReadLeaderboardPin(ref global::DWC_Input.UI_PhoneActions self) => global::DWC_Input.__f_m_UI_Phone_LeaderboardPin(global::DWC_Input.UI_PhoneActions.__f_m_Wrapper(ref self));

        [Restores("DWC_Input/UI_PhoneActions", "get_MapJumpToPlayer")]
        public static global::UnityEngine.InputSystem.InputAction ReadMapJumpToPlayer(ref global::DWC_Input.UI_PhoneActions self) => global::DWC_Input.__f_m_UI_Phone_MapJumpToPlayer(global::DWC_Input.UI_PhoneActions.__f_m_Wrapper(ref self));

        [Restores("DWC_Input/UI_PhoneActions", "get_MusicShuffle")]
        public static global::UnityEngine.InputSystem.InputAction ReadMusicShuffle(ref global::DWC_Input.UI_PhoneActions self) => global::DWC_Input.__f_m_UI_Phone_MusicShuffle(global::DWC_Input.UI_PhoneActions.__f_m_Wrapper(ref self));

        [Restores("DWC_Input/UI_PhoneActions", "get_MusicThumbsDown")]
        public static global::UnityEngine.InputSystem.InputAction ReadMusicThumbsDown(ref global::DWC_Input.UI_PhoneActions self) => global::DWC_Input.__f_m_UI_Phone_MusicThumbsDown(global::DWC_Input.UI_PhoneActions.__f_m_Wrapper(ref self));

        [Restores("DWC_Input/UI_PhoneActions", "get_MusicThumbsUp")]
        public static global::UnityEngine.InputSystem.InputAction ReadMusicThumbsUp(ref global::DWC_Input.UI_PhoneActions self) => global::DWC_Input.__f_m_UI_Phone_MusicThumbsUp(global::DWC_Input.UI_PhoneActions.__f_m_Wrapper(ref self));

        [Restores("DWC_Input/UI_PhoneActions", "get_Next")]
        public static global::UnityEngine.InputSystem.InputAction ReadNext(ref global::DWC_Input.UI_PhoneActions self) => global::DWC_Input.__f_m_UI_Phone_Next(global::DWC_Input.UI_PhoneActions.__f_m_Wrapper(ref self));

        [Restores("DWC_Input/UI_PhoneActions", "get_Next_Alt")]
        public static global::UnityEngine.InputSystem.InputAction ReadNext_Alt(ref global::DWC_Input.UI_PhoneActions self) => global::DWC_Input.__f_m_UI_Phone_Next_Alt(global::DWC_Input.UI_PhoneActions.__f_m_Wrapper(ref self));

        [Restores("DWC_Input/UI_PhoneActions", "get_Point")]
        public static global::UnityEngine.InputSystem.InputAction ReadPoint(ref global::DWC_Input.UI_PhoneActions self) => global::DWC_Input.__f_m_UI_Phone_Point(global::DWC_Input.UI_PhoneActions.__f_m_Wrapper(ref self));

        [Restores("DWC_Input/UI_PhoneActions", "get_Previous")]
        public static global::UnityEngine.InputSystem.InputAction ReadPrevious(ref global::DWC_Input.UI_PhoneActions self) => global::DWC_Input.__f_m_UI_Phone_Previous(global::DWC_Input.UI_PhoneActions.__f_m_Wrapper(ref self));

        [Restores("DWC_Input/UI_PhoneActions", "get_Previous_Alt")]
        public static global::UnityEngine.InputSystem.InputAction ReadPrevious_Alt(ref global::DWC_Input.UI_PhoneActions self) => global::DWC_Input.__f_m_UI_Phone_Previous_Alt(global::DWC_Input.UI_PhoneActions.__f_m_Wrapper(ref self));

        [Restores("DWC_Input/UI_PhoneActions", "get_Submit")]
        public static global::UnityEngine.InputSystem.InputAction ReadSubmit(ref global::DWC_Input.UI_PhoneActions self) => global::DWC_Input.__f_m_UI_Phone_Submit(global::DWC_Input.UI_PhoneActions.__f_m_Wrapper(ref self));

        [Restores("DWC_Input/UI_PhoneActions", "get_TownInfoFilter")]
        public static global::UnityEngine.InputSystem.InputAction ReadTownInfoFilter(ref global::DWC_Input.UI_PhoneActions self) => global::DWC_Input.__f_m_UI_Phone_TownInfoFilter(global::DWC_Input.UI_PhoneActions.__f_m_Wrapper(ref self));

        [Restores("DWC_Input/UI_PhoneActions", "get_TownInfoSearch")]
        public static global::UnityEngine.InputSystem.InputAction ReadTownInfoSearch(ref global::DWC_Input.UI_PhoneActions self) => global::DWC_Input.__f_m_UI_Phone_TownInfoSearch(global::DWC_Input.UI_PhoneActions.__f_m_Wrapper(ref self));

        [Restores("DWC_Input/UI_PlaceStructureActions", "get_Action")]
        public static global::UnityEngine.InputSystem.InputAction ReadAction(ref global::DWC_Input.UI_PlaceStructureActions self) => global::DWC_Input.__f_m_UI_PlaceStructure_Action(global::DWC_Input.UI_PlaceStructureActions.__f_m_Wrapper(ref self));

        [Restores("DWC_Input/UI_PlaceStructureActions", "get_AltNext")]
        public static global::UnityEngine.InputSystem.InputAction ReadAltNext(ref global::DWC_Input.UI_PlaceStructureActions self) => global::DWC_Input.__f_m_UI_PlaceStructure_AltNext(global::DWC_Input.UI_PlaceStructureActions.__f_m_Wrapper(ref self));

        [Restores("DWC_Input/UI_PlaceStructureActions", "get_AltPrev")]
        public static global::UnityEngine.InputSystem.InputAction ReadAltPrev(ref global::DWC_Input.UI_PlaceStructureActions self) => global::DWC_Input.__f_m_UI_PlaceStructure_AltPrev(global::DWC_Input.UI_PlaceStructureActions.__f_m_Wrapper(ref self));

        [Restores("DWC_Input/UI_PlaceStructureActions", "get_ColourPicker")]
        public static global::UnityEngine.InputSystem.InputAction ReadColourPicker(ref global::DWC_Input.UI_PlaceStructureActions self) => global::DWC_Input.__f_m_UI_PlaceStructure_ColourPicker(global::DWC_Input.UI_PlaceStructureActions.__f_m_Wrapper(ref self));

        [Restores("DWC_Input/UI_PlaceStructureActions", "get_CycleColours")]
        public static global::UnityEngine.InputSystem.InputAction ReadCycleColours(ref global::DWC_Input.UI_PlaceStructureActions self) => global::DWC_Input.__f_m_UI_PlaceStructure_CycleColours(global::DWC_Input.UI_PlaceStructureActions.__f_m_Wrapper(ref self));

        [Restores("DWC_Input/UI_PlaceStructureActions", "get_CycleTargets")]
        public static global::UnityEngine.InputSystem.InputAction ReadCycleTargets(ref global::DWC_Input.UI_PlaceStructureActions self) => global::DWC_Input.__f_m_UI_PlaceStructure_CycleTargets(global::DWC_Input.UI_PlaceStructureActions.__f_m_Wrapper(ref self));

        [Restores("DWC_Input/UI_PlaceStructureActions", "get_CycleVariants")]
        public static global::UnityEngine.InputSystem.InputAction ReadCycleVariants(ref global::DWC_Input.UI_PlaceStructureActions self) => global::DWC_Input.__f_m_UI_PlaceStructure_CycleVariants(global::DWC_Input.UI_PlaceStructureActions.__f_m_Wrapper(ref self));

        [Restores("DWC_Input/UI_PlaceStructureActions", "get_Delete")]
        public static global::UnityEngine.InputSystem.InputAction ReadDelete(ref global::DWC_Input.UI_PlaceStructureActions self) => global::DWC_Input.__f_m_UI_PlaceStructure_Delete(global::DWC_Input.UI_PlaceStructureActions.__f_m_Wrapper(ref self));

        [Restores("DWC_Input/UI_PlaceStructureActions", "get_EnterGroup")]
        public static global::UnityEngine.InputSystem.InputAction ReadEnterGroup(ref global::DWC_Input.UI_PlaceStructureActions self) => global::DWC_Input.__f_m_UI_PlaceStructure_EnterGroup(global::DWC_Input.UI_PlaceStructureActions.__f_m_Wrapper(ref self));

        [Restores("DWC_Input/UI_PlaceStructureActions", "get_ExitGroup")]
        public static global::UnityEngine.InputSystem.InputAction ReadExitGroup(ref global::DWC_Input.UI_PlaceStructureActions self) => global::DWC_Input.__f_m_UI_PlaceStructure_ExitGroup(global::DWC_Input.UI_PlaceStructureActions.__f_m_Wrapper(ref self));

        [Restores("DWC_Input/UI_PlaceStructureActions", "get_Eyedropper")]
        public static global::UnityEngine.InputSystem.InputAction ReadEyedropper(ref global::DWC_Input.UI_PlaceStructureActions self) => global::DWC_Input.__f_m_UI_PlaceStructure_Eyedropper(global::DWC_Input.UI_PlaceStructureActions.__f_m_Wrapper(ref self));

        [Restores("DWC_Input/UI_PlaceStructureActions", "get_JumpToZone")]
        public static global::UnityEngine.InputSystem.InputAction ReadJumpToZone(ref global::DWC_Input.UI_PlaceStructureActions self) => global::DWC_Input.__f_m_UI_PlaceStructure_JumpToZone(global::DWC_Input.UI_PlaceStructureActions.__f_m_Wrapper(ref self));

        [Restores("DWC_Input/UI_PlaceStructureActions", "get_MoveCursor")]
        public static global::UnityEngine.InputSystem.InputAction ReadMoveCursor(ref global::DWC_Input.UI_PlaceStructureActions self) => global::DWC_Input.__f_m_UI_PlaceStructure_MoveCursor(global::DWC_Input.UI_PlaceStructureActions.__f_m_Wrapper(ref self));

        [Restores("DWC_Input/UI_PlaceStructureActions", "get_Rebuy")]
        public static global::UnityEngine.InputSystem.InputAction ReadRebuy(ref global::DWC_Input.UI_PlaceStructureActions self) => global::DWC_Input.__f_m_UI_PlaceStructure_Rebuy(global::DWC_Input.UI_PlaceStructureActions.__f_m_Wrapper(ref self));

        [Restores("DWC_Input/UI_PlaceStructureActions", "get_Rotate")]
        public static global::UnityEngine.InputSystem.InputAction ReadRotate(ref global::DWC_Input.UI_PlaceStructureActions self) => global::DWC_Input.__f_m_UI_PlaceStructure_Rotate(global::DWC_Input.UI_PlaceStructureActions.__f_m_Wrapper(ref self));

        [Restores("DWC_Input/UI_PlaceStructureActions", "get_ShowZoneStructures")]
        public static global::UnityEngine.InputSystem.InputAction ReadShowZoneStructures(ref global::DWC_Input.UI_PlaceStructureActions self) => global::DWC_Input.__f_m_UI_PlaceStructure_ShowZoneStructures(global::DWC_Input.UI_PlaceStructureActions.__f_m_Wrapper(ref self));

        [Restores("DWC_Input/UI_PlaceStructureActions", "get_ToggleHighlight")]
        public static global::UnityEngine.InputSystem.InputAction ReadToggleHighlight(ref global::DWC_Input.UI_PlaceStructureActions self) => global::DWC_Input.__f_m_UI_PlaceStructure_ToggleHighlight(global::DWC_Input.UI_PlaceStructureActions.__f_m_Wrapper(ref self));

        [Restores("DWC_Input/CameraActions", "Get")]
        public static global::UnityEngine.InputSystem.InputActionMap Get(ref global::DWC_Input.CameraActions self) => global::DWC_Input.__f_m_Camera(global::DWC_Input.CameraActions.__f_m_Wrapper(ref self));

        [Restores("DWC_Input/ChatActions", "Get")]
        public static global::UnityEngine.InputSystem.InputActionMap Get(ref global::DWC_Input.ChatActions self) => global::DWC_Input.__f_m_Chat(global::DWC_Input.ChatActions.__f_m_Wrapper(ref self));

        [Restores("DWC_Input/CommonActions", "Get")]
        public static global::UnityEngine.InputSystem.InputActionMap Get(ref global::DWC_Input.CommonActions self) => global::DWC_Input.__f_m_Common(global::DWC_Input.CommonActions.__f_m_Wrapper(ref self));

        [Restores("DWC_Input/GameActions", "Get")]
        public static global::UnityEngine.InputSystem.InputActionMap Get(ref global::DWC_Input.GameActions self) => global::DWC_Input.__f_m_Game(global::DWC_Input.GameActions.__f_m_Wrapper(ref self));

        [Restores("DWC_Input/HeldItemsActions", "Get")]
        public static global::UnityEngine.InputSystem.InputActionMap Get(ref global::DWC_Input.HeldItemsActions self) => global::DWC_Input.__f_m_HeldItems(global::DWC_Input.HeldItemsActions.__f_m_Wrapper(ref self));

        [Restores("DWC_Input/PlayerActions", "Get")]
        public static global::UnityEngine.InputSystem.InputActionMap Get(ref global::DWC_Input.PlayerActions self) => global::DWC_Input.__f_m_Player(global::DWC_Input.PlayerActions.__f_m_Wrapper(ref self));

        [Restores("DWC_Input/PlayerVehicleActions", "Get")]
        public static global::UnityEngine.InputSystem.InputActionMap Get(ref global::DWC_Input.PlayerVehicleActions self) => global::DWC_Input.__f_m_PlayerVehicle(global::DWC_Input.PlayerVehicleActions.__f_m_Wrapper(ref self));

        [Restores("DWC_Input/ToolActions", "Get")]
        public static global::UnityEngine.InputSystem.InputActionMap Get(ref global::DWC_Input.ToolActions self) => global::DWC_Input.__f_m_Tool(global::DWC_Input.ToolActions.__f_m_Wrapper(ref self));

        [Restores("DWC_Input/UIActions", "Get")]
        public static global::UnityEngine.InputSystem.InputActionMap Get(ref global::DWC_Input.UIActions self) => global::DWC_Input.__f_m_UI(global::DWC_Input.UIActions.__f_m_Wrapper(ref self));

        [Restores("DWC_Input/UI_InventoryActions", "Get")]
        public static global::UnityEngine.InputSystem.InputActionMap Get(ref global::DWC_Input.UI_InventoryActions self) => global::DWC_Input.__f_m_UI_Inventory(global::DWC_Input.UI_InventoryActions.__f_m_Wrapper(ref self));

        [Restores("DWC_Input/UI_LoadSaveActions", "Get")]
        public static global::UnityEngine.InputSystem.InputActionMap Get(ref global::DWC_Input.UI_LoadSaveActions self) => global::DWC_Input.__f_m_UI_LoadSave(global::DWC_Input.UI_LoadSaveActions.__f_m_Wrapper(ref self));

        [Restores("DWC_Input/UI_MinigameActions", "Get")]
        public static global::UnityEngine.InputSystem.InputActionMap Get(ref global::DWC_Input.UI_MinigameActions self) => global::DWC_Input.__f_m_UI_Minigame(global::DWC_Input.UI_MinigameActions.__f_m_Wrapper(ref self));

        [Restores("DWC_Input/UI_PhoneActions", "Get")]
        public static global::UnityEngine.InputSystem.InputActionMap Get(ref global::DWC_Input.UI_PhoneActions self) => global::DWC_Input.__f_m_UI_Phone(global::DWC_Input.UI_PhoneActions.__f_m_Wrapper(ref self));

        [Restores("DWC_Input/UI_PlaceStructureActions", "Get")]
        public static global::UnityEngine.InputSystem.InputActionMap Get(ref global::DWC_Input.UI_PlaceStructureActions self) => global::DWC_Input.__f_m_UI_PlaceStructure(global::DWC_Input.UI_PlaceStructureActions.__f_m_Wrapper(ref self));

    }
}
