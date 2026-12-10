using Core.UI;
using Core.UI.DataTable;
using Core.UI.Menus.Phone.AppMenus.TownInfo.Widgets;
using Core.Localization;
using Core.Input.Wrapper;
using UnityEngine;
namespace GGT.Recovery.States {
 public static class RestoredTownInfoDisplayCodex {
  const string B="Core.UI.Menus.Phone.AppMenus.TownInfo.Widgets.TownInfoWidgetBase";
  [Restores(B,"get_Height")]
  public static float Height(TownInfoWidgetBase self)=>self.RectTransform.rect.height;
  [Restores(B,"OnTakenFromPoolInternal")]
  public static void Taken(TownInfoWidgetBase self)=>self.Group.alpha=1f;
  [Restores(B,"OnReturnToPoolInternal")]
  public static void Return(TownInfoWidgetBase self){self.m_desiredActiveState=UIBehaviour.EState.None;self.Group.alpha=0f;}
  [Restores(B,"SetVisibility")]
  public static void Visibility(TownInfoWidgetBase self,bool a_isActive)=>self.Group.alpha=a_isActive?1f:0f;
  [Restores(B,"Refresh")]
  public static void Refresh(TownInfoWidgetBase self){self.BeforeRefreshInternal();self.RefreshInternal();}
  const string D="Core.UI.Menus.Phone.AppMenus.TownInfo.Widgets.TIW_DataTable";
  [Restores(D,"Set")]
  public static void Set(TIW_DataTable self,IDataTableContents a_contents,IDataTableSchema a_schema){self.m_contents=a_contents;self.m_schema=a_schema;}
  [Restores(D,"RefreshInternal")]
  public static void TableRefresh(TIW_DataTable self){self.m_table.Clear();self.m_contents.RegisterPrefabs(self.m_table);self.m_table.Set(self.m_schema,self.m_contents);var tr=self.RectTransform;float height=self.m_table.RectTransform.rect.height;tr.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,height);}
  const string H="Core.UI.Menus.Phone.AppMenus.TownInfo.Widgets.TIW_Heading";
  [Restores(H,"Set")]
  public static void HeadingSet(TIW_Heading self,LocalizedString a_string)=>self.m_localizedString=a_string;
  [Restores(H,"RefreshInternal")]
  public static void HeadingRefresh(TIW_Heading self)=>self.m_textComponent.Set(self.m_localizedString,ELocalPlayerId.None);
 }
}
