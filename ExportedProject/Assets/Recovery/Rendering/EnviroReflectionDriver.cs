using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Core.Actors.Debugging;
using Core.Cameras;
using Core.GFX;
using Core.Grids;
using Core.Managers;
using Core.Managers.Common;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;

namespace GGT.Recovery.Rendering {
    // Translation of the native ReflectionDrawRenderGraph renderer feature (ReflectionDraw.cs): every frame, per player
    // camera, it keeps two 64x64 R11G11B10 sphere-map buffers (4 mips) per active grid and, every 12th GFX frame (or
    // right after the buffers were (re)created):
    //   "Reflection Sky"   CommandBuffer.Blit(null, RT1, SkyReflectionRT.mat, 0)       -> RT1 mip 0
    //   "Reflection Mips"  ConvolveSphereMapMips/CSConvolveMipMulti, reads RT1 mip 0  -> RT2 mips 1..3
    //   "Reflection Blur"  ConvolveSphereMapBlur/CSConvolveBlur, per mip 1..3 reads RT2 -> RT1 mips 1..3
    // and every frame "Reflection Bind Global": _enviroReflection = RT1.
    //
    // approx: natively these are four RenderGraph unsafe passes recorded by CustomRenderPass.RecordRenderGraph at
    // RenderPassEvent.BeforeRenderingGbuffer (210) inside the camera's render. ReflectionDrawRenderGraph and its pass
    // derive from URP types that cannot be referenced from GGT.Recovery, so the same commands go into a CommandBuffer
    // executed immediately with Graphics.ExecuteCommandBuffer by Execute(camera), which the caller runs right before
    // the camera renders (after SharedRenderParamsSO globals are bound), and the global is set with Shader.SetGlobalTexture.
    public static class EnviroReflectionDriver {
        // ---- CustomRenderPass..cctor ----
        static readonly int s_SV_cloudTex = Shader.PropertyToID("_cloudTexture");
        static readonly int s_SV_cloudParams = Shader.PropertyToID("_cloudParams");
        static readonly int s_SV_enviroReflection = Shader.PropertyToID("_enviroReflection");
        static readonly int s_SV_readWidth = Shader.PropertyToID("readWidth");
        static readonly int s_SV_readHeight = Shader.PropertyToID("readHeight");
        static readonly int s_SV_mipIndex = Shader.PropertyToID("mipIndex");
        static readonly int s_SV_RWTexture = Shader.PropertyToID("RWTexture");
        static readonly int s_SV_ReadTexture = Shader.PropertyToID("ReadTexture");
        static readonly int[] s_SV_RWwriteTextures = {
            Shader.PropertyToID("RWwriteTexture0"), Shader.PropertyToID("RWwriteTexture1"),
            Shader.PropertyToID("RWwriteTexture2"), Shader.PropertyToID("RWwriteTexture3"),
        };
        const int s_dimRT = 64;
        const int s_MipNum = 4;
        const int s_kernelGroupDim = 8;

        // ---- CustomRenderPass instance fields (one renderer feature -> one static driver) ----
        static Material s_reflectionMat;
        static ComputeShader s_convolveMipsCS;
        static ComputeShader s_convolveBlurCS;
        static int s_mipsKernelID;
        static int s_blurKernelID;
        static bool s_isReady;
        static readonly Dictionary<GridManager.Grid, RefDrawResources> s_gridRefDrawResources = new Dictionary<GridManager.Grid, RefDrawResources>();
        static int s_lastCleanupFrame = -1; // ReflectionDrawRenderGraph.Create sets m_lastCleanupFrame = -1

        // driver bookkeeping (not native)
        static UnityEngine.Object s_feature;
        static PropertyInfo s_featureIsActive;
        static bool s_created;
        static bool s_hooksInstalled;
        static CommandBuffer s_cmd;

        // ================= RefDrawResources =================
        sealed class RefDrawResources {
            const int s_updateHz = 12;
            const int s_updateOffset = 0;
            const string s_refDrawDebugID = "ReflectionDraw";
            const RenderTextureFormat s_renderTextureFormat = RenderTextureFormat.RGB111110Float; // 22

            public RTHandle m_reflectionRT1Handle;
            public RTHandle m_reflectionRT2Handle;
            bool m_doDraw = true;

            public void ForceUpdate() => m_doDraw = true;

            public bool TickUpdateCounter() {
                bool result = m_doDraw
                    || SingletonManager<GFXManager>.Instance.m_gfxSyncTimer.EnsureIndex(s_updateHz) == s_updateOffset;
                m_doDraw = false;
                return result;
            }

