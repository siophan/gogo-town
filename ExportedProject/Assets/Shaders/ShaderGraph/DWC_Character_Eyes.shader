// Stand-in for the game's Shader Graph "DWC_Character_Eyes" (the export only had a white dummy; the dummy is
// backed up in Recovery/backups/shader_standins/face_dummies). Vertex warp, eye/pupil UVs and the colour
// rules are translated from the shipped D3D11 bytecode of the "Universal 2D" pass
// (Recovery/tools/shaders/shader_dump.py); lighting is the shared stand-in sun/sky term (GGT_StandInLighting.hlsl).
//
//   vertex: p = pos + _VertexWarp_Pos.xyz; z += dot(|p.xy|^Scale.z, Scale.xy); the (x, z) pair is turned by
//           _VertexWarp_Rotate (opposite ways per side), x += _VertexWarp_Pos.w * side; then pushed along the
//           object-space view direction by _ViewOffset. side = sign of the original x (left eye < 0).
//   eye UV  = (side < 0 ? u : 1 - u, v)  (mirrored eye shape); pupil UV = (|x|, y) * S.z + 0.5 + S.xy
//             + (_EyeParams.z * side, _EyeParams.w), S = _OffsetScalePupil.
//   colour: g = max(1 - 2 * |pupilUV - 0.5|, 0); sclera -> iris at g > _EyeParams.x, -> pupil at g > _EyeParams.y
//           (x20 ramps); eyebrow colour where the eye texture R is 0; _EyeColourOverride blend by its alpha;
//           eyebrow region (eye texture sampled at uv0, B) on top.
//   alpha = lerp(eyeTex(eyeUV).a, eyeTex(uv0).a * _EyebrowColour.a, eyeTex(uv0).b), clipped at 0.5.
// approx: _DISABLERIGHTEYE is not implemented (no material uses it in the customisation flow);
//         depth is written (the material asks for _ZWrite 0 in queue 1920, which only works with the game's
//         deferred ordering) so the head drawn afterwards does not cover the eyes.
Shader "Shader Graphs/DWC_Character_Eyes"
{
    Properties
    {
        _Metallic ("Metallic", Range(0, 1)) = 0
        _Smoothnes ("Smoothnes", Range(0, 1)) = 0
        _VertexWarp_Scale ("VertexWarp_Scale", Vector) = (0,0,1,0)
        _VertexWarp_Pos ("VertexWarp_Pos", Vector) = (0,0,0,0)
        _VertexWarp_Rotate ("VertexWarp_Rotate", Float) = 0
        [NoScaleOffset] _EyeTexture ("EyeTexture", 2D) = "white" {}
        _ViewOffset ("ViewOffset", Float) = 0
        _ScleraColor ("_ScleraColor", Vector) = (0.9433962,0.8896926,0.8410466,1)
        _IrisColor ("_IrisColor", Vector) = (0.259434,1,0.9920995,1)
        _PupilColor ("_PupilColor", Vector) = (0,0,0,1)
        _EyebrowColour ("_EyebrowColour", Vector) = (0.1415094,0.08610714,0.08610714,1)
        _OffsetScalePupil ("OffsetScalePupil", Vector) = (-0.5,-0.5,1,0)
        _EyeParams ("EyeParams", Vector) = (0.3,0.55,1,1)
        _EyeColourOverride ("_EyeColourOverride", Vector) = (1,0,0,1)
        [Toggle(_DISABLERIGHTEYE)] _DISABLERIGHTEYE ("DisableRightEye", Float) = 0
        _CameraFacingNormals ("CameraFacingNormals", Float) = 0
        [HideInInspector] _WorkflowMode ("_WorkflowMode", Float) = 1
        [HideInInspector] _CastShadows ("_CastShadows", Float) = 0
        [HideInInspector] _ReceiveShadows ("_ReceiveShadows", Float) = 1
        [HideInInspector] _Surface ("_Surface", Float) = 0
        [HideInInspector] _Blend ("_Blend", Float) = 0
        [HideInInspector] _AlphaClip ("_AlphaClip", Float) = 1
        [HideInInspector] _BlendModePreserveSpecular ("_BlendModePreserveSpecular", Float) = 0
        [HideInInspector] _SrcBlend ("_SrcBlend", Float) = 1
        [HideInInspector] _DstBlend ("_DstBlend", Float) = 0
        [HideInInspector] _SrcBlendAlpha ("_SrcBlendAlpha", Float) = 1
        [HideInInspector] _DstBlendAlpha ("_DstBlendAlpha", Float) = 0
        [ToggleUI] [HideInInspector] _ZWrite ("_ZWrite", Float) = 1
        [HideInInspector] _ZWriteControl ("_ZWriteControl", Float) = 2
        [HideInInspector] _ZTest ("_ZTest", Float) = 4
        [HideInInspector] _Cull ("_Cull", Float) = 2
        [HideInInspector] _AlphaToMask ("_AlphaToMask", Float) = 1
        [HideInInspector] _QueueOffset ("_QueueOffset", Float) = 0
        [HideInInspector] _QueueControl ("_QueueControl", Float) = -1
    }
    SubShader
    {
        Tags { "RenderType"="TransparentCutout" "RenderPipeline"="UniversalPipeline" "Queue"="AlphaTest" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "../GGT_StandInLighting.hlsl"

        TEXTURE2D(_EyeTexture); SAMPLER(sampler_EyeTexture);
        CBUFFER_START(UnityPerMaterial)
            float4 _VertexWarp_Scale, _VertexWarp_Pos, _OffsetScalePupil, _EyeParams;
            half4 _ScleraColor, _IrisColor, _PupilColor, _EyebrowColour, _EyeColourOverride;
            float _VertexWarp_Rotate, _ViewOffset;
            half _Metallic, _Smoothnes, _CameraFacingNormals;
        CBUFFER_END

        struct EyeVertex { float3 positionOS; float2 eyeUV; float2 pupilUV; };

        EyeVertex EyeWarp(float3 positionOS, float2 uv)
        {
            EyeVertex o;
            float3 p = positionOS + _VertexWarp_Pos.xyz;
            float2 a = pow(abs(p.xy), _VertexWarp_Scale.z);
            float z = p.z + dot(a, _VertexWarp_Scale.xy);
            bool left = positionOS.x < 0;
            float side = left ? -1 : 1;
            float2 xz = float2(p.x, z);
            xz += _VertexWarp_Rotate * (left ? float2(-xz.x - xz.y, xz.x - xz.y) : float2(xz.y - xz.x, -xz.x - xz.y));
            float x = xz.x + _VertexWarp_Pos.w * side;
            o.positionOS = float3(x, p.y, xz.y) + GGTObjectViewDir(positionOS) * _ViewOffset;
            o.eyeUV = float2(left ? uv.x : 1 - uv.x, uv.y);
            float2 q = float2(abs(positionOS.x), positionOS.y) * _OffsetScalePupil.z + 0.5 + _OffsetScalePupil.xy;
            o.pupilUV = float2(q.x + _EyeParams.z * side, q.y + _EyeParams.w);
            return o;
        }

        half EyeAlpha(float2 uv0, float2 eyeUV, out half4 browTex, out half4 eyeTex)
        {
            eyeTex = SAMPLE_TEXTURE2D(_EyeTexture, sampler_EyeTexture, eyeUV);
            browTex = SAMPLE_TEXTURE2D(_EyeTexture, sampler_EyeTexture, uv0);
            half eyeA = saturate(eyeTex.a);
            half alpha = lerp(eyeA, browTex.a * _EyebrowColour.a, browTex.b);
            clip(alpha - 0.5);
            return alpha;
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForwardOnly" }
            ZWrite On
            Cull Back
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; float2 uv : TEXCOORD2; float4 eyeUVs : TEXCOORD3; };

            Varyings vert (Attributes v)
            {
                Varyings o;
                EyeVertex e = EyeWarp(v.positionOS.xyz, v.uv);
                VertexPositionInputs p = GetVertexPositionInputs(e.positionOS);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.uv = v.uv;
                o.eyeUVs = float4(e.pupilUV, e.eyeUV);
                return o;
            }

            half4 frag (Varyings i) : SV_Target
            {
                half4 browTex, eyeTex;
                EyeAlpha(i.uv, i.eyeUVs.zw, browTex, eyeTex);
                float g = max(1 - 2 * length(i.eyeUVs.xy - 0.5), 0);
                half iris = saturate((g - _EyeParams.x) * 20);
                half pupil = saturate((g - _EyeParams.y) * 20);
                half3 col = lerp(_ScleraColor.rgb, _IrisColor.rgb, iris);
                col = lerp(col, _PupilColor.rgb, pupil);
                col = lerp(_EyebrowColour.rgb, col, eyeTex.r);
                col = lerp(col, _EyeColourOverride.rgb, _EyeColourOverride.a);
                col = lerp(col, _EyebrowColour.rgb, browTex.b);
                float3 n = normalize(i.normalWS);
                return half4(GGTStandInLit(col, n, i.positionWS, _Smoothnes), 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On
            ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            struct V { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float2 eyeUV : TEXCOORD1; };
            V vert (float4 positionOS : POSITION, float2 uv : TEXCOORD0)
            {
                V o; EyeVertex e = EyeWarp(positionOS.xyz, uv);
                o.pos = TransformObjectToHClip(e.positionOS); o.uv = uv; o.eyeUV = e.eyeUV; return o;
            }
            half frag (V i) : SV_Target { half4 b, t; EyeAlpha(i.uv, i.eyeUV, b, t); return 0; }
            ENDHLSL
        }
    }
}
