using Core.Actors;
using Core.Actors.Actions;
using Core.Actors.Modules;
using Core.Sim.Systems;
namespace GGT.Recovery.States {
 public static class RestoredPlayerActionExecuteCodex {
  [Restores("Core.Sim.Systems.PlayerActionSystem","TryExecute")]
  public static void TryExecute(int player,RuntimeActionPath path){
   int owner=path.OwnerId;
   if(!PlayerActionSystem.CanInteractWithOwner(owner)||!ActionsModule.Components.TryGet(owner,out var actions))return;
   if(path.TryResolve(player,out var definition,out var logic,out var group)){
    if(definition.Disabled||(definition.IgnoreIfHasParent&&Actor.ActorHasParent(owner))||!actions.HasPosition(definition.GUID,player)||!ActionsModule.HasPermissionsForActionDefinition(definition,owner,player))return;
    if(!ActionMapModule.Components.TryGet(player,out var map)||!PlayerActionSystem.CanPerform(player,owner,definition,logic,ActionMapModule.Component.__f_m_activeActionMapInfo(ref map).Map)||!ActionTargetModule.Component.Components.TryGet(player,out var target))return;
    PlayerActionSystem.__f_s_positionCache().Clear();
    if(!PlayerActionSystem.IsTriggerPositionValid(player,owner,definition,actions,null,ref PlayerActionSystem.__f_s_positionCache()))return;
    target.TargetActorId=owner;
    PlayerActionSystem.GetBestPositions(owner,ref target.BestPositions,PlayerActionSystem.__f_s_positionCache());
    target.Commit(true);
    if(LogicSystem.CanExecute(definition.GUID,owner,player,group,out var component))LogicSystem.Execute(owner,player,component);
   }else{
    if(group==null){Core.Debugging.Log.Error(string.Format("Unable to resolve logic to variable group: {0}",path),null);return;}
    if(LogicSystem.CanExecute(path.SourceGUID,owner,player,group,out var component))LogicSystem.Execute(owner,player,component);
   }
  }
 }
}
