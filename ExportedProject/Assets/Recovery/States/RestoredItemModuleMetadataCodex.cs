using System;
using Core.Actors.Modules;
using Core.Actors.Types;
namespace GGT.Recovery.States {
    public static class RestoredItemModuleMetadataCodex {
        [Restores("Core.Actors.Types.PropActorType","get_DefaultModules")]
        public static Type[] PropModules(PropActorType self)=>new[]{typeof(PositionModule),typeof(RotationModule),typeof(FootprintModule),typeof(VisualModule),typeof(IconModule)};
        [Restores("Core.Actors.Types.ItemActorType","get_DefaultModules")]
        public static Type[] ItemModules(ItemActorType self)=>new[]{typeof(PositionModule),typeof(RotationModule),typeof(FootprintModule),typeof(VisualModule),typeof(ItemSizeModule),typeof(IconModule)};
        [Restores("Core.Actors.Types.ItemActorType","CanProduce")]
        public static bool ItemCanProduce(ItemActorType self)=>true;
    }
}
