using Core.Map;using Core.Actors.Debugging;using UnityEngine;
namespace GGT.Recovery.States {
 public static class RestoredMapRendererFrameCodex {
  const string T="Core.Map.MapIconRTRenderer";
  [Restores(T,"EnsureRT")]
  public static void EnsureRT(MapIconRTRenderer self,int a_width,int a_height){
   if(MapIconRTRenderer.__f_m_iconRT(self)&&MapIconRTRenderer.__f_m_rtWidth(self)==a_width&&MapIconRTRenderer.__f_m_rtHeight(self)==a_height)return;
   self.ClearRT();MapIconRTRenderer.__f_m_rtWidth(self)=a_width;MapIconRTRenderer.__f_m_rtHeight(self)=a_height;
   var descriptor=new RenderTextureDescriptor(a_width,a_height,RenderTextureFormat.ARGB32,0){sRGB=true,msaaSamples=1};
   MapIconRTRenderer.__f_m_iconRT(self)=new RenderTexture(descriptor){wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
   MapIconRTRenderer.__f_m_iconRT(self).Create();
   GraphicsDebugWindow.RegisterRT(MapIconRTRenderer.__f_m_iconRT(self),MapIconRTRenderer.__f_m_debugName(self));
  }
  [Restores(T,"SetViewArea")]
  public static void SetViewArea(MapIconRTRenderer self,Vector2 a_position,float a_scale,Vector2 a_viewportSize){
   self.EnsureRT(Mathf.Clamp(Mathf.CeilToInt(a_viewportSize.x),64,2048),Mathf.Clamp(Mathf.CeilToInt(a_viewportSize.y),64,2048));
   float halfWidth=a_viewportSize.x/a_scale*0.5f,halfHeight=a_viewportSize.y/a_scale*0.5f;
   MapIconRTRenderer.__f_m_projMatrix(self)=Matrix4x4.Ortho(a_position.x-halfWidth,a_position.x+halfWidth,a_position.y-halfHeight,a_position.y+halfHeight,-1f,1f);
   MapIconRTRenderer.__f_m_viewMatrix(self)=Matrix4x4.identity;
  }
  [Restores(T,"BeginFrame")]
  public static void BeginFrame(MapIconRTRenderer self){
   if(!MapIconRTRenderer.__f_m_iconRT(self))return;
   MapIconRTRenderer.__f_m_mpbPoolIndex(self)=0;
   MapIconRTRenderer.__f_m_iconCB(self).Clear();
   MapIconRTRenderer.__f_m_iconCB(self).SetRenderTarget(MapIconRTRenderer.__f_m_iconRT(self));
   MapIconRTRenderer.__f_m_iconCB(self).ClearRenderTarget(false,true,Color.clear);
   MapIconRTRenderer.__f_m_iconCB(self).SetViewProjectionMatrices(MapIconRTRenderer.__f_m_viewMatrix(self),MapIconRTRenderer.__f_m_projMatrix(self));
  }
  [Restores(T,"EndFrame")]
  public static void EndFrame(MapIconRTRenderer self){if(MapIconRTRenderer.__f_m_iconRT(self))Graphics.ExecuteCommandBuffer(MapIconRTRenderer.__f_m_iconCB(self));}
 }
}
