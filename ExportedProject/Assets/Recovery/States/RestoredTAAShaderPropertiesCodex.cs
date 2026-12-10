using System.Reflection;
using UnityEngine;
using Pass = TAARenderPass.CustomRenderPass;

namespace GGT.Recovery.States
{
    public static class RestoredTAAShaderPropertiesCodex
    {
        [Restores("TAARenderPass/CustomRenderPass", ".cctor")]
        public static void Initialize()
        {
            Set("s_TAAProfilingName", "TAA Render Pass");
            Set("s_CameraDepthTextureID", Shader.PropertyToID("_CameraDepthTexture"));
            Set("s_CameraMaskingTextureID", Shader.PropertyToID("_GBuffer1"));
            Set("s_MainTexID", Shader.PropertyToID("_MainTex"));
            Set("s_JitterID", Shader.PropertyToID("_Jitter"));
            Set("s_PrevTexID", Shader.PropertyToID("_PrevTex"));
            Set("s_Params1ID", Shader.PropertyToID("_Params1"));
            Set("s_CornerID", Shader.PropertyToID("_Corner"));
            Set("s_PrevClipFromViewID", Shader.PropertyToID("_PrevClipFromView"));
            var flipZ = Matrix4x4.identity;
            flipZ.m22 = -1;
            Set("s_flipZ", flipZ);
        }

        static void Set(string name, object value)
        {
            typeof(Pass).GetField(name, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic).SetValue(null, value);
        }
    }
}
