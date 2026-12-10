using System;
using System.Reflection;
using Core.Utils;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;
using UnityEngine.Rendering.Universal;
using Pass = TAARenderPass.CustomRenderPass;
using CameraHistory = TAARenderPass.CustomRenderPass.PerCameraData;
using ResolveData = TAARenderPass.CustomRenderPass.PassData_TAA1;

namespace GGT.Recovery.States
{
    public static class RestoredTAANativeGraph
    {
        private const string Owner = "TAARenderPass/CustomRenderPass";
        private const string OriginalFile = @"C:\Users\build\AppData\Local\Jenkins\.jenkins\workspace\SteamDigiDemoRelease\DWC\Assets\Scripts\Core\GFX\TAA\TAARenderPass.cs";

        [Restores("TAACameraData", "SetAAEnabled")]
        public static void SetEnabled(TAACameraData self, bool enabled)
        {
            self.bAAEnabled = enabled;
            TemporalAA.PSOverride = enabled;
        }

        [Restores("TAACameraData", "get_ActiveSamples")]
        public static Vector4 GetActiveSamples(TAACameraData self)
        {
            return TemporalAA.PSJitterCached;
        }

        [Restores(Owner, "RecordRenderGraph")]
        public static void Record(Pass self, RenderGraph graph, ContextContainer frameData)
        {
            var cameraData = frameData.Get<UniversalCameraData>();
            var resources = frameData.Get<UniversalResourceData>();
            Camera camera = cameraData.camera;
            if (!camera)
            {
                Core.Debugging.Log.Error("Camera is missing.", null, null);
                return;
            }
            CameraHistory history = self.EnsurePerCameraData(camera);
            TextureHandle source = resources.activeColorTexture;
            if (history.IsAAEnabled())
            {
                self.ResolveTAA(graph, camera, ref history, source, ref resources);
                return;
            }
            if (cameraData.resolveFinalTarget && !cameraData.targetTexture)
                return;
            RTHandle target = history.m_reprojectionBuffer[history.m_indexWrite];
            if (target != null && target.rt)
                graph.AddCopyPass(source, graph.ImportTexture(target), "TAA - Disabled Copy", false, OriginalFile, 332);
        }

        [Restores(Owner, "ResolveTAA")]
        public static bool Resolve(Pass self, RenderGraph graph, Camera camera, ref CameraHistory history,
            TextureHandle source, ref UniversalResourceData resources)
        {
            Material material = Pass.__f_m_reprojectionMaterial(self);
            if (!camera || camera.orthographic || !material)
                return false;
            RTHandle[] buffers = history.m_reprojectionBuffer;
            if (buffers == null || buffers[0] == null || !buffers[0].rt || buffers[1] == null || !buffers[1].rt)
                return false;

            TextureHandle depth = resources.cameraDepthTexture;
            TextureHandle mask = resources.gBuffer[1];
            if (!history.m_prevViewMatrix.HasValue)
                history.m_prevViewMatrix = camera.worldToCameraMatrix;
            if (history.m_reprojectionIndex == -1)
            {
                history.m_reprojectionIndex = 0;
                var initial = graph.ImportTexture(buffers[0]);
                graph.AddCopyPass(source, initial, "TAA - bootstrap", false, OriginalFile, 381);
            }
            using (var builder = graph.AddUnsafePass<ResolveData>("TAA - main", out var data, null, OriginalFile, 386))
            {
                int previous = history.m_reprojectionIndex;
                history.m_indexWrite = (previous + 1) % 2;
                var dest = graph.ImportTexture(buffers[history.m_indexWrite]);
                builder.UseTexture(dest, AccessFlags.ReadWrite);
                builder.UseTexture(source, AccessFlags.Read);
                if (depth.IsValid())
                {
                    builder.UseTexture(depth, AccessFlags.Read);
                    ResolveData.__f_cameraDepthTexture(data) = depth;
                }
                if (mask.IsValid())
                {
                    builder.UseTexture(mask, AccessFlags.Read);
                    ResolveData.__f_cameraMaskingTexture(data) = mask;
                }
                ResolveData.__f_source(data) = source;
                ResolveData.__f_destProjBuffer(data) = dest;
                ResolveData.__f_mat(data) = material;
                ResolveData.__f_Jitter(data) = history.TAARef.ActiveSamples;
                ResolveData.__f_PrevTex(data) = buffers[previous];
                var settings = Pass.__f_m_settingsRef(self);
                float inverseSize = 1f / Mathf.Min(camera.pixelWidth, camera.pixelHeight);
                ResolveData.__f_PackedParams1(data) = new Vector4(settings.feedbackMin, settings.feedbackMax, inverseSize, inverseSize * .5f);
                ResolveData.__f_Corner(data) = BaseExtensions.GetPerspectiveProjectionCornerRay(camera, ResolveData.__f_Jitter(data).x, ResolveData.__f_Jitter(data).y);
                ResolveData.__f_PrevClipFromView(data) = camera.projectionMatrix * history.m_prevViewMatrix.Value * camera.cameraToWorldMatrix * Pass.__f_s_flipZ();
                builder.SetRenderFunc<ResolveData>(GetCallback());
                history.m_prevViewMatrix = camera.worldToCameraMatrix;
            }
            history.m_reprojectionIndex = history.m_indexWrite;
            return true;
        }

