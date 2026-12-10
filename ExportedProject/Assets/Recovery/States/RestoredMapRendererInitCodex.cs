using Core.Map;
using UnityEngine;
using UnityEngine.Rendering;
namespace GGT.Recovery.States {
 public static class RestoredMapRendererInitCodex {
  const string T="Core.Map.MapIconRTRenderer";
  [Restores(T,".cctor")]
  public static void StaticConstructor(){
   MapIconRTRenderer.__f_s_SV_Color()=Shader.PropertyToID("_Color");
   MapIconRTRenderer.__f_s_SV_MainTex()=Shader.PropertyToID("_MainTex");
   MapIconRTRenderer.__f_s_SV_MainTex_ST()=Shader.PropertyToID("_MainTex_ST");
  }
  [Restores(T,"Init")]
  public static void Init(MapIconRTRenderer self,Material a_iconQuadMat,Sprite a_defaultSprite,Sprite a_pingSprite,string a_debugName){
   MapIconRTRenderer.__f_m_defaultSprite(self)=a_defaultSprite;MapIconRTRenderer.__f_m_pingSprite(self)=a_pingSprite;MapIconRTRenderer.__f_m_debugName(self)=a_debugName;
   MapIconRTRenderer.__f_m_iconCB(self)=new CommandBuffer();MapIconRTRenderer.__f_m_iconCB(self).name="Draw "+a_debugName;
   MapIconRTRenderer.__f_m_iconMaterial(self)=new Material(a_iconQuadMat);
   MapIconRTRenderer.__f_m_quadMesh(self)=MapIconRTRenderer.CreateQuadMesh();
  }
 }
}
