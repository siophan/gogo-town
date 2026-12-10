using System.Reflection;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;
using Feature = FinalCustomPostProcessFeature;
using Pass = FinalCustomPostProcessFeature.FinalCustomPostProcessPass;
using Settings = FinalCustomPostProcessFeature.Settings;

namespace GGT.Recovery.States
{
    public static class RestoredFinalPostProcessLifecycleCodex
    {
        private const string PassType = "FinalCustomPostProcessFeature/FinalCustomPostProcessPass";

        [Restores("FinalCustomPostProcessFeature/Settings", ".ctor")]
        public static void SettingsConstructor(Settings self)
        {
            self.renderPassEvent = (RenderPassEvent)500;
            self.bloomTint = Color.white;
            self.bloomIntensity = 1f;
            self.bloomMaxIterations = 6;
            self.bloomClamp = 65472f;
            self.bloomThreshold = 0.9f;
            self.bloomScatter = 0.7f;
        }

        [Restores("FinalCustomPostProcessFeature", ".ctor")]
        public static void FeatureConstructor(Feature self)
        {
            self.settings = new Settings();
            self.SetActive(true);
        }

        [Restores("FinalCustomPostProcessFeature", "Create")]
        public static void Create(Feature self)
        {
            self.m_Pass = new Pass(self.settings);
        }

        [Restores("FinalCustomPostProcessFeature", "AddRenderPasses")]
        public static void AddRenderPasses(Feature self, ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            renderer.EnqueuePass(self.m_Pass);
        }

        [Restores("FinalCustomPostProcessFeature", "Dispose")]
        public static void Dispose(Feature self, bool disposing)
        {
            self.m_Pass?.Dispose();
        }

        [Restores(PassType, ".cctor")]
        public static void PassStaticConstructor()
        {
            Pass.__f_k_MaxPyramidSize() = 16;
            SetReadonly("_Grading_Params", Shader.PropertyToID("_Grading_Params"));
            SetReadonly("_SourceTexLowMip", Shader.PropertyToID("_SourceTexLowMip"));
            SetReadonly("_Bloom_Params", Shader.PropertyToID("_Bloom_Params"));
            SetReadonly("_Bloom_Texture", Shader.PropertyToID("_Bloom_Texture"));
            SetReadonly("_Params", Shader.PropertyToID("_Params"));
            SetReadonly("k_BloomMQKeyword", "_BLOOM_MQ");
            SetReadonly("_SVBlurBuffer", Shader.PropertyToID("_GlobalBlurBuffer1"));
            SetReadonly("_AccumAlpha", Shader.PropertyToID("_AccumAlpha"));
            SetReadonly("_InjectTex", Shader.PropertyToID("_InjectTex"));
            SetReadonly("_InjectRect", Shader.PropertyToID("_InjectRect"));
        }

        private static void SetReadonly(string name, object value)
        {
            // This helper is invoked from the original static constructor. C# cannot
            // assign the original public readonly fields from an external helper.
            typeof(Pass).GetField(name, BindingFlags.Public | BindingFlags.Static).SetValue(null, value);
        }

        [Restores(PassType, ".ctor")]
        public static void PassConstructor(Pass self, Settings settings)
        {
            Pass.__f_m_uiBlurAccumRT(self) = new RTHandle[2];
            self.m_settings = settings;
            self.renderPassEvent = settings.renderPassEvent;

            if (!Pass.__f_m_bloomMaterial(self))
            {
                Shader shader = Shader.Find("Hidden/Custom/FinalCustomBloom");
                if (shader)
                    Pass.__f_m_bloomMaterial(self) = new Material(shader);
            }
            if (!Pass.__f_m_compositeMaterial(self))
            {
                Shader shader = Shader.Find("Hidden/Custom/FinalCustomPP");
                if (shader)
                    Pass.__f_m_compositeMaterial(self) = new Material(shader);
            }

            Pass.__f_m_bloomUpsampleMats(self) = new Material[Pass.__f_k_MaxPyramidSize()];
            for (int index = 0; index < Pass.__f_k_MaxPyramidSize(); index++)
                Pass.__f_m_bloomUpsampleMats(self)[index] = new Material(Pass.__f_m_bloomMaterial(self));

            if (Pass.__f_m_bloomMaterial(self) && Pass.__f_m_bloomMaterial(self).shader)
                Pass.__f_m_uiBlurAccumMat(self) = new Material(Pass.__f_m_bloomMaterial(self).shader);

            Pass.__f_m_BloomMipDownName(self) = new string[Pass.__f_k_MaxPyramidSize()];
            Pass.__f_m_BloomMipUpName(self) = new string[Pass.__f_k_MaxPyramidSize()];
            for (int index = 0; index < Pass.__f_k_MaxPyramidSize(); index++)
            {
                Pass.__f_m_BloomMipUpName(self)[index] = "_BloomMipUp" + index;
                Pass.__f_m_BloomMipDownName(self)[index] = "_BloomMipDown" + index;
            }
            Pass.__f__BloomMipUp(self) = new TextureHandle[Pass.__f_k_MaxPyramidSize()];
            Pass.__f__BloomMipDown(self) = new TextureHandle[Pass.__f_k_MaxPyramidSize()];
        }

        [Restores(PassType, "Dispose")]
        public static void DisposePass(Pass self)
        {
            if (Pass.__f_m_thumbnailRT(self) != null)
            {
                Pass.__f_m_thumbnailRT(self).Release();
                Pass.__f_m_thumbnailRT(self) = null;
            }
            // Native construction guarantees two entries. Preserve faults for malformed instances.
            for (int index = 0; index < 2; index++)
            {
                if (Pass.__f_m_uiBlurAccumRT(self)[index] != null)
                {
                    Pass.__f_m_uiBlurAccumRT(self)[index].Release();
                    Pass.__f_m_uiBlurAccumRT(self)[index] = null;
                }
            }

            CoreUtils.Destroy(Pass.__f_m_bloomMaterial(self));
            Pass.__f_m_bloomMaterial(self) = null;
            CoreUtils.Destroy(Pass.__f_m_compositeMaterial(self));
            Pass.__f_m_compositeMaterial(self) = null;
            CoreUtils.Destroy(Pass.__f_m_uiBlurAccumMat(self));
            Pass.__f_m_uiBlurAccumMat(self) = null;
            if (Pass.__f_m_bloomUpsampleMats(self) != null)
            {
                for (int index = 0; index < Pass.__f_m_bloomUpsampleMats(self).Length; index++)
                {
                    CoreUtils.Destroy(Pass.__f_m_bloomUpsampleMats(self)[index]);
                    Pass.__f_m_bloomUpsampleMats(self)[index] = null;
                }
            }
        }
    }
}