        private static BaseRenderFunc<ResolveData, UnsafeGraphContext> GetCallback()
        {
            // Reuse the compiler-generated singleton and its original delegate cache.
            const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;
            Type closure = typeof(Pass).GetNestedType("<>c", flags);
            FieldInfo cache = closure.GetField("<>9__29_0", flags);
            var callback = (BaseRenderFunc<ResolveData, UnsafeGraphContext>)cache.GetValue(null);
            if (callback == null)
            {
                object singleton = closure.GetField("<>9", flags).GetValue(null);
                callback = (BaseRenderFunc<ResolveData, UnsafeGraphContext>)Delegate.CreateDelegate(
                    typeof(BaseRenderFunc<ResolveData, UnsafeGraphContext>), singleton, closure.GetMethod("<ResolveTAA>b__29_0", flags));
                cache.SetValue(null, callback);
            }
            return callback;
        }

        // The exact stateless <>c entry point targets this body via the original signature.
        public static void ResolvePixels(ResolveData data, UnsafeGraphContext context)
        {
            Material material = ResolveData.__f_mat(data);
            if (ResolveData.__f_cameraDepthTexture(data).IsValid())
                material.SetTexture(Pass.__f_s_CameraDepthTextureID(), (Texture)ResolveData.__f_cameraDepthTexture(data));
            if (ResolveData.__f_cameraMaskingTexture(data).IsValid())
                material.SetTexture(Pass.__f_s_CameraMaskingTextureID(), (Texture)ResolveData.__f_cameraMaskingTexture(data));
            material.SetVector(Pass.__f_s_JitterID(), ResolveData.__f_Jitter(data));
            material.SetTexture(Pass.__f_s_PrevTexID(), (Texture)ResolveData.__f_PrevTex(data));
            material.SetVector(Pass.__f_s_Params1ID(), ResolveData.__f_PackedParams1(data));
            material.SetVector(Pass.__f_s_CornerID(), ResolveData.__f_Corner(data));
            material.SetMatrix(Pass.__f_s_PrevClipFromViewID(), ResolveData.__f_PrevClipFromView(data));
            var command = CommandBufferHelpers.GetNativeCommandBuffer(context.cmd);
            material.SetTexture(Pass.__f_s_MainTexID(), (Texture)ResolveData.__f_source(data));
            Blitter.BlitCameraTexture(command, ResolveData.__f_source(data), ResolveData.__f_destProjBuffer(data), RenderBufferLoadAction.DontCare,
                RenderBufferStoreAction.Store, material, 0);
        }
    }
}
