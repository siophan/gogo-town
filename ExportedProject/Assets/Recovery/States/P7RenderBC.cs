using System;
using System.Collections.Generic;
using Core.Actors.Debugging;
using Core.Cameras;
using Core.Debugging;
using Core.GFX;
using Core.Grids;
using Core.Managers;
using Core.Managers.Common;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;
using CRP = ReflectionDrawRenderGraph.CustomRenderPass;
using RDR = ReflectionDrawRenderGraph.CustomRenderPass.RefDrawResources;

namespace GGT.Recovery.States {
    // par7 renderB, part C: ReflectionDrawRenderGraph (ReflectionDraw.cs), the per-grid sky reflection sphere map.
    // Every camera frame it keeps two 64x64 R11G11B10 buffers (4 mips) per active grid; every 12th GFX frame (or right
    // after the buffers were made) it draws the sky into RT1 mip 0 ("Reflection Sky"), builds RT2 mips 1..3 with
    // CSConvolveMipMulti ("Reflection Mips"), blurs them back into RT1 mips 1..3 with CSConvolveBlur ("Reflection
    // Blur"), and always binds RT1 as _enviroReflection ("Reflection Bind Global").
    // Note: GGT.Recovery.Rendering.EnviroReflectionDriver already runs a static copy of this work from the camera
    // code; with the render:ReflectionDrawRenderGraph gate on, both would draw.
    public static class P7RenderBC {
        // ================= ReflectionDrawRenderGraph =================

        [Restores("ReflectionDrawRenderGraph", "Create")]
        public static void RDRG_Create(ReflectionDrawRenderGraph self) {
            // approx: native inlines the CustomRenderPass constructor (calls it instead)
            self.m_scriptablePass = new CRP();
            self.m_scriptablePass.Init(self.reflectionMat, self.convolveMipsCS, self.convolveBlurCS);
            self.m_scriptablePass.renderPassEvent = RenderPassEvent.BeforeRenderingGbuffer;
        }

        [Restores("ReflectionDrawRenderGraph", "AddRenderPasses")]
        public static void RDRG_AddRenderPasses(ReflectionDrawRenderGraph self, ScriptableRenderer renderer, ref RenderingData renderingData) {
            if (!P7Gates.IsOn("render:ReflectionDrawRenderGraph")) return; // approx: gated by P7Gates (render:ReflectionDrawRenderGraph), off by default
            renderer.EnqueuePass(self.m_scriptablePass);
        }

        [Restores("ReflectionDrawRenderGraph", "Dispose")]
        public static void RDRG_Dispose(ReflectionDrawRenderGraph self, bool disposing) {
            if (self.m_scriptablePass != null) self.m_scriptablePass.Dispose();
        }

        // ================= CustomRenderPass =================

        [Restores("ReflectionDrawRenderGraph/CustomRenderPass", ".cctor")]
        public static void CRP_cctor() {
            CRP.__f_s_SV_cloudTex() = Shader.PropertyToID("_cloudTexture");
            CRP.__f_s_SV_cloudParams() = Shader.PropertyToID("_cloudParams");
            CRP.__f_s_SV_enviroReflection() = Shader.PropertyToID("_enviroReflection");
            CRP.__f_s_SV_readWidth() = Shader.PropertyToID("readWidth");
            CRP.__f_s_SV_readHeight() = Shader.PropertyToID("readHeight");
            CRP.__f_s_SV_mipIndex() = Shader.PropertyToID("mipIndex");
            CRP.__f_s_SV_RWTexture() = Shader.PropertyToID("RWTexture");
            CRP.__f_s_SV_ReadTexture() = Shader.PropertyToID("ReadTexture");
            CRP.__f_s_SV_RWwriteTextures() = new int[] {
                Shader.PropertyToID("RWwriteTexture0"), Shader.PropertyToID("RWwriteTexture1"),
                Shader.PropertyToID("RWwriteTexture2"), Shader.PropertyToID("RWwriteTexture3"),
            };
            CRP.__f_s_dimRT() = 64;
            CRP.__f_s_MipNum() = 4;
        }

        [Restores("ReflectionDrawRenderGraph/CustomRenderPass", ".ctor")]
        public static void CRP_ctor(CRP self) {
            CRP.__f_m_gridRefDrawResources(self) = new Dictionary<GridManager.Grid, RDR>();
            CRP.__f_m_lastCleanupFrame(self) = -1;
        }

