using System.Collections.Generic;
using Core.Addressable;
using Core.Map;
using UnityEngine;
namespace GGT.Recovery.States {
 public static class RestoredMapRendererFoundationCodex {
  const string T="Core.Map.MapIconRTRenderer";
  [Restores(T,".ctor")]
  public static void Constructor(MapIconRTRenderer self){
   MapIconRTRenderer.__f_m_mpbPool(self)=new List<MaterialPropertyBlock>();
   MapIconRTRenderer.__f_m_matrices(self)=new Matrix4x4[1023];MapIconRTRenderer.__f_m_colors(self)=new Vector4[1023];
   MapIconRTRenderer.__f_m_drawMatrices(self)=new Matrix4x4[1023];MapIconRTRenderer.__f_m_drawColors(self)=new Vector4[1023];
   MapIconRTRenderer.__f_m_iconBatches(self)=new Dictionary<Sprite,List<MapIconRTRenderer.IconEntry>>();
   MapIconRTRenderer.__f_m_playerEntries(self)=new List<MapIconRTRenderer.IconEntry>();
   MapIconRTRenderer.__f_m_collectedActors(self)=new HashSet<int>();
   MapIconRTRenderer.__f_m_spriteLoaders(self)=new Dictionary<int,SpriteLoader>();
   MapIconRTRenderer.__f_m_loadedSprites(self)=new Dictionary<int,Sprite>();
  }
  [Restores(T,"GetPooledMPB")]
  public static MaterialPropertyBlock PropertyBlock(MapIconRTRenderer self){
   if(MapIconRTRenderer.__f_m_mpbPoolIndex(self)>=MapIconRTRenderer.__f_m_mpbPool(self).Count){
    var block=new MaterialPropertyBlock();MapIconRTRenderer.__f_m_mpbPool(self).Add(block);MapIconRTRenderer.__f_m_mpbPoolIndex(self)++;return block;
   }
   return MapIconRTRenderer.__f_m_mpbPool(self)[MapIconRTRenderer.__f_m_mpbPoolIndex(self)++];
  }
  [Restores(T,"GetSpriteUVRect")]
  public static Rect UV(Sprite a_sprite){
   var uv=a_sprite.uv;if(uv==null||uv.Length<2)return new Rect(0,0,1,1);
   float minX=uv[0].x,minY=uv[0].y,maxX=minX,maxY=minY;
   for(int i=1;i<uv.Length;i++){minX=Mathf.Min(minX,uv[i].x);minY=Mathf.Min(minY,uv[i].y);maxX=Mathf.Max(maxX,uv[i].x);maxY=Mathf.Max(maxY,uv[i].y);}
   return new Rect(minX,minY,maxX-minX,maxY-minY);
  }
 }
}