            public void EnsureResources(GridManager.Grid a_gridRef) {
                if (m_reflectionRT1Handle != null) {
                    if (m_reflectionRT1Handle.rt.IsCreated() && m_reflectionRT2Handle.rt.IsCreated()) return;
                    ClearAllMips(m_reflectionRT1Handle.rt);
                    ClearAllMips(m_reflectionRT2Handle.rt);
                    m_doDraw = true;
                    return;
                }

                var desc = new RenderTextureDescriptor(s_dimRT, s_dimRT, s_renderTextureFormat, 0, s_MipNum, RenderTextureReadWrite.Linear);
                desc.enableRandomWrite = true;
                desc.useMipMap = true;
                desc.autoGenerateMips = false;
                desc.graphicsFormat = GraphicsFormatUtility.GetLinearFormat(desc.graphicsFormat);

                string levelName = a_gridRef == null ? "EDITOR VIEW" : Grid2D.__f_m_level(a_gridRef).GetLevelName();
                string name1 = "Reflection Draw Buffer 1 - " + levelName;
                string name2 = "Reflection Draw Buffer 2 - " + levelName;

                m_reflectionRT1Handle = RTHandles.Alloc(desc, filterMode: FilterMode.Point, wrapMode: TextureWrapMode.Repeat,
                    isShadowMap: false, anisoLevel: 1, mipMapBias: 0f, name: name1);
                m_reflectionRT1Handle.rt.wrapMode = TextureWrapMode.Clamp;
                m_reflectionRT1Handle.rt.filterMode = FilterMode.Trilinear;
                m_reflectionRT1Handle.rt.anisoLevel = 2;
                m_reflectionRT2Handle = RTHandles.Alloc(desc, filterMode: FilterMode.Point, wrapMode: TextureWrapMode.Repeat,
                    isShadowMap: false, anisoLevel: 1, mipMapBias: 0f, name: name2);
                m_reflectionRT2Handle.rt.wrapMode = TextureWrapMode.Clamp;
                m_reflectionRT2Handle.rt.filterMode = FilterMode.Trilinear;
                m_reflectionRT2Handle.rt.anisoLevel = 2;

                GraphicsDebugWindow.RegisterRT(m_reflectionRT1Handle?.rt, name1);
                GraphicsDebugWindow.RegisterRT(m_reflectionRT2Handle?.rt, name2);
                ClearAllMips(m_reflectionRT1Handle.rt);
                ClearAllMips(m_reflectionRT2Handle.rt);
            }

            public static void ClearAllMips(RenderTexture a_rt) {
                var active = RenderTexture.active;
                for (int mip = 0; mip < s_MipNum; mip++) {
                    Graphics.SetRenderTarget(a_rt, mip, CubemapFace.Unknown, 0);
                    GL.Clear(false, true, new Color(0f, 0f, 0f, 0f), 1f);
                }
                RenderTexture.active = active;
            }

            public void Dispose() {
                if (m_reflectionRT1Handle != null) {
                    RTHandles.Release(m_reflectionRT1Handle);
                    m_reflectionRT1Handle = null;
                }
                if (m_reflectionRT2Handle != null) {
                    RTHandles.Release(m_reflectionRT2Handle);
                    m_reflectionRT2Handle = null;
                }
            }
        }

        // ================= CustomRenderPass =================
        static RefDrawResources GetRefDrawResources(GridManager.Grid a_gridRef) {
            if (s_gridRefDrawResources.TryGetValue(a_gridRef, out var resources)) return resources;
            resources = new RefDrawResources();
            s_gridRefDrawResources.Add(a_gridRef, resources);
            return resources;
        }

        // CustomRenderPass.Init(material, mipCS, blurCS)
        static void Init(Material material, ComputeShader mipCS, ComputeShader blurCS) {
            s_reflectionMat = material;
            s_convolveMipsCS = mipCS;
            s_convolveBlurCS = blurCS;
            s_mipsKernelID = s_convolveMipsCS != null ? s_convolveMipsCS.FindKernel("CSConvolveMipMulti") : -1;
            s_blurKernelID = s_convolveBlurCS != null ? s_convolveBlurCS.FindKernel("CSConvolveBlur") : -1;
            s_isReady = s_reflectionMat != null && s_convolveMipsCS != null && s_mipsKernelID >= 0
                && s_convolveBlurCS != null && s_blurKernelID >= 0;
            if (s_isReady) return;
            if (s_reflectionMat == null)
                Core.Debugging.Log.Error("ReflectionDraw: reflectionMat serialized reference is missing - reflection pass disabled.");
            if (s_convolveMipsCS == null)
                Core.Debugging.Log.Error("ReflectionDraw: convolveMipsCS serialized reference is missing - reflection pass disabled.");
            else if (s_mipsKernelID < 0)
                Core.Debugging.Log.Error("ReflectionDraw: kernel CSConvolveMipMulti not found in convolveMipsCS - reflection pass disabled.");
            if (s_convolveBlurCS == null)
                Core.Debugging.Log.Error("ReflectionDraw: convolveBlurCS serialized reference is missing - reflection pass disabled.");
            else if (s_blurKernelID < 0)
                Core.Debugging.Log.Error("ReflectionDraw: kernel CSConvolveBlur not found in convolveBlurCS - reflection pass disabled.");
        }

