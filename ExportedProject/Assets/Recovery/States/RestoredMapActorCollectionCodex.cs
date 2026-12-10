using Core.Actors;
using Core.Actors.Components;
using Core.Networking;
namespace GGT.Recovery.States {
 public static class RestoredMapActorCollectionCodex {
  // Native ActorComponent cctor 0x180E8A110: allocate collection, write field +0x10=-1,
  // then assign Components. This does not register an actor or synthesize its data.
  [Restores("Core.Actors.Components.ActorComponent",".cctor")]
  public static void Initialize()=>ActorComponent.Components=new ComponentCollection<ActorComponent>{SerializedComponentId=(SerializedComponentId)(-1)};
 }
}
