// DWC_FX_Transparent: translated from the shipped D3D11 bytecode of the 'Universal Forward' pass (Shader Graph Unlit
// target, transparent; Recovery/tools/shaders/shader_dump.py). The transparent sibling of DWC_FX_Solid, used by emote,
// motion-line, trail and skid-mark particles (EmoteFX_*, MotionLine*, SkidMark_RainbowMAT, StarTrail, Spark_MAT, ...).
//   base  = [_USEVERTEXCOLOR] ? particle vertex colour : _AlbedoColor        (rgba)
//   tex   = _AlbedoMap(uv * _AlbedoMap_ST.xy + _AlbedoMap_ST.zw)             (sampled whenever albedo map or decay is on)
//   rgb   = base.rgb [* tex.rgb  _USEALBEDOMAP]
//   alpha = [_USEDECAYALPHA] saturate(tex.a - (1 - saturate(decay)))         (particles fade by eroding the texture alpha)
//             decay = base.a  [_USEDEPTHALPHA: saturate(saturate((sceneEyeDepth - clipW) * _DepthAlpha) * base.a)]
//           otherwise base.a [* tex.a  _USEALBEDOMAP]
//   out   = (rgb, alpha) * _Color; rgb *= saturate(dot(-_SunDir, n)) * _SunColor.rgb + _enviroReflection(sphereUV(n), mip 3)
//           [_USEFAKELIGHTING]
//   sceneEyeDepth: LinearEyeDepth(_CameraDepthTexture); orthographic: |view z| of the reconstructed scene point.
// Shipped variants: none, VC, VC+decay, VC+albedo, VC+albedo+decay(+fake lighting(+depth alpha)); the other branches
// follow the same rules. _USELIGHTINGNORMALMAP has no shipped variant (not implemented; _NormalMap unused).
// Particle vertex streams: TEXCOORD0.xy (uv), COLOR, NORMAL (fake lighting); no custom streams.
// Native state: Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha; ZWrite Off; ZTest LEqual; Cull Off;
// queue Transparent; no LightMode tag (SRPDefaultUnlit). FOG_LINEAR and _SCREEN_SPACE_OCCLUSION variants are
// byte-identical to the plain ones natively: no fog, no SSAO.
// Globals: _SunDir / _SunColor (SharedRenderParamsSO, Recovery/States/RestoredLighting.cs, P5LightC.cs);
//          _enviroReflection (ReflectionDraw feature, declared in GGT_StandInLighting.hlsl).
// approx: _USEDEPTHALPHA without _USEDECAYALPHA (not shipped) multiplies the depth fade into alpha.
// approx: the native graph's own sampler for _enviroReflection is replaced by sampler_ggt_linear_clamp.
// approx: the MotionVectors / DepthNormalsOnly / GBuffer passes are not translated (transparent queue: unused in URP).
// Original dummy backup: Recovery/backups/shader_standins/fx_transparent/DWC_FX_Transparent.dummy.shader
Shader "Shader Graphs/DWC_FX_Transparent" {
	Properties {
		[HDR] _Color ("Color", Vector) = (1,1,1,1)
		[Toggle(_USEDECAYALPHA)] _USEDECAYALPHA ("UseDecayAlpha", Float) = 0
		[Toggle(_USEDEPTHALPHA)] _USEDEPTHALPHA ("UseDepthAlpha", Float) = 0
		_DepthAlpha ("_DepthAlpha", Float) = 1
		[Toggle(_USEALBEDOMAP)] _USEALBEDOMAP ("UseAlbedoMap", Float) = 0
		_AlbedoMap ("_AlbedoMap", 2D) = "white" {}
		[Toggle(_USEVERTEXCOLOR)] _USEVERTEXCOLOR ("UseVertexColor", Float) = 1
		_AlbedoColor ("_AlbedoColor", Vector) = (1,1,1,1)
		[Toggle(_USEFAKELIGHTING)] _USEFAKELIGHTING ("UseFakeLighting", Float) = 0
		[Toggle(_USELIGHTINGNORMALMAP)] _USELIGHTINGNORMALMAP ("UseLightingNormalMap", Float) = 0
		[Normal] _NormalMap ("_NormalMap", 2D) = "bump" {}
		[HideInInspector] _QueueOffset ("_QueueOffset", Float) = 0
		[HideInInspector] _QueueControl ("_QueueControl", Float) = -1
		[HideInInspector] [NoScaleOffset] unity_Lightmaps ("unity_Lightmaps", 2DArray) = "" {}
		[HideInInspector] [NoScaleOffset] unity_LightmapsInd ("unity_LightmapsInd", 2DArray) = "" {}
		[HideInInspector] [NoScaleOffset] unity_ShadowMasks ("unity_ShadowMasks", 2DArray) = "" {}
	}
	SubShader {
		Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "DisableBatching"="False" }

		HLSLINCLUDE
		#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

		TEXTURE2D(_AlbedoMap); SAMPLER(sampler_AlbedoMap);
		TEXTURE2D(_NormalMap); SAMPLER(sampler_NormalMap);
		CBUFFER_START(UnityPerMaterial)
			float4 _AlbedoColor;
			float4 _AlbedoMap_ST;
			float4 _Color;
			float4 _NormalMap_ST;
			float _DepthAlpha;
		CBUFFER_END
		ENDHLSL

		Pass {
			Name "Universal Forward"
			Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
			ZWrite Off
			ZTest LEqual
			Cull Off
			HLSLPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			#pragma shader_feature_local_fragment _USEALBEDOMAP
			#pragma shader_feature_local_fragment _USEVERTEXCOLOR
			#pragma shader_feature_local_fragment _USEDECAYALPHA
			#pragma shader_feature_local_fragment _USEDEPTHALPHA
			#pragma shader_feature_local_fragment _USEFAKELIGHTING
			#include "../GGT_StandInLighting.hlsl"
			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

			float3 _SunDir;
			float4 _SunColor;

			struct Attributes {
				float4 positionOS : POSITION;
				float3 normalOS : NORMAL;
				float4 uv0 : TEXCOORD0;
				float4 color : COLOR;
			};
			struct Varyings {
				float4 positionCS : SV_POSITION;
				float2 uv : TEXCOORD0;
				float4 color : TEXCOORD1;
				float3 positionWS : TEXCOORD2;
				float3 normalWS : TEXCOORD3;
			};

			Varyings vert(Attributes v)
			{
				Varyings o;
				float3 positionWS = TransformObjectToWorld(v.positionOS.xyz);
				o.positionCS = TransformWorldToHClip(positionWS);
				o.positionWS = positionWS;
				o.normalWS = TransformObjectToWorldNormal(v.normalOS);
				o.uv = v.uv0.xy;
				o.color = v.color;
				return o;
			}

			// native: Shader Graph Scene Depth (Eye) node
			float FXSceneEyeDepth(float4 positionCS)
			{
				float2 uv = GetNormalizedScreenSpaceUV(positionCS);
				float raw = SampleSceneDepth(uv);
				if (unity_OrthoParams.w == 1)
				{
					float3 p = ComputeWorldSpacePosition(uv, raw, UNITY_MATRIX_I_VP);
					return abs(mul(UNITY_MATRIX_V, float4(p, 1)).z);
				}
				return LinearEyeDepth(raw, _ZBufferParams);
			}

			half4 frag(Varyings i) : SV_Target
			{
				float4 baseCol = _AlbedoColor;
				#if defined(_USEVERTEXCOLOR)
					baseCol = i.color;
				#endif
				float4 c = baseCol;
				#if defined(_USEALBEDOMAP) || defined(_USEDECAYALPHA)
					float4 tex = SAMPLE_TEXTURE2D_BIAS(_AlbedoMap, sampler_AlbedoMap, i.uv * _AlbedoMap_ST.xy + _AlbedoMap_ST.zw, _GlobalMipBias.x);
				#endif
				#if defined(_USEALBEDOMAP)
					c.rgb *= tex.rgb;
				#endif

				#if defined(_USEDEPTHALPHA)
					// native: fragment depth is the clip-space w of the world position (unity_MatrixVP row 4)
					float clipW = mul(UNITY_MATRIX_VP, float4(i.positionWS, 1)).w;
					float depthFade = saturate((FXSceneEyeDepth(i.positionCS) - clipW) * _DepthAlpha);
				#endif

				#if defined(_USEDECAYALPHA)
					float decay = baseCol.a;
					#if defined(_USEDEPTHALPHA)
						decay = depthFade * baseCol.a;
					#endif
					c.a = saturate(tex.a - (1 - saturate(decay)));
				#else
					#if defined(_USEALBEDOMAP)
						c.a *= tex.a;
					#endif
					#if defined(_USEDEPTHALPHA)
						c.a *= depthFade; // approx: no shipped variant
					#endif
				#endif

				c *= _Color;

				#if defined(_USEFAKELIGHTING)
					float3 n = normalize(i.normalWS);
					float3 fakeLight = saturate(dot(-_SunDir, n)) * _SunColor.rgb
						+ SAMPLE_TEXTURE2D_LOD(_enviroReflection, sampler_ggt_linear_clamp, GGTSphereUV(n), 3).rgb;
					c.rgb *= fakeLight;
				#endif
				return half4(c);
			}
			ENDHLSL
		}
	}
}
