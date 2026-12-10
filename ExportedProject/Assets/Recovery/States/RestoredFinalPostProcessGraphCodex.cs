using System;
using System.Reflection;
using Core.Cameras;
using Core.Options;
using Core.States;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;
using Feature = FinalCustomPostProcessFeature;
using Pass = FinalCustomPostProcessFeature.FinalCustomPostProcessPass;
using Callbacks = GGT.Recovery.States.RestoredFinalPostProcessCallbacksCodex;

namespace GGT.Recovery.States
{
    public static class RestoredFinalPostProcessGraphCodex
    {
        private const string Owner = "FinalCustomPostProcessFeature/FinalCustomPostProcessPass";
        private const string NativeFile = @"C:\Users\build\AppData\Local\Jenkins\.jenkins\workspace\SteamDigiDemoRelease\DWC\Assets\Scripts\Core\GFX\PostProcessing\FinalCustomPostProcessFeature.cs";


        private static BaseRenderFunc<TData, TContext> OriginalCallback<TData, TContext>(string method, string ordinal) where TData : class, new()
        {
            const BindingFlags flags = BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            Type closure = typeof(Pass).GetNestedType("<>c", flags);
            FieldInfo cache = closure.GetField("<>9__" + ordinal + "_0", flags);
            var callback = (BaseRenderFunc<TData, TContext>)cache.GetValue(null);
            if (callback == null)
            {
                object receiver = closure.GetField("<>9", flags).GetValue(null);
                callback = (BaseRenderFunc<TData, TContext>)Delegate.CreateDelegate(typeof(BaseRenderFunc<TData, TContext>),
                    receiver, closure.GetMethod("<" + method + ">b__" + ordinal + "_0", flags));
                cache.SetValue(null, callback);
            }
            return callback;
        }

        [Restores("TAARenderPass/CustomRenderPass", "GetPerCameraData")]
        public static TAARenderPass.CustomRenderPass.PerCameraData GetPerCameraData(TAARenderPass.CustomRenderPass self, Camera camera)
        {
            if (TAARenderPass.CustomRenderPass.__f_m_perCameraData(self).TryGetValue(camera, out var data))
                return data;
            Core.Debugging.Log.Error("Camera data not (yet?) valid", null, null);
            return null;
        }

        [Restores(Owner, "EnsureUIBlurAccumRT")]
        public static void EnsureUIBlurAccumRT(Pass self, int width, int height)
        {
            var handles = Pass.__f_m_uiBlurAccumRT(self);
            bool valid = true;
            for (int index = 0; index < 2; index++)
            {
                RTHandle handle = handles[index];
                if (handle == null || !handle.rt || !handle.rt.IsCreated() || handle.rt.width != width || handle.rt.height != height)
                {
                    valid = false;
                    break;
                }
            }
            if (valid)
                return;
            for (int index = 0; index < 2; index++)
            {
                if (handles[index] != null)
                {
                    handles[index].Release();
                    handles[index] = null;
                }
            }
            var descriptor = new RenderTextureDescriptor(width, height, (GraphicsFormat)48, 0)
            {
                msaaSamples = 1,
                useMipMap = false,
                autoGenerateMips = false
            };
            handles[0] = RTHandles.Alloc(descriptor, FilterMode.Bilinear, TextureWrapMode.Clamp, false, 1, 0f, "FinalCustomPP_UIBlurAccum0");
            handles[1] = RTHandles.Alloc(descriptor, FilterMode.Bilinear, TextureWrapMode.Clamp, false, 1, 0f, "FinalCustomPP_UIBlurAccum1");
            Pass.__f_m_uiBlurAccumNeedsClear(self) = true;
        }

        [Restores(Owner, "RecordUIBlurClearPass")]
        public static void RecordUIBlurClearPass(Pass self, RenderGraph graph, TextureHandle target)
        {
            using (var builder = graph.AddUnsafePass<Pass.UIBlurClearPassData>("Clear UI Blur Accum", out var data))
            {
                builder.UseTexture(target, AccessFlags.WriteAll);
                builder.AllowPassCulling(false);
                Pass.UIBlurClearPassData.__f_target(data) = target;
                builder.SetRenderFunc<Pass.UIBlurClearPassData>(OriginalCallback<Pass.UIBlurClearPassData, UnsafeGraphContext>("RecordUIBlurClearPass", "38"));
            }
        }

