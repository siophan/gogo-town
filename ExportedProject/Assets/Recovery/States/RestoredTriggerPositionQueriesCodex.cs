using Core.Actors.Actions;using Core.Actors.Actions.Positions;using Core.Actors.Modules;using Core.Actors.Modules.Interaction;using Core.GameData;using Core.Managers;
namespace GGT.Recovery.States {public static class RestoredTriggerPositionQueriesCodex {
 const string T="Core.Actors.Actions.Positions.TriggerPosition";
 [Restores(T,"get_Default")]public static TriggerPosition Default(){if(!SingletonManager<GameDataManager>.s_instance||!GameDataManager.Instance.m_worldInstanceData.ActiveWorldData)return default;return GameDataManager.Instance.m_worldInstanceData.ActiveWorldData.DefaultTriggerPosition;}
 [Restores(T,"GetTriggerPosition")]public static TriggerPosition Potential(PotentialAction a_potentialAction)=>TriggerPosition.GetTriggerPosition(a_potentialAction.OwnerId);
 [Restores(T,"GetTriggerPosition")]public static TriggerPosition Position(int a_ownerId,ActionPosition a_position)=>a_position.TriggerPosition.Override?a_position.TriggerPosition.Value:TriggerPosition.GetTriggerPosition(a_ownerId);
 [Restores(T,"GetTriggerPosition")]public static TriggerPosition Owner(int a_ownerId){
  if(StorageModule.Component.Components.TryGet(a_ownerId,out var storage)&&StorageModule.__f_m_addDefaultActions(storage.Source)&&storage.Source.DefaultTriggerPosition.Override)return storage.Source.DefaultTriggerPosition.Value;
  if(ActionsModule.Components.TryGet(a_ownerId,out var actions)&&actions.Source.DefaultTriggerPosition.Override)return actions.Source.DefaultTriggerPosition.Value;
  if(ActionPositionModule.TryGet(a_ownerId,out var module)&&module.TriggerPosition.Override)return module.TriggerPosition.Value;
  return TriggerPosition.GetTriggerPositionFallback(a_ownerId);
 }
 [Restores(T,"GetTriggerPosition")]public static TriggerPosition Guid(int a_ownerId,int a_sourceGuid){if(ActionsModule.Components.TryGet(a_ownerId,out var actions)){foreach(var action in ActionsModule.__f_m_actions(actions.Source))if(action.GUID==a_sourceGuid&&action.DefaultTriggerPosition.Override)return action.DefaultTriggerPosition.Value;}return TriggerPosition.GetTriggerPosition(a_ownerId);}
 [Restores(T,"GetTriggerPosition")]public static TriggerPosition ActionPosition(int a_ownerId,ActionsModule.ActionDefinition a_action,ActionPosition a_position)=>a_position.TriggerPosition.Override?a_position.TriggerPosition.Value:TriggerPosition.GetTriggerPosition(a_ownerId,a_action);
}}
