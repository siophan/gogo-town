using System;using Core.Common;using Core.GameEvents;using Core.GameEvents.Collections;using Core.Tools.Extensions;using Core.Utils;using UnityEngine;
namespace GGT.Recovery.States {public static class RestoredGameEventRefRoutingCodex {
 const string M="Core.GameEvents.GameEventManager";
 [Restores(M,"TryGetCollection")]
 public static bool Find(GameEventManager self,UIDCollectionBase<GameEventCollection.Data>.Ref reference,out GameEventCollection result){foreach(var item in self.Collections)if(item.ID==reference.CollectionId){result=item;return true;}result=null;return false;}
 [Restores(M,"TryGetCollection")]
 public static bool Find<T,E>(GameEventManager self,UIDCollectionBase<GameEventCollection.Data>.Ref reference,out T result)where T:GameEventCollection<E> where E:IGameEvent{foreach(var item in self.Collections){if(item.ID!=reference.CollectionId)continue;var typed=item as T;if((object)typed!=null){result=typed;return true;}Core.Debugging.Log.Error(string.Format("TryGetCollection, Invalid Type for collection {0}. Looking for {1}, found {2}",reference.CollectionId,typeof(T),TypeExtensions.GetFriendlyName(item.GetType())),null);Debug.LogException(new Exception("Invalid Collection Type"));}result=null;return false;}
 [Restores(M,"TryGetCollectionBase")]
 public static bool Find(GameEventManager self,UID id,out GameEventCollection result){foreach(var item in self.Collections)if(item.ID==id){result=item;return true;}result=null;return false;}
 [Restores(M,"Trigger")]
 public static void Trigger<T,E>(GameEventManager self,UIDCollectionBase<GameEventCollection.Data>.Ref reference,E data)where T:GameEventCollection<E> where E:IGameEvent{if(self.IsReady&&self.TryGetCollection<T,E>(reference,out var collection))collection.Trigger(reference.ItemId,data);}
 [Restores("Core.GameEvents.Collections.GameEvent_Tally","Trigger")]
 public static void Tally(UIDCollectionBase<GameEventCollection.Data>.Ref reference,int actor,int quantity,UID source){var data=new GameEvent_Tally{AgentActor=IGameEventActor.Resolve(actor),Quantity=quantity,Source=source};GameEventManager.Instance.Trigger<GameEventCollection_Tally,GameEvent_Tally>(reference,data);}
}}