        [Restores("ReflectionDrawRenderGraph/CustomRenderPass", "GetRefDrawResources")]
        public static RDR CRP_GetRefDrawResources(CRP self, GridManager.Grid a_gridRef) {
            var dict = CRP.__f_m_gridRefDrawResources(self);
            if (dict.TryGetValue(a_gridRef, out RDR resources)) return resources;
            resources = new RDR();
            dict.Add(a_gridRef, resources);
            return resources;
        }

        [Restores("ReflectionDrawRenderGraph/CustomRenderPass", "Init")]
        public static void CRP_Init(CRP self, Material material, ComputeShader mipCS, ComputeShader blurCS) {
            CRP.__f_reflectionMat(self) = material;
            CRP.__f_convolveMipsCS(self) = mipCS;
            CRP.__f_convolveBlurCS(self) = blurCS;
            ComputeShader mips = CRP.__f_convolveMipsCS(self);
            // approx: HasKernel check added at merge (the exported compute shaders have no Metal variant: FindKernel throws there and Create runs at boot)
            CRP.__f_mipsKernelID(self) = mips != null && mips.HasKernel("CSConvolveMipMulti") ? mips.FindKernel("CSConvolveMipMulti") : -1;
            ComputeShader blur = CRP.__f_convolveBlurCS(self);
            CRP.__f_blurKernelID(self) = blur != null && blur.HasKernel("CSConvolveBlur") ? blur.FindKernel("CSConvolveBlur") : -1;
            CRP.__f_m_isReady(self) = CRP.__f_reflectionMat(self) != null
                && CRP.__f_convolveMipsCS(self) != null && CRP.__f_mipsKernelID(self) >= 0
                && CRP.__f_convolveBlurCS(self) != null && CRP.__f_blurKernelID(self) >= 0;
            if (CRP.__f_m_isReady(self)) return;
            if (CRP.__f_reflectionMat(self) == null)
                Log.Error((object)"ReflectionDraw: reflectionMat serialized reference is missing - reflection pass disabled.");
            if (CRP.__f_convolveMipsCS(self) == null)
                Log.Error((object)"ReflectionDraw: convolveMipsCS serialized reference is missing - reflection pass disabled.");
            else if (CRP.__f_mipsKernelID(self) < 0)
                Log.Error((object)"ReflectionDraw: kernel CSConvolveMipMulti not found in convolveMipsCS - reflection pass disabled.");
            if (CRP.__f_convolveBlurCS(self) == null)
                Log.Error((object)"ReflectionDraw: convolveBlurCS serialized reference is missing - reflection pass disabled.");
            else if (CRP.__f_blurKernelID(self) < 0)
                Log.Error((object)"ReflectionDraw: kernel CSConvolveBlur not found in convolveBlurCS - reflection pass disabled.");
        }

