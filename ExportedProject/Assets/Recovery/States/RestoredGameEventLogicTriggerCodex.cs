using System;using Core.Common;using Core.GameEvents;using Core.GameEvents.Collections;using Core.GameLogic;
namespace GGT.Recovery.States {public static class RestoredGameEventLogicTriggerCodex {
 [Restores("Core.GameEvents.ILogicEvent`2","Core.GameEvents.ILogicEvent.Trigger")]
 public static void Trigger<C,E,T>(ILogicEvent<C,E> self,UIDCollectionBase<GameEventCollection.Data>.Ref reference,T owner)where C:GameEventCollection<E> where E:IGameEvent where T:ILogicOwner {var created=self.Create(owner);if(!(created is E))throw new Exception(string.Format("Exception trying to cast {0} as {1}",created.GetType(),typeof(E)));GameEventManager.Instance.Trigger<C,E>(reference,(E)created);}
 [Restores("Core.GameEvents.Collections.GameEvent_Trigger/Logic","Create")]
 public static IGameEvent Create<T>(ref GameEvent_Trigger.Logic self,T owner)where T:ILogicOwner {return default(GameEvent_Trigger);}
}}
