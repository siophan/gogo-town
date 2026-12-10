using Core.Actors.Actions;using Core.Actors.Modules;using Core.Networking;using Core.Sim.Systems;
namespace GGT.Recovery.States
{
 public static class RestoredPlayerAutoActionCodex
 {
  // ActionTargetModule.Component.TryProcessAutoInput: native 0x180DA6DA0.
  [Restores("Core.Actors.Modules.ActionTargetModule/Component","TryProcessAutoInput")]
  public static bool Process(ref ActionTargetModule.Component self,int agentId)
  {
   var agent=ActionTargetModule.Component.Components.Get(agentId);
   if(self.PotentialActions==null)return false;
   foreach(var pair in agent.PotentialActions)
   {
    var actions=pair.Value;
    for(int i=0;i<actions.Count;i++)
    {
     var action=actions[i];
     if(action.OwnerId!=self.TargetActorId||action.ExecutionState!=PotentialAction.EExecutionState.Valid||!action.IsAutoExecutable())continue;
     if(!NetworkState.IsOnlineCoopClient)
     {
      int source=action.SourceGUID,owner=action.OwnerId;
      var variables=action.GetVariableGroup(false);
      LogicSystem.Execute(source,owner,agentId,variables);
     }
     return true;
    }
   }
   return false;
  }
 }
}