        // approx: native ReflectionDrawRenderGraph.Create builds the pass once when the renderer is created and calls
        // Init with the feature's serialized reflectionMat / convolveMipsCS / convolveBlurCS. Here the feature asset
        // (Assets/Renderer/ReflectionDraw.asset) is found on first use in the camera's URP renderer feature list (same
        // reflection path as RestoredGFXManager.EnsureRenderPipeline) and its fields are read by reflection.
        static void EnsureCreated(Camera a_camera) {
            if (s_created) return;
            s_created = true;
            InstallHooks();

            var featureCache = typeof(GFXManager).GetField("m_featureCache", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            var urp = featureCache.FieldType.GetGenericArguments()[1].Assembly;
            var getCameraData = urp.GetType("UnityEngine.Rendering.Universal.CameraExtensions").GetMethod("GetUniversalAdditionalCameraData");
            var scriptableRenderer = urp.GetType("UnityEngine.Rendering.Universal.UniversalAdditionalCameraData").GetProperty("scriptableRenderer");
            var rendererFeatures = urp.GetType("UnityEngine.Rendering.Universal.ScriptableRenderer").GetProperty("rendererFeatures", BindingFlags.Instance | BindingFlags.NonPublic);
            s_featureIsActive = urp.GetType("UnityEngine.Rendering.Universal.ScriptableRendererFeature").GetProperty("isActive");

            var renderer = scriptableRenderer.GetValue(getCameraData.Invoke(null, new object[] { a_camera }));
            var features = renderer != null ? rendererFeatures.GetValue(renderer) as IList : null;
            if (features != null) {
                foreach (var entry in features) {
                    var feature = entry as UnityEngine.Object;
                    if (feature != null && feature.GetType().Name == "ReflectionDrawRenderGraph") { s_feature = feature; break; }
                }
            }
            if (s_feature == null) {
                // not native: without the feature in the renderer the native pass simply never runs
                Debug.LogWarning("[Recovery] EnviroReflectionDriver: ReflectionDrawRenderGraph not found in the camera renderer; _enviroReflection stays unbound.");
                return;
            }
            var type = s_feature.GetType();
            Init(type.GetField("reflectionMat").GetValue(s_feature) as Material,
                 type.GetField("convolveMipsCS").GetValue(s_feature) as ComputeShader,
                 type.GetField("convolveBlurCS").GetValue(s_feature) as ComputeShader);
        }

        // CustomRenderPass.RecordRenderGraph for one camera
        public static void Execute(Camera camera) {
            if (camera == null) {
                Core.Debugging.Log.Error("Camera is missing.");
                return;
            }
            EnsureCreated(camera);
            // ScriptableRenderer only calls AddRenderPasses for active features
            if (s_feature == null || !(bool)s_featureIsActive.GetValue(s_feature)) return;
            if (!s_isReady) return;
            if (!PlayerCamera.TryGetPlayerCamera(camera, out var playerCamera)) return;

            // once per frame: drop the buffers of grids that are no longer active
            int frame = Time.frameCount;
            if (s_lastCleanupFrame != frame) {
                s_lastCleanupFrame = frame;
                using (ThreadSafeListPool<GridManager.Grid>.Get(out List<GridManager.Grid> inactive)) {
                    foreach (var grid in s_gridRefDrawResources.Keys)
                        if (!grid.IsActiveGrid()) inactive.Add(grid);
                    foreach (var grid in inactive) {
                        s_gridRefDrawResources[grid].Dispose();
                        s_gridRefDrawResources.Remove(grid);
                    }
                }
            }

            var localId = playerCamera.LocalSource.LocalId;
            if (!SingletonManager<GridManager>.Instance.m_activeGrids.TryGetValue(localId, out var activeGrid)) return;
            var resources = GetRefDrawResources(activeGrid);
            resources.EnsureResources(activeGrid);

            var sharedParams = RenderManager.GetActiveSharedRenderParams();
            if (sharedParams == null) return;

            var rt1 = resources.m_reflectionRT1Handle.rt;
            var rt2 = resources.m_reflectionRT2Handle.rt;
            if (s_cmd == null) s_cmd = new CommandBuffer { name = "ReflectionDraw" };
            var cmd = s_cmd;

            if (resources.TickUpdateCounter()) {
                // approx: the native render-graph pass names ("Reflection Sky" / "Mips" / "Blur") become profiler samples
                // "Reflection Sky"
                var tod = sharedParams.m_timeOfDayParams;
                Texture cloudTex = tod.cloudTexture != null ? tod.cloudTexture : Texture2D.whiteTexture;
                Vector4 cloudParams = tod.cloudParams;
                cmd.BeginSample("Reflection Sky");
                cmd.SetGlobalTexture(s_SV_cloudTex, cloudTex);
                cmd.SetGlobalVector(s_SV_cloudParams, cloudParams);
                cmd.Blit((Texture)null, new RenderTargetIdentifier(rt1), s_reflectionMat, 0);
                cmd.EndSample("Reflection Sky");

                // "Reflection Mips"
                cmd.BeginSample("Reflection Mips");
                ExecuteMipChainGeneration(s_convolveMipsCS, s_mipsKernelID, rt1, rt2, cmd);
                cmd.EndSample("Reflection Mips");

                // "Reflection Blur"
                cmd.BeginSample("Reflection Blur");
                ExecuteBlurPass(s_convolveBlurCS, s_blurKernelID, rt2, rt1, cmd);
                cmd.EndSample("Reflection Blur");

                Graphics.ExecuteCommandBuffer(cmd);
                cmd.Clear();
            }

            // "Reflection Bind Global": builder.SetGlobalTextureAfterPass(RT1, _enviroReflection)
            Shader.SetGlobalTexture(s_SV_enviroReflection, rt1);
        }

        // CustomRenderPass.ExecuteMipChainGeneration
        static void ExecuteMipChainGeneration(ComputeShader cs, int kernel, RenderTexture readTex, RenderTexture writeTex, CommandBuffer cmd) {
            int dim = s_dimRT;
            cmd.SetComputeTextureParam(cs, kernel, s_SV_ReadTexture, new RenderTargetIdentifier(readTex), 0, RenderTextureSubElement.Default);
            cmd.SetComputeIntParam(cs, s_SV_readWidth, dim);
            cmd.SetComputeIntParam(cs, s_SV_readHeight, dim);
            for (int mip = 1; mip < s_MipNum; mip++)
                cmd.SetComputeTextureParam(cs, kernel, s_SV_RWwriteTextures[mip], new RenderTargetIdentifier(writeTex), mip, RenderTextureSubElement.Default);
            cmd.DispatchCompute(cs, kernel, (dim + s_kernelGroupDim - 1) / s_kernelGroupDim, (dim + s_kernelGroupDim - 1) / s_kernelGroupDim, 1);
        }

        // CustomRenderPass.ExecuteBlurPass
        static void ExecuteBlurPass(ComputeShader cs, int kernel, RenderTexture readTex, RenderTexture writeTex, CommandBuffer cmd) {
            for (int mip = 1; mip < s_MipNum; mip++) {
                int width = s_dimRT >> mip;
                int height = s_dimRT >> mip;
                cmd.SetComputeIntParam(cs, s_SV_readWidth, width);
                cmd.SetComputeIntParam(cs, s_SV_readHeight, height);
                cmd.SetComputeIntParam(cs, s_SV_mipIndex, mip);
                cmd.SetComputeTextureParam(cs, kernel, s_SV_ReadTexture, new RenderTargetIdentifier(readTex), 0, RenderTextureSubElement.Default);
                cmd.SetComputeTextureParam(cs, kernel, s_SV_RWTexture, new RenderTargetIdentifier(writeTex), mip, RenderTextureSubElement.Default);
                cmd.DispatchCompute(cs, kernel, (width + s_kernelGroupDim - 1) / s_kernelGroupDim, (height + s_kernelGroupDim - 1) / s_kernelGroupDim, 1);
            }
        }

        // CustomRenderPass.Dispose (called natively from ReflectionDrawRenderGraph.Dispose)
        public static void Dispose() {
            foreach (var resources in s_gridRefDrawResources.Values) resources.Dispose();
            s_gridRefDrawResources.Clear();
        }

        // approx: native lifetime follows the renderer feature (Dispose when the renderer is destroyed). The driver is
        // static, so it releases everything when the application quits / play mode ends (the project enters play mode
        // without a domain reload, so statics survive into the next session) and on domain unload, and forgets the
        // feature so the next session looks it up again.
        static void InstallHooks() {
            if (s_hooksInstalled) return;
            s_hooksInstalled = true;
            Application.quitting += Shutdown;
            AppDomain.CurrentDomain.DomainUnload += (sender, args) => Shutdown();
        }

        static void Shutdown() {
            Dispose();
            if (s_cmd != null) { s_cmd.Release(); s_cmd = null; }
            s_feature = null;
            s_created = false;
            s_isReady = false;
            s_lastCleanupFrame = -1;
        }
    }
}
