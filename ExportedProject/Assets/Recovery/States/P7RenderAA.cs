using System;
using Core.Debugging;
using Core.Managers;
using Core.Managers.Common;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;
using UnityEngine.Rendering.Universal;
using BMP = FinalCustomPostProcessFeature.FinalCustomPostProcessPass.BloomMaterialParams;
using MCDPass = ManualCopyDepthFeature.ManualCopyDepthPass;

namespace GGT.Recovery.States
{
    // par7 renderA: DitherEffectFeature / DitherEffectPass and ManualCopyDepthFeature (+ pass), translated from native.
    public static class P7RenderAA
    {
        internal static void SetStatic(Type type, string name, object value)
        {
            type.GetField(name, System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic).SetValue(null, value);
        }

        // ---------------- DitherEffectFeature ----------------

        [Restores("DitherEffectFeature", ".ctor")]
        public static void DitherEffectFeature_Ctor(DitherEffectFeature self)
        {
            self.injectionPoint = RenderPassEvent.AfterRenderingPostProcessing;
        }

        [Restores("DitherEffectFeature", "Create")]
        public static void DitherEffectFeature_Create(DitherEffectFeature self)
        {
            self.m_Pass = new DitherEffectPass();
            self.m_Pass.renderPassEvent = self.injectionPoint;
        }

        [Restores("DitherEffectFeature", "AddRenderPasses")]
        public static void DitherEffectFeature_AddRenderPasses(DitherEffectFeature self, ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            if (!P7Gates.IsOn("render:DitherEffectFeature")) return; // approx: gated by P7Gates (render:DitherEffectFeature), off by default
            if (self.material == null) return;
            // approx: inlined DitherEffectPass.Setup (same two statements, restored below)
            self.m_Pass.Setup(self.material);
            renderer.EnqueuePass(self.m_Pass);
        }

        // ---------------- DitherEffectPass ----------------

        [Restores("DitherEffectPass", "Setup")]
        public static void DitherEffectPass_Setup(DitherEffectPass self, Material mat)
        {
            DitherEffectPass.__f_m_BlitMaterial(self) = mat;
            self.requiresIntermediateTexture = true;
        }

        [Restores("DitherEffectPass", "RecordRenderGraph")]
        public static void DitherEffectPass_RecordRenderGraph(DitherEffectPass self, RenderGraph renderGraph, ContextContainer frameData)
        {
            UniversalResourceData resourceData = frameData.Get<UniversalResourceData>();
            if (resourceData.isActiveTargetBackBuffer)
            {
                Log.Error((object)"Skipping render pass. DitherEffectRendererFeature requires an intermediate ColorTexture, we can't use the BackBuffer as a texture input.", null);
                return;
            }
            TextureHandle source = resourceData.activeColorTexture;
            TextureDesc destinationDesc = renderGraph.GetTextureDesc(source);
            destinationDesc.name = "CameraColor-DitherEffectPass";
            TextureHandle destination = renderGraph.CreateTexture(destinationDesc);
            RenderGraphUtils.BlitMaterialParameters para = new RenderGraphUtils.BlitMaterialParameters(source, destination, DitherEffectPass.__f_m_BlitMaterial(self), 0);
            // approx: native passes the build machine's caller file / line 58 explicitly.
            renderGraph.AddBlitPass(para, "DitherEffectPass");
            resourceData.cameraColor = destination;
        }

        // ---------------- ManualCopyDepthFeature ----------------

        [Restores("ManualCopyDepthFeature/Settings", ".ctor")]
        public static void ManualCopyDepthSettings_Ctor(ManualCopyDepthFeature.Settings self)
        {
            self.renderPassEvent = RenderPassEvent.AfterRenderingOpaques;
        }

        [Restores("ManualCopyDepthFeature", ".ctor")]
        public static void ManualCopyDepthFeature_Ctor(ManualCopyDepthFeature self)
        {
            self.settings = new ManualCopyDepthFeature.Settings();
        }

