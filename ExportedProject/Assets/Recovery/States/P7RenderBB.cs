using System;
using System.Collections.Generic;
using System.Reflection;
using Core.Sim.Systems;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;
using VBF = VisBlockingRGRenderFeature;
using VBP = VisBlockingRGRenderPass;

namespace GGT.Recovery.States {
    // par7 renderB, part B: VisBlockingRGRenderFeature / VisBlockingRGRenderPass, a copy of URP's RenderObjects feature
    // (render-graph only) that draws the vis-blocker layers with an override material, optionally only while some
    // vis-blocker mask is active.
    public static class P7RenderBB {
        // ScriptableRenderPass.passName (protected internal) and profilingSampler (protected) as open-instance delegates.
        static readonly Func<ScriptableRenderPass, string> s_getPassName = (Func<ScriptableRenderPass, string>)Delegate.CreateDelegate(
            typeof(Func<ScriptableRenderPass, string>),
            typeof(ScriptableRenderPass).GetProperty("passName", BindingFlags.Instance | BindingFlags.NonPublic).GetGetMethod(true));
        static readonly Func<ScriptableRenderPass, ProfilingSampler> s_getProfilingSampler = (Func<ScriptableRenderPass, ProfilingSampler>)Delegate.CreateDelegate(
            typeof(Func<ScriptableRenderPass, ProfilingSampler>),
            typeof(ScriptableRenderPass).GetProperty("profilingSampler", BindingFlags.Instance | BindingFlags.NonPublic).GetGetMethod(true));
        static readonly Action<ScriptableRenderPass, ProfilingSampler> s_setProfilingSampler = (Action<ScriptableRenderPass, ProfilingSampler>)Delegate.CreateDelegate(
            typeof(Action<ScriptableRenderPass, ProfilingSampler>),
            typeof(ScriptableRenderPass).GetProperty("profilingSampler", BindingFlags.Instance | BindingFlags.NonPublic).GetSetMethod(true));

        // ================= VisBlockingRGRenderFeature and its settings =================

        [Restores("VisBlockingRGRenderFeature/CustomCameraSettings", ".ctor")]
        public static void CustomCameraSettings_ctor(VBF.CustomCameraSettings self) {
            self.restoreCamera = true;
            self.cameraFieldOfView = 60f;
        }

        [Restores("VisBlockingRGRenderFeature/CustomStencilStateData", ".ctor")]
        public static void CustomStencilStateData_ctor(VBF.CustomStencilStateData self) {
            self.stencilWriteRef = 96;
            self.stencilReference = 32;
            self.stencilCompareFunction = CompareFunction.Always;
        }

        [Restores("VisBlockingRGRenderFeature/FilterSettings", ".ctor")]
        public static void FilterSettings_ctor(VBF.FilterSettings self) {
            self.RenderQueueType = RenderQueueType.Opaque;
            self.LayerMask = 0;
            self.RenderingLayerMask = 0;
        }

        [Restores("VisBlockingRGRenderFeature/RenderObjectsSettings", ".ctor")]
        public static void RenderObjectsSettings_ctor(VBF.RenderObjectsSettings self) {
            self.passTag = "VisBlockingRGRenderFeature";
            self.Event = RenderPassEvent.AfterRenderingOpaques;
            // approx: native inlines the FilterSettings constructor (calls it instead)
            self.filterSettings = new VBF.FilterSettings();
            self.overrideMode = VBF.RenderObjectsSettings.OverrideMaterialMode.Material;
            self.depthCompareFunction = CompareFunction.LessEqual;
            self.enableWrite = true;
            // approx: native inlines the CustomStencilStateData / CustomCameraSettings constructors (calls them instead)
            self.stencilSettings = new VBF.CustomStencilStateData();
            self.cameraSettings = new VBF.CustomCameraSettings();
        }

        [Restores("VisBlockingRGRenderFeature", ".ctor")]
        public static void Feature_ctor(VBF self) {
            self.settings = new VBF.RenderObjectsSettings();
        }