        [Restores(Owner, "RecordUIBlurAccumCombinedPass")]
        public static void RecordUIBlurAccumCombinedPass(Pass self, RenderGraph graph, TextureHandle previous,
            TextureHandle current, TextureHandle injectSource, Vector4 injectRectUV, Rect viewportRect)
        {
            using (var builder = graph.AddUnsafePass<Pass.UIBlurAccumPassData>("UI Blur Accum Tick", out var data))
            {
                builder.UseTexture(previous, AccessFlags.Read);
                builder.UseTexture(injectSource, AccessFlags.Read);
                builder.UseTexture(current, AccessFlags.ReadWrite);
                Pass.UIBlurAccumPassData.__f_previous(data) = previous;
                Pass.UIBlurAccumPassData.__f_current(data) = current;
                Pass.UIBlurAccumPassData.__f_injectSource(data) = injectSource;
                Pass.UIBlurAccumPassData.__f_material(data) = Pass.__f_m_uiBlurAccumMat(self);
                Pass.UIBlurAccumPassData.__f_injectRectUV(data) = injectRectUV;
                Pass.UIBlurAccumPassData.__f_viewportRect(data) = viewportRect;
                Pass.UIBlurAccumPassData.__f_accumAlpha(data) = .25f;
                builder.SetRenderFunc<Pass.UIBlurAccumPassData>(OriginalCallback<Pass.UIBlurAccumPassData, UnsafeGraphContext>("RecordUIBlurAccumCombinedPass", "37"));
            }
        }

        [Restores(Owner, "RecordUIBlurAccumPass")]
        public static TextureHandle RecordUIBlurAccumPass(Pass self, RenderGraph graph, in int mipCount, Camera camera)
        {
            int screenWidth = Mathf.Max(1, Screen.width);
            int screenHeight = Mathf.Max(1, Screen.height);
            int width = Mathf.Max(1, screenWidth >> 5);
            int height = Mathf.Max(1, screenHeight >> 5);
            self.EnsureUIBlurAccumRT(width, height);
            bool playerFound = PlayerCamera.TryGetPlayerCamera(camera, out PlayerCamera player);
            if (playerFound && player.IsFirstDrawnCamera())
                Pass.__f_m_uiBlurAccumReadIdx(self) = 1 - Pass.__f_m_uiBlurAccumReadIdx(self);
            int read = Pass.__f_m_uiBlurAccumReadIdx(self);
            TextureHandle current = graph.ImportTexture(Pass.__f_m_uiBlurAccumRT(self)[read]);
            TextureHandle previous = graph.ImportTexture(Pass.__f_m_uiBlurAccumRT(self)[1 - read]);
            if (Pass.__f_m_uiBlurAccumNeedsClear(self))
            {
                self.RecordUIBlurClearPass(graph, current);
                self.RecordUIBlurClearPass(graph, previous);
                Pass.__f_m_uiBlurAccumNeedsClear(self) = false;
            }
            if (!Pass.__f_m_uiBlurAccumMat(self) || !playerFound)
                return current;
            Rect rect = camera.pixelRect;
            int minX = Mathf.Clamp(Mathf.FloorToInt(width * rect.x / screenWidth), 0, width);
            int minY = Mathf.Clamp(Mathf.FloorToInt(height * rect.y / screenHeight), 0, height);
            int maxX = Mathf.Clamp(Mathf.CeilToInt((rect.x + rect.width) * width / screenWidth), minX, width);
            int maxY = Mathf.Clamp(Mathf.CeilToInt((rect.y + rect.height) * height / screenHeight), minY, height);
            int rectWidth = Mathf.Max(1, maxX - minX);
            int rectHeight = Mathf.Max(1, maxY - minY);
            int mip = Mathf.Clamp(mipCount - 2, 0, mipCount - 1);
            TextureHandle inject = Pass.__f__BloomMipDown(self)[mip];
            if (!inject.IsValid())
                return current;
            float invWidth = 1f / width;
            float invHeight = 1f / height;
            self.RecordUIBlurAccumCombinedPass(graph, previous, current, inject,
                new Vector4(minX * invWidth, minY * invHeight, maxX * invWidth, maxY * invHeight),
                new Rect(minX, minY, rectWidth, rectHeight));
            return current;
        }

        [Restores(Owner, "SetupBloomComposite")]
        public static void SetupBloomComposite(Pass self, RenderGraph graph, in TextureHandle bloomTexture,
            in int mipCount, in TextureHandle uiBlurAccum, Material material)
        {
            using (var builder = graph.AddRasterRenderPass<Pass.SetupBloomPassData>("Setup Bloom Post Processing", out var data))
            {
                Color tint = self.m_settings.bloomTint;
                float intensity = self.m_settings.bloomIntensity;
                if (GameOptions.Initialised)
                    intensity *= GameOptions.Options.GetOption((EOptionsKeys)14, 1f);
                Pass.SetupBloomPassData.__f_bloomParams(data) = new Vector4(intensity, tint.r, tint.g, tint.b);
                Pass.SetupBloomPassData.__f_bloomTexture(data) = bloomTexture;
                builder.UseTexture(bloomTexture, AccessFlags.Read);
                Pass.SetupBloomPassData.__f_blurBuffer(data) = uiBlurAccum;
                if (uiBlurAccum.IsValid())
                    builder.UseTexture(uiBlurAccum, AccessFlags.Read);
                Pass.SetupBloomPassData.__f_destMaterial(data) = material;
                builder.AllowPassCulling(false);
                builder.AllowGlobalStateModification(true);
                builder.SetRenderFunc<Pass.SetupBloomPassData>(OriginalCallback<Pass.SetupBloomPassData, RasterGraphContext>("SetupBloomComposite", "40"));
            }
        }

