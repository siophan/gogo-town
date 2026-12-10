using Core.Actors.Debugging;using Core.Grids;using Core.Map;using UnityEngine;using UnityEngine.Rendering;
using MapDraw=Core.Map.MapManager.MapDrawResources;
namespace GGT.Recovery.States {
 public static class RestoredMapTerrainResourcesCodex {
  const string Type="Core.Map.MapManager/MapDrawResources";
  [Restores(Type,"Init")]
  public static void Init(MapDraw self,GridManager.Grid a_gridRef){
   MapDraw.__f_m_grid(self)=a_gridRef;
   MapDraw.__f_m_computeDrawBufferData(self)=new ComputeBuffer(MapManager.s_drawMax,20);
   MapDraw.__f_m_mapDrawCB(self)=new CommandBuffer();
   MapDraw.__f_m_mapDrawCB(self).name="Draw Map "+MapDraw.__f_m_grid(self).Level.GetLevelName();
   MapDraw.__f_m_opMapDrawData(self)=new MapDraw.MapDrawData[MapManager.s_drawMax];self.InvokeRedraw();self.EnsureResources(true);
  }
  // 0x1809A5100 differs from player overlay: always destroys the old RT on rebuild.
  [Restores(Type,"EnsureResources")]
  public static void Ensure(MapDraw self,bool a_forceRebuild){
   var grid=MapDraw.__f_m_grid(self);
   if(!a_forceRebuild&&MapDraw.__f_m_mapRT(self)&&MapDraw.__f_currentWidth(self)==grid.Width&&MapDraw.__f_currentHeight(self)==grid.Height)return;
   MapDraw.__f_currentWidth(self)=grid.Width;MapDraw.__f_currentHeight(self)=grid.Height;
   var d=new RenderTextureDescriptor(MapDraw.__f_currentWidth(self),MapDraw.__f_currentHeight(self),RenderTextureFormat.ARGB32,0){enableRandomWrite=true,shadowSamplingMode=ShadowSamplingMode.None,sRGB=false};
   self.ClearRT();var rt=new RenderTexture(d);rt.wrapMode=TextureWrapMode.Clamp;rt.filterMode=FilterMode.Bilinear;rt.anisoLevel=2;MapDraw.__f_m_mapRT(self)=rt;
   MapDraw.__f_m_mapRT(self).Create();MapManager.ClearRenderTexture(MapDraw.__f_m_mapDrawCB(self),MapDraw.__f_m_mapRT(self));
   GraphicsDebugWindow.RegisterRT(MapDraw.__f_m_mapRT(self),"Map Cells - "+MapDraw.__f_m_grid(self).Level.GetLevelName());
  }
  // 0x1809A5600: dimensions then two native ComputeBuffer.Dispose calls then CB and RT.
  [Restores(Type,"Dispose")]
  public static void Dispose(MapDraw self){
   MapDraw.__f_currentWidth(self)=-1;MapDraw.__f_currentHeight(self)=-1;
   if(MapDraw.__f_m_computeDrawBufferData(self)!=null){MapDraw.__f_m_computeDrawBufferData(self).Dispose();MapDraw.__f_m_computeDrawBufferData(self).Dispose();MapDraw.__f_m_computeDrawBufferData(self)=null;}
   if(MapDraw.__f_m_mapDrawCB(self)!=null){MapDraw.__f_m_mapDrawCB(self).Dispose();MapDraw.__f_m_mapDrawCB(self)=null;}
   self.ClearRT();
  }
  [Restores(Type,"ClearRT")]
  public static void Clear(MapDraw self){
   if(MapDraw.__f_m_mapRT(self)){GraphicsDebugWindow.UnregisterRT(MapDraw.__f_m_mapRT(self));MapDraw.__f_m_mapRT(self).Release();Object.Destroy(MapDraw.__f_m_mapRT(self));MapDraw.__f_m_mapRT(self)=null;}
  }
 }
}
