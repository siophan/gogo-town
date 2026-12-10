// Stand-in for the game's Shader Graph "DWC_WaterGlobal" (the export only had a white dummy; the dummy is backed up in
// Recovery/backups/shader_standins/water/DWC_WaterGlobal.dummy.shader). Surface rules are translated from the shipped
// D3D11 bytecode of the "Universal 2D" and "GBuffer" passes (Recovery/tools/shaders/shader_dump.py, dumps in
// ~/Applications/rea-work/par2/shaders_water); lighting is the forward translation of the game's deferred lighting
// (GGT_StandInLighting.hlsl). Used by Material_WaterGlobal (town water tiles), WaterSewer, Mana, OceanMAT (_OCEANCLIP),
// WaterLava (_USEVERTEXCOLORS + _SUPPORTSWATERFALL).
//
// Native water is OPAQUE (RenderType Opaque, Queue AlphaTest, GBuffer pass, blend One Zero, ZWrite on): there is no
// transparency, no depth/opaque-texture read; the "depth tint" look is the fresnel-darkened HDR albedo below.
//   vertex:  flowUV = (positionWS.xzxz + _Pan1xy2zw * _Time) * _Scale1xy2zw
//            sideUV = (uv.x, uv.y * _ScaleSideOn + _Time * _PanSideOn)
//   T(uv)  = _WaterMap(frac(uv))  (rg = flow/normal offset, b = height)
//   side   = T(sideUV).rg - 0.5
//   s2 = T(flowUV.zw), d2 = s2.rg - 0.5;  s1 = T(d2 * _SubDistort + flowUV.xy)      (layer 1 distorted by layer 2)
//   top    = (d2.x - (s1.r - 0.5), d2.y + (s1.g - 0.5))
//   flow   = lerp(side, top, sat(n.y * 4 - 2))                                      (top faces vs. side faces)
//   N      = normalize(n + (flow.x, 0, flow.y) * _NormalWeight)
//   h      = ((s2.b + s1.b) / 8 + s2.b * s1.b)^2 * _HeightWeight
//   base   = sat(dot(normalize(-_SunDir.xz), N.xz)) * h * _TransColor + _AlbedoColor  (crests lit from the sun side)
//   albedo = base * (sat(0.5 - 0.5 * dot(V, N))^2 * 0.96 + 0.04)  [* vertexColour.rgb with _USEVERTEXCOLORS]
//   GBuffer: albedo (8-bit, so clamped to 1), emission = max(albedo - 1, 0), metal/smoothness = _Metal/_Smoothness,
//            normal = N; the GBuffer SH term uses the unclamped albedo (reproduced below as extra emission).
//   clip   = _ALPHATEST_ON: alpha - _AlphaClipping, alpha = _OCEANCLIP ? 1 - inside(_GridXZExtent: xz >= .xy && xz <= .zw) : 1
//   _SUPPORTSWATERFALL changes nothing in the shipped bytecode (it only ships together with _USEVERTEXCOLORS).
// Globals: _SunDir (SharedRenderParamsSO.BindGlobals, restored in Assets/Recovery/States/RestoredLighting.cs);
//          _TimeParameters, _WorldSpaceCameraPos, unity_OrthoParams, unity_MatrixV, _GlobalMipBias are URP built-ins.
// approx: if _SunDir is still zero (edit mode, before the time-of-day code ran) the URP main light direction is used.
// approx: the deferred lighting is GGTNativeLit (point/spot lights and SSAO are not added, see GGT_StandInLighting.hlsl).
// approx: DepthNormals writes the geometric normal (the stand-in renderer does not use the water's normal buffer).
Shader "Shader Graphs/DWC_WaterGlobal" {
	Properties {
		_Pan1xy2zw ("_Pan1xy2zw", Vector) = (0.1,0.15,0.15,0.1)
		_Scale1xy2zw ("_Scale1xy2zw", Vector) = (0.1,0.15,0.15,0.1)
		[NoScaleOffset] _WaterMap ("_WaterMap", 2D) = "white" {}
		_PanSideOn ("_PanSideOn", Float) = 0.5
		_ScaleSideOn ("_ScaleSideOn", Float) = 0.125
		[Toggle(_USEVERTEXCOLORS)] _USEVERTEXCOLORS ("_UseVertexColors", Float) = 0
		[Toggle(_SUPPORTSWATERFALL)] _SUPPORTSWATERFALL ("_SupportsWaterfall", Float) = 0
		[Toggle(_OCEANCLIP)] _OCEANCLIP ("OceanClip", Float) = 0
		_GridXZExtent ("_GridXZExtent", Vector) = (0,0,0,0)
		[HDR] _AlbedoColor ("_AlbedoColor", Vector) = (0.4764151,0.8057319,1,1)
		[HDR] _TransColor ("_TransColor", Vector) = (0.2216981,1,0.6094397,1)
		_Metal ("_Metal", Range(0, 1)) = 0
		_NormalWeight ("_NormalWeight", Float) = 1
		_HeightWeight ("_HeightWeight", Float) = 1
		_SubDistort ("_SubDistort", Float) = 0.05
		_Smoothness ("_Smoothness", Range(0, 1)) = 0.333
		_AlphaClipping ("_AlphaClipping", Range(0, 1)) = 0.5
		[HideInInspector] _WorkflowMode ("_WorkflowMode", Float) = 1
		[HideInInspector] _CastShadows ("_CastShadows", Float) = 1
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
		[HideInInspector] _ZWriteControl ("_ZWriteControl", Float) = 0
		[HideInInspector] _ZTest ("_ZTest", Float) = 4
		[HideInInspector] _Cull ("_Cull", Float) = 2
		[HideInInspector] _AlphaToMask ("_AlphaToMask", Float) = 1
		[HideInInspector] _QueueOffset ("_QueueOffset", Float) = 0
		[HideInInspector] _QueueControl ("_QueueControl", Float) = -1
		[HideInInspector] [NoScaleOffset] unity_Lightmaps ("unity_Lightmaps", 2DArray) = "" {}
		[HideInInspector] [NoScaleOffset] unity_LightmapsInd ("unity_LightmapsInd", 2DArray) = "" {}
		[HideInInspector] [NoScaleOffset] unity_ShadowMasks ("unity_ShadowMasks", 2DArray) = "" {}
	}
	SubShader {
		Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="AlphaTest" }

		HLSLINCLUDE
		#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

		TEXTURE2D(_WaterMap); SAMPLER(sampler_WaterMap);
		CBUFFER_START(UnityPerMaterial)
			float4 _Pan1xy2zw, _Scale1xy2zw, _GridXZExtent, _AlbedoColor, _TransColor;
			float _PanSideOn, _ScaleSideOn, _Metal, _NormalWeight, _HeightWeight, _SubDistort, _Smoothness, _AlphaClipping;
		CBUFFER_END

		// set by SharedRenderParamsSO.BindGlobals (time-of-day sun direction, pointing from the sun)
		float3 _SunDir;

		// native: every _WaterMap lookup is sample_b(frac(uv)) with the URP global mip bias (SAMPLE_TEXTURE2D adds it)
		half4 WaterTex(float2 uv)
		{
			return SAMPLE_TEXTURE2D(_WaterMap, sampler_WaterMap, frac(uv));
		}

		// normalize(-_SunDir.xz)
		float2 WaterSunXZ()
		{
			float3 d = _SunDir;
			// approx: _SunDir unset (zero) -> URP main light (direction towards the light, hence the sign flip)
			if (dot(d, d) < 1e-8) d = -_MainLightPosition.xyz;
			return -d.xz * rsqrt(max(dot(d.xz, d.xz), 1e-8));
		}

		// native: alpha = _OCEANCLIP ? 1 - inside(_GridXZExtent) : 1; discard when alpha - _AlphaClipping < 0
		void WaterClip(float3 positionWS)
		{
		#if defined(_ALPHATEST_ON)
			half alpha = 1;
			#if defined(_OCEANCLIP)
				float2 ge0 = step(_GridXZExtent.xy, positionWS.xz);   // xz >= extent min
				float2 ge1 = step(positionWS.xz, _GridXZExtent.zw);   // extent max >= xz
				alpha = 1 - ge0.x * ge0.y * ge1.x * ge1.y;
			#endif
			clip(alpha - _AlphaClipping);
		#endif
		}
		ENDHLSL

		Pass {
			Name "ForwardLit"
			Tags { "LightMode"="UniversalForwardOnly" }
			Cull [_Cull]
			ZWrite [_ZWrite]
			HLSLPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			#pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
			#pragma multi_compile_fragment _ _SHADOWS_SOFT
			#pragma shader_feature_local_fragment _ALPHATEST_ON
			#pragma shader_feature_local_fragment _OCEANCLIP
			#pragma shader_feature_local_fragment _USEVERTEXCOLORS
			#include "../GGT_StandInLighting.hlsl"

			struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; half4 color : COLOR; };
			struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; float2 sideUV : TEXCOORD2; float4 flowUV : TEXCOORD3; half4 color : COLOR; };

			Varyings vert(Attributes v)
			{
				Varyings o;
				VertexPositionInputs p = GetVertexPositionInputs(v.positionOS.xyz);
				o.positionCS = p.positionCS;
				o.positionWS = p.positionWS;
				o.normalWS = TransformObjectToWorldNormal(v.normalOS);
				o.flowUV = (p.positionWS.xzxz + _Pan1xy2zw * _TimeParameters.x) * _Scale1xy2zw;
				// native computes the side-on v in the fragment stage; identical result
				o.sideUV = float2(v.uv.x, v.uv.y * _ScaleSideOn + _TimeParameters.x * _PanSideOn);
				o.color = v.color;
				return o;
			}

			half4 frag(Varyings i) : SV_Target
			{
				WaterClip(i.positionWS);

				float3 n0 = normalize(i.normalWS);
				float2 side = WaterTex(i.sideUV).xy - 0.5;
				half4 s2 = WaterTex(i.flowUV.zw);
				float2 d2 = s2.xy - 0.5;
				half4 s1 = WaterTex(d2 * _SubDistort + i.flowUV.xy);
				float2 top = float2(d2.x - (s1.x - 0.5), d2.y + (s1.y - 0.5));
				float2 flow = lerp(side, top, saturate(n0.y * 4 - 2));
				float3 n = normalize(n0 + float3(flow.x, 0, flow.y) * _NormalWeight);

				float h = (s2.z + s1.z) * 0.125 + s2.z * s1.z;
				h = h * h * _HeightWeight;
				float sunFacing = saturate(dot(WaterSunXZ(), n.xz));
				float3 baseCol = sunFacing * h * _TransColor.rgb + _AlbedoColor.rgb;

				float3 V = GetWorldSpaceNormalizeViewDir(i.positionWS);
				float f = saturate(0.5 - 0.5 * dot(V, n));
				float3 albedo = baseCol * (f * f * 0.96 + 0.04);
				#if defined(_USEVERTEXCOLORS)
					albedo *= i.color.rgb;
				#endif

				// GBuffer: albedo target clamps; overbright part goes to emission; SH term used the unclamped albedo
				half3 albedoG = saturate(albedo);
				half3 emission = max(albedo - 1, 0) + SampleSH(n) * (albedo - albedoG) * (0.96 - 0.96 * _Metal);
				return half4(GGTNativeLit(albedoG, n, i.positionWS, _Metal, _Smoothness, 1, emission), 1);
			}
			ENDHLSL
		}

		Pass {
			Name "ShadowCaster"
			Tags { "LightMode"="ShadowCaster" }
			ZWrite On
			ZTest LEqual
			ColorMask 0
			Cull [_Cull]
			HLSLPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			#pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
			#pragma shader_feature_local_fragment _ALPHATEST_ON
			#pragma shader_feature_local_fragment _OCEANCLIP
			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
			float3 _LightDirection;
			float3 _LightPosition;
			struct V { float4 pos : SV_POSITION; float3 positionWS : TEXCOORD0; };
			V vert(float4 positionOS : POSITION, float3 normalOS : NORMAL)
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
				o.positionWS = positionWS;
				return o;
			}
			half4 frag(V i) : SV_Target { WaterClip(i.positionWS); return 0; }
			ENDHLSL
		}

		Pass {
			Name "DepthOnly"
			Tags { "LightMode"="DepthOnly" }
			ZWrite On
			ColorMask R
			Cull [_Cull]
			HLSLPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			#pragma shader_feature_local_fragment _ALPHATEST_ON
			#pragma shader_feature_local_fragment _OCEANCLIP
			struct V { float4 pos : SV_POSITION; float3 positionWS : TEXCOORD0; };
			V vert(float4 positionOS : POSITION) { V o; o.positionWS = TransformObjectToWorld(positionOS.xyz); o.pos = TransformWorldToHClip(o.positionWS); return o; }
			half frag(V i) : SV_Target { WaterClip(i.positionWS); return 0; }
			ENDHLSL
		}

		Pass {
			Name "DepthNormals"
			Tags { "LightMode"="DepthNormals" }
			ZWrite On
			Cull [_Cull]
			HLSLPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			#pragma shader_feature_local_fragment _ALPHATEST_ON
			#pragma shader_feature_local_fragment _OCEANCLIP
			struct V { float4 pos : SV_POSITION; float3 n : TEXCOORD0; float3 positionWS : TEXCOORD1; };
			V vert(float4 positionOS : POSITION, float3 normalOS : NORMAL) { V o; o.positionWS = TransformObjectToWorld(positionOS.xyz); o.pos = TransformWorldToHClip(o.positionWS); o.n = TransformObjectToWorldNormal(normalOS); return o; }
			half4 frag(V i) : SV_Target { WaterClip(i.positionWS); return half4(normalize(i.n), 0); }
			ENDHLSL
		}
	}
}
