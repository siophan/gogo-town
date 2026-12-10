using Core.UI;
using Core.UI.Visuals;
using Core.UI.DataTable.Elements;
using Core.UI.Menus.Phone.AppMenus.TownInfo;
using Core.Actors.Modules;
using Core.Managers;
using Core.Actors;
using Core.Utils;
using UnityEngine;
namespace GGT.Recovery.States {
 public static class RestoredLocationWidgetCodex {
  const string T="Core.UI.Menus.Phone.AppMenus.TownInfo.UIV_LocationWidget";
  [Restores(T,"get_ControlVisibilityFromCanvas")]
  public static bool Visibility(UIV_LocationWidget self)=>true;
  [Restores(T,"AddBinds")]
  public static void Add(UIV_LocationWidget self){self.m_label.text="";if(UIV_ActorBind.__bf_BindTarget(self)>0)return;self.m_sameMapContainer.SetActive(false);self.m_offMapContainer.SetActive(false);}
  [Restores(T,"DoLateUpdateInternal")]
  public static void Update(UIV_LocationWidget self,float a_deltaTime){
   if(self.m_active!=UIBehaviour.ETransitioningState.True||!UIHelper.IsVisible(self))return;
   if(!ActorManager.Instance.HasActor(UIV_ActorBind.__bf_BindTarget(self),true)) {self.m_sameMapContainer.SetActive(false);self.m_offMapContainer.SetActive(false);return;}
   if(!PositionModule.Components.TryGet(UIV_ActorBind.__bf_BindTarget(self),out var target))return;
   if(!PositionModule.Components.TryGet(self.OwnerPlayer.ActorId,out var owner))return;
   bool same=target.Level.LevelIndex==owner.Level.LevelIndex;
   self.m_sameMapContainer.SetActive(same);self.m_offMapContainer.SetActive(!same);if(!same)return;
   self.m_label.text=Mathf.RoundToInt(Vector3.Distance(target.UnityWorldPosition,owner.UnityWorldPosition)).ToString();
   float dz=target.UnityWorldPosition.z-owner.UnityWorldPosition.z;
   float dx=target.UnityWorldPosition.x-owner.UnityWorldPosition.x;
   float angle=Mathf.Atan2(dz,dx);
   float yaw=self.OwnerPlayer.m_cameraModule.Solver.Rotation.eulerAngles.y;
   self.m_arrow.localRotation=Quaternion.Euler(0f,0f,(yaw*0.01745329238474369f+angle)*57.295780181884766f);
  }
  [Restores("Core.UI.DataTable.Elements.UI_DataTableElement_ActorPosition","PopulateInternal")]
  public static void Populate(UI_DataTableElement_ActorPosition self){var table=self.m_table;int actor=table.Schema.GetColumnValue<int>(table.Contents,self.m_row,self.m_column);self.m_locationWidget.Bind(actor);}
 }
}
