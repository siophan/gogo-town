using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using Pass = FinalCustomPostProcessFeature.FinalCustomPostProcessPass;

namespace GGT.Recovery.States
{
    public static class RestoredThumbnailTargetsCodex
    {
        private const string Target = "FinalCustomPostProcessFeature/FinalCustomPostProcessPass";

        [Restores(Target, "EnsureThumbnailRT")]
        public static void EnsureThumbnailTarget(Pass self, int width, int height)
        {
            RTHandle handle = Pass.__f_m_thumbnailRT(self);
            if (handle != null && handle.rt && handle.rt.IsCreated()
                && handle.rt.width == width && handle.rt.height == height)
            {
                return;
            }

            if (Pass.__f_m_thumbnailRT(self) != null)
            {
                Pass.__f_m_thumbnailRT(self).Release();
                Pass.__f_m_thumbnailRT(self) = null;
            }

            RenderTextureDescriptor descriptor = Pass.__f_m_Descriptor(self);
            descriptor.width = width;
            descriptor.height = height;
            descriptor.msaaSamples = 1;
            descriptor.useMipMap = false;
            descriptor.autoGenerateMips = false;
            descriptor.depthStencilFormat = GraphicsFormat.None;
            Pass.__f_m_thumbnailRT(self) = RTHandles.Alloc(descriptor, FilterMode.Bilinear,
                TextureWrapMode.Clamp, false, 1, 0f, "FinalCustomPP_ThumbnailRT");
        }

        [Restores(Target, "GetCompatibleDescriptor", IsStatic = false)]
        public static RenderTextureDescriptor GetCompatibleDescriptor(Pass self)
        {
            return self.GetCompatibleDescriptor(Pass.__f_m_Descriptor(self).width, Pass.__f_m_Descriptor(self).height,
                Pass.__f_m_Descriptor(self).graphicsFormat, GraphicsFormat.None);
        }

        [Restores(Target, "GetCompatibleDescriptor", IsStatic = false)]
        public static RenderTextureDescriptor GetCompatibleDescriptor(Pass self, int width, int height,
            GraphicsFormat format, GraphicsFormat depthStencilFormat)
        {
            return Pass.GetCompatibleDescriptor(Pass.__f_m_Descriptor(self), width, height, format, depthStencilFormat);
        }

        [Restores(Target, "GetCompatibleDescriptor", IsStatic = true)]
        public static RenderTextureDescriptor GetCompatibleDescriptor(RenderTextureDescriptor descriptor,
            int width, int height, GraphicsFormat format, GraphicsFormat depthStencilFormat)
        {
            descriptor.width = width;
            descriptor.height = height;
            descriptor.msaaSamples = 1;
            descriptor.depthStencilFormat = depthStencilFormat;
            descriptor.graphicsFormat = format;
            return descriptor;
        }
    }
}
