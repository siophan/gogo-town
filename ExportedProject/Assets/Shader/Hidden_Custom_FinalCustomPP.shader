Shader "Hidden/Custom/FinalCustomPP"
{
    Properties {}
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }
        ZTest Always ZWrite Off Cull Off
        Pass
        {
            Name "CustomComposite"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Composite
            #pragma multi_compile_local_fragment _ _BLOOM_COMPOSITE_LQ
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Filtering.hlsl"
            SAMPLER(sampler_BlitTexture);
            TEXTURE2D_X(_Bloom_Texture);
            float4 _Bloom_Texture_TexelSize, _Bloom_Params, _Grading_Params;

            float4 Composite(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 uv = input.texcoord;
                float2 bloomUV = min(uv, _RTHandleScale.xy - 0.5 * _Bloom_Texture_TexelSize.xy);
                #if defined(_BLOOM_COMPOSITE_LQ)
                    float3 bloom = SAMPLE_TEXTURE2D_X_LOD(_Bloom_Texture, sampler_LinearClamp, bloomUV, 0).rgb;
                #else
                    float3 bloom = SampleTexture2DBicubic(TEXTURE2D_X_ARGS(_Bloom_Texture, sampler_LinearClamp),
                        bloomUV, _Bloom_Texture_TexelSize.zwxy, float2(1,1), unity_StereoEyeIndex).rgb;
                #endif
                float3 scene = SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_BlitTexture, uv, 0).rgb;
                float3 added = max(bloom * bloom - 0.05, 0.0) * _Bloom_Params.yzw;
                float3 c = (scene + added * _Bloom_Params.x) * _Grading_Params.x;
                return float4(c * (c * 0.6275 + 0.05) / (c * (c * 0.6075 + 0.295) + 0.14), 1);
            }
            ENDHLSL
        }
    }
}
