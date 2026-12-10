using System;
using System.Collections.Generic;
using Core.Actors.Debugging;
using Core.Cameras;
using Core.Debugging;
using Core.GFX;
using Core.Grids;
using Core.Input.Wrapper;
using Core.Managers;
using Core.Managers.Common;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;
using LXPass = LXDraw.CustomRenderPass;
using LXRes = LXDraw.CustomRenderPass.LXDrawResources;

namespace GGT.Recovery.States
{
    // par7 renderA: LXDraw renderer feature (loxel GI grid), its CustomRenderPass and LXDrawResources, translated from native.
    // Plus the natively empty GlobalsPass.OnCameraCleanup.
    public static class P7RenderAB
    {
        // ---------------- LXDraw ----------------

        [Restores("LXDraw", "Create")]
        public static void LXDraw_Create(LXDraw self)
        {
            self.m_ScriptablePass = new LXPass();
            self.m_ScriptablePass.Init(self.m_LXScatterCS, self.m_LXPropogateCS);
            self.m_ScriptablePass.renderPassEvent = RenderPassEvent.BeforeRenderingGbuffer;
        }

        [Restores("LXDraw", "AddRenderPasses")]
        public static void LXDraw_AddRenderPasses(LXDraw self, ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            if (!P7Gates.IsOn("render:LXDraw")) return; // approx: gated by P7Gates (render:LXDraw), off by default
            renderer.EnqueuePass(self.m_ScriptablePass);
        }

        [Restores("LXDraw", "Dispose")]
        public static void LXDraw_Dispose(LXDraw self, bool disposing)
        {
            if (self.m_ScriptablePass != null)
                self.m_ScriptablePass.Dispose();
        }

        // ---------------- LXDraw.CustomRenderPass ----------------

        [Restores("LXDraw/CustomRenderPass", ".ctor")]
        public static void Pass_Ctor(LXPass self)
        {
            self.m_gridLXDrawResources = new Dictionary<GridManager.Grid, LXRes>();
        }

        [Restores("LXDraw/CustomRenderPass", ".cctor")]
        public static void Pass_Cctor()
        {
            LXPass.__f_s_LXProfilingName() = "LXDraw";
            LXPass.__f_s_ProfilingSampler() = new ProfilingSampler(LXPass.__f_s_LXProfilingName());
            LXPass.__f_s_cPoolFloor() = 3;
            LXPass.__f_s_cPoolShrinkFrames() = 120;
            P7RenderAA.SetStatic(typeof(LXPass), "s_numRT", 6);
            P7RenderAA.SetStatic(typeof(LXPass), "s_LXRT_GI_1", 0);
            P7RenderAA.SetStatic(typeof(LXPass), "s_LXRT_GI_2", 1);
            P7RenderAA.SetStatic(typeof(LXPass), "s_LXRT_GI_3", 2);
            P7RenderAA.SetStatic(typeof(LXPass), "s_LXRT_Direct_1", 3);
            P7RenderAA.SetStatic(typeof(LXPass), "s_LXRT_Direct_2", 4);
            P7RenderAA.SetStatic(typeof(LXPass), "s_LXRT_Direct_3", 5);
            LXPass.__f_s_SV_enviroGILX() = Shader.PropertyToID("_enviroGILX");
            LXPass.__f_s_SV_enviroDirectLX() = Shader.PropertyToID("_enviroDirectLX");
            LXPass.__f_s_SV_enviroLXParams() = Shader.PropertyToID("_enviroLXParams");
            LXPass.__f_s_SV_readWidth() = Shader.PropertyToID("readWidth");
            LXPass.__f_s_SV_readHeight() = Shader.PropertyToID("readHeight");
            LXPass.__f_s_SV_lxBorder() = Shader.PropertyToID("lxBorder");
            LXPass.__f_s_SV_lxEdgeColor() = Shader.PropertyToID("lxEdgeColor");
            LXPass.__f_s_SV_ReadLXTexture() = Shader.PropertyToID("ReadLXTexture");
            LXPass.__f_s_SV_WriteLXTexture() = Shader.PropertyToID("WriteLXTexture");
            LXPass.__f_s_SV_ReadDirectLXTexture() = Shader.PropertyToID("ReadDirectLXTexture");
            LXPass.__f_s_SV_WriteDirectLXTexture() = Shader.PropertyToID("WriteDirectLXTexture");
            LXPass.__f_s_SV_CombinedLightingColor() = Shader.PropertyToID("_CombinedLightingColor");
            LXPass.__f_s_SV_worldGridWidth() = Shader.PropertyToID("worldGridWidth");
            LXPass.__f_s_SV_worldGridHeight() = Shader.PropertyToID("worldGridHeight");
            LXPass.__f_s_SV_LoxelBuffer() = Shader.PropertyToID("LoxelBuffer");
            LXPass.__f_s_SV_LoxelNum() = Shader.PropertyToID("LoxelNum");
            LXPass.__f_clearColLX() = new Color(0f, 0f, 0f, 0f);
        }

