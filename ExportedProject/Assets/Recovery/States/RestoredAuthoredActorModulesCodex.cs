using System;
using Core.Actors.Modules;
using Core.Actors.Types;

namespace GGT.Recovery.States
{
    public static class RestoredAuthoredActorModulesCodex
    {
        [Restores("CinematicStageActorType", "get_DefaultModules")]
        public static Type[] DefaultModules(CinematicStageActorType actorType) => new Type[]
        {
            typeof(PositionModule),
            typeof(RotationModule),
            typeof(FootprintModule),
        };

        [Restores("Core.Actors.Types.BubbleMoundActorType", "get_DefaultModules")]
        public static Type[] DefaultModules(BubbleMoundActorType actorType) => new Type[]
        {
            typeof(PositionModule),
            typeof(FootprintModule),
            typeof(BubbleMoundModule),
            typeof(VisualModule),
        };

        [Restores("Core.Actors.Types.EmitActorType", "get_DefaultModules")]
        public static Type[] DefaultModules(EmitActorType actorType) => new Type[]
        {
            typeof(global::Core.Actors.GridEmit.GridEmitModuleProvider),
            typeof(PositionModule),
            typeof(RotationModule),
        };

        [Restores("Core.Actors.Types.GarageActorType", "get_DefaultModules")]
        public static Type[] DefaultModules(GarageActorType actorType) => new Type[]
        {
            typeof(PositionModule),
            typeof(RotationModule),
            typeof(FootprintModule),
            typeof(VisualModule),
        };

        [Restores("Core.Actors.Types.GrowChildActorType", "get_DefaultModules")]
        public static Type[] DefaultModules(GrowChildActorType actorType) => new Type[]
        {
            typeof(PositionModule),
            typeof(RotationModule),
            typeof(FootprintModule),
            typeof(VisualModule),
        };

        [Restores("Core.Actors.Types.ToolActorType", "get_DefaultModules")]
        public static Type[] DefaultModules(ToolActorType actorType) => new Type[]
        {
            typeof(PositionModule),
            typeof(RotationModule),
            typeof(FootprintModule),
            typeof(VisualModule),
        };

        [Restores("Core.Actors.Types.TransitionActorType", "get_DefaultModules")]
        public static Type[] DefaultModules(TransitionActorType actorType) => new Type[]
        {
            typeof(PositionModule),
            typeof(RotationModule),
            typeof(FootprintModule),
            typeof(TransitionModule),
        };

        [Restores("Core.Actors.Types.VehicleActorType", "get_DefaultModules")]
        public static Type[] DefaultModules(VehicleActorType actorType) => new Type[]
        {
            typeof(PositionModule),
            typeof(RotationModule),
            typeof(FootprintModule),
            typeof(VisualModule),
        };

    }
}
