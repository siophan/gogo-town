using System.Collections.Generic;
using Core.GameEvents;
using Core.GameEvents.Collections;
using Core.GameData;
using Core.Utils;

namespace GGT.Recovery.States {
public static class RestoredGameEventRoutingCodex {
 const string M="Core.GameEvents.GameEventManager", C="Core.GameEvents.GameEventCollection`1", G=M+"/EventGroup`1", D="Core.GameEvents.GameEventCollection/Data";
 // Original PE / ISIL: manager fields +80/+88; world instance +96, world +16,
 // GameDataSetup +160, EventCollections +128. No readiness guard on Collections.
 [Restores(M,".ctor")] public static void Manager(GameEventManager self) {
  self.m_data=new Dictionary<GameEventCollection,GameEventManager.CollectionData>();
  self.m_genericEventGroups=new Dictionary<EGenericEventTypes,GameEventManager.GenericEventGroup>();
 }
 [Restores(M,"get_IsReady")] public static bool Ready(GameEventManager self)=>GameDataManager.Instance.m_worldInstanceData.ActiveWorldData;
 [Restores(M,"get_Collections")] public static GameEventCollection[] Collections(GameEventManager self)=>GameDataManager.Instance.m_worldInstanceData.ActiveWorldData.m_gameDataSetup.EventCollections;
 [Restores(M,"GetOrCreateData")] public static GameEventManager.CollectionData Data(GameEventManager self,GameEventCollection source) {
  if(!self.m_data.TryGetValue(source,out var data)) {var dictionary=self.m_data;data=source.CreateCollectionData();dictionary[source]=data;}
  return self.m_data[source];
 }
 [Restores(M,"TryGetCollection")] public static bool Find<T>(GameEventManager self,out T collection) where T:GameEventCollection {
  foreach(var item in self.Collections) {var match=item as T;if((object)match!=null){collection=match;return true;}}
  collection=null;return false;
 }
 [Restores(M,"TryGetCollection")] public static bool Find<T,E>(GameEventManager self,string name,out T collection,out UID id) where T:GameEventCollection<E> where E:IGameEvent {
  foreach(var item in self.Collections){var match=item as T;if((object)match!=null&&match.TryGetUID(name,out id)){collection=match;return true;}}
  id=default;collection=null;return false;
 }
 [Restores(M,"Trigger")] public static void Trigger<T,E>(GameEventManager self,string name,E data) where T:GameEventCollection<E> where E:IGameEvent {
  if(self.IsReady&&self.TryGetCollection<T,E>(name,out var collection,out var id))collection.Trigger(id,data);
 }
 [Restores(M+"/CollectionData`1",".ctor")] public static void CollectionData<E>(GameEventManager.CollectionData<E> self) where E:IGameEvent=>self.EventGroups=new Dictionary<UID,GameEventManager.EventGroup<E>>();
 [Restores(C+"/Collection",".ctor")] public static void Processor<E>(GameEventCollection<E>.Collection self,GameEventCollection<E> source) where E:IGameEvent {
  // The patcher preserves the original base constructor, including EventGroups allocation.
  GameEventCollection<E>.Collection.__f_m_source(self)=source;
 }
 [Restores(C,"Get")] public static GameEventCollection<E>.Collection Get<E>(GameEventCollection<E> self) where E:IGameEvent=>GameEventManager.Instance.GetOrCreateData(self) as GameEventCollection<E>.Collection;
 [Restores(C,"CreateCollectionData")] public static GameEventManager.CollectionData Create<E>(GameEventCollection<E> self) where E:IGameEvent=>new GameEventCollection<E>.Collection(self);
 [Restores(C,"Trigger")] public static void Trigger<E>(GameEventCollection<E> self,UID id,E data) where E:IGameEvent=>self.Get().Trigger(id,data);
 [Restores(C+"/Collection","Trigger")] public static void Dispatch<E>(GameEventCollection<E>.Collection self,UID id,E data) where E:IGameEvent {
  if(self.EventGroups.TryGetValue(id,out var group))group.OnChanged(id,data);
  // Preserve the native network entry. Its wire implementation remains a separate restoration.
  GameEventManager.Instance.NetworkWrite(GameEventCollection<E>.Collection.__f_m_source(self),id,data);
 }
 [Restores(G,"AddListener")] public static void Add<E>(GameEventManager.EventGroup<E> self,GameEventManager.EventGroup<E>.Delegate callback) where E:IGameEvent {
  if(GameEventManager.EventGroup<E>.__f_m_events(self)==null)GameEventManager.EventGroup<E>.__f_m_events(self)=new List<GameEventManager.EventGroup<E>.Delegate>();
  GameEventManager.EventGroup<E>.__f_m_events(self).Add(callback);
 }
 [Restores(G,"RemoveListener")] public static void Remove<E>(GameEventManager.EventGroup<E> self,GameEventManager.EventGroup<E>.Delegate callback) where E:IGameEvent=>GameEventManager.EventGroup<E>.__f_m_events(self)?.Remove(callback);
 [Restores(G,"AddGenericListener")] public static void AddCommon<E>(GameEventManager.EventGroup<E> self,GameEventManager.CommonDelegate callback) where E:IGameEvent {
  if(GameEventManager.EventGroup<E>.__f_m_genericDelegates(self)==null)GameEventManager.EventGroup<E>.__f_m_genericDelegates(self)=new List<GameEventManager.CommonDelegate>();
  GameEventManager.EventGroup<E>.__f_m_genericDelegates(self).Add(callback);
 }
 [Restores(G,"RemoveGenericListener")] public static void RemoveCommon<E>(GameEventManager.EventGroup<E> self,GameEventManager.CommonDelegate callback) where E:IGameEvent=>GameEventManager.EventGroup<E>.__f_m_genericDelegates(self)?.Remove(callback);
 [Restores(G,"OnChanged")] public static void Changed<E>(GameEventManager.EventGroup<E> self,UID id,E data) where E:IGameEvent {
  if(GameEventManager.EventGroup<E>.__f_m_events(self)!=null)
   for(int i=GameEventManager.EventGroup<E>.__f_m_events(self).Count-1;i>=0;i--)GameEventManager.EventGroup<E>.__f_m_events(self)[i]?.Invoke(id,data);
  if(GameEventManager.EventGroup<E>.__f_m_genericDelegates(self)!=null&&GameEventManager.EventGroup<E>.__f_m_genericDelegates(self).Count>0){
   // One boxed event shared by all common listeners; typed listeners run first in reverse order.
   int count=GameEventManager.EventGroup<E>.__f_m_genericDelegates(self).Count;IGameEvent boxed=data;
   for(int i=count-1;i>=0;i--)GameEventManager.EventGroup<E>.__f_m_genericDelegates(self)[i]?.Invoke(id,boxed);
  }
 }
 [Restores(C,"AddEventListener")] public static void Add<E>(GameEventCollection<E> self,UID id,GameEventManager.EventGroup<E>.Delegate callback) where E:IGameEvent {
  var processor=self.Get();if(!processor.EventGroups.TryGetValue(id,out var group))processor.EventGroups[id]=new GameEventManager.EventGroup<E>();
  processor.EventGroups[id].AddListener(callback);
 }
 [Restores(C,"AddEventListener")] public static void Add<E>(GameEventCollection<E> self,UID id,GameEventManager.CommonDelegate callback) where E:IGameEvent {
  var processor=self.Get();if(!processor.EventGroups.TryGetValue(id,out var group)){group=new GameEventManager.EventGroup<E>();processor.EventGroups[id]=group;}
  group.AddGenericListener(callback);
 }
 [Restores(C,"RemoveEventListener")] public static void Remove<E>(GameEventCollection<E> self,UID id,GameEventManager.EventGroup<E>.Delegate callback) where E:IGameEvent {
  var processor=self.Get();if(processor.EventGroups.ContainsKey(id))processor.EventGroups[id].RemoveListener(callback);
 }
 [Restores(C,"RemoveEventListener")] public static void Remove<E>(GameEventCollection<E> self,UID id,GameEventManager.CommonDelegate callback) where E:IGameEvent {
  var processor=self.Get();if(processor.EventGroups.TryGetValue(id,out var group))group.RemoveGenericListener(callback);
 }
 [Restores(D,"get_ID")]public static UID Id(GameEventCollection.Data self)=>GameEventCollection.Data.__f_m_id(self);
 [Restores(D,"set_ID")]public static void Id(GameEventCollection.Data self,UID value)=>GameEventCollection.Data.__f_m_id(self)=value;
 [Restores(D,"get_DebugName")]public static string Name(GameEventCollection.Data self)=>GameEventCollection.Data.__f_m_name(self);
 [Restores("Core.GameEvents.Collections.GameEvent_Tally","Trigger")]public static void Tally(string name,int actor,int amount,UID item) {
  var data=new GameEvent_Tally{AgentActor=IGameEventActor.Resolve(actor),Source=item,Quantity=amount};
  GameEventManager.Instance.Trigger<GameEventCollection_Tally,GameEvent_Tally>(name,data);
 }
}
}
