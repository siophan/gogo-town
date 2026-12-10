using Core.Common;using Core.GameEvents;using Core.GameLogic;
namespace GGT.Recovery.States {public static class RestoredGameEventReferenceCodex {
 const string R="Core.GameEvents.GameEventRef";
 [Restores(R,"get_GameEvent")]public static ILogicEvent Logic(ref GameEventRef self){return GameEventRef.__f_m_gameEvent(ref self);}
 [Restores(R,"get_Event")]public static UIDCollectionBase<GameEventCollection.Data>.Ref Reference(ref GameEventRef self){return GameEventRef.__f_m_event(ref self);}
 [Restores(R,"Trigger")]public static void Trigger<T>(ref GameEventRef self,T owner)where T:ILogicOwner{var logic=GameEventRef.__f_m_gameEvent(ref self);if(logic!=null)logic.Trigger(GameEventRef.__f_m_event(ref self),owner);}
}}
