using Core.Actors;
using Core.Actors.Types;
namespace GGT.Recovery.States {
    public static class RestoredPropQueryFlagsCodex {
        [Restores("Core.Actors.Types.PropActorType","get_CanBoot")]
        public static bool Boot(PropActorType self)=>!self.m_doNotBootActorsInFootprintOnMove;
        [Restores("Core.Actors.Types.PropActorType","get_DirtyCells")]
        public static bool Dirty(PropActorType self)=>true;
        [Restores("Core.Actors.Types.PropActorType","get_SampleYPosition")]
        public static ActorType.SampleYPositionType SampleY(PropActorType self)=>self.m_sampleYPosition;
    }
}