        [Restores(Owner, "RenderBloomTexture")]
        public static void RenderBloomTexture(Pass self, RenderGraph graph, in TextureHandle source,
            out TextureHandle destination, bool enableAlphaOutput, out int mipCount)
        {
            int width = Mathf.Max(1, Pass.__f_m_Descriptor(self).width >> 1);
            int height = Mathf.Max(1, Pass.__f_m_Descriptor(self).height >> 1);
            mipCount = Mathf.Clamp(Mathf.FloorToInt(Mathf.Log(Mathf.Max(width, height), 2f) - 1f), 1, self.m_settings.bloomMaxIterations);
            float threshold = Mathf.GammaToLinearSpace(self.m_settings.bloomThreshold);
            float scatter = .05f + .9f * Mathf.Clamp01(self.m_settings.bloomScatter);
            Vector4 parameters = new Vector4(scatter, self.m_settings.bloomClamp, threshold, threshold * .5f);
            Material material = Pass.__f_m_bloomMaterial(self);
            material.SetVector(Pass._Params, parameters);
            CoreUtils.SetKeyword(material, "_BLOOM_HQ", true);
            CoreUtils.SetKeyword(material, Pass.k_BloomMQKeyword, false);
            CoreUtils.SetKeyword(material, "_ENABLE_ALPHA_OUTPUT", enableAlphaOutput);
            for (int index = 0; index < Pass.__f_k_MaxPyramidSize(); index++)
            {
                Material upsample = Pass.__f_m_bloomUpsampleMats(self)[index];
                upsample.SetVector(Pass._Params, parameters);
                CoreUtils.SetKeyword(upsample, "_BLOOM_HQ", true);
                CoreUtils.SetKeyword(upsample, "_ENABLE_ALPHA_OUTPUT", enableAlphaOutput);
            }
            var descriptor = self.GetCompatibleDescriptor(width, height, (GraphicsFormat)74, GraphicsFormat.None);
            var down = Pass.__f__BloomMipDown(self);
            var up = Pass.__f__BloomMipUp(self);
            down[0] = UniversalRenderer.CreateRenderGraphTexture(graph, descriptor, Pass.__f_m_BloomMipDownName(self)[0], false, FilterMode.Bilinear, TextureWrapMode.Clamp);
            up[0] = UniversalRenderer.CreateRenderGraphTexture(graph, descriptor, Pass.__f_m_BloomMipUpName(self)[0], false, FilterMode.Bilinear, TextureWrapMode.Clamp);
            for (int index = 1; index < mipCount; index++)
            {
                width = Mathf.Max(1, width >> 1);
                height = Mathf.Max(1, height >> 1);
                descriptor.width = width;
                descriptor.height = height;
                down[index] = UniversalRenderer.CreateRenderGraphTexture(graph, descriptor, Pass.__f_m_BloomMipDownName(self)[index], false, FilterMode.Bilinear, TextureWrapMode.Clamp);
                if (index < mipCount - 1)
                    up[index] = UniversalRenderer.CreateRenderGraphTexture(graph, descriptor, Pass.__f_m_BloomMipUpName(self)[index], false, FilterMode.Bilinear, TextureWrapMode.Clamp);
            }
            using (var builder = graph.AddUnsafePass<Pass.BloomPassData>("Blit Bloom Mipmaps", out var data))
            {
                Pass.BloomPassData.__f_mipCount(data) = mipCount;
                Pass.BloomPassData.__f_material(data) = material;
                Pass.BloomPassData.__f_upsampleMaterials(data) = Pass.__f_m_bloomUpsampleMats(self);
                Pass.BloomPassData.__f_sourceTexture(data) = source;
                Pass.BloomPassData.__f_bloomMipDown(data) = down;
                Pass.BloomPassData.__f_bloomMipUp(data) = up;
                builder.AllowPassCulling(false);
                builder.UseTexture(source, AccessFlags.Read);
                for (int index = 0; index < mipCount; index++)
                {
                    builder.UseTexture(down[index], AccessFlags.ReadWrite);
                    if (index < mipCount - 1)
                        builder.UseTexture(up[index], AccessFlags.ReadWrite);
                }
                builder.SetRenderFunc<Pass.BloomPassData>(OriginalCallback<Pass.BloomPassData, UnsafeGraphContext>("RenderBloomTexture", "43"));
                destination = mipCount == 1 ? Pass.BloomPassData.__f_bloomMipDown(data)[0] : Pass.BloomPassData.__f_bloomMipUp(data)[0];
            }
        }

