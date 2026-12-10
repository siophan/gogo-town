using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using Feature = FinalCustomPostProcessFeature;
using Pass = FinalCustomPostProcessFeature.FinalCustomPostProcessPass;

namespace GGT.Recovery.States
{
    // Exact five original stateless <>c entry points are bound by the private Cecil whitelist.
    public static class RestoredFinalPostProcessCallbacksCodex
    {
        public static void ClearBlur(Pass.UIBlurClearPassData data, UnsafeGraphContext context)
        {
            CommandBuffer command = CommandBufferHelpers.GetNativeCommandBuffer(context.cmd);
            command.SetRenderTarget(Pass.UIBlurClearPassData.__f_target(data));
            command.ClearRenderTarget(RTClearFlags.Color, Color.black, 1f, 0);
        }

        public static void AccumulateBlur(Pass.UIBlurAccumPassData data, UnsafeGraphContext context)
        {
            CommandBuffer command = CommandBufferHelpers.GetNativeCommandBuffer(context.cmd);
            Pass.UIBlurAccumPassData.__f_material(data).SetFloat(Pass._AccumAlpha, Pass.UIBlurAccumPassData.__f_accumAlpha(data));
            Pass.UIBlurAccumPassData.__f_material(data).SetVector(Pass._InjectRect, Pass.UIBlurAccumPassData.__f_injectRectUV(data));
            Pass.UIBlurAccumPassData.__f_material(data).SetTexture(Pass._InjectTex, (Texture)Pass.UIBlurAccumPassData.__f_injectSource(data));
            command.SetRenderTarget(Pass.UIBlurAccumPassData.__f_current(data));
            command.SetViewport(Pass.UIBlurAccumPassData.__f_viewportRect(data));
            Blitter.BlitTexture(command, Pass.UIBlurAccumPassData.__f_previous(data), new Vector4(1f, 1f, 0f, 0f), Pass.UIBlurAccumPassData.__f_material(data), 5);
        }

        public static void SetupBloom(Pass.SetupBloomPassData data, RasterGraphContext context)
        {
            Pass.SetupBloomPassData.__f_destMaterial(data).SetVector(Pass._Bloom_Params, Pass.SetupBloomPassData.__f_bloomParams(data));
            Pass.SetupBloomPassData.__f_destMaterial(data).SetTexture(Pass._Bloom_Texture, (Texture)Pass.SetupBloomPassData.__f_bloomTexture(data));
            context.cmd.SetGlobalTexture(Pass._SVBlurBuffer, Pass.SetupBloomPassData.__f_blurBuffer(data));
        }

        public static void Bloom(Pass.BloomPassData data, UnsafeGraphContext context)
        {
            RTHandle source = Pass.BloomPassData.__f_sourceTexture(data);
            if (source == null)
                return;
            CommandBuffer command = CommandBufferHelpers.GetNativeCommandBuffer(context.cmd);
            Blitter.BlitCameraTexture(command, source, Pass.BloomPassData.__f_bloomMipDown(data)[0], RenderBufferLoadAction.DontCare,
                RenderBufferStoreAction.Store, Pass.BloomPassData.__f_material(data), 0);
            TextureHandle previous = Pass.BloomPassData.__f_bloomMipDown(data)[0];
            for (int index = 1; index < Pass.BloomPassData.__f_mipCount(data); index++)
            {
                TextureHandle current = Pass.BloomPassData.__f_bloomMipDown(data)[index];
                Blitter.BlitCameraTexture(command, previous, current, RenderBufferLoadAction.DontCare,
                    RenderBufferStoreAction.Store, Pass.BloomPassData.__f_material(data), 4);
                previous = current;
            }
            for (int index = Pass.BloomPassData.__f_mipCount(data) - 2; index >= 0; index--)
            {
                TextureHandle lowMip = index == Pass.BloomPassData.__f_mipCount(data) - 2 ? Pass.BloomPassData.__f_bloomMipDown(data)[index + 1] : Pass.BloomPassData.__f_bloomMipUp(data)[index + 1];
                Material material = Pass.BloomPassData.__f_upsampleMaterials(data)[index];
                material.SetTexture(Pass._SourceTexLowMip, (Texture)lowMip);
                Blitter.BlitCameraTexture(command, Pass.BloomPassData.__f_bloomMipDown(data)[index], Pass.BloomPassData.__f_bloomMipUp(data)[index], RenderBufferLoadAction.DontCare,
                    RenderBufferStoreAction.Store, material, 3);
            }
        }

        public static void Composite(Pass.CompositePassData data, UnsafeGraphContext context)
        {
            CommandBuffer command = CommandBufferHelpers.GetNativeCommandBuffer(context.cmd);
            data.material.SetVector(Pass._Grading_Params, data.gradingParams);
            if (data.captureThumbnail)
            {
                command.SetRenderTarget(data.thumbnailDest);
                command.SetViewport(data.thumbnailRect);
                Blitter.BlitTexture(command, data.source, new Vector4(1f, 1f, 0f, 0f), data.material, data.passIndex);
                Feature.s_captureThumbnailRequested = false;
                Feature.s_lastCompletedCaptureId = data.thumbnailRequestId;
            }
            command.SetRenderTarget(data.dest);
            command.SetViewport(data.rect);
            Blitter.BlitTexture(command, data.source, new Vector4(1f, -1f, 0f, 1f), data.material, data.passIndex);
        }
    }
}