        [Restores("VisBlockingRGRenderFeature", "Create")]
        public static void Feature_Create(VBF self) {
            VBF.FilterSettings filter = self.settings.filterSettings;
            if (self.settings.Event < RenderPassEvent.BeforeRenderingPrePasses)
                self.settings.Event = RenderPassEvent.BeforeRenderingPrePasses;
            // approx: native inlines the VisBlockingRGRenderPass constructor (calls it instead)
            self.visBlockPass = new VBP(self.settings.passTag, self.settings.Event + self.settings.EventOffset, filter.PassNames,
                filter.RenderQueueType, filter.LayerMask, filter.RenderingLayerMask, self.settings.bindGbufferWriteTargets,
                self.settings.depthStencilOnly, self.settings.cameraSettings);

            switch (self.settings.overrideMode) {
                case VBF.RenderObjectsSettings.OverrideMaterialMode.None:
                    self.visBlockPass.matOverrides = new VBP.MatOverrides[0];
                    self.visBlockPass.overrideShader = null;
                    break;
                case VBF.RenderObjectsSettings.OverrideMaterialMode.Material:
                    self.visBlockPass.matOverrides = self.settings.matOverrides;
                    self.visBlockPass.overrideShader = null;
                    break;
                case VBF.RenderObjectsSettings.OverrideMaterialMode.Shader:
                    self.visBlockPass.matOverrides = new VBP.MatOverrides[0];
                    self.visBlockPass.overrideShader = self.settings.overrideShader;
                    self.visBlockPass.overrideShaderPassIndex = self.settings.overrideShaderPassIndex;
                    break;
            }

            // approx: native inlines SetDepthState / SetStencilState (calls them instead)
            if (self.settings.overrideDepthState)
                self.visBlockPass.SetDepthState(self.settings.enableWrite, self.settings.depthCompareFunction);

            VBF.CustomStencilStateData stencil = self.settings.stencilSettings;
            if (stencil.overrideStencilState)
                self.visBlockPass.SetStencilState(stencil.stencilReadRef, stencil.stencilWriteRef, stencil.stencilReference,
                    stencil.stencilCompareFunction, stencil.passOperation, stencil.failOperation, stencil.zFailOperation);
        }

        [Restores("VisBlockingRGRenderFeature", "AddRenderPasses")]
        public static void Feature_AddRenderPasses(VBF self, ScriptableRenderer renderer, ref RenderingData renderingData) {
            if (!P7Gates.IsOn("render:VisBlockingRGRenderFeature")) return; // approx: gated by P7Gates (render:VisBlockingRGRenderFeature), off by default
            if (renderingData.cameraData.cameraType == CameraType.Preview) return;
            if (UniversalRenderer.IsOffscreenDepthTexture(ref renderingData.cameraData)) return;
            if (self.settings.gateOnVisBlockerActive && !VisBlockerSystem.IsAnyMaskActive()) return;
            renderer.EnqueuePass(self.visBlockPass);
        }

        // ================= VisBlockingRGRenderPass =================

        [Restores("VisBlockingRGRenderPass", ".cctor")]
        public static void Pass_cctor() {
            VBP.__f_s_ShaderTagValues() = new ShaderTagId[1];
            VBP.__f_s_RenderStateBlocks() = new RenderStateBlock[1];
        }

        [Restores("VisBlockingRGRenderPass", ".ctor")]
        public static void Pass_ctor(VBP self, string profilerTag, RenderPassEvent renderPassEvent, string[] shaderTags,
                RenderQueueType renderQueueType, int layerMask, int renderingLayerMask, bool bindGbufferWriteTargets,
                bool depthStencilOnly, VBF.CustomCameraSettings cameraSettings) {
            VBP.__f_m_ShaderTagIdList(self) = new List<ShaderTagId>();
            // approx: the protected profilingSampler setter is reached through a cached delegate
            s_setProfilingSampler(self, new ProfilingSampler(profilerTag));
            self.Init(renderPassEvent, shaderTags, renderQueueType, layerMask, renderingLayerMask, bindGbufferWriteTargets,
                depthStencilOnly, cameraSettings);
        }

        [Restores("VisBlockingRGRenderPass", "Init")]
        public static void Pass_Init(VBP self, RenderPassEvent renderPassEvent, string[] shaderTags, RenderQueueType renderQueueType,
                int layerMask, int renderingLayerMask, bool bindGbufferWriteTargets, bool depthStencilOnly,
                VBF.CustomCameraSettings cameraSettings) {
            self.renderPassEvent = renderPassEvent;
            VBP.__f_renderQueueType(self) = renderQueueType;
            self.matOverrides = new VBP.MatOverrides[0];
            self.overrideShader = null;
            self.overrideShaderPassIndex = 0;
            VBP.__f_bindGbufferWriteTargets(self) = bindGbufferWriteTargets;
            VBP.__f_depthStencilOnly(self) = depthStencilOnly;

            RenderQueueRange renderQueueRange = renderQueueType == RenderQueueType.Transparent
                ? RenderQueueRange.transparent
                : RenderQueueRange.opaque;
            uint renderingLayer = renderingLayerMask == 0 ? uint.MaxValue : 1u << renderingLayerMask;
            VBP.__f_m_FilteringSettings(self) = new FilteringSettings(renderQueueRange, layerMask, renderingLayer);

            List<ShaderTagId> tags = VBP.__f_m_ShaderTagIdList(self);
            if (shaderTags != null && shaderTags.Length > 0) {
                foreach (string tag in shaderTags) tags.Add(new ShaderTagId(tag));
            } else {
                tags.Add(new ShaderTagId("SRPDefaultUnlit"));
                tags.Add(new ShaderTagId("UniversalForward"));
                tags.Add(new ShaderTagId("UniversalForwardOnly"));
            }

            VBP.__f_m_RenderStateBlock(self) = new RenderStateBlock(RenderStateMask.Nothing);
            VBP.__f_m_CameraSettings(self) = cameraSettings;
        }

