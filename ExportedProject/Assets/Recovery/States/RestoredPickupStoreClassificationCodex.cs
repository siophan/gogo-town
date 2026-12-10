using Core.Actors;using Core.Actors.Actions;using Core.Actors.Modules;using Core.Actors.Modules.Interaction;using Core.Actors.Modules.Inventories;using Core.Actors.Types;using Core.Data;using Core.GameLogic;
namespace GGT.Recovery.States {public static class RestoredPickupStoreClassificationCodex {
 const string T="Core.GameLogic.GlobalVars_Logic";
 [Restores(T,"IsValidPickupAction")]public static bool ValidPickup(PotentialAction a_action,out int a_storageId){
  a_storageId=a_action.AgentId;
  if(ActorManager.Instance.GetActorType(a_action.OwnerId) is ItemActorType)return true;
  int storageId=InventoryModuleHelper.GetOutputStorage(a_action.OwnerId);
  if(storageId>0){a_storageId=storageId;var storage=StorageModule.Components.Get(storageId);return storage.StoredItems.Count!=0;}
  if(GrowModule.Components.TryGet(a_action.OwnerId,out var grow))return true;
  if(StorageModule.Components.TryGetInChildren(a_action.OwnerId,out var child,out int childId)){a_storageId=childId;return child.StoredItems.Count!=0;}
  return false;
 }
 [Restores(T,"IsPickupAction")]public static bool Pickup(PotentialAction a_action,out int a_storageId)=>GlobalVars_Logic.IsValidPickupAction(a_action,out a_storageId)&&GlobalVariableManager.Get<GlobalVars_Logic>().PickupArchetypes.Contains(a_action.Archetype);
 [Restores(T,"IsValidStoreAction")]public static bool ValidStore(PotentialAction a_action,out int a_storageId){
  a_storageId=a_action.AgentId;var storage=StorageModule.Components.Get(a_action.AgentId);if(storage.StoredItems.Count==0)return false;
  int storageId=InventoryModuleHelper.GetInputStorage(a_action.OwnerId);if(storageId>0){a_storageId=storageId;return true;}
  if(StorageModule.Components.TryGetInChildren(a_action.OwnerId,out var child,out int childId)){a_storageId=childId;return true;}return false;
 }
 [Restores(T,"IsStoreAction")]public static bool Store(PotentialAction a_action,out int a_storageId)=>GlobalVars_Logic.IsValidStoreAction(a_action,out a_storageId)&&GlobalVariableManager.Get<GlobalVars_Logic>().StoreArchetypes.Contains(a_action.Archetype);
}}
