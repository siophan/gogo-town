using Core.Actors;
using Core.Common;
using Core.Visuals;
using UnityEngine;
namespace GGT.Recovery.States {
 public static class RestoredPFXPositionQueryCodex {
  // PFXHelper native: clears out before registry checks; optional live tag replaces the visual transform.
  // Only queries existing actor/visual registries. No FX creation or ActorVisual lifecycle work.
  [Restores("Core.Visuals.PFXHelper","TryGetActorVisualFXPosition")]
  public static bool Position(int actorId,Vector3 localOffset,out Vector3 position,Tag bindTag){
   position=Vector3.zero;
   if(!ActorManager.Instance.HasActor(actorId,true))return false;
   if(!VisualManager.Instance.TryGetModule<ActorVisuals>(out var visuals))return false;
   if(!visuals.TryGetVisualForActor(actorId,out var visual))return false;
   var target=visual.transform;
   if(bindTag&&visual.gameObject.TryGetComponent<VisTagTarget>(out var tags)&&tags.GetTransformFromTag(bindTag,out var entry))target=entry.m_targetTransform;
   position=target.TransformPoint(localOffset);
   return true;
  }
 }
}
