// Stand-in for the game's Shader Graph lit family (DWC_PBRStandard*, DWC_PBRStandardNPC, ...).
// The albedo rules are translated from the shipped D3D11 bytecode of the GBuffer pass (see
// Recovery/tools/shaders/shader_dump.py); lighting is a plain forward Lambert because the game's
// deferred + loxel lighting passes are not available.
//
//   _GGTMode 0  legacy: base map x base colour x vertex colour (materials that never used the DWC graphs)
//   _GGTMode 1  DWC rules, driven by the original material keywords (copied to floats by
//               Recovery/tools/shaders/patch_material_flags.py):
//     no vertex colour      albedo = [albedo map] x _AlbedoColor
//     vertex colour         albedo = [albedo map] x vertex colour
//     tri-colour masking    UV quadrant picks the tint: u<0,v>=0 -> _TriColor1; u<0,v<0 -> _TriColor2;
//                           u>=0,v<0 -> _TriColor3; otherwise untinted
//     NPC skin shading      u>1 -> skin (_SkinColor, view-dependent tint); v>1,u<=1 -> x _HairColor
Shader "GGT/VertexColorLit"
{
    Properties
    {
        _BaseMap ("Base Map", 2D) = "white" {}
        _BaseColor ("Base Color", Color) = (1,1,1,1)
        _TriColor1 ("Tri Colour 1", Color) = (1,0,0,1)
        _TriColor2 ("Tri Colour 2", Color) = (0,1,0,1)
        _TriColor3 ("Tri Colour 3", Color) = (0,0,1,1)
        [HDR] _SkinColor ("Skin Colour", Color) = (0.783,0.604,0.513,1)
        _HairColor ("Hair Colour", Color) = (1,0.904,0.392,1)
        _Tiling ("Tiling", Float) = 1
        _AlphaClipping ("Alpha Clipping", Range(0,1)) = 0.5
        _UseVertexColor ("Use Vertex Colour", Float) = 1
        _GGTMode ("Mode (0 legacy, 1 DWC)", Float) = 0
        _UseTriMask ("Tri-colour masking", Float) = 0
        _UseAlbedoMap ("Use albedo map", Float) = 0
        _UseSkin ("NPC skin/hair masks", Float) = 0
        _PostMulAlbedo ("Post-multiply albedo colour", Float) = 0
        _AlphaTest ("Alpha test", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor, _TriColor1, _TriColor2, _TriColor3, _SkinColor, _HairColor;
            half _Tiling, _AlphaClipping, _UseVertexColor, _GGTMode, _UseTriMask, _UseAlbedoMap, _UseSkin, _PostMulAlbedo, _AlphaTest;
        CBUFFER_END

        float2 GGTTexUV(float2 uv)
        {
            return _GGTMode > 0.5 ? uv * _Tiling : uv * _BaseMap_ST.xy + _BaseMap_ST.zw;
        }

        void GGTAlphaClip(float2 uv)
        {
            if (_AlphaTest > 0.5)
                clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, GGTTexUV(uv)).a - _AlphaClipping);
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            // time-of-day globals (TimeOfDayManager)
            float4 _SkyColor, _HorizonColor;

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; half4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; float2 uv : TEXCOORD2; half4 color : COLOR; };

            Varyings vert (Attributes v)
            {
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(v.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }

            half4 frag (Varyings i) : SV_Target
            {
                float3 n = normalize(i.normalWS);
                half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, GGTTexUV(i.uv));
                half3 albedo;
                half3 emission = 0;
                if (_GGTMode > 0.5)
                {
                    if (_AlphaTest > 0.5) clip(tex.a - _AlphaClipping);
                    albedo = _UseAlbedoMap > 0.5 ? tex.rgb : half3(1, 1, 1);
                    if (_UseVertexColor > 0.5)
                    {
                        half3 vc = i.color.rgb;
                        if (_UseTriMask > 0.5)
                        {
                            // native: mul uv by _Tiling first, then test the sign
                            float2 uvt = i.uv * _Tiling;
                            half un = uvt.x < 0 ? 1 : 0, vn = uvt.y < 0 ? 1 : 0;
                            half3 tri = un * (1 - vn) * _TriColor1.rgb + un * vn * _TriColor2.rgb + (1 - un) * vn * _TriColor3.rgb;
                            vc = lerp(vc, vc * tri, min(un + vn, 1));
                        }
                        albedo *= vc;
                        if (_PostMulAlbedo > 0.5) albedo *= _BaseColor.rgb;
                    }
                    else albedo *= _BaseColor.rgb;

                    if (_UseSkin > 0.5)
                    {
                        // native vertex stage: masks from uv > 1
                        half a = i.uv.x > 1 ? 1 : 0, b = i.uv.y > 1 ? 1 : 0;
                        half skinMask = a, hairMask = b * (1 - a * b), flatSkin = a * b;
                        albedo = lerp(albedo, albedo * _HairColor.rgb, hairMask);
                        float3 v = GetWorldSpaceNormalizeViewDir(i.positionWS);
                        half f = saturate(1 - dot(n, v));
                        half3 lo = (1 - f) * (1 - f) * half3(0.038, 0.057, 0.076) + _SkinColor.rgb * 0.5;
                        half3 skin = lerp(lo, _SkinColor.rgb * half3(1.54, 0.61, 0.836), f) * albedo;
                        skin = lerp(skin, _SkinColor.rgb * albedo, flatSkin);
                        albedo = lerp(albedo, skin, skinMask);
                        emission = max(_SkinColor.rgb - 1, 0) * skinMask;
                    }
                }
                else
                {
                    half3 vc = i.color.r * _TriColor1.rgb + i.color.g * _TriColor2.rgb + i.color.b * _TriColor3.rgb;
                    vc = lerp(half3(1, 1, 1), vc, _UseVertexColor);
                    albedo = tex.rgb * _BaseColor.rgb * vc;
                }
                // Sun term translated from the game's customised Hidden/Universal Render Pipeline/StencilDeferred,
                // pass "Deferred Directional Light (Lit)".
                // approx: ambient. Natively (HIGH/ULTRA quality) ambient comes from the loxel GI textures
                // (_enviroGILX / _enviroDirectLX, built by LXManager compute passes that are not restored). The
                // LOW-quality variant adds an analytic hemisphere, lerp(1.5 * _HorizonColor, 12 * _SkyColor, w);
                // used on its own that is far brighter than the shipped look, so the sky colour is weighted 1.5
                // like the horizon instead of 12 (matched by eye against the official store screenshots).
                // approx: smoothness is a constant (native reads it from the GBuffer); specular and fog are left out.
                Light l = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                float3 viewDir = GetWorldSpaceNormalizeViewDir(i.positionWS);
                half pr = 1 - 0.3;
                half rough = max(pr * pr, 0.0078125);
                half ndl = saturate(dot(n, l.direction));
                half sun = lerp(min(sqrt(4 * ndl), 1), ndl, 0.75 * (1 - rough));
                sun *= ((1 - rough) * 0.75 + 1.25) * 0.5;
                half ndv = saturate(dot(n, viewDir));
                sun *= 1 + rough * ((rough - ndv) * (rough - ndv) * 4 - 0.5);
                half3 sky = saturate(n.y * 0.5 + 0.5) * 1.5 * lerp(_HorizonColor.rgb, _SkyColor.rgb, 0.5 * saturate(n.y * 0.5 + 0.125));
                half3 lit = albedo * 0.96 * (l.color * (sun * l.shadowAttenuation) + sky + SampleSH(n)) + emission;
                return half4(lit, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            float3 _LightPosition;
            struct V { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            V vert (float4 positionOS : POSITION, float3 normalOS : NORMAL, float2 uv : TEXCOORD0)
            {
                V o;
                float3 positionWS = TransformObjectToWorld(positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(normalOS);
            #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 lightDirectionWS = normalize(_LightPosition - positionWS);
            #else
                float3 lightDirectionWS = _LightDirection;
            #endif
                o.pos = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDirectionWS));
            #if UNITY_REVERSED_Z
                o.pos.z = min(o.pos.z, UNITY_NEAR_CLIP_VALUE);
            #else
                o.pos.z = max(o.pos.z, UNITY_NEAR_CLIP_VALUE);
            #endif
                o.uv = uv;
                return o;
            }
            half4 frag (V i) : SV_Target { GGTAlphaClip(i.uv); return 0; }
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
            V vert (float4 positionOS : POSITION, float2 uv : TEXCOORD0) { V o; o.pos = TransformObjectToHClip(positionOS.xyz); o.uv = uv; return o; }
            half frag (V i) : SV_Target { GGTAlphaClip(i.uv); return 0; }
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
            struct V { float4 pos : SV_POSITION; float3 n : TEXCOORD0; float2 uv : TEXCOORD1; };
            V vert (float4 positionOS : POSITION, float3 normalOS : NORMAL, float2 uv : TEXCOORD0) { V o; o.pos = TransformObjectToHClip(positionOS.xyz); o.n = TransformObjectToWorldNormal(normalOS); o.uv = uv; return o; }
            half4 frag (V i) : SV_Target { GGTAlphaClip(i.uv); return half4(normalize(i.n), 0); }
            ENDHLSL
        }
    }
}