        [Restores("LXDraw/CustomRenderPass", "GetLXDrawResources")]
        public static LXRes Pass_GetLXDrawResources(LXPass self, GridManager.Grid a_gridRef)
        {
            if (self.m_gridLXDrawResources.TryGetValue(a_gridRef, out LXRes res))
                return res;
            res = new LXRes();
            self.m_gridLXDrawResources.Add(a_gridRef, res);
            return res;
        }

        [Restores("LXDraw/CustomRenderPass", "ResetComputeBufferPoolUsage")]
        public static void Pass_ResetComputeBufferPoolUsage(LXPass self)
        {
            ref List<ComputeBuffer> pool = ref LXPass.__f_m_computeBufferPool(self);
            if (pool == null)
                pool = new List<ComputeBuffer>();
            if (pool.Count < LXPass.__f_s_cPoolFloor())
                self.ExpandComputePool(LXPass.__f_s_cPoolFloor() - pool.Count);
            int used = LXPass.__f_m_cPoolHighCapThisFrame(self) + 1;
            if (used < pool.Count)
            {
                ref int below = ref LXPass.__f_m_cPoolFramesBelowCapacity(self);
                below++;
                if (below >= LXPass.__f_s_cPoolShrinkFrames())
                {
                    int keep = Math.Max(LXPass.__f_s_cPoolFloor(), used);
                    for (int i = pool.Count - 1; i >= keep; i--)
                    {
                        pool[i].Dispose();
                        pool.RemoveAt(i);
                    }
                    below = 0;
                }
            }
            else
            {
                LXPass.__f_m_cPoolFramesBelowCapacity(self) = 0;
            }
            LXPass.__f_m_cPoolIDX(self) = -1;
            LXPass.__f_m_cPoolHighCapThisFrame(self) = -1;
        }

        [Restores("LXDraw/CustomRenderPass", "GetNextBuffer")]
        public static ComputeBuffer Pass_GetNextBuffer(LXPass self)
        {
            ref int idx = ref LXPass.__f_m_cPoolIDX(self);
            idx++;
            if (idx >= LXPass.__f_m_computeBufferPool(self).Count)
                self.ExpandComputePool(1);
            if (idx > LXPass.__f_m_cPoolHighCapThisFrame(self))
                LXPass.__f_m_cPoolHighCapThisFrame(self) = idx;
            return LXPass.__f_m_computeBufferPool(self)[idx];
        }

        [Restores("LXDraw/CustomRenderPass", "ExpandComputePool")]
        public static void Pass_ExpandComputePool(LXPass self, int a_num)
        {
            for (int i = 0; i < a_num; i++)
                LXPass.__f_m_computeBufferPool(self).Add(new ComputeBuffer(LXManager.s_baseMaxOps, SingletonManager<LXManager>.Instance.m_loxelDataSize));
        }

        [Restores("LXDraw/CustomRenderPass", "Init")]
        public static void Pass_Init(LXPass self, ComputeShader LXScatterShader, ComputeShader LXPropogateShader)
        {
            LXPass.__f_s_LatestInstance() = self;
            LXPass.__f_m_LXScatterCS(self) = LXScatterShader;
            LXPass.__f_m_LXPropogateCS(self) = LXPropogateShader;
            LXPass.__f_m_scatterKernelID(self) = 0;
            LXPass.__f_m_injectKernelID(self) = 0;
            LXPass.__f_m_borderFillKernelID(self) = 0;
            LXPass.__f_m_propogateKernelID(self) = 0;
            ComputeShader scatter = LXPass.__f_m_LXScatterCS(self);
            if (scatter != null)
            {
                if (scatter.HasKernel("CSLXScatter"))
                    LXPass.__f_m_scatterKernelID(self) = scatter.FindKernel("CSLXScatter");
                if (scatter.HasKernel("CSLXInject"))
                    LXPass.__f_m_injectKernelID(self) = scatter.FindKernel("CSLXInject");
                if (scatter.HasKernel("CSLXBorderFill"))
                    LXPass.__f_m_borderFillKernelID(self) = scatter.FindKernel("CSLXBorderFill");
            }
            ComputeShader prop = LXPass.__f_m_LXPropogateCS(self);
            if (prop != null && prop.HasKernel("CSLXPropogate"))
                LXPass.__f_m_propogateKernelID(self) = prop.FindKernel("CSLXPropogate");
            LXPass.__f_m_execScatter(self) = new BaseRenderFunc<LXPass.PassData_Scatter, UnsafeGraphContext>(self.ExecutePass_Scatter);
            LXPass.__f_m_execInject(self) = new BaseRenderFunc<LXPass.PassData_Inject, UnsafeGraphContext>(self.ExecutePass_Inject);
            LXPass.__f_m_execPropogate(self) = new BaseRenderFunc<LXPass.PassData_Propogate, UnsafeGraphContext>(self.ExecutePass_Propogate);
            LXPass.__f_m_execBorderFill(self) = new BaseRenderFunc<LXPass.PassData_BorderFill, UnsafeGraphContext>(self.ExecutePass_BorderFill);
            LXPass.__f_m_whiteTexRTHandle(self) = RTHandles.Alloc(Texture2D.whiteTexture);
            LXPass.__f_m_blackTexRTHandle(self) = RTHandles.Alloc(Texture2D.blackTexture);
        }

