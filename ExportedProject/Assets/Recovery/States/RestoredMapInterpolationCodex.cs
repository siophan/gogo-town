using Core.Actors;
using Core.Actors.Modules;
using Core.Sim.Systems;
using Core.UI.Map;
using UnityEngine;
namespace GGT.Recovery.States {
 // Native map-only interpolation. Tick returns true when a fresh actor position is required,
 // false when it already supplied the display position; it is not a success/failure flag.
 public static class RestoredMapInterpolationCodex {
  const string T="Core.UI.Map.UIV_Map";
  [Restores(T,"IsActorLod0")]
  public static bool IsActorLod0(int a_actorId){
   int lod=MoveSystem.Instance.GetActorLodLevel(a_actorId);
   if(lod<0){int parent=Actor.GetParentActor(a_actorId);if(parent!=a_actorId)lod=MoveSystem.Instance.GetActorLodLevel(parent);}
   return lod<=0;
  }
  [Restores(T,"SnapInterpState")]
  public static void Snap(UIV_Map self,ref UIV_Map.ActorInterpState a_state,Vector2 a_pos,bool a_isLod0){
   a_state.DisplayPos=a_pos;a_state.P1=a_pos;a_state.P2=a_pos;
   a_state.TickCounter=unchecked(self.m_interpStagger++)%120;
   a_state.TransitionBlend=a_isLod0?1f:0f;a_state.WasLod0=a_isLod0;
  }
  [Restores(T,"TickInterpState")]
  public static bool Tick(UIV_Map self,int a_actorId,out Vector2 a_displayPos){
   a_displayPos=default;
   if(!self.m_interpStates.TryGetValue(a_actorId,out var state))return true;
   int frame=Time.frameCount;
   if(state.LastFrameUpdated==frame){a_displayPos=state.DisplayPos;return false;}
   state.LastFrameUpdated=frame;
   if(!state.WasLod0&&state.TransitionBlend<=0f){
    state.TickCounter=unchecked(state.TickCounter+1);
    if(state.TickCounter<120){
     state.DisplayPos=Vector2.Lerp(state.P1,state.P2,state.TickCounter*(1f/120f));
     self.m_interpStates[a_actorId]=state;a_displayPos=state.DisplayPos;return false;
    }
   }
   self.m_interpStates[a_actorId]=state;return true;
  }
  [Restores(T,"UpdateInterpState")]
  public static Vector2 Update(UIV_Map self,int a_actorId,Vector2 a_realPos){
   int frame=Time.frameCount;
   bool exists=self.m_interpStates.TryGetValue(a_actorId,out var state);
   state.LastFrameUpdated=frame;
   bool lod=MoveSystem.Instance!=null&&UIV_Map.IsActorLod0(a_actorId);
   if(!exists||(state.DisplayPos-a_realPos).sqrMagnitude>100f){
    self.SnapInterpState(ref state,a_realPos,lod);self.m_interpStates[a_actorId]=state;return a_realPos;
   }
   if(!lod){
    state.TickCounter=0;
    if(state.WasLod0){state.P1=state.DisplayPos;state.P2=state.DisplayPos;}
    else {state.P1=state.P2;state.P2=a_realPos;}
   }else{
    if(!state.WasLod0){state.P1=state.DisplayPos;state.P2=state.DisplayPos;}
    else if(state.TransitionBlend>=1f){state.P1=a_realPos;state.P2=a_realPos;}
    state.TickCounter=0;
   }
   state.TransitionBlend=Mathf.MoveTowards(state.TransitionBlend,lod?1f:0f,1f/60f);
   state.WasLod0=lod;
   state.DisplayPos=Vector2.Lerp(Vector2.Lerp(state.P1,state.P2,state.TickCounter*(1f/120f)),a_realPos,state.TransitionBlend);
   self.m_interpStates[a_actorId]=state;return state.DisplayPos;
  }
  [Restores(T,"TryGetActorGridPosition")]
  public static bool Position(UIV_Map self,int a_actorId,out Vector2 a_gridPos){
   if(!self.TickInterpState(a_actorId,out a_gridPos))return true;
   if(!PositionModule.Components.TryGet(a_actorId,out var position)||position.Level!=self.m_currentLevel){a_gridPos=Vector2.zero;return false;}
   var world=position.GridWorldPosition;a_gridPos=new Vector2(world.x,world.z);
   if(FootprintModule.Components.TryGet(a_actorId,out var footprint)&&footprint.Source!=null&&footprint.Source.GridFootprint!=null){var center=footprint.GetFootprintCenter();a_gridPos+=new Vector2(center.x,center.z);}
   a_gridPos=self.UpdateInterpState(a_actorId,a_gridPos);return true;
  }
 }
}
