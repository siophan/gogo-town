using Core.Actors;using Core.Events;using Core.GameData.Data;using Core.Grids;using Core.Input.Wrapper;using Core.Managers;using Core.UI.Map;
namespace GGT.Recovery.States {
 public static class RestoredMapRegistrationCodex {
  const string T="Core.UI.Map.UIV_Map";
  [Restores(T,"get_CanChangeFilters")]public static bool CanChange(UIV_Map self)=>self.m_filters;
  [Restores(T,"RegisterEventsInternal")]
  public static void Register(UIV_Map self){
   SingletonManager<GridManager>.Instance.OnLevelChanged.AddListener(self.EVENT_HandleOnLevelChanged);
   SingletonManager<GridManager>.Instance.OnActorLevelChanged.AddListener(self.EVENT_HandleOnActorLevelChanged);
   SingletonManager<ActorManager>.Instance.OnActorCreated.AddListener(self.EVENT_OnActorCreated);
   SingletonManager<ActorManager>.Instance.OnActorDestroying.AddListener(self.EVENT_HandleOnActorDestroyed);
   GlobalEvents.OnPropMoved.AddListener(self.EVENT_UpdateActor);
   GlobalEvents.OnTerrainStateChanged.AddListener(self.EVENT_OnStateChange);
   if(self.CanChangeFilters){
    GameData_MapFilters.OnFilterChanged.AddListener(self.EVENT_OnFilterChanged);
    self.OwnerPlayer.Actions.AddEventListener(self.m_toggleFilters.action,self.EVENT_OnToggleFilters,PlayerInputActions.EEventType.PERFORMED,false);
    self.m_filterPrompt.OnSubmitted.AddListener(self.EVENT_OnToggleFilters);
   }
  }
  [Restores(T,"DeregisterEventsInternal")]
  public static void Deregister(UIV_Map self){
   SingletonManager<GridManager>.Instance.OnLevelChanged.RemoveListener(self.EVENT_HandleOnLevelChanged);
   SingletonManager<GridManager>.Instance.OnActorLevelChanged.RemoveListener(self.EVENT_HandleOnActorLevelChanged);
   SingletonManager<ActorManager>.Instance.OnActorCreated.RemoveListener(self.EVENT_OnActorCreated);
   SingletonManager<ActorManager>.Instance.OnActorDestroying.RemoveListener(self.EVENT_HandleOnActorDestroyed);
   GlobalEvents.OnPropMoved.RemoveListener(self.EVENT_UpdateActor);
   GlobalEvents.OnTerrainStateChanged.RemoveListener(self.EVENT_OnStateChange);
   if(self.CanChangeFilters){
    GameData_MapFilters.OnFilterChanged.RemoveListener(self.EVENT_OnFilterChanged);
    self.OwnerPlayer.Actions.RemoveEventListener(self.m_toggleFilters.action,self.EVENT_OnToggleFilters,PlayerInputActions.EEventType.PERFORMED,false);
    self.m_filterPrompt.OnSubmitted.RemoveListener(self.EVENT_OnToggleFilters);
   }
  }
 }
}
