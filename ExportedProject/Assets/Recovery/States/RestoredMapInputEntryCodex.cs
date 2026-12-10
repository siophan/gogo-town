using Core.Conditions;using Core.Conditions.Common;using Core.GameData;using Core.GameData.Data;using Core.GameLogic;using Core.Logic.Elements;using Core.Managers.Common;using Core.UI.PlayerModules;
namespace GGT.Recovery.States {public static class RestoredMapInputEntryCodex {
 const string T="Core.Logic.Elements.LogicElement_JumpToPhoneApp";
 [Restores(T,"CanExecute")]public static bool CanExecute<T>(LogicElement_JumpToPhoneApp self,T a_owner)where T:ILogicOwner=>self.CanOpen(a_owner.Agent);
 [Restores(T,"CanOpen")]public static bool CanOpen(LogicElement_JumpToPhoneApp self,int a_agentId)=>GameDataManager.Instance.TryGetData<GameData_Inventory_Apps>(out var apps)&&(apps.IsInstalled(a_agentId,LogicElement_JumpToPhoneApp.__f_m_phoneApp(self))||apps.IsReadyToInstall(a_agentId,LogicElement_JumpToPhoneApp.__f_m_phoneApp(self)));
 [Restores(T,"Execute")]public static bool Execute<T>(LogicElement_JumpToPhoneApp self,T a_owner,TimeManager.LocalTimeTicker a_time,out bool a_success)where T:ILogicOwner {if(IUIStack.IsPauseMenuOpen(a_owner.Agent))a_success=false;else{IUIStack.OpenAndBind(Core.Data.TypeRef.__f_m_type(LogicElement_JumpToPhoneApp.__f_m_phoneApp(self).m_menuRef),a_owner.Agent,a_owner.Owner);a_success=true;}return true;}
 [Restores("Core.Conditions.Common.Condition_IsAppInstalled","EvaluateInternal")]public static bool Installed(Condition_IsAppInstalled self,ConditionElement.StateData a_stateData)=>GameDataManager.Instance.TryGetData<GameData_Inventory_Apps>(out var apps)&&apps.IsInstalled(a_stateData.Agent,Condition_IsAppInstalled.__f_m_phoneAppDef(self));
}}