        [Restores("ManualCopyDepthFeature", "Create")]
        public static void ManualCopyDepthFeature_Create(ManualCopyDepthFeature self)
        {
            self.m_Pass = new MCDPass(self.settings.renderPassEvent, self.settings.renderPassOffset);
        }

        [Restores("ManualCopyDepthFeature", "AddRenderPasses")]
        public static void ManualCopyDepthFeature_AddRenderPasses(ManualCopyDepthFeature self, ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            if (!P7Gates.IsOn("render:ManualCopyDepthFeature")) return; // approx: gated by P7Gates (render:ManualCopyDepthFeature), off by default
            renderer.EnqueuePass(self.m_Pass);
        }

        [Restores("ManualCopyDepthFeature", "Dispose")]
        public static void ManualCopyDepthFeature_Dispose(ManualCopyDepthFeature self, bool disposing)
        {
            if (disposing && self.m_Pass != null)
            {
                // inlined ManualCopyDepthPass.Dispose
                CoreUtils.Destroy(MCDPass.__f_m_CopyDepthMaterial(self.m_Pass));
                MCDPass.__f_m_CopyDepthMaterial(self.m_Pass) = null;
            }
        }

        // ---------------- ManualCopyDepthFeature.ManualCopyDepthPass ----------------

        [Restores("ManualCopyDepthFeature/ManualCopyDepthPass", ".cctor")]
        public static void ManualCopyDepthPass_Cctor()
        {
            // static readonly fields: assigned by reflection
            SetStatic(typeof(MCDPass), "_CameraDepthAttachment", Shader.PropertyToID("_CameraDepthAttachment"));
            SetStatic(typeof(MCDPass), "_CameraDepthTexture", Shader.PropertyToID("_CameraDepthTexture"));
            SetStatic(typeof(MCDPass), "_ZWriteShaderHandle", Shader.PropertyToID("_ZWrite"));
        }

        [Restores("ManualCopyDepthFeature/ManualCopyDepthPass", ".ctor")]
        public static void ManualCopyDepthPass_Ctor(MCDPass self, RenderPassEvent evt, int renderPassOffset)
        {
            MCDPass.GKW_OUTPUT_DEPTH = GlobalKeyword.Create("_OUTPUT_DEPTH");
            MCDPass.GKWDepthMsaa2 = GlobalKeyword.Create("_DEPTH_MSAA_2");
            MCDPass.GKWDepthMsaa4 = GlobalKeyword.Create("_DEPTH_MSAA_4");
            MCDPass.GKWDepthMsaa8 = GlobalKeyword.Create("_DEPTH_MSAA_8");
            self.renderPassEvent = evt + renderPassOffset;
            if (MCDPass.__f_m_CopyDepthMaterial(self) == null)
                MCDPass.__f_m_CopyDepthMaterial(self) = CoreUtils.CreateEngineMaterial("Hidden/Universal Render Pipeline/CopyDepth");
            if (MCDPass.__f_m_CopyDepthMaterial(self) == null)
                Log.Error((object)"ManualCopyDepthPass: Failed to load CopyDepth shader.", null);
        }

        [Restores("ManualCopyDepthFeature/ManualCopyDepthPass", "Dispose")]
        public static void ManualCopyDepthPass_Dispose(MCDPass self)
        {
            CoreUtils.Destroy(MCDPass.__f_m_CopyDepthMaterial(self));
            MCDPass.__f_m_CopyDepthMaterial(self) = null;
        }

        [Restores("ManualCopyDepthFeature/ManualCopyDepthPass", "RecordRenderGraph")]
        public static void ManualCopyDepthPass_RecordRenderGraph(MCDPass self, RenderGraph renderGraph, ContextContainer frameData)
        {
            self.CopyMethod(renderGraph, frameData);
        }