        [Restores("LXDraw/CustomRenderPass", "Dispose")]
        public static void Pass_Dispose(LXPass self)
        {
            if (LXPass.__f_s_LatestInstance() == self)
                LXPass.__f_s_LatestInstance() = null;
            foreach (LXRes res in self.m_gridLXDrawResources.Values)
                res.Dispose();
            self.m_gridLXDrawResources.Clear();
            List<ComputeBuffer> pool = LXPass.__f_m_computeBufferPool(self);
            if (pool != null)
            {
                for (int i = 0; i < pool.Count; i++)
                    pool[i].Dispose();
                pool.Clear();
            }
            if (LXPass.__f_m_whiteTexRTHandle(self) != null)
            {
                LXPass.__f_m_whiteTexRTHandle(self).Release();
                LXPass.__f_m_whiteTexRTHandle(self) = null;
            }
            if (LXPass.__f_m_blackTexRTHandle(self) != null)
            {
                LXPass.__f_m_blackTexRTHandle(self).Release();
                LXPass.__f_m_blackTexRTHandle(self) = null;
            }
        }

        [Restores("LXDraw/CustomRenderPass", "ExecutePass_Scatter")]
        public static void Pass_ExecutePass_Scatter(LXPass self, LXPass.PassData_Scatter data, UnsafeGraphContext context)
        {
            CommandBuffer cmd = CommandBufferHelpers.GetNativeCommandBuffer(context.cmd);
            ComputeShader cs = LXPass.__f_m_LXScatterCS(self);
            int kernel = LXPass.__f_m_scatterKernelID(self);
            cmd.SetComputeIntParam(cs, LXPass.__f_s_SV_worldGridWidth(), data.LoxelGridRefWidth);
            cmd.SetComputeIntParam(cs, LXPass.__f_s_SV_worldGridHeight(), data.LoxelGridRefHeight);
            cmd.SetComputeIntParam(cs, LXPass.__f_s_SV_readWidth(), data.destWidth);
            cmd.SetComputeIntParam(cs, LXPass.__f_s_SV_readHeight(), data.destHeight);
            cmd.SetComputeIntParam(cs, LXPass.__f_s_SV_lxBorder(), 1);
            cmd.SetComputeTextureParam(cs, kernel, LXPass.__f_s_SV_WriteLXTexture(), data.dest);
            cmd.SetComputeVectorParam(cs, LXPass.__f_s_SV_CombinedLightingColor(), data.scatterLighting);
            cmd.SetComputeBufferParam(cs, kernel, LXPass.__f_s_SV_LoxelBuffer(), data.scatterBuffer);
            cmd.SetComputeIntParam(cs, LXPass.__f_s_SV_LoxelNum(), data.scatterOpNum);
            cmd.DispatchCompute(cs, kernel, (data.scatterOpNum + 63) / 64, 1, 1);
        }

        [Restores("LXDraw/CustomRenderPass", "ExecutePass_Inject")]
        public static void Pass_ExecutePass_Inject(LXPass self, LXPass.PassData_Inject data, UnsafeGraphContext context)
        {
            CommandBuffer cmd = CommandBufferHelpers.GetNativeCommandBuffer(context.cmd);
            ComputeShader cs = LXPass.__f_m_LXScatterCS(self);
            int kernel = LXPass.__f_m_injectKernelID(self);
            cmd.SetComputeIntParam(cs, LXPass.__f_s_SV_worldGridWidth(), data.LoxelGridRefWidth);
            cmd.SetComputeIntParam(cs, LXPass.__f_s_SV_worldGridHeight(), data.LoxelGridRefHeight);
            cmd.SetComputeIntParam(cs, LXPass.__f_s_SV_readWidth(), data.destWidth);
            cmd.SetComputeIntParam(cs, LXPass.__f_s_SV_readHeight(), data.destHeight);
            cmd.SetComputeIntParam(cs, LXPass.__f_s_SV_lxBorder(), 1);
            cmd.SetComputeTextureParam(cs, kernel, LXPass.__f_s_SV_WriteLXTexture(), data.dest);
            cmd.SetComputeBufferParam(cs, kernel, LXPass.__f_s_SV_LoxelBuffer(), data.injectBuffer);
            cmd.SetComputeIntParam(cs, LXPass.__f_s_SV_LoxelNum(), data.injectOpNum);
            cmd.DispatchCompute(cs, kernel, (data.injectOpNum + 63) / 64, 1, 1);
        }

