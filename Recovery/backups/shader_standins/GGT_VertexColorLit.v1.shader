// Stand-in for the game's custom shaders: base map x base colour x vertex colour
// (vertex RGB remapped through _TriColor1..3, identity by default), lit by the main light + ambient.
Shader "GGT/VertexColorLit"
{
    Properties
    {
        _BaseMap ("Base Map", 2D) = "white" {}
        _BaseColor ("Base Color", Color) = (1,1,1,1)
        _TriColor1 ("Vertex R Colour", Color) = (1,0,0,1)
        _TriColor2 ("Vertex G Colour", Color) = (0,1,0,1)
        _TriColor3 ("Vertex B Colour", Color) = (0,0,1,1)
        _UseVertexColor ("Use Vertex Colour", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor, _TriColor1, _TriColor2, _TriColor3;
                half _UseVertexColor;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; half4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; float2 uv : TEXCOORD2; half4 color : COLOR; };

            Varyings vert (Attributes v)
            {
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(v.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                o.color = v.color;
                return o;
            }

            half4 frag (Varyings i) : SV_Target
            {
                half3 vc = i.color.r * _TriColor1.rgb + i.color.g * _TriColor2.rgb + i.color.b * _TriColor3.rgb;
                vc = lerp(half3(1,1,1), vc, _UseVertexColor);
                half3 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb * _BaseColor.rgb * vc;
                float3 n = normalize(i.normalWS);
                Light l = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                half ndl = saturate(dot(n, l.direction)) * l.shadowAttenuation;
                half3 lit = albedo * (l.color * ndl + SampleSH(n));
                return half4(lit, 1);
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
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor, _TriColor1, _TriColor2, _TriColor3;
                half _UseVertexColor;
            CBUFFER_END
            float4 vert (float4 positionOS : POSITION) : SV_POSITION { return TransformObjectToHClip(positionOS.xyz); }
            half frag () : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormals" }
            ZWrite On
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor, _TriColor1, _TriColor2, _TriColor3;
                half _UseVertexColor;
            CBUFFER_END
            struct V { float4 pos : SV_POSITION; float3 n : TEXCOORD0; };
            V vert (float4 positionOS : POSITION, float3 normalOS : NORMAL) { V o; o.pos = TransformObjectToHClip(positionOS.xyz); o.n = TransformObjectToWorldNormal(normalOS); return o; }
            half4 frag (V i) : SV_Target { return half4(normalize(i.n), 0); }
            ENDHLSL
        }
    }
}