        [Restores("ReflectionDrawRenderGraph/CustomRenderPass", "RecordRenderGraph")]
        public static void CRP_RecordRenderGraph(CRP self, RenderGraph renderGraph, ContextContainer frameContext) {
            if (!CRP.__f_m_isReady(self)) return;
            UniversalCameraData cameraData = frameContext.Get<UniversalCameraData>();
            Camera camera = cameraData.camera;
            if (camera == null) {
                Log.Error((object)"Camera is missing.");
                return;
            }
            if (!PlayerCamera.TryGetPlayerCamera(cameraData.camera, out PlayerCamera playerCamera)) return;

            // once per frame: drop the buffers of grids that are no longer active
            int frame = Time.frameCount;
            if (CRP.__f_m_lastCleanupFrame(self) != frame) {
                CRP.__f_m_lastCleanupFrame(self) = frame;
                using (ThreadSafeListPool<GridManager.Grid>.Get(out List<GridManager.Grid> inactive)) {
                    foreach (GridManager.Grid grid in CRP.__f_m_gridRefDrawResources(self).Keys)
                        if (!grid.IsActiveGrid()) inactive.Add(grid);
                    foreach (GridManager.Grid grid in inactive) {
                        CRP.__f_m_gridRefDrawResources(self)[grid].Dispose();
                        CRP.__f_m_gridRefDrawResources(self).Remove(grid);
                    }
                }
            }

            GridManager gridManager = SingletonManager<GridManager>.Instance;
            var localId = playerCamera.LocalSource.LocalId;
            if (!gridManager.m_activeGrids.TryGetValue(localId, out GridManager.Grid activeGrid)) return;
            RDR resources = self.GetRefDrawResources(activeGrid);
            resources.EnsureResources(activeGrid);

            SharedRenderParamsSO sharedParams = RenderManager.GetActiveSharedRenderParams();
            if (sharedParams == null) return;

            TextureHandle rt1 = renderGraph.ImportTexture(resources.m_reflectionRT1Handle);
            TextureHandle rt2 = renderGraph.ImportTexture(resources.m_reflectionRT2Handle);

            if (resources.TickUpdateCounter()) {
                Texture cloudTex = sharedParams.m_timeOfDayParams.cloudTexture;
                if (cloudTex == null) cloudTex = Texture2D.whiteTexture;
                Vector4 cloudParams = sharedParams.m_timeOfDayParams.cloudParams;

                // approx: native passes the build machine's caller file path and line 314 explicitly.
                using (IUnsafeRenderGraphBuilder builder = renderGraph.AddUnsafePass<CRP.SkyPassData>("Reflection Sky", out CRP.SkyPassData passData)) {
                    passData.dest = rt1;
                    passData.material = CRP.__f_reflectionMat(self);
                    passData.cloudTex = cloudTex;
                    passData.cloudParams = cloudParams;
                    builder.UseTexture(in rt1, AccessFlags.Write);
                    builder.AllowPassCulling(false);
                    builder.AllowGlobalStateModification(true);
                    // <>c.<RecordRenderGraph>b__27_0
                    builder.SetRenderFunc<CRP.SkyPassData>(static (CRP.SkyPassData data, UnsafeGraphContext context) => {
                        CommandBuffer cmd = CommandBufferHelpers.GetNativeCommandBuffer(context.cmd);
                        cmd.SetGlobalTexture(CRP.__f_s_SV_cloudTex(), new RenderTargetIdentifier(data.cloudTex));
                        cmd.SetGlobalVector(CRP.__f_s_SV_cloudParams(), data.cloudParams);
                        cmd.Blit((Texture)null, (RenderTargetIdentifier)data.dest, data.material, 0);
                    });
                }

                // approx: native passes the build machine's caller file path and line 335 explicitly.
                using (IUnsafeRenderGraphBuilder builder = renderGraph.AddUnsafePass<CRP.ComputePassData>("Reflection Mips", out CRP.ComputePassData passData)) {
                    passData.cs = CRP.__f_convolveMipsCS(self);
                    passData.kernel = CRP.__f_mipsKernelID(self);
                    passData.readTex = rt1;
                    passData.writeTex = rt2;
                    builder.UseTexture(in rt1, AccessFlags.Read);
                    builder.UseTexture(in rt2, AccessFlags.Write);
                    builder.AllowPassCulling(false);
                    builder.SetRenderFunc<CRP.ComputePassData>((CRP.ComputePassData data, UnsafeGraphContext context) =>
                        CRP_RecordRenderGraph_b27_1(self, data, context));
                }

                // approx: native passes the build machine's caller file path and line 354 explicitly.
                using (IUnsafeRenderGraphBuilder builder = renderGraph.AddUnsafePass<CRP.ComputePassData>("Reflection Blur", out CRP.ComputePassData passData)) {
                    passData.cs = CRP.__f_convolveBlurCS(self);
                    passData.kernel = CRP.__f_blurKernelID(self);
                    passData.readTex = rt2;
                    passData.writeTex = rt1;
                    builder.UseTexture(in rt2, AccessFlags.Read);
                    builder.UseTexture(in rt1, AccessFlags.Write);
                    builder.AllowPassCulling(false);
                    builder.SetRenderFunc<CRP.ComputePassData>((CRP.ComputePassData data, UnsafeGraphContext context) =>
                        CRP_RecordRenderGraph_b27_2(self, data, context));
                }
            }

            // approx: native passes the build machine's caller file path and line 374 explicitly.
            using (IUnsafeRenderGraphBuilder builder = renderGraph.AddUnsafePass<CRP.BindPassData>("Reflection Bind Global", out CRP.BindPassData passData)) {
                passData.handle = rt1;
                builder.UseTexture(in rt1, AccessFlags.Read);
                builder.AllowPassCulling(false);
                builder.AllowGlobalStateModification(true);
                builder.SetGlobalTextureAfterPass(in rt1, CRP.__f_s_SV_enviroReflection());
                // <>c.<RecordRenderGraph>b__27_3: empty
                builder.SetRenderFunc<CRP.BindPassData>(static (CRP.BindPassData data, UnsafeGraphContext context) => { });
            }
        }