        [Restores("LXDraw/CustomRenderPass", "ExecutePass_BorderFill")]
        public static void Pass_ExecutePass_BorderFill(LXPass self, LXPass.PassData_BorderFill data, UnsafeGraphContext context)
        {
            CommandBuffer cmd = CommandBufferHelpers.GetNativeCommandBuffer(context.cmd);
            ComputeShader cs = LXPass.__f_m_LXScatterCS(self);
            int kernel = LXPass.__f_m_borderFillKernelID(self);
            cmd.SetComputeIntParam(cs, LXPass.__f_s_SV_readWidth(), data.width);
            cmd.SetComputeIntParam(cs, LXPass.__f_s_SV_readHeight(), data.height);
            cmd.SetComputeVectorParam(cs, LXPass.__f_s_SV_lxEdgeColor(), data.edgeColor);
            cmd.SetComputeTextureParam(cs, kernel, LXPass.__f_s_SV_WriteLXTexture(), data.dest);
            cmd.DispatchCompute(cs, kernel, ((data.width + data.height) * 2 + 67) / 64, 1, 1);
        }

        [Restores("LXDraw/CustomRenderPass", "ExecutePass_Propogate")]
        public static void Pass_ExecutePass_Propogate(LXPass self, LXPass.PassData_Propogate data, UnsafeGraphContext context)
        {
            CommandBuffer cmd = CommandBufferHelpers.GetNativeCommandBuffer(context.cmd);
            ComputeShader cs = LXPass.__f_m_LXPropogateCS(self);
            int kernel = LXPass.__f_m_propogateKernelID(self);
            cmd.SetComputeIntParam(cs, LXPass.__f_s_SV_readWidth(), data.width);
            cmd.SetComputeIntParam(cs, LXPass.__f_s_SV_readHeight(), data.height);
            cmd.SetComputeIntParam(cs, LXPass.__f_s_SV_lxBorder(), 1);
            cmd.SetComputeTextureParam(cs, kernel, LXPass.__f_s_SV_ReadLXTexture(), data.lxRead);
            cmd.SetComputeTextureParam(cs, kernel, LXPass.__f_s_SV_WriteLXTexture(), data.lxWrite);
            cmd.SetComputeTextureParam(cs, kernel, LXPass.__f_s_SV_ReadDirectLXTexture(), data.directRead);
            cmd.SetComputeTextureParam(cs, kernel, LXPass.__f_s_SV_WriteDirectLXTexture(), data.directWrite);
            cmd.DispatchCompute(cs, kernel, (data.width + 7) / 8, (data.height + 7) / 8, 1);
        }

        [Restores("LXDraw/CustomRenderPass", "ExecutePass_DisabledClearing")]
        public static void Pass_ExecutePass_DisabledClearing(LXPass self, RenderGraph a_renderGraph)
        {
            // approx: native passes caller file LXDraw.cs / line 1019 explicitly.
            using (IRasterRenderGraphBuilder builder = a_renderGraph.AddRasterRenderPass<LXPass.PassData_DisableClear>("LX -- disabled clear", out LXPass.PassData_DisableClear passData))
            {
                builder.AllowPassCulling(false);
                builder.AllowGlobalStateModification(true);
                TextureHandle gi = a_renderGraph.ImportTexture(LXPass.__f_m_whiteTexRTHandle(self));
                TextureHandle direct = a_renderGraph.ImportTexture(LXPass.__f_m_blackTexRTHandle(self));
                builder.UseTexture(gi, AccessFlags.Read);
                builder.UseTexture(direct, AccessFlags.Read);
                passData.enviroGITex = gi;
                passData.enviroDirectTex = direct;
                passData.sampleParams = new Vector4(0.125f, 0.125f, 0f, 0f);
                builder.SetRenderFunc((LXPass.PassData_DisableClear data, RasterGraphContext ctx) =>
                {
                    ctx.cmd.SetGlobalTexture(LXPass.__f_s_SV_enviroGILX(), data.enviroGITex);
                    ctx.cmd.SetGlobalTexture(LXPass.__f_s_SV_enviroDirectLX(), data.enviroDirectTex);
                    ctx.cmd.SetGlobalVector(LXPass.__f_s_SV_enviroLXParams(), data.sampleParams);
                });
            }
        }

        static void ClearPassFunc(LXPass.PassData_PartialClear data, UnsafeGraphContext context)
        {
            CommandBuffer cmd = CommandBufferHelpers.GetNativeCommandBuffer(context.cmd);
            cmd.SetRenderTarget((RenderTargetIdentifier)data.clearTarget);
            cmd.ClearRenderTarget(RTClearFlags.Color, data.clearCol, 0f, 0u);
        }

