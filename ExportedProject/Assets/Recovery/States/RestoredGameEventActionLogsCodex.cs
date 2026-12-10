using Core.GameEvents.Collections;
namespace GGT.Recovery.States {public static class RestoredGameEventActionLogsCodex {
 [Restores("Core.GameEvents.Collections.GameEvent_ActorAction","GetLog")]
 public static string ActorAction(ref GameEvent_ActorAction self,string name){return string.Format("{0} {1} {2} of {3} at {4}",self.SourceActor?.Id,name,self.Quantity,self.TargetActor?.Id,self.LocationActor?.Id);}
 [Restores("Core.GameEvents.Collections.GameEvent_SOAction","GetLog")]
 public static string SOAction(ref GameEvent_SOAction self,string name){return string.Format("{0}, {1} {2} -> {3}",self.AgentActor?.Id,self.OwnerActor?.Id,name,self.Target);}
}}