        [Restores(Owner, "RecordRenderGraph")]
        public static void RecordRenderGraph(Pass self, RenderGraph graph, ContextContainer frameData)
        {
            if (TAARenderPass.CustomRenderPass.Instance == null)
                return;
            UniversalCameraData cameraData = frameData.Get<UniversalCameraData>();
            if (!cameraData.camera)
            {
                Core.Debugging.Log.Error("Camera is missing.", null, null);
                return;
            }
            Camera camera = cameraData.camera;
            UniversalResourceData resources = frameData.Get<UniversalResourceData>();
            var perCamera = TAARenderPass.CustomRenderPass.Instance.GetPerCameraData(camera);
            if (perCamera == null)
                return;
            bool postProcessing = cameraData.postProcessEnabled && cameraData.cameraType != CameraType.Preview && cameraData.cameraType != CameraType.SceneView;
            bool screenOutput = postProcessing && !cameraData.targetTexture;
            TextureHandle destination = screenOutput ? resources.backBufferColor : resources.activeColorTexture;
            TextureHandle source;
            // native: `xor al,1; test al,sil; jne` -> the raw colour is used only for screen output with AA off
            // (was `screenOutput == !IsAAEnabled()`: showed the jittered, unresolved frame whenever TAA was on)
            if (!(screenOutput && !perCamera.IsAAEnabled()))
            {
                RTHandle target = perCamera.m_reprojectionBuffer[perCamera.m_indexWrite];
                if (target != null && target.rt)
                    source = graph.ImportTexture(target);
                else
                {
                    if (!screenOutput)
                        return;
                    source = resources.activeColorTexture;
                }
            }
            else
                source = resources.activeColorTexture;
            Pass.__f_m_Descriptor(self) = cameraData.cameraTargetDescriptor;
            Pass.__f_m_Descriptor(self).useMipMap = false;
            Pass.__f_m_Descriptor(self).autoGenerateMips = false;
            if (!source.IsValid() || !destination.IsValid() || !Pass.__f_m_compositeMaterial(self) || !Pass.__f_m_bloomMaterial(self))
                return;
            self.RenderBloomTexture(graph, in source, out TextureHandle bloom, cameraData.isAlphaOutputEnabled, out int mipCount);
            TextureHandle blur = self.RecordUIBlurAccumPass(graph, in mipCount, camera);
            self.SetupBloomComposite(graph, in bloom, in mipCount, in blur, Pass.__f_m_compositeMaterial(self));
            using (var builder = graph.AddUnsafePass<Pass.CompositePassData>("Final Custom Post", out var data))
            {
                builder.UseTexture(source, AccessFlags.Read);
                builder.UseTexture(destination, AccessFlags.WriteAll);
                float exposure = self.m_settings.exposure;
                if (GameOptions.Initialised)
                    exposure = Mathf.Clamp01(GameOptions.Options.GetOption((EOptionsKeys)13, 1f)) - 2f;
                data.gradingParams = new Vector4(Mathf.Pow(2f, exposure), 0f, 0f, 0f);
                data.source = source;
                data.dest = destination;
                data.material = Pass.__f_m_compositeMaterial(self);
                data.passIndex = 0;
                data.rect = camera.pixelRect;
                data.captureThumbnail = Feature.s_captureThumbnailRequested && perCamera.m_isCachedScreenshotProvider;
                if (data.captureThumbnail)
                {
                    self.EnsureThumbnailRT(camera.pixelWidth, camera.pixelHeight);
                    TextureHandle thumbnail = graph.ImportTexture(Pass.__f_m_thumbnailRT(self));
                    builder.UseTexture(thumbnail, AccessFlags.WriteAll);
                    data.thumbnailDest = thumbnail;
                    data.thumbnailRect = new Rect(0f, 0f, Pass.__f_m_thumbnailRT(self).rt.width, Pass.__f_m_thumbnailRT(self).rt.height);
                    data.thumbnailRequestId = Feature.s_captureRequestId;
                    GameState_Pause.LastScreenshotRT = Pass.__f_m_thumbnailRT(self).rt;
                }
                else
                {
                    data.thumbnailDest = default;
                    data.thumbnailRect = default;
                    data.thumbnailRequestId = 0;
                }
                builder.SetRenderFunc<Pass.CompositePassData>(OriginalCallback<Pass.CompositePassData, UnsafeGraphContext>("RecordRenderGraph", "16"));
            }
            // Stock URP schedules a final copy unless the resolving camera marks its output as the backbuffer.
            if (screenOutput && cameraData.resolveFinalTarget)
                resources.SwitchActiveTexturesToBackbuffer();
        }
    }
}
