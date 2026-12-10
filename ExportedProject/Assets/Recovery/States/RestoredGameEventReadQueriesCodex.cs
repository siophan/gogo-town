using System;using Core.GameEvents;using Core.GameEvents.Collections;using Core.Utils;
namespace GGT.Recovery.States {public static class RestoredGameEventReadQueriesCodex {
 [Restores("Core.GameEvents.GameEventManager","GetEventFromId")]
 public static bool FromId<E,N>(GameEventManager self,UID id,out N result)where E:IGameEvent where N:Enum {foreach(var collection in self.Collections){if(collection.EventType==typeof(E)&&collection.TryGetValue(id,out var data)&&Enum.TryParse(typeof(N),Core.GameEvents.GameEventCollection.Data.__f_m_name(data),true,out var parsed)){result=(N)parsed;return true;}}result=default;return false;}
 [Restores("Core.GameEvents.GameEventManager","TryGetGenericEvent")]
 public static bool Generic(GameEventManager self,EGenericEventTypes type,out GameEventCollection_Generic.Data result){foreach(var collection in self.GenericCollections)foreach(var data in collection.m_values)if(data.EventType==type){result=data;return true;}result=null;return false;}
}}
