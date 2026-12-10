using Core.Common;using Core.GameEvents;using Core.GameEvents.Collections;using Core.Utils;
namespace GGT.Recovery.States {public static class RestoredGameEventStaticWrappersCodex {
 [Restores("Core.GameEvents.Collections.GameEvent_Trigger","Trigger")]
 public static void Trigger(GameEventTypes.GGT_GameEvents_Trigger id){var manager=GameEventManager.Instance;manager.Trigger<GameEventCollection_Trigger,GameEvent_Trigger>(id.ToString(),default);}
 [Restores("Core.GameEvents.Collections.GameEvent_UID","Trigger")]
 public static void Uid(GameEventTypes.GGT_GameEvents_UID id,UID value,int actor){var manager=GameEventManager.Instance;manager.Trigger<GameEventCollection_UID,GameEvent_UID>(id.ToString(),new GameEvent_UID(value,actor));}
 [Restores("Core.GameEvents.Collections.GameEvent_Actor","Trigger")]
 public static void Actor(string name,int actor){var manager=GameEventManager.Instance;var value=new GameEvent_Actor{SourceActor=IGameEventActor.Resolve(actor)};manager.Trigger<GameEventCollection_Actor,GameEvent_Actor>(name,value);}
 [Restores("Core.GameEvents.Collections.GameEvent_ActorAction","Trigger")]
 public static void ActorAction(string name,int source,int target,int location,int quantity){var manager=GameEventManager.Instance;var value=new GameEvent_ActorAction{SourceActor=IGameEventActor.Resolve(source),TargetActor=IGameEventActor.Resolve(target),LocationActor=IGameEventActor.Resolve(location),Quantity=quantity};manager.Trigger<GameEventCollection_ActorAction,GameEvent_ActorAction>(name,value);}
 [Restores("Core.GameEvents.Collections.GameEvent_ActorAction","Trigger")]
 public static void ActorAction(GameEventTypes.GGT_GameEvents_ActorAction id,int source,int target,int location,int quantity){GameEvent_ActorAction.Trigger(id.ToString(),source,target,location,quantity);}
 [Restores("Core.GameEvents.Collections.GameEvent_SOAction","Trigger")]
 public static void SOAction<T>(string name,int agent,int owner,T target)where T:ScriptableObjectWithGUID{var value=new GameEvent_SOAction{AgentActor=IGameEventActor.Resolve(agent),OwnerActor=IGameEventActor.Resolve(owner),Target=target};GameEventManager.Instance.Trigger<GameEventCollection_SOAction,GameEvent_SOAction>(name,value);}
}}
