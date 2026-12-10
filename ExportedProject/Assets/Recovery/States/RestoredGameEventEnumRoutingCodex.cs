using System;using Core.GameEvents;using Core.GameEvents.Collections;using Core.Utils;
namespace GGT.Recovery.States {
public static class RestoredGameEventEnumRoutingCodex {
 const string M="Core.GameEvents.GameEventManager",C="Core.GameEvents.GameEventCollection`1";
 [Restores(M,"TryGetCollection")]public static bool Find<T,E,N>(GameEventManager self,N name,out T collection,out UID id)where T:GameEventCollection<E> where E:IGameEvent where N:Enum=>self.TryGetCollection<T,E>(name.ToString(),out collection,out id);
 [Restores(M,"AddEventListener")]public static void Add<T,E,N>(GameEventManager self,N name,GameEventManager.EventGroup<E>.Delegate callback)where T:GameEventCollection<E> where E:IGameEvent where N:Enum {
  if(self.TryGetCollection<T,E,N>(name,out var source,out var id))source.AddEventListener(id,callback);
 }
 [Restores(M,"RemoveEventListener")]public static void Remove<T,E,N>(GameEventManager self,N name,GameEventManager.EventGroup<E>.Delegate callback)where T:GameEventCollection<E> where E:IGameEvent where N:Enum {
  if(self.TryGetCollection<T,E,N>(name,out var source,out var id))source.RemoveEventListener(id,callback);
 }
 [Restores("Core.GameEvents.Collections.GameEvent_Tally","Trigger")]public static void Tally(GameEventTypes.GGT_GameEvents_Tally name,int actor,int amount,UID item)=>GameEvent_Tally.Trigger(name.ToString(),actor,amount,item);
 [Restores(C,"get_EventType")]public static Type EventType<E>(GameEventCollection<E> self)where E:IGameEvent=>typeof(E);
 [Restores(C,"TryGetData")]public static bool TryData<E>(GameEventCollection<E> self,string name,out GameEventCollection.Data data)where E:IGameEvent {
  foreach(var entry in self.m_values)if(GameEventCollection.Data.__f_m_name(entry)==name){data=entry;return true;}
  data=null;return false;
 }
 [Restores(C,"AddEventListener")]public static void Add<E,N>(GameEventCollection<E> self,N name,GameEventManager.EventGroup<E>.Delegate callback)where E:IGameEvent where N:Enum {
  if(self.TryGetData(name.ToString(),out var entry))self.AddEventListener(entry.ID,callback);
  else throw new Exception(string.Format("No enum value {0} on {1}",name,self));
 }
 [Restores(C,"RemoveEventListener")]public static void Remove<E,N>(GameEventCollection<E> self,N name,GameEventManager.EventGroup<E>.Delegate callback)where E:IGameEvent where N:Enum {
  if(self.TryGetData(name.ToString(),out var entry))self.RemoveEventListener(entry.ID,callback);
  else throw new Exception(string.Format("No enum value {0} on {1}",name,self));
 }
}
}
