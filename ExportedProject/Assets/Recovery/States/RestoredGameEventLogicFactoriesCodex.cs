using Core.GameEvents;using Core.GameEvents.Collections;
namespace GGT.Recovery.States {public static class RestoredGameEventLogicFactoriesCodex {
 [Restores("Core.GameEvents.Collections.GameEvent_UID","GetLogicEvent")]
 public static ILogicEvent UidLogic(ref GameEvent_UID self){return default(GameEvent_UID.Logic);}
 [Restores("Core.GameEvents.Collections.GameEvent_Trigger","GetLogicEvent")]
 public static ILogicEvent TriggerLogic(ref GameEvent_Trigger self){return default(GameEvent_Trigger.Logic);}
 [Restores("Core.GameEvents.Collections.GameEvent_Tally","GetLogicEvent")]
 public static ILogicEvent TallyLogic(ref GameEvent_Tally self){return default(GameEvent_Tally.Logic);}
}}
