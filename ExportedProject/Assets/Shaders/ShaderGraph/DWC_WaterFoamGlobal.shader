// Stand-in for the game's Shader Graph "DWC_WaterFoamGlobal" (the export only had a white dummy; the dummy is backed up
// in Recovery/backups/shader_standins/water/DWC_WaterFoamGlobal.dummy.shader). Surface rules are translated from the
// shipped D3D11 bytecode of the "Universal 2D", "GBuffer" and "DepthOnly" passes (Recovery/tools/shaders/shader_dump.py,
// dumps in ~/Applications/rea-work/par2/shaders_water); lighting is the forward translation of the game's deferred
// lighting (GGT_StandInLighting.hlsl). Used by Material_WaterGlobalFoam (shore/ring foam meshes), WaterFountainFoam,
// LavaGlobalFoam.
//
// Native foam is alpha-tested opaque (RenderType Opaque, Queue AlphaTest, GBuffer pass, Cull Off, ZWrite on); it has
// no shader keywords in the shipped build and no ShadowCaster pass.
//   vertex:  wobble = (0.05 * |sin(x * k)| + 0.04 * |sin(z * k)|) * _SideOnSpatialVariations.y,  k = .x,  (x, z) world
//            foamUV = (uv.x, uv.y * _ScaleSideOn + _Time * _PanSideOn + wobble)
//   s      = _WaterMap(frac(foamUV))       (rg = normal offset, b = foam density)
//   alpha  = sat(vertexColour.r * 1024 - (1 - s.b)^2 * 1023.8), discard when alpha < 0.5
//            (i.e. foam is kept where vertexColour.r >= (1 - s.b)^2: vertex red is the foam reach)
//   N      = normalize(n + (s.r - 0.5, 0, s.g - 0.5) * _NormalWeight)
//   albedo = sat(dot(normalize(-_SunDir.xz), N.xz)) * s.b * _TransColor + _AlbedoColor      (no fresnel term)
//   GBuffer: albedo (8-bit, clamped), emission = max(albedo - 1, 0), metal/smoothness = _Metal/_Smoothness, normal = N.
//   The clip threshold is the literal 0.5 (_AlphaClipping is not read); _Pan1xy2zw/_Scale1xy2zw/_HeightWeight/
//   _SubDistort are bound but unused by the shipped fragment code; _USEVERTEXCOLORS/_SUPPORTSWATERFALL have no variants.
// Globals: _SunDir (SharedRenderParamsSO.BindGlobals, restored in Assets/Recovery/States/RestoredLighting.cs);
//          _TimeParameters, _WorldSpaceCameraPos, unity_OrthoParams, unity_MatrixV, _GlobalMipBias are URP built-ins.
// approx: if _SunDir is still zero (edit mode, before the time-of-day code ran) the URP main light direction is used.
// approx: the deferred lighting is GGTNativeLit (point/spot lights and SSAO are not added, see GGT_StandInLighting.hlsl).
// approx: DepthNormals writes the geometric normal.
Shader "Shader Graphs/DWC_WaterFoamGlobal" {
	Properties {
		_Pan1xy2zw ("_Pan1xy2zw", Vector) = (0.1,0.15,0.15,0.1)
		_Scale1xy2zw ("_Scale1xy2zw", Vector) = (0.1,0.15,0.15,0.1)
		[NoScaleOffset] _WaterMap ("_WaterMap", 2D) = "white" {}
		_PanSideOn ("_PanSideOn", Float) = 0.5
		_ScaleSideOn ("_ScaleSideOn", Float) = 0.125
		[Toggle(_USEVERTEXCOLORS)] _USEVERTEXCOLORS ("_UseVertexColors", Float) = 0
		[Toggle(_SUPPORTSWATERFALL)] _SUPPORTSWATERFALL ("_SupportsWaterfall", Float) = 0
		_SideOnSpatialVariations ("_SideOnSpatialVariations", Vector) = (1.570796,-4,0,0)
		[HDR] _AlbedoColor ("_AlbedoColor", Vector) = (0.4764151,0.8057319,1,1)
		[HDR] _TransColor ("_TransColor", Vector) = (0.2216981,1,0.6094397,1)
		_Metal ("_Metal", Range(0, 1)) = 0
		_NormalWeight ("_NormalWeight", Float) = 1
		_HeightWeight ("_HeightWeight", Float) = 1
		_SubDistort ("_SubDistort", Float) = 0.05
		_Smoothness ("_Smoothness", Range(0, 1)) = 0.333
		_AlphaClipping ("_AlphaClipping", Range(0, 1)) = 0.5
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
			float4 _Pan1xy2zw, _Scale1xy2zw, _SideOnSpatialVariations, _AlbedoColor, _TransColor;
			float _PanSideOn, _ScaleSideOn, _Metal, _NormalWeight, _HeightWeight, _SubDistort, _Smoothness, _AlphaClipping;
		CBUFFER_END

		// set by SharedRenderParamsSO.BindGlobals (time-of-day sun direction, pointing from the sun)
		float3 _SunDir;

		// native vertex stage: side-on v with time pan and a world-position wobble
		float2 FoamUV(float3 positionWS, float2 uv)
		{
			float2 s = abs(sin(positionWS.xz * _SideOnSpatialVariations.x));
			float wobble = dot(s, float2(0.05, 0.04)) * _SideOnSpatialVariations.y;
			return float2(uv.x, uv.y * _ScaleSideOn + _TimeParameters.x * _PanSideOn + wobble);
		}

		// native: sample_b(frac(uv)) with the URP global mip bias (SAMPLE_TEXTURE2D adds it)
		half4 FoamTex(float2 uv)
		{
			return SAMPLE_TEXTURE2D(_WaterMap, sampler_WaterMap, frac(uv));
		}

		// native: discard when sat(vc.r * 1024 - (1 - b)^2 * 1023.8) - 0.5 < 0
		void FoamClip(half density, half vcR)
		{
			float k = 1 - density;
			clip(saturate(vcR * 1024 - k * k * 1023.8) - 0.5);
		}

		// normalize(-_SunDir.xz)
		float2 WaterSunXZ()
		{
			float3 d = _SunDir;
			// approx: _SunDir unset (zero) -> URP main light (direction towards the light, hence the sign flip)
			if (dot(d, d) < 1e-8) d = -_MainLightPosition.xyz;
			return -d.xz * rsqrt(max(dot(d.xz, d.xz), 1e-8));
		}
		ENDHLSL

		Pass {
			Name "ForwardLit"
			Tags { "LightMode"="UniversalForwardOnly" }
			Cull Off
			ZWrite On
			HLSLPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			#pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
			#pragma multi_compile_fragment _ _SHADOWS_SOFT
			#include "../GGT_StandInLighting.hlsl"

			struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; half4 color : COLOR; };
			struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; float2 foamUV : TEXCOORD2; half4 color : COLOR; };

			Varyings vert(Attributes v)
			{
				Varyings o;
				VertexPositionInputs p = GetVertexPositionInputs(v.positionOS.xyz);
				o.positionCS = p.positionCS;
				o.positionWS = p.positionWS;
				o.normalWS = TransformObjectToWorldNormal(v.normalOS);
				o.foamUV = FoamUV(p.positionWS, v.uv);
				o.color = v.color;
				return o;
			}

			half4 frag(Varyings i) : SV_Target
			{
				half4 s = FoamTex(i.foamUV);
				FoamClip(s.z, i.color.r);

				// native: the normal is not flipped on back faces (Cull Off, no VFACE)
				float3 n0 = normalize(i.normalWS);
				float3 n = normalize(n0 + float3(s.x - 0.5, 0, s.y - 0.5) * _NormalWeight);
				float sunFacing = saturate(dot(WaterSunXZ(), n.xz));
				float3 albedo = sunFacing * s.z * _TransColor.rgb + _AlbedoColor.rgb;

				// GBuffer: albedo target clamps; overbright part goes to emission; SH term used the unclamped albedo
				half3 albedoG = saturate(albedo);
				half3 emission = max(albedo - 1, 0) + SampleSH(n) * (albedo - albedoG) * (0.96 - 0.96 * _Metal);
				return half4(GGTNativeLit(albedoG, n, i.positionWS, _Metal, _Smoothness, 1, emission), 1);
			}
			ENDHLSL
		}

		Pass {
			Name "DepthOnly"
			Tags { "LightMode"="DepthOnly" }
			ZWrite On
			ColorMask R
			Cull Off
			HLSLPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			struct V { float4 pos : SV_POSITION; float2 foamUV : TEXCOORD0; half4 color : COLOR; };
			V vert(float4 positionOS : POSITION, float2 uv : TEXCOORD0, half4 color : COLOR)
			{
				V o;
				float3 positionWS = TransformObjectToWorld(positionOS.xyz);
				o.pos = TransformWorldToHClip(positionWS);
				o.foamUV = FoamUV(positionWS, uv);
				o.color = color;
				return o;
			}
			half frag(V i) : SV_Target { FoamClip(FoamTex(i.foamUV).z, i.color.r); return 0; }
			ENDHLSL
		}

		Pass {
			Name "DepthNormals"
			Tags { "LightMode"="DepthNormals" }
			ZWrite On
			Cull Off
			HLSLPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			struct V { float4 pos : SV_POSITION; float3 n : TEXCOORD0; float2 foamUV : TEXCOORD1; half4 color : COLOR; };
			V vert(float4 positionOS : POSITION, float3 normalOS : NORMAL, float2 uv : TEXCOORD0, half4 color : COLOR)
			{
				V o;
				float3 positionWS = TransformObjectToWorld(positionOS.xyz);
				o.pos = TransformWorldToHClip(positionWS);
				o.n = TransformObjectToWorldNormal(normalOS);
				o.foamUV = FoamUV(positionWS, uv);
				o.color = color;
				return o;
			}
			half4 frag(V i) : SV_Target { FoamClip(FoamTex(i.foamUV).z, i.color.r); return half4(normalize(i.n), 0); }
			ENDHLSL
		}
	}
}
