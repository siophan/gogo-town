using Core.Common;using Core.GameEvents;
namespace GGT.Recovery.States {public static class RestoredGameEventRefSubscriptionsCodex {
 [Restores("Core.GameEvents.GameEventManager","AddEventListener")]
 public static void Add(GameEventManager self,UIDCollectionBase<GameEventCollection.Data>.Ref reference,GameEventManager.CommonDelegate callback){if(self.TryGetCollectionBase(reference.CollectionId,out var collection))collection.AddEventListener(reference.ItemId,callback);}
 [Restores("Core.GameEvents.GameEventManager","RemoveEventListener")]
 public static void Remove(GameEventManager self,UIDCollectionBase<GameEventCollection.Data>.Ref reference,GameEventManager.CommonDelegate callback){if(self.TryGetCollectionBase(reference.CollectionId,out var collection))collection.RemoveEventListener(reference.ItemId,callback);}
}}
