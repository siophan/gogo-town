using Core.GameEvents;using Core.GameEvents.Collections;using Core.GameLogic;
namespace GGT.Recovery.States {public static class RestoredGameEventUnconditionalValidationCodex {
 [Restores("Core.GameEvents.Collections.GameEvent_Trigger/Logic","IsValid")]
 public static bool Trigger(ref GameEvent_Trigger.Logic self,IGameEvent data,Blackboard.Instance blackboard){return true;}
 [Restores("Core.GameEvents.Collections.GameEvent_UID/Logic","IsValid")]
 public static bool UID(ref GameEvent_UID.Logic self,IGameEvent data,Blackboard.Instance blackboard){return true;}
}}
