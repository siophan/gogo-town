using Core.GameEvents;using Core.Utils;
namespace GGT.Recovery.States {
public static class RestoredGameEventSubscriptionsCodex {
 const string M="Core.GameEvents.GameEventManager";
 // Native manager listener overloads intentionally query collections without IsReady.
 [Restores(M,"AddEventListener")]public static void Add<C,E>(GameEventManager self,UID id,GameEventManager.EventGroup<E>.Delegate callback)where C:GameEventCollection<E> where E:IGameEvent {
  if(self.TryGetCollection<C>(out var source))source.AddEventListener(id,callback);
 }
 [Restores(M,"RemoveEventListener")]public static void Remove<C,E>(GameEventManager self,UID id,GameEventManager.EventGroup<E>.Delegate callback)where C:GameEventCollection<E> where E:IGameEvent {
  if(self.TryGetCollection<C>(out var source))source.RemoveEventListener(id,callback);
 }
 [Restores(M,"AddEventListener")]public static void Add<C,E>(GameEventManager self,string name,GameEventManager.EventGroup<E>.Delegate callback)where C:GameEventCollection<E> where E:IGameEvent {
  if(self.TryGetCollection<C,E>(name,out var source,out var id))source.AddEventListener(id,callback);
 }
 [Restores(M,"RemoveEventListener")]public static void Remove<C,E>(GameEventManager self,string name,GameEventManager.EventGroup<E>.Delegate callback)where C:GameEventCollection<E> where E:IGameEvent {
  if(self.TryGetCollection<C,E>(name,out var source,out var id))source.RemoveEventListener(id,callback);
 }
}
}