        [Restores("LXDraw/CustomRenderPass", "RecordRenderGraph")]
        public static void Pass_RecordRenderGraph(LXPass self, RenderGraph renderGraph, ContextContainer frameData)
        {
            // approx: native passes caller file LXDraw.cs and lines 623 / 679 / 759 / 791 / 857 / 877 / 911 explicitly to the
            // AddUnsafePass / AddRasterRenderPass calls below.
            // approx: the two identical native lambdas b__58_0 / b__58_1 (SetRenderTarget + colour clear) share ClearPassFunc.
            UniversalCameraData cameraData = frameData.Get<UniversalCameraData>();
            if (cameraData.camera == null)
            {
                Log.Error((object)"Camera is missing.", null);
                return;
            }
            if (!PlayerCamera.TryGetPlayerCamera(cameraData.camera, out PlayerCamera playerCamera))
                return;

            Dictionary<GridManager.Grid, LXRes> resources = self.m_gridLXDrawResources;
            if (playerCamera.IsFirstDrawnCamera())
            {
                if (resources.Count > 0)
                {
                    using (ThreadSafeListPool<GridManager.Grid>.Get(out List<GridManager.Grid> inactive))
                    {
                        foreach (GridManager.Grid grid in resources.Keys)
                        {
                            if (!grid.IsActiveGrid())
                                inactive.Add(grid);
                        }
                        foreach (GridManager.Grid grid in inactive)
                        {
                            resources[grid].Dispose();
                            resources.Remove(grid);
                        }
                    }
                }

                self.ResetComputeBufferPoolUsage();
                foreach (LXRes res in resources.Values)
                {
                    res.TickUpdateCounter();
                    if (!res.DoDrawClearUpdate || res.m_requestedClear)
                        continue;
                    using (IUnsafeRenderGraphBuilder builder = renderGraph.AddUnsafePass<LXPass.PassData_PartialClear>("LX -- once-per-frame clears", out LXPass.PassData_PartialClear passData))
                    {
                        TextureHandle target = renderGraph.ImportTexture(res.m_LXRT[res.bFlip ? LXPass.s_LXRT_Direct_1 : LXPass.s_LXRT_Direct_2]);
                        builder.UseTexture(target, AccessFlags.WriteAll);
                        builder.AllowPassCulling(false);
                        passData.clearTarget = target;
                        passData.clearCol = LXPass.__f_clearColLX();
                        builder.SetRenderFunc((LXPass.PassData_PartialClear data, UnsafeGraphContext context) => ClearPassFunc(data, context));
                    }
                }

                SingletonManager<LXManager>.Instance.CleanInactiveResources();

                Dictionary<Camera, PlayerCamera> playerCameras = PlayerCamera.__f_m_PlayerCameraLookup();
                foreach (PlayerCamera other in playerCameras.Values)
                {
                    // approx: SingletonManager<GridManager>.get_Instance and GridManager.TryGetActiveGrid inlined natively
                    ELocalPlayerId localId = PlayerWrapper_Local.__bf_LocalId((PlayerWrapper_Local)other.Source);
                    if (SingletonManager<GridManager>.Instance.m_activeGrids.TryGetValue(localId, out GridManager.Grid activeGrid))
                        self.GetLXDrawResources(activeGrid).EnsureResources(activeGrid);
                }

                foreach (GridManager.Grid grid in resources.Keys)
                {
                    if (grid == null || grid.Width <= 0 || grid.Height <= 0)
                        continue;
                    if (LXPass.__f_m_LXScatterCS(self) == null)
                        continue;
                    if (LXPass.__f_m_LXPropogateCS(self) == null)
                        continue;
                    LXRes res = self.GetLXDrawResources(grid);
                    if (res.m_requestedClear)
                    {
                        res.m_requestedClear = false;
                        for (int i = 0; i < res.m_LXRT.Length; i++)
                        {
                            using (IUnsafeRenderGraphBuilder builder = renderGraph.AddUnsafePass<LXPass.PassData_PartialClear>(string.Format("LX -- clear grid pass {0}", i), out LXPass.PassData_PartialClear passData))
                            {
                                TextureHandle target = renderGraph.ImportTexture(res.m_LXRT[i]);
                                builder.UseTexture(target, AccessFlags.WriteAll);
                                builder.AllowPassCulling(false);
                                passData.clearTarget = target;
                                passData.clearCol = LXPass.__f_clearColLX();
                                builder.SetRenderFunc((LXPass.PassData_PartialClear data, UnsafeGraphContext context) => ClearPassFunc(data, context));
                            }
                        }
                    }

                    List<LXManager.LoxelGridOps> gridOps = SingletonManager<LXManager>.Instance.GetLoxelGridOps(grid);
                    if (gridOps != null)
                    {
                        bool doScatter = false;
                        bool doInject = false;
                        foreach (LXManager.LoxelGridOps op in gridOps)
                        {
                            doScatter |= op.m_activeLoxelNum > 0;
                            doInject |= op.m_injectionLoxelNum > 0;
                        }
                        doScatter &= res.DoDrawScatterUpdate;
                        doInject &= res.DoDrawInjectUpdate;
                        if (doScatter || doInject)
                        {
                            if (doScatter)
                            {
                                SharedRenderParamsSO shared = null;
                                foreach (PlayerCamera other in playerCameras.Values)
                                {
                                    GridManager gm = SingletonManager<GridManager>.Instance;
                                    if (gm.TryGetActiveGrid(PlayerWrapper_Local.__bf_LocalId(other.LocalSource), out GridManager.Grid otherGrid) && otherGrid == grid)
                                    {
                                        shared = PlayerCamera.__f_m_sharedRenderParamsInstance(other);
                                        break;
                                    }
                                }
                                if (shared != null)
                                {
                                    SharedRenderParamsSO.TODParams tod = shared.m_timeOfDayParams;
                                    Color scatterLighting = (tod.skyCol + tod.horizonCol + tod.sunCol) * tod.packedParams.x;
                                    RTHandle dest = res.m_LXRT[res.bFlip ? LXPass.s_LXRT_GI_1 : LXPass.s_LXRT_GI_2];
                                    for (int i = 0; i < gridOps.Count; i++)
                                    {
                                        LXManager.LoxelGridOps op = gridOps[i];
                                        if (op.m_activeLoxelNum <= 0)
                                            continue;
                                        ComputeBuffer buffer = self.GetNextBuffer();
                                        buffer.SetData(op.loxelGridData, 0, 0, op.m_activeLoxelNum);
                                        using (IUnsafeRenderGraphBuilder builder = renderGraph.AddUnsafePass<LXPass.PassData_Scatter>("LX -- scatter", out LXPass.PassData_Scatter passData))
                                        {
                                            builder.AllowPassCulling(false);
                                            passData.scatterLighting = scatterLighting;
                                            passData.dest = dest;
                                            passData.destWidth = res.m_width;
                                            passData.destHeight = res.m_height;
                                            passData.LoxelGridRefWidth = LXRes.__f_m_gridWidthLX(res);
                                            passData.LoxelGridRefHeight = LXRes.__f_m_gridHeightLX(res);
                                            passData.scatterBuffer = buffer;
                                            passData.scatterOpNum = op.m_activeLoxelNum;
                                            builder.SetRenderFunc(LXPass.__f_m_execScatter(self));
                                        }
                                    }
                                }
                            }
                            if (doInject)
                            {
                                RTHandle dest = res.m_LXRT[res.bFlip ? LXPass.s_LXRT_Direct_1 : LXPass.s_LXRT_Direct_2];
                                for (int i = 0; i < gridOps.Count; i++)
                                {
                                    LXManager.LoxelGridOps op = gridOps[i];
                                    if (op.m_injectionLoxelNum <= 0)
                                        continue;
                                    ComputeBuffer buffer = self.GetNextBuffer();
                                    buffer.SetData(op.loxelInjectData, 0, 0, op.m_injectionLoxelNum);
                                    using (IUnsafeRenderGraphBuilder builder = renderGraph.AddUnsafePass<LXPass.PassData_Inject>("LX -- inject", out LXPass.PassData_Inject passData))
                                    {
                                        builder.AllowPassCulling(false);
                                        passData.dest = dest;
                                        passData.destWidth = res.m_width;
                                        passData.destHeight = res.m_height;
                                        passData.LoxelGridRefWidth = LXRes.__f_m_gridWidthLX(res);
                                        passData.LoxelGridRefHeight = LXRes.__f_m_gridHeightLX(res);
                                        passData.injectBuffer = buffer;
                                        passData.injectOpNum = op.m_injectionLoxelNum;
                                        builder.SetRenderFunc(LXPass.__f_m_execInject(self));
                                    }
                                }
                            }
                        }
                    }
                    if (res.DoDrawInjectUpdate)
                        res.bFlip = !res.bFlip;
                }

                foreach (KeyValuePair<GridManager.Grid, LXRes> pair in resources)
                {
                    GridManager.Grid grid = pair.Key;
                    LXRes res = pair.Value;
                    if (grid == null)
                        continue;
                    if (res.m_width <= 0 || res.m_height <= 0 || res.m_LXRT == null || !res.DoPropogateUpdate)
                        continue;
                    EnviroDataSO enviro = null;
                    Color edgeColor = new Color(0f, 0f, 0f, 1f);
                    foreach (PlayerCamera other in playerCameras.Values)
                    {
                        GridManager gm = SingletonManager<GridManager>.Instance;
                        if (!gm.TryGetActiveGrid(PlayerWrapper_Local.__bf_LocalId(other.LocalSource), out GridManager.Grid otherGrid) || otherGrid != grid)
                            continue;
                        enviro = SingletonManager<EnviroManager>.Instance.GetActiveEnviro(PlayerWrapper_Local.__bf_LocalId(other.LocalSource));
                        if (enviro != null)
                        {
                            SharedRenderParamsSO.TODParams tod = PlayerCamera.__f_m_sharedRenderParamsInstance(other).m_timeOfDayParams;
                            float r = (tod.skyCol.r + tod.horizonCol.r + tod.sunCol.r) * tod.packedParams.x;
                            float g = (tod.skyCol.g + tod.horizonCol.g + tod.sunCol.g) * tod.packedParams.x;
                            float b = (tod.skyCol.b + tod.horizonCol.b + tod.sunCol.b) * tod.packedParams.x;
                            edgeColor = new Color(r * enviro.m_lxEdgeColor.r, g * enviro.m_lxEdgeColor.g, b * enviro.m_lxEdgeColor.b, 0f);
                        }
                        break;
                    }
                    if (enviro == null)
                        edgeColor = new Color(0f, 0f, 0f, 0f);
                    using (IUnsafeRenderGraphBuilder builder = renderGraph.AddUnsafePass<LXPass.PassData_BorderFill>("LX -- border fill", out LXPass.PassData_BorderFill passData))
                    {
                        builder.AllowPassCulling(false);
                        passData.dest = res.m_LXRT[LXPass.s_LXRT_GI_3];
                        passData.width = res.m_width;
                        passData.height = res.m_height;
                        passData.edgeColor = edgeColor;
                        builder.SetRenderFunc(LXPass.__f_m_execBorderFill(self));
                    }
                }

                foreach (LXRes res in resources.Values)
                {
                    if (!res.DoPropogateUpdate || res.m_width <= 0 || res.m_height <= 0)
                        continue;
                    using (IUnsafeRenderGraphBuilder builder = renderGraph.AddUnsafePass<LXPass.PassData_Propogate>("LX -- propogation", out LXPass.PassData_Propogate passData))
                    {
                        builder.AllowPassCulling(false);
                        passData.width = res.m_width;
                        passData.height = res.m_height;
                        passData.lxRead = res.m_LXRT[res.bFlip ? LXPass.s_LXRT_GI_2 : LXPass.s_LXRT_GI_1];
                        passData.lxWrite = res.m_LXRT[LXPass.s_LXRT_GI_3];
                        passData.directRead = res.m_LXRT[res.bFlip ? LXPass.s_LXRT_Direct_2 : LXPass.s_LXRT_Direct_1];
                        passData.directWrite = res.m_LXRT[LXPass.s_LXRT_Direct_3];
                        builder.SetRenderFunc(LXPass.__f_m_execPropogate(self));
                    }
                }
            }

            // every camera: bind the GI / direct results of its own active grid
            GridManager gridManager = SingletonManager<GridManager>.Instance;
            ELocalPlayerId cameraPlayer = PlayerWrapper_Local.__bf_LocalId((PlayerWrapper_Local)playerCamera.Source);
            // approx: GridManager.TryGetActiveGrid inlined natively
            if (!gridManager.m_activeGrids.TryGetValue(cameraPlayer, out GridManager.Grid cameraGrid))
                return;
            if (cameraGrid == null || !cameraGrid.IsActiveGrid() || cameraGrid.Width <= 0 || cameraGrid.Height <= 0)
                return;
            LXRes cameraRes = self.GetLXDrawResources(cameraGrid);
            // approx: RenderGraph.ImportTexture inlined natively (RenderGraphResourceRegistry.ImportTexture with default params)
            TextureHandle giTex = renderGraph.ImportTexture(cameraRes.m_LXRT[LXPass.s_LXRT_GI_3]);
            TextureHandle directTex = renderGraph.ImportTexture(cameraRes.m_LXRT[LXPass.s_LXRT_Direct_3]);
            using (IRasterRenderGraphBuilder builder = renderGraph.AddRasterRenderPass<LXPass.BindPassData>("LX -- Global Binds", out LXPass.BindPassData passData))
            {
                builder.AllowGlobalStateModification(true);
                builder.AllowPassCulling(false);
                builder.SetGlobalTextureAfterPass(giTex, LXPass.__f_s_SV_enviroGILX());
                builder.SetGlobalTextureAfterPass(directTex, LXPass.__f_s_SV_enviroDirectLX());
                // approx: GridManager.GetGridUnityOffset inlined natively (same TryGetValue + "Unable to find world offset" throw)
                Vector3 offset = SingletonManager<GridManager>.Instance.GetGridUnityOffset(cameraGrid);
                passData.lxParams = new Vector4(1f / (cameraRes.m_width + 2), 1f / (cameraRes.m_height + 2), offset.x - 1f, offset.z - 1f);
                builder.SetRenderFunc((LXPass.BindPassData data, RasterGraphContext ctx) =>
                {
                    ctx.cmd.SetGlobalVector(LXPass.__f_s_SV_enviroLXParams(), data.lxParams);
                });
            }
        }

