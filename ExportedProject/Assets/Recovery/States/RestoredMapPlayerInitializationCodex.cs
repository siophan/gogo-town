using Core.Actors.Debugging;
using Core.Grids;
using Core.Map;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Rendering;
using PlayerDraw=Core.Map.MapManager.PlayerDrawResources;
namespace GGT.Recovery.States {
 public static class RestoredMapPlayerInitializationCodex {
  const string Manager="Core.Map.MapManager",Player="Core.Map.MapManager/PlayerDrawResources";
  [Restores(Manager,".cctor")]
  public static void ManagerStatic(){
   MapManager.p_iterativeMapUpdateMarker=new ProfilerMarker("MapManager.IterativeMapUpdate");
   MapManager.s_SV_gridWidth=Shader.PropertyToID("gridWidth");
   MapManager.s_SV_gridHeight=Shader.PropertyToID("gridHeight");
   MapManager.s_SV_mapDrawBuffer=Shader.PropertyToID("mapDrawBuffer");
   MapManager.s_SV_overlayDrawBuffer=Shader.PropertyToID("overlayDrawBuffer");
   MapManager.s_SV_DrawNum=Shader.PropertyToID("drawBufferNum");
   MapManager.s_SV_WriteMapTexture=Shader.PropertyToID("WriteMapTexture");
   MapManager.s_SV_WriteOverlayTexture=Shader.PropertyToID("WriteOverlayTexture");
   MapManager.s_drawMax=256;
   MapManager.p_calculateCellColour=new ProfilerMarker("MapManager.CalculateOverlayColour");
   MapManager.s_emptyVal=Vector4.zero;
  }
  [Restores(Player,".cctor")]
  public static void PlayerStatic()=>PlayerDraw.__f_p_getActorColour()=new ProfilerMarker("MapManager.GetActorColour");
  // 0x1809A18A0: append to the existing command buffer, execute it, then clear it.
  [Restores(Manager,"ClearRenderTexture")]
  public static void Clear(CommandBuffer a_cb,RenderTexture a_rt){
   if(!a_rt||a_cb==null)return;
   a_cb.SetRenderTarget(a_rt);a_cb.ClearRenderTarget(false,true,Color.clear,1f);
   Graphics.ExecuteCommandBuffer(a_cb);a_cb.Clear();
  }
  [Restores(Player,"Init")]
  public static void Initialize(PlayerDraw self,GridManager.Grid a_gridRef,int a_playerId){
   PlayerDraw.__f_m_grid(self)=a_gridRef;PlayerDraw.__f_m_playerId(self)=a_playerId;
   PlayerDraw.__f_m_computeDrawBufferData(self)=new ComputeBuffer(MapManager.s_drawMax,20);
   PlayerDraw.__f_m_overlayDrawCB(self)=new CommandBuffer();
   PlayerDraw.__f_m_overlayDrawCB(self).name="Draw Overlay "+PlayerDraw.__f_m_grid(self).Level.GetLevelName();
   PlayerDraw.__f_m_opOverlayDrawData(self)=new PlayerDraw.OverlayDrawData[MapManager.s_drawMax];
   self.InvokeRedraw();self.EnsureResources(true);
  }
  // 0x1809A6B50: reuse a live matching RT even if its GPU storage was released.
  // Rebuild reuses existing RT identity and only changes dimensions; new-only sampler settings.
  [Restores(Player,"EnsureResources")]
  public static void Ensure(PlayerDraw self,bool a_forceRebuild){
   var grid=PlayerDraw.__f_m_grid(self);
   if(!a_forceRebuild&&PlayerDraw.__f_m_overlayRT(self)&&PlayerDraw.__f_currentWidth(self)==grid.Width&&PlayerDraw.__f_currentHeight(self)==grid.Height)return;
   PlayerDraw.__f_currentWidth(self)=grid.Width;PlayerDraw.__f_currentHeight(self)=grid.Height;
   var descriptor=new RenderTextureDescriptor(PlayerDraw.__f_currentWidth(self),PlayerDraw.__f_currentHeight(self),RenderTextureFormat.ARGB32,0){enableRandomWrite=true,shadowSamplingMode=ShadowSamplingMode.None,sRGB=false};
   if(PlayerDraw.__f_m_overlayRT(self)){
    GraphicsDebugWindow.UnregisterRT(PlayerDraw.__f_m_overlayRT(self));
    PlayerDraw.__f_m_overlayRT(self).Release();
    PlayerDraw.__f_m_overlayRT(self).width=PlayerDraw.__f_currentWidth(self);
    PlayerDraw.__f_m_overlayRT(self).height=PlayerDraw.__f_currentHeight(self);
   }else{
    var rt=new RenderTexture(descriptor);rt.wrapMode=TextureWrapMode.Clamp;rt.filterMode=FilterMode.Bilinear;rt.anisoLevel=2;PlayerDraw.__f_m_overlayRT(self)=rt;
   }
   PlayerDraw.__f_m_overlayRT(self).Create();
   MapManager.ClearRenderTexture(PlayerDraw.__f_m_overlayDrawCB(self),PlayerDraw.__f_m_overlayRT(self));
   GraphicsDebugWindow.RegisterRT(PlayerDraw.__f_m_overlayRT(self),"Map Overlay - "+PlayerDraw.__f_m_grid(self).Level.GetLevelName());
  }
 }
}
