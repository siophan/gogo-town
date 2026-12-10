using System.Collections.Generic;
using Core.Actors;
using Core.Actors.Types;
using Core.Actors.Modules.Spawning;
using Core.Loot;
using Core.UI.Map;
namespace GGT.Recovery.States {
 // UIV_Map native 0x180772E20/2F40/3080 and ctor 0x180778C50.
 // Eligibility is a cached resource query; it does not run actor/NPC behavior.
 public static class RestoredMapEligibilityCodex {
  const string T="Core.UI.Map.UIV_Map";
  [Restores(T,".ctor")]
  public static void Constructor(UIV_Map self){
   self.m_scale=10f;
   self.m_activeArrows=new Dictionary<int,UIV_MapOffscreenArrow>();
   self.m_validActorTypeCache=new Dictionary<ActorType,bool>();
   self.m_iconCache=new Dictionary<int,UIV_Map.CachedActorIcon>();
   self.m_iconCacheDirty=true;
   self.m_offscreenActors=new Dictionary<int,MapFiltersSO.Filter>();
   self.m_offscreenDirty=true;
   self.m_interpStates=new Dictionary<int,UIV_Map.ActorInterpState>();
   self.m_activeCells=new HashSet<int>();self.m_newCells=new HashSet<int>();
  }
  [Restores(T,"IsValidActorType")]
  public static bool Actor(UIV_Map self,int a_actor){
   return ActorManager.Instance.m_actors.TryGetValue(a_actor,out var actor)&&self.IsValidActorType(actor.ActorType);
  }
  [Restores(T,"IsValidActorType")]
  public static bool Type(UIV_Map self,ActorType a_type){
   if(self.m_validActorTypeCache.TryGetValue(a_type,out var valid))return valid;
   valid=UIV_Map.IsValidActorTypeUncached(a_type);
   self.m_validActorTypeCache[a_type]=valid;return valid;
  }
  [Restores(T,"IsValidActorTypeUncached")]
  public static bool Uncached(ActorType a_type){
   if(a_type is ItemActorType||a_type is ZonedPropActorType||a_type is LogicActorType||a_type is EmitActorType)return false;
   return !a_type.HasModule(typeof(LootableModule))&&!a_type.HasModule(typeof(SpawnerModule))&&!a_type.Is(EActorTag.Vegetation);
  }
 }
}
