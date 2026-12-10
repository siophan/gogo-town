using System.Collections.Generic;using Core.Actors;
namespace GGT.Recovery.States {public static class RestoredCinematicActorQueryCodex {
 [Restores("Core.Actors.ActorManager","GetActorsOfType")]
 public static void Get(ActorManager self,ActorType type,ref List<Actor> actors,bool ignoreDestroyed){foreach(var actor in self.m_actors.Values){if(ignoreDestroyed&&self.m_actorsToDestroy.Contains(actor.Id))continue;if(Actor.__f_m_actorType(actor)==type&&!actors.Contains(actor))actors.Add(actor);}}
}}