        [Restores("ReflectionDrawRenderGraph/CustomRenderPass", "<RecordRenderGraph>b__27_1")]
        public static void CRP_RecordRenderGraph_b27_1(CRP self, CRP.ComputePassData data, UnsafeGraphContext context) {
            self.ExecuteMipChainGeneration(data, CommandBufferHelpers.GetNativeCommandBuffer(context.cmd));
        }

        [Restores("ReflectionDrawRenderGraph/CustomRenderPass", "<RecordRenderGraph>b__27_2")]
        public static void CRP_RecordRenderGraph_b27_2(CRP self, CRP.ComputePassData data, UnsafeGraphContext context) {
            self.ExecuteBlurPass(data, CommandBufferHelpers.GetNativeCommandBuffer(context.cmd));
        }

        [Restores("ReflectionDrawRenderGraph/CustomRenderPass", "ExecuteMipChainGeneration")]
        public static void CRP_ExecuteMipChainGeneration(CRP self, CRP.ComputePassData data, CommandBuffer cmd) {
            int dim = CRP.__f_s_dimRT();
            cmd.SetComputeTextureParam(data.cs, data.kernel, CRP.__f_s_SV_ReadTexture(), (RenderTargetIdentifier)data.readTex, 0, RenderTextureSubElement.Default);
            cmd.SetComputeIntParam(data.cs, CRP.__f_s_SV_readWidth(), dim);
            cmd.SetComputeIntParam(data.cs, CRP.__f_s_SV_readHeight(), dim);
            for (int mip = 1; mip < CRP.__f_s_MipNum(); mip++)
                cmd.SetComputeTextureParam(data.cs, data.kernel, CRP.__f_s_SV_RWwriteTextures()[mip], (RenderTargetIdentifier)data.writeTex, mip, RenderTextureSubElement.Default);
            cmd.DispatchCompute(data.cs, data.kernel, (dim + 7) / 8, (dim + 7) / 8, 1);
        }

        [Restores("ReflectionDrawRenderGraph/CustomRenderPass", "ExecuteBlurPass")]
        public static void CRP_ExecuteBlurPass(CRP self, CRP.ComputePassData data, CommandBuffer cmd) {
            for (int mip = 1; mip < CRP.__f_s_MipNum(); mip++) {
                int width = CRP.__f_s_dimRT() >> mip;
                int height = CRP.__f_s_dimRT() >> mip;
                cmd.SetComputeIntParam(data.cs, CRP.__f_s_SV_readWidth(), width);
                cmd.SetComputeIntParam(data.cs, CRP.__f_s_SV_readHeight(), height);
                cmd.SetComputeIntParam(data.cs, CRP.__f_s_SV_mipIndex(), mip);
                cmd.SetComputeTextureParam(data.cs, data.kernel, CRP.__f_s_SV_ReadTexture(), (RenderTargetIdentifier)data.readTex, 0, RenderTextureSubElement.Default);
                cmd.SetComputeTextureParam(data.cs, data.kernel, CRP.__f_s_SV_RWTexture(), (RenderTargetIdentifier)data.writeTex, mip, RenderTextureSubElement.Default);
                cmd.DispatchCompute(data.cs, data.kernel, (width + 7) / 8, (height + 7) / 8, 1);
            }
        }

        [Restores("ReflectionDrawRenderGraph/CustomRenderPass", "Dispose")]
        public static void CRP_Dispose(CRP self) {
            var dict = CRP.__f_m_gridRefDrawResources(self);
            foreach (RDR resources in dict.Values) resources.Dispose();
            dict.Clear();
        }

        // ================= RefDrawResources =================

        [Restores("ReflectionDrawRenderGraph/CustomRenderPass/RefDrawResources", ".cctor")]
        public static void RDR_cctor() {
            RDR.__f_s_updateHz() = 12;
            RDR.__f_s_updateOffset() = 0;
            RDR.__f_s_refDrawDebugID() = "ReflectionDraw";
            RDR.__f_s_renderTextureFormat() = RenderTextureFormat.RGB111110Float;
        }

        [Restores("ReflectionDrawRenderGraph/CustomRenderPass/RefDrawResources", ".ctor")]
        public static void RDR_ctor(RDR self) {
            RDR.__f_m_doDraw(self) = true;
        }

        [Restores("ReflectionDrawRenderGraph/CustomRenderPass/RefDrawResources", "ForceUpdate")]
        public static void RDR_ForceUpdate(RDR self) {
            RDR.__f_m_doDraw(self) = true;
        }

