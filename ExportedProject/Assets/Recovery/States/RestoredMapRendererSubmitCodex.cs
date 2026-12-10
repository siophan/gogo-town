using System;using Core.Map;using UnityEngine;
namespace GGT.Recovery.States {
 public static class RestoredMapRendererSubmitCodex {
  [Restores("Core.Map.MapIconRTRenderer","Submit")]
  public static void Submit(MapIconRTRenderer self,Vector2 a_position,float a_scale,Vector2 a_viewportSize){
   self.SetViewArea(a_position,a_scale,a_viewportSize);self.BeginFrame();
   float size=Mathf.Clamp(a_scale,20f,50f)/a_scale;
   var matrix=Matrix4x4.identity;matrix.m00=size;matrix.m11=size;
   foreach(var pair in MapIconRTRenderer.__f_m_iconBatches(self)){
    var entries=pair.Value;if(entries.Count==0)continue;
    int count=Math.Min(entries.Count,MapIconRTRenderer.__f_m_drawMatrices(self).Length);
    for(int i=0;i<count;i++){var entry=entries[i];matrix.m03=entry.gridPosition.x;matrix.m13=entry.gridPosition.y;MapIconRTRenderer.__f_m_drawMatrices(self)[i]=matrix;MapIconRTRenderer.__f_m_drawColors(self)[i]=entry.color;}
    self.DrawBatch(pair.Key,MapIconRTRenderer.__f_m_drawMatrices(self),MapIconRTRenderer.__f_m_drawColors(self),count);
   }
   if(MapIconRTRenderer.__f_m_playerEntries(self).Count>0){
    size*=2.5f;matrix=Matrix4x4.identity;matrix.m00=size;matrix.m11=size;
    int count=Math.Min(MapIconRTRenderer.__f_m_playerEntries(self).Count,MapIconRTRenderer.__f_m_drawMatrices(self).Length);
    for(int i=0;i<count;i++){var entry=MapIconRTRenderer.__f_m_playerEntries(self)[i];matrix.m03=entry.gridPosition.x;matrix.m13=entry.gridPosition.y;MapIconRTRenderer.__f_m_drawMatrices(self)[i]=matrix;MapIconRTRenderer.__f_m_drawColors(self)[i]=entry.color;}
    self.DrawPingBatch(MapIconRTRenderer.__f_m_drawMatrices(self),MapIconRTRenderer.__f_m_drawColors(self),count);
   }
   self.EndFrame();
  }
 }
}