        [Restores("VisBlockingRGRenderPass", "SetDepthState")]
        public static void Pass_SetDepthState(VBP self, bool writeEnabled, CompareFunction function) {
            ref RenderStateBlock rsb = ref VBP.__f_m_RenderStateBlock(self);
            rsb.mask |= RenderStateMask.Depth;
            rsb.depthState = new DepthState(writeEnabled, function);
        }

        [Restores("VisBlockingRGRenderPass", "SetStencilState")]
        public static void Pass_SetStencilState(VBP self, int read, int write, int reference, CompareFunction compareFunction,
                StencilOp passOp, StencilOp failOp, StencilOp zFailOp) {
            StencilState stencilState = StencilState.defaultValue;
            stencilState.enabled = true;
            stencilState.SetCompareFunction(compareFunction);
            stencilState.SetPassOperation(passOp);
            stencilState.SetFailOperation(failOp);
            stencilState.SetZFailOperation(zFailOp);
            stencilState.readMask = (byte)read;
            stencilState.writeMask = (byte)write;

            ref RenderStateBlock rsb = ref VBP.__f_m_RenderStateBlock(self);
            rsb.mask |= RenderStateMask.Stencil;
            rsb.stencilReference = reference;
            rsb.stencilState = stencilState;
        }

        [Restores("VisBlockingRGRenderPass", "InitPassData")]
        public static void Pass_InitPassData(VBP self, UniversalCameraData cameraData, ref VBP.PassData passData) {
            VBP.PassData.__f_cameraSettings(passData) = VBP.__f_m_CameraSettings(self);
            VBP.PassData.__f_renderPassEvent(passData) = self.renderPassEvent;
            VBP.PassData.__f_cameraData(passData) = cameraData;
        }

        [Restores("VisBlockingRGRenderPass", "InitRendererLists")]
        public static void Pass_InitRendererLists(VBP self, UniversalRenderingData renderingData, UniversalLightData lightData,
                ref VBP.PassData passData, ScriptableRenderContext context, RenderGraph renderGraph, bool useRenderGraph,
                Material matOverride, int matPassIndex, int passIdx) {
            UniversalCameraData cameraData = VBP.PassData.__f_cameraData(passData);
            SortingCriteria sortingCriteria = VBP.__f_renderQueueType(self) == RenderQueueType.Transparent
                ? SortingCriteria.CommonTransparent
                : cameraData.defaultOpaqueSortFlags;
            DrawingSettings drawingSettings = RenderingUtils.CreateDrawingSettings(VBP.__f_m_ShaderTagIdList(self), renderingData,
                cameraData, lightData, sortingCriteria);
            drawingSettings.overrideShader = self.overrideShader;
            drawingSettings.overrideShaderPassIndex = self.overrideShaderPassIndex;
            if (matOverride != null) {
                drawingSettings.overrideMaterial = matOverride;
                drawingSettings.overrideMaterialPassIndex = matPassIndex;
            } else {
                drawingSettings.overrideMaterial = null;
                drawingSettings.overrideMaterialPassIndex = 0;
            }

            if (useRenderGraph)
                VBP.CreateRendererListWithRenderStateBlock(renderGraph, ref renderingData.cullResults, drawingSettings,
                    VBP.__f_m_FilteringSettings(self), VBP.__f_m_RenderStateBlock(self),
                    ref VBP.PassData.__f_rendererListHdl(passData)[passIdx]);
            else
                VBP.CreateRendererListWithRenderStateBlock(context, ref renderingData.cullResults, drawingSettings,
                    VBP.__f_m_FilteringSettings(self), VBP.__f_m_RenderStateBlock(self),
                    ref VBP.PassData.__f_rendererList(passData));
        }

