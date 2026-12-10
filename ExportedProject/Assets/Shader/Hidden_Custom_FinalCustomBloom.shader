Shader "Hidden/Custom/FinalCustomBloom"
{
    Properties {}
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }
        ZTest Always ZWrite Off Cull Off
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
        #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Filtering.hlsl"
        TEXTURE2D_X(_SourceTexLowMip);
        TEXTURE2D_X(_InjectTex);
        float4 _SourceTexLowMip_TexelSize, _InjectTex_TexelSize;
        float4 _Params, _InjectRect;
        float _AccumAlpha;

        float3 ReadSource(float2 uv)
        {
            return SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, uv, 0).rgb;
        }

        float3 BoxSum(float2 uv, float2 stepUV)
        {
            return ReadSource(uv - stepUV) + ReadSource(uv + float2(stepUV.x, -stepUV.y))
                + ReadSource(uv + float2(-stepUV.x, stepUV.y)) + ReadSource(uv + stepUV);
        }

        float3 FiniteColour(float3 c)
        {
            return float3(isfinite(c.r) ? c.r : 0, isfinite(c.g) ? c.g : 0, isfinite(c.b) ? c.b : 0);
        }

        float4 Prefilter(Varyings input) : SV_Target
        {
            UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
            float2 uv = input.texcoord, stepUV = _BlitTexture_TexelSize.xy;
            #if defined(_BLOOM_HQ)
                float3 corners = BoxSum(uv, stepUV);
                float3 edges = ReadSource(uv - float2(stepUV.x, 0)) + ReadSource(uv + float2(stepUV.x, 0))
                    + ReadSource(uv - float2(0, stepUV.y)) + ReadSource(uv + float2(0, stepUV.y));
                float3 inner = BoxSum(uv, stepUV * 0.5) + ReadSource(uv);
                float3 colour = (corners + 2 * edges + 4 * inner) / 32;
            #elif defined(_BLOOM_MQ)
                float3 colour = BoxSum(uv, stepUV) * 0.25;
            #else
                float3 colour = ReadSource(uv);
            #endif
            return float4(max(0, min(FiniteColour(colour), _Params.y)), 1);
        }

        float4 Blur(float2 uv, float2 axis)
        {
            float2 bound = _RTHandleScale.xy - _BlitTexture_TexelSize.xy;
            float3 nearTaps = ReadSource(min(uv - 1.38461538 * axis, bound))
                + ReadSource(min(uv + 1.38461538 * axis, bound));
            float3 farTaps = ReadSource(min(uv - 3.23076923 * axis, bound))
                + ReadSource(min(uv + 3.23076923 * axis, bound));
            return float4(0.22702703 * ReadSource(min(uv, bound)) + 0.31621622 * nearTaps + 0.07027027 * farTaps, 1);
        }

        float4 Horizontal(Varyings input) : SV_Target
        {
            UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
            return Blur(input.texcoord, float2(2 * _BlitTexture_TexelSize.x, 0));
        }

        float4 Vertical(Varyings input) : SV_Target
        {
            UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
            return Blur(input.texcoord, float2(0, _BlitTexture_TexelSize.y));
        }

        float4 Upsample(Varyings input) : SV_Target
        {
            UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
            float2 uv = input.texcoord;
            #if defined(_BLOOM_HQ)
                float3 low = SampleTexture2DBicubic(TEXTURE2D_X_ARGS(_SourceTexLowMip, sampler_LinearClamp),
                    uv, _SourceTexLowMip_TexelSize.zwxy, float2(1,1), unity_StereoEyeIndex).rgb;
            #else
                float3 low = SAMPLE_TEXTURE2D_X_LOD(_SourceTexLowMip, sampler_LinearClamp, uv, 0).rgb;
            #endif
            return float4(lerp(ReadSource(uv), low, _Params.x), 1);
        }

        float4 Downsample(Varyings input) : SV_Target
        {
            UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
            return float4(BoxSum(input.texcoord, _BlitTexture_TexelSize.xy) * 0.25, 1);
        }

        float4 BlurAccumulation(Varyings input) : SV_Target
        {
            UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
            float2 uv = input.texcoord, halfTexel = 0.5 * _InjectTex_TexelSize.xy;
            float3 inject = SAMPLE_TEXTURE2D_X_LOD(_InjectTex, sampler_LinearClamp, uv - halfTexel, 0).rgb
                + SAMPLE_TEXTURE2D_X_LOD(_InjectTex, sampler_LinearClamp, uv + float2(halfTexel.x, -halfTexel.y), 0).rgb
                + SAMPLE_TEXTURE2D_X_LOD(_InjectTex, sampler_LinearClamp, uv + float2(-halfTexel.x, halfTexel.y), 0).rgb
                + SAMPLE_TEXTURE2D_X_LOD(_InjectTex, sampler_LinearClamp, uv + halfTexel, 0).rgb;
            float3 history = BoxSum(lerp(_InjectRect.xy, _InjectRect.zw, uv), 0.5 * _BlitTexture_TexelSize.xy);
            return float4(FiniteColour(lerp(history * 0.25, inject * 0.25, _AccumAlpha)), 1);
        }
        ENDHLSL
        Pass
        {
            Name "Bloom Prefilter"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Prefilter
            #pragma multi_compile_local_fragment _ _BLOOM_HQ _BLOOM_MQ
            ENDHLSL
        }
        Pass
        {
            Name "Bloom Blur Horizontal"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Horizontal
            ENDHLSL
        }
        Pass
        {
            Name "Bloom Blur Vertical"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Vertical
            ENDHLSL
        }
        Pass
        {
            Name "Bloom Upsample"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Upsample
            #pragma multi_compile_local_fragment _ _BLOOM_HQ
            ENDHLSL
        }
        Pass
        {
            Name "Bloom Downsample Box"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Downsample
            ENDHLSL
        }
        Pass
        {
            Name "UI Blur Accum Combined"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment BlurAccumulation
            ENDHLSL
        }
    }
}