        // ---------------- LXDraw.CustomRenderPass.LXDrawResources ----------------

        [Restores("LXDraw/CustomRenderPass/LXDrawResources", ".cctor")]
        public static void Res_Cctor()
        {
            LXRes.__f_s_LXPropDebugID() = "LX Prop";
            LXRes.__f_s_LXClearDebugID() = "LX Clear";
            LXRes.__f_s_LXScatterDebugID() = "LX Scatter";
            LXRes.__f_s_LXInjectDebugID() = "LX Inject";
            LXRes.__f_s_rtfColOnly() = RenderTextureFormat.RGB111110Float;
            LXRes.__f_s_rtfColOnlyFallback() = RenderTextureFormat.ARGBHalf;
            LXRes.__f_s_rtfColHeight() = RenderTextureFormat.ARGBHalf;
        }

        [Restores("LXDraw/CustomRenderPass/LXDrawResources", "TickUpdateCounter")]
        public static void Res_TickUpdateCounter(LXRes self)
        {
            // approx: GFXSyncTimer.IsModulusCycleOffset inlined natively
            self.DoPropogateUpdate = SingletonManager<GFXManager>.Instance.m_gfxSyncTimer.IsModulusCycleOffset(LXRes.__f_s_LXPropDebugID(), LXDraw.s_updateHzPropogate, LXDraw.s_updateHzPropogateOffset);
            self.DoDrawClearUpdate = SingletonManager<GFXManager>.Instance.m_gfxSyncTimer.EnsureIndex(LXDraw.s_updateHzRange) == LXDraw.s_updateIDXClear;
            self.DoDrawScatterUpdate = SingletonManager<GFXManager>.Instance.m_gfxSyncTimer.EnsureIndex(LXDraw.s_updateHzRange) == LXDraw.s_updateIDXScatter;
            self.DoDrawInjectUpdate = SingletonManager<GFXManager>.Instance.m_gfxSyncTimer.EnsureIndex(LXDraw.s_updateHzRange) == LXDraw.s_updateIDXInject;
        }

