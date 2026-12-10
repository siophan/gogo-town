using Core.GameData;using Core.GameData.Data;using Core.UI;using Core.UI.Menus.Phone;using UnityEngine;
namespace GGT.Recovery.States {public static class RestoredUIPhoneInstallCodex {
 const string T="Core.UI.Menus.Phone.UIV_AppInstall";
 [Restores(T,"get_HasPendingInstall")]public static bool Pending(UIV_AppInstall self)=>self.m_target;
 [Restores(T,"TerminateInstall")]public static void Terminate(UIV_AppInstall self){self.m_target=null;self.m_isInstalling=false;self.Deactivate(false);}
 [Restores(T,"OnDeactivateInternal")]public static void Deactivate(UIV_AppInstall self,bool a_saveDesiredState){self.m_isInstalling=false;GGT.Recovery.UI.RestoredUIVisualBase.OnDeactivateInternal(self,a_saveDesiredState);}
 [Restores(T,"DoUpdateInternal")]public static void Update(UIV_AppInstall self,float a_deltaTime){if(!self.m_isInstalling)return;self.m_installProgress+=a_deltaTime;var parent=self.m_progressBar.transform.parent as RectTransform;var ratio=self.m_installProgress/1.2f;var rect=self.m_progressBar.rectTransform;rect.sizeDelta=new Vector2(parent.rect.width*Mathf.Clamp01(ratio),0f);if(ratio>=1f){self.m_isInstalling=false;self.OnInstallComplete();}}
 [Restores(T,"OnInstallComplete")]public static void Complete(UIV_AppInstall self){GameDataManager.Instance.TryGetData<GameData_Inventory_Apps>(out var apps);apps.MarkAsSeen(self.OwnerActorId,self.m_target);self.Deactivate(false);(self.m_parent as UIMenu_Phone).OnInstallComplete();self.m_target=null;}
}}