        [Restores("ReflectionDrawRenderGraph/CustomRenderPass/RefDrawResources", "TickUpdateCounter")]
        public static bool RDR_TickUpdateCounter(RDR self) {
            bool result = RDR.__f_m_doDraw(self)
                || SingletonManager<GFXManager>.Instance.m_gfxSyncTimer.EnsureIndex(RDR.__f_s_updateHz()) == RDR.__f_s_updateOffset();
            RDR.__f_m_doDraw(self) = false;
            return result;
        }

        [Restores("ReflectionDrawRenderGraph/CustomRenderPass/RefDrawResources", "EnsureResources")]
        public static void RDR_EnsureResources(RDR self, GridManager.Grid a_gridRef) {
            if (self.m_reflectionRT1Handle != null) {
                if (self.m_reflectionRT1Handle.rt.IsCreated() && self.m_reflectionRT2Handle.rt.IsCreated()) return;
                RDR.ClearAllMips(self.m_reflectionRT1Handle.rt);
                RDR.ClearAllMips(self.m_reflectionRT2Handle.rt);
                RDR.__f_m_doDraw(self) = true;
                return;
            }

            int dim = CRP.__f_s_dimRT();
            var desc = new RenderTextureDescriptor(dim, dim, RDR.__f_s_renderTextureFormat(), 0, CRP.__f_s_MipNum(), RenderTextureReadWrite.Linear);
            desc.enableRandomWrite = true;
            desc.useMipMap = true;
            desc.autoGenerateMips = false;
            desc.graphicsFormat = GraphicsFormatUtility.GetLinearFormat(desc.graphicsFormat);

            string levelName = a_gridRef == null ? "EDITOR VIEW" : Grid2D.__f_m_level(a_gridRef).GetLevelName();
            string name1 = "Reflection Draw Buffer 1 - " + levelName;
            string name2 = "Reflection Draw Buffer 2 - " + levelName;

            self.m_reflectionRT1Handle = RTHandles.Alloc(desc, filterMode: FilterMode.Point, wrapMode: TextureWrapMode.Repeat,
                isShadowMap: false, anisoLevel: 1, mipMapBias: 0f, name: name1);
            self.m_reflectionRT1Handle.rt.wrapMode = TextureWrapMode.Clamp;
            self.m_reflectionRT1Handle.rt.filterMode = FilterMode.Trilinear;
            self.m_reflectionRT1Handle.rt.anisoLevel = 2;
            self.m_reflectionRT2Handle = RTHandles.Alloc(desc, filterMode: FilterMode.Point, wrapMode: TextureWrapMode.Repeat,
                isShadowMap: false, anisoLevel: 1, mipMapBias: 0f, name: name2);
            self.m_reflectionRT2Handle.rt.wrapMode = TextureWrapMode.Clamp;
            self.m_reflectionRT2Handle.rt.filterMode = FilterMode.Trilinear;
            self.m_reflectionRT2Handle.rt.anisoLevel = 2;

            GraphicsDebugWindow.RegisterRT(self.m_reflectionRT1Handle?.rt, name1);
            GraphicsDebugWindow.RegisterRT(self.m_reflectionRT2Handle?.rt, name2);
            RDR.ClearAllMips(self.m_reflectionRT1Handle.rt);
            RDR.ClearAllMips(self.m_reflectionRT2Handle.rt);
        }

        [Restores("ReflectionDrawRenderGraph/CustomRenderPass/RefDrawResources", "ClearAllMips")]
        public static void RDR_ClearAllMips(RenderTexture a_rt) {
            RenderTexture active = RenderTexture.active;
            for (int mip = 0; mip < CRP.__f_s_MipNum(); mip++) {
                Graphics.SetRenderTarget(a_rt, mip, CubemapFace.Unknown, 0);
                GL.Clear(false, true, new Color(0f, 0f, 0f, 0f), 1f);
            }
            RenderTexture.active = active;
        }

        [Restores("ReflectionDrawRenderGraph/CustomRenderPass/RefDrawResources", "Dispose")]
        public static void RDR_Dispose(RDR self) {
            if (self.m_reflectionRT1Handle != null) {
                RTHandles.Release(self.m_reflectionRT1Handle);
                self.m_reflectionRT1Handle = null;
            }
            if (self.m_reflectionRT2Handle != null) {
                RTHandles.Release(self.m_reflectionRT2Handle);
                self.m_reflectionRT2Handle = null;
            }
        }
    }
}
