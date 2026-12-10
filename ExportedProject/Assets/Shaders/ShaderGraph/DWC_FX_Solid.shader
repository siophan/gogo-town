// DWC_FX_Solid: translated from the shipped D3D11 bytecode of the GBuffer pass (Recovery/tools/shaders/shader_dump.py);
// lighting is the forward translation in GGT_StandInLighting.hlsl (same as GGT/VertexColorLit).
// Used by the opaque, lit particle materials (Smoke_Puff foot puffs, WoodShard, RockShard, WaterDrops, ...).
//   albedo   = [_AlbedoMap.rgb] x [particle vertex colour.rgb]       (_AlbedoColor is not read natively)
//   clip     = _AlbedoMap.a - (1 - saturate(vc.a)) [_USEDECAYALPHA] - _AlphaClipping   (particles fade by dissolving)
//   normal   = _NormalMap (AG/RG packed) in the particle mesh tangent frame
//   metal / smoothness = _Metal / _Smoothness
// Only the full-keyword and no-normal-map variants ship natively; the other branches follow the same rules.
// Original dummy backup: Recovery/backups/shader_standins/fx_solid/DWC_FX_Solid.dummy.shader
Shader "Shader Graphs/DWC_FX_Solid" {
	Properties {
		[Toggle(_USEDECAYALPHA)] _USEDECAYALPHA ("UseDecayAlpha", Float) = 0
		[Toggle(_USEALBEDOMAP)] _USEALBEDOMAP ("UseAlbedoMap", Float) = 0
		[NoScaleOffset] _AlbedoMap ("_AlbedoMap", 2D) = "white" {}
		[Toggle(_USEVERTEXCOLOR)] _USEVERTEXCOLOR ("UseVertexColor", Float) = 1
		_AlbedoColor ("_AlbedoColor", Vector) = (1,1,1,1)
		[Toggle(_USENORMALMAP)] _USENORMALMAP ("UseNormalMap", Float) = 0
		[NoScaleOffset] [Normal] _NormalMap ("_NormalMap", 2D) = "bump" {}
		[Toggle(_USEPBRPARAMS)] _USEPBRPARAMS ("UsePBRParams", Float) = 0
		[NoScaleOffset] _PBRParamsMap ("_PBRParamsMap", 2D) = "white" {}
		_Metal ("_Metal", Range(0, 1)) = 0
		_Smoothness ("_Smoothness", Range(0, 1)) = 0.333
		_AlphaClipping ("_AlphaClipping", Range(0, 1)) = 0.5
		[HideInInspector] _WorkflowMode ("_WorkflowMode", Float) = 1
		[HideInInspector] _CastShadows ("_CastShadows", Float) = 1
		[HideInInspector] _ReceiveShadows ("_ReceiveShadows", Float) = 1
		[HideInInspector] _Surface ("_Surface", Float) = 0
		[HideInInspector] _Blend ("_Blend", Float) = 0
		[HideInInspector] _AlphaClip ("_AlphaClip", Float) = 1
		[HideInInspector] _BlendModePreserveSpecular ("_BlendModePreserveSpecular", Float) = 1
		[HideInInspector] _SrcBlend ("_SrcBlend", Float) = 1
		[HideInInspector] _DstBlend ("_DstBlend", Float) = 0
		[HideInInspector] _SrcBlendAlpha ("_SrcBlendAlpha", Float) = 1
		[HideInInspector] _DstBlendAlpha ("_DstBlendAlpha", Float) = 0
		[ToggleUI] [HideInInspector] _ZWrite ("_ZWrite", Float) = 1
		[HideInInspector] _ZWriteControl ("_ZWriteControl", Float) = 0
		[HideInInspector] _ZTest ("_ZTest", Float) = 4
		[HideInInspector] _Cull ("_Cull", Float) = 0
		[HideInInspector] _AlphaToMask ("_AlphaToMask", Float) = 1
		[HideInInspector] _QueueOffset ("_QueueOffset", Float) = 0
		[HideInInspector] _QueueControl ("_QueueControl", Float) = -1
	}
	SubShader {
		Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="AlphaTest" }

		HLSLINCLUDE
		#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

		TEXTURE2D(_AlbedoMap); SAMPLER(sampler_AlbedoMap);
		TEXTURE2D(_NormalMap); SAMPLER(sampler_NormalMap);
		TEXTURE2D(_PBRParamsMap); SAMPLER(sampler_PBRParamsMap);
		CBUFFER_START(UnityPerMaterial)
			float4 _AlbedoColor;
			float _Metal, _Smoothness, _AlphaClipping;
		CBUFFER_END

		// native: discard when albedo.a - (1 - sat(vc.a)) - _AlphaClipping < 0
		void FXSolidClip(float2 uv, half4 vc)
		{
		#if defined(_ALPHATEST_ON)
			half a = 1;
			#if defined(_USEALBEDOMAP)
				a = SAMPLE_TEXTURE2D(_AlbedoMap, sampler_AlbedoMap, uv).a;
			#endif
			#if defined(_USEDECAYALPHA)
				a -= 1 - saturate(vc.a);
			#endif
			clip(a - _AlphaClipping);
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
			#pragma shader_feature_local_fragment _USEALBEDOMAP
			#pragma shader_feature_local_fragment _USEVERTEXCOLOR
			#pragma shader_feature_local_fragment _USEDECAYALPHA
			#pragma shader_feature_local _USENORMALMAP
			#pragma shader_feature_local_fragment _USEPBRPARAMS
			#include "../GGT_StandInLighting.hlsl"

			struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 tangentOS : TANGENT; float2 uv : TEXCOORD0; half4 color : COLOR; };
			struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; float4 tangentWS : TEXCOORD2; float2 uv : TEXCOORD3; half4 color : COLOR; };

			Varyings vert(Attributes v)
			{
				Varyings o;
				VertexPositionInputs p = GetVertexPositionInputs(v.positionOS.xyz);
				o.positionCS = p.positionCS;
				o.positionWS = p.positionWS;
				o.normalWS = TransformObjectToWorldNormal(v.normalOS);
				o.tangentWS = float4(TransformObjectToWorldDir(v.tangentOS.xyz), v.tangentOS.w);
				o.uv = v.uv;
				o.color = v.color;
				return o;
			}

			half4 frag(Varyings i) : SV_Target
			{
				FXSolidClip(i.uv, i.color);
				half3 albedo = 1;
				#if defined(_USEALBEDOMAP)
					albedo = SAMPLE_TEXTURE2D(_AlbedoMap, sampler_AlbedoMap, i.uv).rgb;
				#endif
				#if defined(_USEVERTEXCOLOR)
					albedo *= i.color.rgb;
				#endif

				float3 n = i.normalWS;
				#if defined(_USENORMALMAP)
					half4 nm = SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, i.uv);
					half2 xy = half2(nm.r * nm.a, nm.g) * 2 - 1;
					half z = max(sqrt(1 - min(dot(xy, xy), 1)), 1e-16);
					float sgn = (i.tangentWS.w > 0 ? 1 : -1) * (unity_WorldTransformParams.w >= 0 ? 1 : -1);
					float3 b = sgn * cross(i.normalWS, i.tangentWS.xyz);
					n = xy.x * i.tangentWS.xyz + xy.y * b + z * i.normalWS;
				#endif
				n = normalize(n);

				half metal = _Metal, smoothness = _Smoothness;
				#if defined(_USEPBRPARAMS)
					half2 pbr = SAMPLE_TEXTURE2D(_PBRParamsMap, sampler_PBRParamsMap, i.uv).xy;
					smoothness = pbr.x;
					metal = pbr.y;
				#endif
				return half4(GGTNativeLit(albedo, n, i.positionWS, metal, smoothness, 1, 0), 1);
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
			#pragma shader_feature_local_fragment _USEALBEDOMAP
			#pragma shader_feature_local_fragment _USEDECAYALPHA
			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
			float3 _LightDirection;
			float3 _LightPosition;
			struct V { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; };
			V vert(float4 positionOS : POSITION, float3 normalOS : NORMAL, float2 uv : TEXCOORD0, half4 color : COLOR)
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
				o.color = color;
				return o;
			}
			half4 frag(V i) : SV_Target { FXSolidClip(i.uv, i.color); return 0; }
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
			#pragma shader_feature_local_fragment _USEALBEDOMAP
			#pragma shader_feature_local_fragment _USEDECAYALPHA
			struct V { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; };
			V vert(float4 positionOS : POSITION, float2 uv : TEXCOORD0, half4 color : COLOR) { V o; o.pos = TransformObjectToHClip(positionOS.xyz); o.uv = uv; o.color = color; return o; }
			half frag(V i) : SV_Target { FXSolidClip(i.uv, i.color); return 0; }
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
			#pragma shader_feature_local_fragment _USEALBEDOMAP
			#pragma shader_feature_local_fragment _USEDECAYALPHA
			struct V { float4 pos : SV_POSITION; float3 n : TEXCOORD0; float2 uv : TEXCOORD1; half4 color : COLOR; };
			V vert(float4 positionOS : POSITION, float3 normalOS : NORMAL, float2 uv : TEXCOORD0, half4 color : COLOR) { V o; o.pos = TransformObjectToHClip(positionOS.xyz); o.n = TransformObjectToWorldNormal(normalOS); o.uv = uv; o.color = color; return o; }
			half4 frag(V i) : SV_Target { FXSolidClip(i.uv, i.color); return half4(normalize(i.n), 0); }
			ENDHLSL
		}
	}
}