        [Restores("ManualCopyDepthFeature/ManualCopyDepthPass", "IndirectionMethod")]
        public static void ManualCopyDepthPass_IndirectionMethod(MCDPass self, RenderGraph renderGraph, ContextContainer frameData)
        {
            UniversalResourceData resourceData = frameData.Get<UniversalResourceData>();
            UniversalCameraData cameraData = frameData.Get<UniversalCameraData>();
            TextureHandle destination = resourceData.gBuffer[4];
            if (!destination.IsValid()) return;
            // approx: native passes sampler = null and the build machine's caller file / line 111 explicitly.
            using (IUnsafeRenderGraphBuilder builder = renderGraph.AddUnsafePass<MCDPass.IndirectionPassData>("Indirection Depth Inline", out MCDPass.IndirectionPassData passData))
            {
                passData.destination = destination;
                builder.UseTexture(destination, AccessFlags.WriteAll);
                builder.AllowPassCulling(false);
                builder.AllowGlobalStateModification(true);
                if (destination.IsValid())
                    builder.SetGlobalTextureAfterPass(destination, MCDPass._CameraDepthTexture);
                // ManualCopyDepthPass.<>c.<IndirectionMethod>b__13_0: natively empty
                builder.SetRenderFunc<MCDPass.IndirectionPassData>(static (MCDPass.IndirectionPassData data, UnsafeGraphContext ctx) => { });
            }
        }

        [Restores("ManualCopyDepthFeature/ManualCopyDepthPass", "CopyMethod")]
        public static void ManualCopyDepthPass_CopyMethod(MCDPass self, RenderGraph renderGraph, ContextContainer frameData)
        {
            UniversalResourceData resourceData = frameData.Get<UniversalResourceData>();
            UniversalCameraData cameraData = frameData.Get<UniversalCameraData>();
            TextureHandle source = resourceData.activeDepthTexture;
            TextureHandle destination = resourceData.cameraDepthTexture;
            if (!source.IsValid() || !destination.IsValid()) return;
            // approx: native passes sampler = null and the build machine's caller file / line 147 explicitly.
            using (IUnsafeRenderGraphBuilder builder = renderGraph.AddUnsafePass<MCDPass.CopyPassData>("Copy Depth Inline", out MCDPass.CopyPassData passData))
            {
                passData.source = source;
                passData.destination = destination;
                passData.material = MCDPass.__f_m_CopyDepthMaterial(self);
                passData.cameraData = cameraData;
                builder.UseTexture(source, AccessFlags.Read);
                builder.UseTexture(destination, AccessFlags.WriteAll);
                builder.AllowPassCulling(false);
                builder.AllowGlobalStateModification(true);
                if (destination.IsValid())
                    builder.SetGlobalTextureAfterPass(destination, MCDPass._CameraDepthTexture);
                // ManualCopyDepthPass.<>c.<CopyMethod>b__14_0
                builder.SetRenderFunc<MCDPass.CopyPassData>(static (MCDPass.CopyPassData data, UnsafeGraphContext ctx) =>
                {
                    CommandBuffer cmd = CommandBufferHelpers.GetNativeCommandBuffer(ctx.cmd);
                    RTHandle src = data.source;
                    // computed but unused natively (only its null checks survive in native code)
                    Vector2 viewportScale = src.useScaling ? new Vector2(src.rtHandleProperties.rtHandleScale.x, src.rtHandleProperties.rtHandleScale.y) : Vector2.one;
                    cmd.SetKeyword(MCDPass.GKW_OUTPUT_DEPTH, false);
                    cmd.SetKeyword(MCDPass.GKWDepthMsaa2, false);
                    cmd.SetKeyword(MCDPass.GKWDepthMsaa4, false);
                    cmd.SetKeyword(MCDPass.GKWDepthMsaa8, false);
                    data.material.SetTexture(MCDPass._CameraDepthAttachment, (Texture)data.source);
                    data.material.SetFloat(MCDPass._ZWriteShaderHandle, 0f);
                    Blitter.BlitCameraTexture(cmd, data.source, data.destination, RenderBufferLoadAction.DontCare, RenderBufferStoreAction.Store, data.material, 0);
                });
            }
        }

        // ---------------- GlobalsPass (queued by SetGlobals, whose Create / AddRenderPasses live in P5LightB) ----------------

