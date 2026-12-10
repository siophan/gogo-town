// Stand-in for the game's Shader Graph "DWC_Character_Mouth" (the export only had a white dummy; the dummy is
// backed up in Recovery/backups/shader_standins/face_dummies). Vertex warp, UVs and colour rules are translated
// from the shipped D3D11 bytecode of the "Universal 2D" pass (Recovery/tools/shaders/shader_dump.py); lighting is
// the shared stand-in sun/sky term (GGT_StandInLighting.hlsl).
//
//   vertex: p = pos + _VertexWarp_Pos.xyz; z += dot(|p.xy|^Scale.z, Scale.xy); pushed along the object-space
//           view direction by _ViewOffset. teeth UV = pos.xy * T.z + 0.5 + T.xy (T = _OffsetScaleTeeth),
//           tongue UV likewise with _OffsetScaleTongue (both from the unwarped position).
//   colour: inside = lerp(_MouthColor, _TongueColor, tex(tongueUV).g) * m, m = lerp(_MouthColorMod, 1, 0.5);
//           teeth mask = max(tex(teethU, max(teethV - FA.x, 0.5)).b, tex(teethU, min(teethV + FA.y, 0.5)).b)
//           (FA = _FaceAnimParams: upper/lower teeth slide); inside = lerp(inside, _TeethColor, teeth);
//           result = lerp(_LipColor, inside, tex(uv0).r); alpha = tex(uv0).a, clipped at 0.5.
// approx: depth is written (the material asks for _ZWrite 0 in queue 1910, which only works with the game's
//         deferred ordering) so the head drawn afterwards does not cover the mouth.
Shader "Shader Graphs/DWC_Character_Mouth"
{
    Properties
    {
        _Metallic ("Metallic", Range(0, 1)) = 0
        _Smoothness ("Smoothness", Range(0, 1)) = 0
        _VertexWarp_Scale ("VertexWarp_Scale", Vector) = (0,0,1,0)
        _VertexWarp_Pos ("VertexWarp_Pos", Vector) = (0,0,0,0)
        [NoScaleOffset] _MouthTexture ("MouthTexture", 2D) = "white" {}
        _ViewOffset ("ViewOffset", Float) = 0
        _MouthColor ("MouthColor", Vector) = (1,0.3160377,0.5228579,1)
        _MouthColorMod ("_MouthColorMod", Vector) = (0.5471698,0.4183076,0.3948914,1)
        _LipColor ("LipColor", Vector) = (0.4622642,0.2203953,0.1853418,1)
        _TeethColor ("TeethColor", Vector) = (0.8584906,0.809137,0.7410555,1)
        _TongueColor ("TongueColor", Vector) = (0.5943396,0.126157,0.126157,1)
        _OffsetScaleTongue ("OffsetScaleTongue", Vector) = (-0.5,-0.5,1,0)
        _OffsetScaleTeeth ("OffsetScaleTeeth", Vector) = (-0.5,-0.5,1,0)
        _FaceAnimParams ("_FaceAnimParams", Vector) = (0,0,0,0)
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

        TEXTURE2D(_MouthTexture); SAMPLER(sampler_MouthTexture);
        CBUFFER_START(UnityPerMaterial)
            float4 _VertexWarp_Scale, _VertexWarp_Pos, _OffsetScaleTongue, _OffsetScaleTeeth, _FaceAnimParams;
            half4 _MouthColor, _MouthColorMod, _LipColor, _TeethColor, _TongueColor;
            float _ViewOffset;
            half _Metallic, _Smoothness;
        CBUFFER_END

        float3 MouthWarp(float3 positionOS)
        {
            float3 p = positionOS + _VertexWarp_Pos.xyz;
            float2 a = pow(abs(p.xy), _VertexWarp_Scale.z);
            p.z += dot(a, _VertexWarp_Scale.xy);
            return p + GGTObjectViewDir(positionOS) * _ViewOffset;
        }

        half4 MouthBase(float2 uv0)
        {
            half4 t = SAMPLE_TEXTURE2D(_MouthTexture, sampler_MouthTexture, uv0);
            clip(t.a - 0.5);
            return t;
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
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; float2 uv : TEXCOORD2; float4 innerUVs : TEXCOORD3; };

            Varyings vert (Attributes v)
            {
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(MouthWarp(v.positionOS.xyz));
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.uv = v.uv;
                float2 tongue = v.positionOS.xy * _OffsetScaleTongue.z + 0.5 + _OffsetScaleTongue.xy;
                float2 teeth = v.positionOS.xy * _OffsetScaleTeeth.z + 0.5 + _OffsetScaleTeeth.xy;
                o.innerUVs = float4(tongue, teeth);
                return o;
            }

            half4 frag (Varyings i) : SV_Target
            {
                half4 base = MouthBase(i.uv);
                float2 teeth = i.innerUVs.zw;
                half upper = SAMPLE_TEXTURE2D(_MouthTexture, sampler_MouthTexture, float2(teeth.x, max(teeth.y - _FaceAnimParams.x, 0.5))).b;
                half lower = SAMPLE_TEXTURE2D(_MouthTexture, sampler_MouthTexture, float2(teeth.x, min(teeth.y + _FaceAnimParams.y, 0.5))).b;
                half teethMask = max(lower, upper);
                half tongue = SAMPLE_TEXTURE2D(_MouthTexture, sampler_MouthTexture, i.innerUVs.xy).g;
                half3 inside = lerp(_MouthColor.rgb, _TongueColor.rgb, tongue) * lerp(_MouthColorMod.rgb, 1, 0.5);
                inside = lerp(inside, _TeethColor.rgb, teethMask);
                half3 col = lerp(_LipColor.rgb, inside, base.r);
                float3 n = normalize(i.normalWS);
                return half4(GGTStandInLit(col, n, i.positionWS, _Smoothness), 1);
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
            struct V { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            V vert (float4 positionOS : POSITION, float2 uv : TEXCOORD0) { V o; o.pos = TransformObjectToHClip(MouthWarp(positionOS.xyz)); o.uv = uv; return o; }
            half frag (V i) : SV_Target { MouthBase(i.uv); return 0; }
            ENDHLSL
        }
    }
}
