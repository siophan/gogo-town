using System.Collections.Generic;
using Core.UI.Components;
using UnityEngine;
using UnityEngine.UI;
using S=Core.UI.Components.UIC_SafeZone;
namespace GGT.Recovery.States {
 public static class RestoredUISafeZoneCodex {
  const string T="Core.UI.Components.UIC_SafeZone";
  [Restores(T,".cctor")]
  public static void StaticConstruct(){S.ZoneSizes=new Dictionary<S.EZone,float>{{S.EZone.Full,0f},{S.EZone.Visible,.05f},{S.EZone.Critical,.1f},{S.EZone.Dynamic,.01f}};}
  [Restores(T,".ctor")]
  public static void Construct(S self){self.m_top=true;self.m_left=true;self.m_bottom=true;self.m_right=true;}
  [Restores(T,"GetZoneSize")]
  public static float Zone(S self,S.EZone a_zone)=>S.ZoneSizes[a_zone];
  [Restores(T,"CreateInternal")]
  public static void Create(S self)=>self.RefreshSize();
  [Restores(T,"SetMin")]
  public static bool Min(S self,RectTransform a_transform,float a_x,float a_y){var result=a_transform.anchorMin;if(self.m_left)result.x=a_x;if(self.m_bottom)result.y=a_y;var old=a_transform.anchorMin;float x=result.x-old.x,y=result.y-old.y;if(y*y+x*x<9.99999944E-11f)return false;a_transform.anchorMin=result;return true;}
  [Restores(T,"SetMax")]
  public static bool Max(S self,RectTransform a_transform,float a_x,float a_y){var result=a_transform.anchorMax;if(self.m_right)result.x=a_x;if(self.m_top)result.y=a_y;var old=a_transform.anchorMax;float x=result.x-old.x,y=result.y-old.y;if(y*y+x*x<9.99999944E-11f)return false;a_transform.anchorMax=result;return true;}
  [Restores(T,"RefreshSize")]
  public static void Refresh(S self){float size=self.GetZoneSize(self.m_zone);bool changed=false;if(self.m_bottom||self.m_left)changed=self.SetMin(self.RectTransform,size,size);if(self.m_top||self.m_right)changed=self.SetMax(self.RectTransform,1f-size,1f-size)|changed;if(changed)LayoutRebuilder.ForceRebuildLayoutImmediate(self.RectTransform);}
 }
}