        [Restores("GlobalsPass", ".cctor")]
        public static void GlobalsPass_Cctor()
        {
            GlobalsPass.__f_s_MainLightWorldToLight() = Shader.PropertyToID("_MainLightWorldToLight");
        }

        [Restores("GlobalsPass", "RecordRenderGraph")]
        public static void GlobalsPass_RecordRenderGraph(GlobalsPass self, RenderGraph renderGraph, ContextContainer frameData)
        {
            if (!P7Gates.IsOn("render:SetGlobals")) return; // approx: gated by P7Gates (render:SetGlobals), off by default
            UniversalCameraData cameraData = frameData.Get<UniversalCameraData>();
            SharedRenderParamsSO sharedRenderParams = RenderManager.GetActiveSharedRenderParams();
            if (sharedRenderParams == null) return;
            if (cameraData.camera == null) return;
            // approx: native passes sampler = null and the build machine's caller file / line 60 explicitly.
            using (IRasterRenderGraphBuilder builder = renderGraph.AddRasterRenderPass<GlobalsPass.GlobalsPassData>("SetGlobalsPass", out GlobalsPass.GlobalsPassData passData))
            {
                builder.AllowPassCulling(false);
                builder.AllowGlobalStateModification(true);
                passData.camera = cameraData.camera;
                passData.sharedRenderParams = sharedRenderParams;
                passData.hasCookieOverride = SingletonManager<TimeOfDayManager>.Instance != null
                    && SingletonManager<TimeOfDayManager>.Instance.TryBuildMainLightCookieMatrixOverride(out passData.cookieOverrideMatrix);
                // GlobalsPass.<>c.<RecordRenderGraph>b__2_0
                builder.SetRenderFunc<GlobalsPass.GlobalsPassData>(static (GlobalsPass.GlobalsPassData data, RasterGraphContext ctx) =>
                {
                    data.sharedRenderParams.BindGlobals(ctx.cmd, data.camera);
                    if (data.hasCookieOverride)
                        ctx.cmd.SetGlobalMatrix(GlobalsPass.__f_s_MainLightWorldToLight(), data.cookieOverrideMatrix);
                });
            }
        }

        // ---------------- TAARenderPass ----------------

        [Restores("TAARenderPass", "NotifyCameraRemoval")]
        public static void TAARenderPass_NotifyCameraRemoval(TAARenderPass self, Camera a_camera)
        {
            if (a_camera == null)
                Log.Error((object)"ERROR: Camera is null already :(", null);
            if (self.m_ScriptablePass != null)
                self.m_ScriptablePass.NotifyCameraRemoval(a_camera);
        }

        [Restores("TAARenderPass/CustomRenderPass", "NotifyCameraRemoval")]
        public static void TAACustomRenderPass_NotifyCameraRemoval(TAARenderPass.CustomRenderPass self, Camera a_camera)
        {
            var perCameraData = TAARenderPass.CustomRenderPass.__f_m_perCameraData(self);
            foreach (var kv in perCameraData)
            {
                if (kv.Key == a_camera)
                {
                    kv.Value.Dispose();
                    TAARenderPass.CustomRenderPass.__f_m_perCameraData(self).Remove(kv.Key);
                    break;
                }
            }
        }

        // ---------------- FinalCustomPostProcessFeature leftovers ----------------

        [Restores("FinalCustomPostProcessFeature/FinalCustomPostProcessPass/BloomMaterialParams", "Equals")]
        public static bool BloomMaterialParams_Equals(ref FinalCustomPostProcessFeature.FinalCustomPostProcessPass.BloomMaterialParams self, ref FinalCustomPostProcessFeature.FinalCustomPostProcessPass.BloomMaterialParams other)
        {
            return BMP.__f_parameters(ref self) == BMP.__f_parameters(ref other)
                && BMP.__f_highQualityFiltering(ref self) == BMP.__f_highQualityFiltering(ref other)
                && BMP.__f_mediumQualityPrefilter(ref self) == BMP.__f_mediumQualityPrefilter(ref other)
                && BMP.__f_enableAlphaOutput(ref self) == BMP.__f_enableAlphaOutput(ref other);
        }
    }
}
