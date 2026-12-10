using System.Collections.Generic;
using Core.UI.Map;
using UnityEngine;
namespace GGT.Recovery.States {
 public static class RestoredMapViewportQueriesCodex {
  const string T="Core.UI.Map.UIV_Map";
  [Restores(T,"GetVisibleArea")]
  public static Rect Area(UIV_Map self){
   var offset=-self.m_rawImage.rectTransform.anchoredPosition;
   var rect=self.RectTransform.rect;
   return new Rect(offset.x-rect.width*.5f,offset.y-rect.height*.5f,rect.width+1,rect.height+1);
  }
  [Restores(T,"GetVisibleWorldArea")]
  public static RectInt WorldArea(UIV_Map self){
   var offset=-self.m_rawImage.rectTransform.anchoredPosition;
   var rect=self.RectTransform.rect;float scale=self.m_scale;
   int x=unchecked(Mathf.FloorToInt((offset.x-rect.width*.5f)/scale)-2);
   int y=unchecked(Mathf.FloorToInt((offset.y-rect.height*.5f)/scale)-2);
   int width=unchecked(Mathf.CeilToInt(self.RectTransform.rect.width/self.m_scale)+4);
   int height=unchecked(Mathf.CeilToInt(self.RectTransform.rect.height/self.m_scale)+4);
   return new RectInt(x,y,width,height);
  }
  [Restores(T,"IsOnScreen")]
  public static bool OnScreen(UIV_Map self,Vector2 a_position)=>self.VisibleArea.Contains(a_position);
  [Restores(T,"ClampOffscreen")]
  public static void ClampOffscreen(UIV_Map self,RectTransform a_offscreen,Vector2 a_position){
   var rect=self.VisibleArea;rect.xMin-= -15f;rect.xMax-=15f;rect.yMin-= -15f;rect.yMax-=15f;
   a_offscreen.anchoredPosition=new Vector2(Mathf.Clamp(a_position.x,rect.xMin,rect.xMax),Mathf.Clamp(a_position.y,rect.yMin,rect.yMax));
  }
  [Restores(T,"GetNew")]
  public static void GetNew(HashSet<int> a_activeCells,HashSet<int> a_value,ref HashSet<int> a_newCells){
   foreach(int cell in a_value)if(!a_activeCells.Contains(cell))a_newCells.Add(cell);
  }
 }
}
