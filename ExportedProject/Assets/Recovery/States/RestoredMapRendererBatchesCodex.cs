using System;using Core.Map;using UnityEngine;
namespace GGT.Recovery.States {
 public static class RestoredMapRendererBatchesCodex {
  const string T="Core.Map.MapIconRTRenderer";
  [Restores(T,"DrawBatch")]
  public static void DrawBatch(MapIconRTRenderer self,Sprite a_sprite,Matrix4x4[] a_matrices,Vector4[] a_colors,int a_count){
   if(a_count<=0||!MapIconRTRenderer.__f_m_iconRT(self))return;
   Texture texture=(a_sprite?a_sprite:MapIconRTRenderer.__f_m_defaultSprite(self)).texture;
   Rect uv=a_sprite&&a_sprite.packed?MapIconRTRenderer.GetSpriteUVRect(a_sprite):new Rect(0,0,1,1);
   for(int offset=0;offset<a_count;){
    int count=Math.Min(1023,a_count-offset);var block=self.GetPooledMPB();block.Clear();
    block.SetTexture(MapIconRTRenderer.__f_s_SV_MainTex(),texture);block.SetVector(MapIconRTRenderer.__f_s_SV_MainTex_ST(),new Vector4(uv.width,uv.height,uv.x,uv.y));
    if(offset==0){int length=a_colors.Length;block.SetVectorArray(MapIconRTRenderer.__f_s_SV_Color(),a_colors);MapIconRTRenderer.__f_m_iconCB(self).DrawMeshInstanced(MapIconRTRenderer.__f_m_quadMesh(self),0,MapIconRTRenderer.__f_m_iconMaterial(self),0,a_matrices,count,block);}
    else{Array.Copy(a_colors,offset,MapIconRTRenderer.__f_m_colors(self),0,count);Array.Copy(a_matrices,offset,MapIconRTRenderer.__f_m_matrices(self),0,count);int length=MapIconRTRenderer.__f_m_colors(self).Length;block.SetVectorArray(MapIconRTRenderer.__f_s_SV_Color(),MapIconRTRenderer.__f_m_colors(self));MapIconRTRenderer.__f_m_iconCB(self).DrawMeshInstanced(MapIconRTRenderer.__f_m_quadMesh(self),0,MapIconRTRenderer.__f_m_iconMaterial(self),0,MapIconRTRenderer.__f_m_matrices(self),count,block);}
    offset+=count;
   }
  }
  [Restores(T,"DrawPingBatch")]
  public static void DrawPingBatch(MapIconRTRenderer self,Matrix4x4[] a_matrices,Vector4[] a_colors,int a_count){
   if(a_count<=0||!MapIconRTRenderer.__f_m_iconRT(self))return;
   Texture texture=(MapIconRTRenderer.__f_m_pingSprite(self)?MapIconRTRenderer.__f_m_pingSprite(self):MapIconRTRenderer.__f_m_defaultSprite(self)).texture;
   var block=self.GetPooledMPB();block.Clear();block.SetTexture(MapIconRTRenderer.__f_s_SV_MainTex(),texture);block.SetVector(MapIconRTRenderer.__f_s_SV_MainTex_ST(),new Vector4(1,1,0,0));int length=a_colors.Length;block.SetVectorArray(MapIconRTRenderer.__f_s_SV_Color(),a_colors);
   MapIconRTRenderer.__f_m_iconCB(self).DrawMeshInstanced(MapIconRTRenderer.__f_m_quadMesh(self),0,MapIconRTRenderer.__f_m_iconMaterial(self),1,a_matrices,a_count,block);
  }
 }
}
