using Core.Actors;using Core.Actors.Types;using Core.Player;
namespace GGT.Recovery.States {public static class RestoredCinematicActorFirstQueryCodex {
 [Restores("Core.Actors.ActorManager","GetFirstActorOfType")]
 public static Actor Get(ActorManager self,ActorType type){if(type is PlayerActorType)return PlayerManager.Instance.LocalPrimaryPlayer;foreach(var actor in self.m_actors.Values)if(Actor.__f_m_actorType(actor)==type)return actor;return null;}
}}
