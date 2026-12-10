using System.Collections.Generic;
using Core.Actors.Debugging;
using Core.Map;
using UnityEngine;
namespace GGT.Recovery.States {
 public static class RestoredMapRendererReleaseCodex {
  const string Renderer="Core.Map.MapIconRTRenderer", Tracking="Core.Actors.Debugging.GraphicsDebugWindow";
  [Restores(Tracking,".cctor")]
  public static void StaticConstructor(){
   GraphicsDebugWindow.__f_s_drawColMask()=new[]{Color.white,Color.red,Color.green,Color.blue,Color.black};
   GraphicsDebugWindow.__f_s_registeredRTs()=new List<GraphicsDebugWindow.TrackedRT>();
  }
  [Restores(Tracking,"RegisterRT")]
  public static void RegisterRT(RenderTexture a_rt,string a_name){
   if(Application.isPlaying)GraphicsDebugWindow.__f_s_registeredRTs().Add(new GraphicsDebugWindow.TrackedRT{rt=a_rt,name=a_name});
  }
  [Restores(Tracking,"UnregisterRT")]
  public static void UnregisterRT(RenderTexture a_rt){
   for(int i=GraphicsDebugWindow.__f_s_registeredRTs().Count-1;i>=0;--i){
    var entry=GraphicsDebugWindow.__f_s_registeredRTs()[i];
    if(entry==null||!entry.rt||entry.rt==a_rt)GraphicsDebugWindow.__f_s_registeredRTs().RemoveAt(i);
   }
  }
  [Restores(Renderer,"ClearRT")]
  public static void ClearRT(MapIconRTRenderer self){
   if(MapIconRTRenderer.__f_m_iconRT(self)){
    GraphicsDebugWindow.UnregisterRT(MapIconRTRenderer.__f_m_iconRT(self));
    MapIconRTRenderer.__f_m_iconRT(self).Release();
    Object.Destroy(MapIconRTRenderer.__f_m_iconRT(self));
    MapIconRTRenderer.__f_m_iconRT(self)=null;
   }
  }
  [Restores(Renderer,"Dispose")]
  public static void Dispose(MapIconRTRenderer self){
   self.ClearRT();self.ClearSpriteCache();
   if(MapIconRTRenderer.__f_m_iconCB(self)!=null){MapIconRTRenderer.__f_m_iconCB(self).Dispose();MapIconRTRenderer.__f_m_iconCB(self)=null;}
   if(MapIconRTRenderer.__f_m_iconMaterial(self)){Object.Destroy(MapIconRTRenderer.__f_m_iconMaterial(self));MapIconRTRenderer.__f_m_iconMaterial(self)=null;}
   if(MapIconRTRenderer.__f_m_quadMesh(self)){Object.Destroy(MapIconRTRenderer.__f_m_quadMesh(self));MapIconRTRenderer.__f_m_quadMesh(self)=null;}
  }
 }
}
