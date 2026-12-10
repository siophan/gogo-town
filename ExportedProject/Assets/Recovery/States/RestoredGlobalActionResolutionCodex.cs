using System;
using System.Collections.Generic;
using Core.Actors.Modules;
using Core.GameLogic;
using Core.Utils;
namespace GGT.Recovery.States {
 public static class RestoredGlobalActionResolutionCodex {
  [Restores("Core.GameLogic.GlobalVars_Logic","TryGetActionDefinition")]
  public static bool OwnById(GlobalVars_Logic self,int id,out ActionsModule.ActionDefinition definition){self.BuildGlobalActionDefinitionCache();foreach(var action in self.m_globalActionDefinitions)if(action.GUID==id){definition=action;return true;}definition=null;return false;}
  [Restores("Core.GameLogic.GlobalVars_Logic","GetActionDefinitions")]
  public static void OwnDefinitions(GlobalVars_Logic self,ref List<ActionsModule.ActionDefinition> definitions){self.BuildGlobalActionDefinitionCache();definitions.AddRange(self.m_globalActionDefinitions);}

  [Restores("Core.GameLogic.GlobalVars_Logic","TryResolveActionDefinition")]
  public static bool ById(GlobalVars_Logic self,int id,out ActionsModule.ActionDefinition definition){
   self.BuildCache();
   foreach(var holder in self.m_actionDefHolders)if(holder.TryGetActionDefinition(id,out definition))return true;
   definition=null;return false;
  }
  [Restores("Core.GameLogic.GlobalVars_Logic","TryResolveActionDefinition")]
  public static bool ByGroup(GlobalVars_Logic self,UID group,int mode,int index,out ActionsModule.ActionDefinition definition){
   self.BuildCache();
   using(ThreadSafeListPool<ActionsModule.ActionDefinition>.Get(out var definitions)){
    foreach(var holder in self.m_actionDefHolders){
     definitions.Clear();holder.GetActionDefinitions(ref definitions);
     foreach(var action in definitions){
      if((int)action.Mode!=mode)continue;
      switch((int)action.Mode){
       case 0:
        if(!action.Action||index<0||index>=action.Action.Logic.Length)continue;
        if(Core.Actors.Actions.ActionDef.ActionLogic.__f_m_logic(action.Action.Logic[index]).VariableGroup.GUID!=group)continue;
        definition=action;return true;
       case 1:
        if(action.VariableGroup==null||action.VariableGroup.GUID!=group)continue;
        definition=action;return true;
       default:throw new ArgumentOutOfRangeException();
      }
     }
    }
   }
   definition=null;return false;
  }
 }
}
