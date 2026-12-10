using Core.GameEvents;using Core.GameEvents.Collections;using Core.Utils;
namespace GGT.Recovery.States {public static class RestoredGameEventValueDisplayCodex {
 [Restores("Core.GameEvents.Collections.GameEvent_UID",".ctor")]
 public static void UidCtor(ref GameEvent_UID self,UID id,int actorId){self.Id=id;self.actorId=actorId;}
 [Restores("Core.GameEvents.Collections.GameEvent_UID","GetLog")]
 public static string UidLog(ref GameEvent_UID self,string name){return name;}
 [Restores("Core.GameEvents.Collections.GameEvent_Trigger","GetLog")]
 public static string TriggerLog(ref GameEvent_Trigger self,string name){return name;}
 [Restores("Core.GameEvents.Collections.GameEvent_Actor","GetLog")]
 public static string ActorLog(ref GameEvent_Actor self,string name){return string.Format("{0} {1}",self.SourceActor?.Id,name);}
 [Restores("Core.GameEvents.Collections.GameEvent_Tally","GetLog")]
 public static string TallyLog(ref GameEvent_Tally self,string name){return string.Format("{0} {1} x {2}",name,self.Source,self.Quantity);}
}}