        [Restores("VisBlockingRGRenderPass", "CreateRendererListWithRenderStateBlock")]
        public static unsafe void Pass_CreateRendererListWithRenderStateBlock(ScriptableRenderContext context, ref CullingResults cullResults,
                DrawingSettings ds, FilteringSettings fs, RenderStateBlock rsb, ref RendererList rl) {
            // The state block and the shader tag are aliased from the stack as one-element native arrays.
            RenderStateBlock* rsbPtr = &rsb;
            NativeArray<RenderStateBlock> stateBlocks = NativeArrayUnsafeUtility.ConvertExistingDataToNativeArray<RenderStateBlock>(rsbPtr, 1, Allocator.None);
            ShaderTagId shaderTag = ShaderTagId.none;
            NativeArray<ShaderTagId> tagValues = NativeArrayUnsafeUtility.ConvertExistingDataToNativeArray<ShaderTagId>(&shaderTag, 1, Allocator.None);
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            // editor / development safety checks only; compiled out of the shipped player like the native build
            AtomicSafetyHandle safetyHandle = AtomicSafetyHandle.Create();
            AtomicSafetyHandle.SetAllowReadOrWriteAccess(safetyHandle, true);
            NativeArrayUnsafeUtility.SetAtomicSafetyHandle(ref stateBlocks, safetyHandle);
            NativeArrayUnsafeUtility.SetAtomicSafetyHandle(ref tagValues, safetyHandle);
#endif
            RendererListParams param = new RendererListParams(cullResults, ds, fs) {
                tagValues = tagValues,
                stateBlocks = stateBlocks,
                isPassTagName = false,
            };
            rl = context.CreateRendererList(ref param);
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            AtomicSafetyHandle.Release(safetyHandle);
#endif
        }

        [Restores("VisBlockingRGRenderPass", "CreateRendererListWithRenderStateBlock")]
        public static void Pass_CreateRendererListWithRenderStateBlock(RenderGraph renderGraph, ref CullingResults cullResults,
                DrawingSettings ds, FilteringSettings fs, RenderStateBlock rsb, ref RendererListHandle rl) {
            VBP.__f_s_ShaderTagValues()[0] = ShaderTagId.none;
            VBP.__f_s_RenderStateBlocks()[0] = rsb;
            NativeArray<ShaderTagId> tagValues = new NativeArray<ShaderTagId>(VBP.__f_s_ShaderTagValues(), Allocator.Temp);
            NativeArray<RenderStateBlock> stateBlocks = new NativeArray<RenderStateBlock>(VBP.__f_s_RenderStateBlocks(), Allocator.Temp);
            RendererListParams param = new RendererListParams(cullResults, ds, fs) {
                tagValues = tagValues,
                stateBlocks = stateBlocks,
                isPassTagName = false,
            };
            rl = renderGraph.CreateRendererList(param);
        }

        [Restores("VisBlockingRGRenderPass", "ExecutePass")]
        public static void Pass_ExecutePass(VBP.PassData passData, RasterCommandBuffer cmd, RendererList rendererList, bool isYFlipped) {
            UniversalCameraData cameraData = VBP.PassData.__f_cameraData(passData);
            VBF.CustomCameraSettings cameraSettings = VBP.PassData.__f_cameraSettings(passData);
            Camera camera = cameraData.camera;
            Rect pixelRect = cameraData.camera.pixelRect;
            float cameraAspect = pixelRect.width / pixelRect.height;

            if (cameraSettings.overrideCamera) {
                Matrix4x4 projectionMatrix = Matrix4x4.Perspective(cameraSettings.cameraFieldOfView, cameraAspect,
                    camera.nearClipPlane, camera.farClipPlane);
                projectionMatrix = GL.GetGPUProjectionMatrix(projectionMatrix, isYFlipped);
                // approx: native inlines UniversalCameraData.GetViewMatrix (its non-XR path, calls it instead)
                Matrix4x4 viewMatrix = cameraData.GetViewMatrix();
                Vector4 cameraTranslation = viewMatrix.GetColumn(3);
                viewMatrix.SetColumn(3, cameraTranslation + cameraSettings.offset);
                RenderingUtils.SetViewAndProjectionMatrices(cmd, viewMatrix, projectionMatrix, false);
            }

            cmd.DrawRendererList(rendererList);

            if (cameraSettings.overrideCamera && cameraSettings.restoreCamera) {
                // approx: native inlines UniversalCameraData.GetViewMatrix (its non-XR path, calls it instead)
                RenderingUtils.SetViewAndProjectionMatrices(cmd, cameraData.GetViewMatrix(),
                    GL.GetGPUProjectionMatrix(cameraData.GetProjectionMatrix(), isYFlipped), false);
            }
        }

