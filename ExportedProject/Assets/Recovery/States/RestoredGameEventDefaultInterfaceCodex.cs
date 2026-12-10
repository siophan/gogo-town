using System;using Core.GameEvents;using Core.GameEvents.Collections;
namespace GGT.Recovery.States {public static class RestoredGameEventDefaultInterfaceCodex {
 [Restores("Core.GameEvents.IGameEvent","GetNetworkTarget")]
 public static int Target(IGameEvent self){return self.TryGetActor(out var id)&&id>=1&&id<=4?id:-1;}
 [Restores("Core.GameEvents.IGameEvent","TryGetActor")]
 public static bool Actor(IGameEvent self,out int id){switch(self){case GameEvent_ActorAction e:id=e.SourceActor.Id;return true;case GameEvent_Actor e:id=e.SourceActor.Id;return true;case GameEvent_SOAction e:id=e.AgentActor.Id;return true;case GameEvent_Tally e:id=e.AgentActor.Id;return true;case GameEvent_UID e:id=e.actorId;return true;default:throw new NotImplementedException("haven't implemented this yet");}}
 [Restores("Core.GameEvents.IGameEvent","TryGetQuantity")]
 public static bool Quantity(IGameEvent self,out int quantity){if(self is GameEvent_ActorAction action){quantity=action.Quantity;return true;}throw new NotImplementedException("haven't implemented this yet");}
}}
