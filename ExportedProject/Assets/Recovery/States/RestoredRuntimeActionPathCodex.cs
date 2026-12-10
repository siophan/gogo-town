using System;
using Core.Actors.Actions;
using Core.Actors.Modules;
using Core.GameLogic;
using Core.Managers;
using Core.Data;
namespace GGT.Recovery.States {
 public static class RestoredRuntimeActionPathCodex {
  const string T="Core.Actors.Actions.RuntimeActionPath";
  [Restores(T,"ToString")]
  public static string Describe(ref RuntimeActionPath self){switch((int)RuntimeActionPath.__f_m_pathType(ref self)){case 0:return string.Format("[ActionDef Path] Target:{0}. SourceGUID:{1}, LogicIndex: {2}, Variable Group UID {3}",self.OwnerId,self.SourceGUID,self.LogicIndex,self.VariableGroupUID);case 1:return string.Format("[Inline Path] Target:{0}. SourceGUID:{1}, Variable Group UID {2}",self.OwnerId,self.SourceGUID,self.VariableGroupUID);default:throw new ArgumentOutOfRangeException();}}
  [Restores(T,"FromPotentialAction")]
  public static RuntimeActionPath From(PotentialAction action){
   var path=new RuntimeActionPath();
   switch((int)action.Mode){case 0:RuntimeActionPath.__f_m_pathType(ref path)=RuntimeActionPath.EPathType.ActionDef;break;case 1:RuntimeActionPath.__f_m_pathType(ref path)=RuntimeActionPath.EPathType.Inline;break;default:throw new ArgumentOutOfRangeException();}
   path.OwnerId=action.OwnerId;path.SourceGUID=action.SourceGUID;path.LogicIndex=-1;path.VariableGroupUID=action.GetVariableGroup(false).GUID;
   if(ActionsModule.Components.TryGet(path.OwnerId,out var component)&&(int)action.Mode==0){var logic=PotentialAction.__f_m_actionDefinition(action).Action.Logic;if(logic!=null)for(int i=0;i<logic.Length;i++)if(logic[i]!=null&&logic[i].Equals(PotentialAction.__f_m_logic(action))){path.LogicIndex=i;break;}}
   return path;
  }
  [Restores(T,"TryResolveActionDefinition")]
  public static bool Definition(ref RuntimeActionPath self,out ActionsModule.ActionDefinition definition){
   GlobalVariableManager.TryGet(out GlobalVars_Logic globals);
   if(globals.TryResolveActionDefinition(self.SourceGUID,out definition))return true;
   if(ActionsModule.Components.TryGet(self.OwnerId,out var component))foreach(var action in ActionsModule.__f_m_actions(component.Source))if(action.GUID==self.SourceGUID){definition=action;return true;}
   Core.Debugging.Log.Error(string.Format("Couldn't resolve {0}, so using aggressive check",self),null);
   if(globals.TryResolveActionDefinition(self.VariableGroupUID,(int)RuntimeActionPath.__f_m_pathType(ref self),self.LogicIndex,out definition))return true;
   definition=null;return false;
  }
  [Restores(T,"TryResolve")]
  public static bool Resolve(ref RuntimeActionPath self,int player,out ActionsModule.ActionDefinition definition,out ActionDef.ActionLogic logic,out LogicGroup.VariableGroup group){
   definition=null;logic=null;group=null;
   if(!self.TryResolveActionDefinition(out definition))return false;
   switch((int)RuntimeActionPath.__f_m_pathType(ref self)){
    case 0:if(!definition.Action||self.LogicIndex<0||self.LogicIndex>=definition.Action.Logic.Length)return false;logic=definition.Action.Logic[self.LogicIndex];if(!ActionDef.ActionLogic.__f_m_logic(logic))return false;group=ActionDef.ActionLogic.__f_m_logic(logic).VariableGroup;return true;
    case 1:group=definition.VariableGroup;return true;
    default:throw new ArgumentOutOfRangeException();
   }
  }
 }
}
