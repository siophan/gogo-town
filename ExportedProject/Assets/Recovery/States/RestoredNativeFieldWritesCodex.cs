namespace GGT.Recovery.States
{
    public static class RestoredNativeFieldWritesCodex
    {
        [Restores("Anim_InteractJiggle", "SetNoiseSpeed")]
        public static void SetNoiseSpeed(global::Anim_InteractJiggle self, global::System.Single value) => self.@m_noiseSpeed = value;

        [Restores("Anim_InteractJiggle", "SetTransitionSpeed")]
        public static void SetTransitionSpeed(global::Anim_InteractJiggle self, global::System.Single value) => self.@m_transSpeed = value;

        [Restores("Core.Actors.Actions.Scheduling.TouristTaskCache", "set_State")]
        public static void SetState(global::Core.Actors.Actions.Scheduling.TouristTaskCache self, global::Core.Actors.Actions.Scheduling.TouristTaskCache.EState value) => global::Core.Actors.Actions.Scheduling.TouristTaskCache.__f_m_state(self) = value;

        [Restores("Core.Actors.Components.ActorComponent", "SetActive")]
        public static void SetActive(ref global::Core.Actors.Components.ActorComponent self, global::System.Boolean value) => self.@IsActive = value;

        [Restores("Core.Actors.Modules.FluxOperatorCurves", "SetCurveParams")]
        public static void SetCurveParams(global::Core.Actors.Modules.FluxOperatorCurves self, global::System.Single value) => global::Core.Actors.Modules.FluxOperatorCurves.__f_m_lifeSpan(self) = value;

        [Restores("Core.Actors.Modules.PipeTechModule/Component", "SetEngaged")]
        public static void SetEngaged(ref global::Core.Actors.Modules.PipeTechModule.Component self, global::System.Boolean value) => global::Core.Actors.Modules.PipeTechModule.Component.__f_m_isEngaged(ref self) = value;

        [Restores("Core.Actors.Modules.VehicleDriverModule/Component", "AssignVehicle")]
        public static void AssignVehicle(ref global::Core.Actors.Modules.VehicleDriverModule.Component self, global::System.Int32 value) => self.@VehicleActorId = value;

        [Restores("Core.Actors.Modules.VehicleDriverModule/Component", "set_IsDriving")]
        public static void SetIsDriving(ref global::Core.Actors.Modules.VehicleDriverModule.Component self, global::System.Boolean value) => global::Core.Actors.Modules.VehicleDriverModule.Component.__f_m_isDriving(ref self) = value;

        [Restores("Core.Actors.Modules.VehicleDriverModule/Component", "set_IsPassenger")]
        public static void SetIsPassenger(ref global::Core.Actors.Modules.VehicleDriverModule.Component self, global::System.Boolean value) => global::Core.Actors.Modules.VehicleDriverModule.Component.__f_m_isPassenger(ref self) = value;

        [Restores("Core.Actors.Modules.VehicleModule/Component", "SetEngineActive")]
        public static void SetEngineActive(ref global::Core.Actors.Modules.VehicleModule.Component self, global::System.Boolean value) => self.@IsEngineStarted = value;

        [Restores("Core.Feelings.FeelingsModule/Component", "SetMood")]
        public static void SetMood(ref global::Core.Feelings.FeelingsModule.Component self, global::System.Single value) => global::Core.Feelings.FeelingsModule.Component.__f_m_mood(ref self) = value;

        [Restores("Core.Grids.GridManager", "BootActorsAtFootprint")]
        public static void BootActorsAtFootprint(global::Core.Grids.GridManager self, global::System.Int32 value) => self.@m_bootFootprintActorId = value;

        [Restores("Core.ImportExport.ImportExportSO/Instance", "set_MinutesUntilMiniExport")]
        public static void SetMinutesUntilMiniExport(global::Core.ImportExport.ImportExportSO.Instance self, global::System.Single value) => global::Core.ImportExport.ImportExportSO.Instance.__f_m_minutesUntilMiniExport(self) = value;

        [Restores("Core.Networking.Messages.NetworkMessage_DestroyActor", "set_ActorId")]
        public static void SetActorId(global::Core.Networking.Messages.NetworkMessage_DestroyActor self, global::System.Int32 value) => self.@Value = value;

        [Restores("Core.Networking.Messages.NetworkMessage_EndSyncActorUpdate", "set_TargetId")]
        public static void SetTargetId(global::Core.Networking.Messages.NetworkMessage_EndSyncActorUpdate self, global::System.Int32 value) => self.@Value = value;

        [Restores("Core.Stats.StatType_Desire/Desire", "set_Mode")]
        public static void SetMode(ref global::Core.Stats.StatType_Desire.Desire self, global::Core.Stats.StatType_Desire.Desire.EMode value) => global::Core.Stats.StatType_Desire.Desire.__f_m_mode(ref self) = value;

        [Restores("Core.UI.Menus.Phone.AppMenus.TownInfo.Widgets.TIW_Recipes", "Set")]
        public static void Set(global::Core.UI.Menus.Phone.AppMenus.TownInfo.Widgets.TIW_Recipes self, global::System.Int32 value) => self.@m_actorId = value;

        [Restores("Core.UI.Menus.Phone.AppMenus.TownInfo.Widgets.TIW_Workers", "Set")]
        public static void Set(global::Core.UI.Menus.Phone.AppMenus.TownInfo.Widgets.TIW_Workers self, global::System.Int32 value) => self.@m_actorId = value;

        [Restores("Core.UI.WorldSpace.Validation.PlacementValidation_ActorInspect", "OnVariationUpdated")]
        public static void OnVariationUpdated(global::Core.UI.WorldSpace.Validation.PlacementValidation_ActorInspect self, global::System.Int32 value) => self.@m_variationIndex = value;

        [Restores("TransformAnimator/AnimElement", "Init")]
        public static void Init(global::TransformAnimator.AnimElement self, global::System.Single value) => global::TransformAnimator.AnimElement.__f_timer(self) = value;

        [Restores("VehicleSubMove", "OnCodeDrivenRectify")]
        public static void OnCodeDrivenRectify(global::VehicleSubMove self, global::System.Boolean value) => self.@m_driving = value;

    }
}