        [Restores("VisBlockingRGRenderPass", "RecordRenderGraph")]
        public static void Pass_RecordRenderGraph(VBP self, RenderGraph renderGraph, ContextContainer frameData) {
            UniversalCameraData cameraData = frameData.Get<UniversalCameraData>();
            UniversalRenderingData renderingData = frameData.Get<UniversalRenderingData>();
            UniversalLightData lightData = frameData.Get<UniversalLightData>();

            int passCount = self.matOverrides.Length; // <>c__DisplayClass32_0 field
            if (passCount < 1) passCount = 1;

            // approx: the protected-internal passName / protected profilingSampler getters are reached through cached delegates;
            // native passes the build machine's caller file path and line 339 explicitly.
            using (IRasterRenderGraphBuilder builder = renderGraph.AddRasterRenderPass<VBP.PassData>(s_getPassName(self), out VBP.PassData passData, s_getProfilingSampler(self))) {
                UniversalResourceData resourceData = frameData.Get<UniversalResourceData>();
                // approx: native inlines InitPassData (calls it instead)
                self.InitPassData(cameraData, ref passData);
                VBP.PassData.__f_color(passData) = resourceData.activeColorTexture;

                if (!VBP.__f_depthStencilOnly(self)) {
                    if (VBP.__f_bindGbufferWriteTargets(self)) {
                        for (int i = 0; i < resourceData.gBuffer.Length; i++)
                            builder.SetRenderAttachment(resourceData.gBuffer[i], i, AccessFlags.Write);
                    } else {
                        builder.SetRenderAttachment(resourceData.activeColorTexture, 0, AccessFlags.Write);
                    }
                }
                builder.SetRenderAttachmentDepth(resourceData.activeDepthTexture, AccessFlags.Write);

                TextureHandle mainShadowsTexture = resourceData.mainShadowsTexture;
                TextureHandle additionalShadowsTexture = resourceData.additionalShadowsTexture;
                if (mainShadowsTexture.IsValid()) builder.UseTexture(mainShadowsTexture, AccessFlags.Read);
                if (additionalShadowsTexture.IsValid()) builder.UseTexture(additionalShadowsTexture, AccessFlags.Read);

                TextureHandle[] dBufferHandles = resourceData.dBuffer;
                for (int i = 0; i < dBufferHandles.Length; i++) {
                    TextureHandle dBuffer = dBufferHandles[i];
                    if (dBuffer.IsValid()) builder.UseTexture(dBuffer, AccessFlags.Read);
                }

                TextureHandle ssaoTexture = resourceData.ssaoTexture;
                if (ssaoTexture.IsValid()) builder.UseTexture(ssaoTexture, AccessFlags.Read);

                ref RendererListHandle[] handles = ref VBP.PassData.__f_rendererListHdl(passData);
                if (handles == null || handles.Length != passCount) handles = new RendererListHandle[passCount];

                for (int i = 0; i < passCount; i++) {
                    if (self.matOverrides == null || self.matOverrides.Length == 0)
                        self.InitRendererLists(renderingData, lightData, ref passData, default(ScriptableRenderContext), renderGraph, true, null, 0, i);
                    else
                        self.InitRendererLists(renderingData, lightData, ref passData, default(ScriptableRenderContext), renderGraph, true,
                            self.matOverrides[i].overrideMaterial, self.matOverrides[i].overrideMaterialPassIndex, i);
                    builder.UseRendererList(VBP.PassData.__f_rendererListHdl(passData)[i]);
                }

                if (!VBP.__f_depthStencilOnly(self)) {
                    builder.AllowPassCulling(false);
                    builder.AllowGlobalStateModification(true);
                } else {
                    builder.AllowGlobalStateModification(false);
                }

                // <>c__DisplayClass32_0.<RecordRenderGraph>b__0
                builder.SetRenderFunc<VBP.PassData>((VBP.PassData data, RasterGraphContext context) => {
                    bool yFlip = VBP.PassData.__f_cameraData(data).IsRenderTargetProjectionMatrixFlipped(VBP.PassData.__f_color(data));
                    for (int i = 0; i < passCount; i++)
                        VBP.ExecutePass(data, context.cmd, VBP.PassData.__f_rendererListHdl(data)[i], yFlip);
                });
            }
        }
    }
}
