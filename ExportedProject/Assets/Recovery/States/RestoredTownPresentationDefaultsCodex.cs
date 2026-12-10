namespace GGT.Recovery.States
{
    public static class RestoredTownPresentationDefaultsCodex
    {
        [Restores("LightDataSkyPortalSO", "RequiresUpdatePerCamera")]
        public static bool RequiresUpdatePerCamera(global::LightDataSkyPortalSO self) => true;

        [Restores("Core.ImportExport.UI.UIMenu_ExportItemGroup", "Core.UI.Alignment.IAlignable.get_AlignHorizontally")]
        public static bool AlignHorizontally(global::Core.ImportExport.UI.UIMenu_ExportItemGroup self) => true;

        [Restores("Core.ImportExport.UI.UIMenu_ExportItemGroup", "Core.UI.Alignment.IAlignable.get_AlignVertically")]
        public static bool AlignVertically(global::Core.ImportExport.UI.UIMenu_ExportItemGroup self) => true;

        [Restores("Core.Visuals.ActorVisualCritter", "get_UseSampledYPos")]
        public static bool UseSampledYPos(global::Core.Visuals.ActorVisualCritter self) => true;

        [Restores("Core.Visuals.ActorVisualWildlifeBird", "get_UseSampledYPos")]
        public static bool UseSampledYPos(global::Core.Visuals.ActorVisualWildlifeBird self) => true;

        [Restores("Core.Visuals.ActorVisualWildlifeGround", "get_UseSampledYPos")]
        public static bool UseSampledYPos(global::Core.Visuals.ActorVisualWildlifeGround self) => true;

        [Restores("Core.Visuals.ActorVisualWildlifeSwarm", "get_UseSampledYPos")]
        public static bool UseSampledYPos(global::Core.Visuals.ActorVisualWildlifeSwarm self) => true;

        [Restores("Core.Visuals.Types.ActorVisual_BubbleMound", "get_UseSampledYPos")]
        public static bool UseSampledYPos(global::Core.Visuals.Types.ActorVisual_BubbleMound self) => true;

        [Restores("Core.Visuals.Types.ActorVisual_Collectable", "get_UseSampledYPos")]
        public static bool UseSampledYPos(global::Core.Visuals.Types.ActorVisual_Collectable self) => true;

        [Restores("Core.Actors.Modules.ActionsModule", "Core.Common.UIDValidation.IUIDValidator.get_UIDValidatorCount")]
        public static int UIDValidatorCount(global::Core.Actors.Modules.ActionsModule self) => 2;

    }
}