        [Restores("LXDraw/CustomRenderPass/LXDrawResources", "EnsureResources")]
        public static void Res_EnsureResources(LXRes self, GridManager.Grid a_gridRef)
        {
            if (self.m_LXRT == null)
            {
                self.bFlip = false;
                LXRes.__f_m_gridWidthLX(self) = a_gridRef.Width;
                LXRes.__f_m_gridHeightLX(self) = a_gridRef.Height;
                self.m_width = Math.Min(LXManager.s_maxGridSize, LXRes.__f_m_gridWidthLX(self));
                self.m_height = Math.Min(LXManager.s_maxGridSize, LXRes.__f_m_gridHeightLX(self));

                RenderTextureDescriptor directDesc = new RenderTextureDescriptor(self.m_width + 2, self.m_height + 2, LXRes.__f_s_rtfColOnlyFallback(), 0);
                directDesc.enableRandomWrite = true;
                directDesc.graphicsFormat = GraphicsFormatUtility.GetLinearFormat(directDesc.graphicsFormat);
                RenderTextureDescriptor giDesc = new RenderTextureDescriptor(self.m_width + 2, self.m_height + 2, LXRes.__f_s_rtfColHeight(), 0);
                giDesc.enableRandomWrite = true;
                giDesc.graphicsFormat = GraphicsFormatUtility.GetLinearFormat(giDesc.graphicsFormat);

                self.m_LXRT = new RTHandle[LXPass.s_numRT];
                for (int i = 0; i < self.m_LXRT.Length; i++)
                {
                    string name = string.Format("LX Buffer {0} - {1}", i, Grid2D.__f_m_level(a_gridRef).GetLevelName());
                    RenderTextureDescriptor desc = i > LXPass.s_LXRT_GI_3 ? directDesc : giDesc;
                    self.m_LXRT[i] = RTHandles.Alloc(desc, FilterMode.Point, TextureWrapMode.Repeat, false, 1, 0f, name);
                    self.m_LXRT[i].rt.wrapMode = TextureWrapMode.Clamp;
                    self.m_LXRT[i].rt.filterMode = FilterMode.Bilinear;
                    self.m_LXRT[i].rt.anisoLevel = 0;
                    GraphicsDebugWindow.RegisterRT(self.m_LXRT[i] != null ? self.m_LXRT[i].rt : null, name);
                }
                self.m_requestedClear = true;
            }
            for (int i = 0; i < self.m_LXRT.Length; i++)
            {
                if (self.m_LXRT[i] != null && !self.m_LXRT[i].rt.IsCreated())
                {
                    self.m_LXRT[i].rt.Create();
                    self.m_requestedClear = true;
                }
            }
        }

        [Restores("LXDraw/CustomRenderPass/LXDrawResources", "Dispose")]
        public static void Res_Dispose(LXRes self)
        {
            if (self.m_LXRT == null)
                return;
            for (int i = 0; i < self.m_LXRT.Length; i++)
            {
                if (self.m_LXRT[i] != null)
                {
                    self.m_LXRT[i].Release();
                    self.m_LXRT[i] = null;
                }
            }
        }

        // ---------------- natively empty methods ----------------

        [Restores("LXDraw/CustomRenderPass/LXDrawResources", ".ctor")]
        public static void Res_Ctor(LXRes self)
        {
        }

        [Restores("GlobalsPass", "OnCameraCleanup")]
        public static void GlobalsPass_OnCameraCleanup(GlobalsPass self, CommandBuffer cmd)
        {
        }
    }
}
