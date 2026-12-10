using System;using Core.Actors;using Core.Actors.Modules;using Core.Actors.Types;using Core.GameEvents;using Core.NPC;
namespace GGT.Recovery.States {public static class RestoredGameEventActorResolutionCodex {
 [Restores("Core.GameEvents.PlayerEventActor",".ctor")]
 public static void Player(ref PlayerEventActor self,int id){self.Id=id;}
 [Restores("Core.GameEvents.GameEventActor",".ctor")]
 public static void Generic(ref GameEventActor self,int id){self.Id=id;}
 [Restores("Core.GameEvents.GameEventActor_ActorType",".ctor")]
 public static void Item(ref GameEventActor_ActorType self,int id,ItemActorType type){self.Id=id;self.Source=type;}
 [Restores("Core.GameEvents.GameEventActor_Spawnable",".ctor")]
 public static void Spawnable(ref GameEventActor_Spawnable self,int id,NPCDefSO source){self.Id=id;self.Source=source;}
 [Restores("Core.GameEvents.IGameEventActor","Resolve")]
 public static IGameEventActor Resolve(int id){if(id<=0)return null;if(id<=4)return new PlayerEventActor(id);if(ActorManager.Instance.m_actors.TryGetValue(id,out var actor)){if(Actor.__f_m_actorType(actor) is ItemActorType item)return new GameEventActor_ActorType(id,item);var collection=NPCDefinitionModule.Components;if(collection==null)throw new NullReferenceException();if(ComponentCollection<NPCDefinitionModule.Component>.__f_s_actorIdToComponent().TryGetValue(id,out var npc)&&npc.m_npcDef)return new GameEventActor_Spawnable(id,npc.m_npcDef);}return new GameEventActor(id);}
}}
