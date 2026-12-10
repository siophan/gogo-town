// DWC/FX/Transparent clip: translated from the shipped D3D11 bytecode of its single (unnamed) pass
// (Recovery/tools/shaders/shader_dump.py; all 160 keyword variants ship, every feature is one #if block below).
// Render state (native): Blend SrcAlpha OneMinusSrcAlpha, ZWrite Off, ZTest LEqual, Cull [_Cull], Queue Transparent.
// Vertex inputs: POSITION, NORMAL, COLOR, TEXCOORD0.xy only (no particle custom vertex streams).
//   t        = _ScrollPhaseOffset + _Time.y
//   uv4      = uv0.xyxy * _MainTex_ST.xyxy + _MainTex_ST.zwzw  [+ _ScrollParams * t  (_SCROLLPARAMS_ON)]
//   dispUV   = uv4.zw * _DisplaceTex_ST.xy + _DisplaceTex_ST.zw [+ _ScrollParams.zw * t]   (scroll is applied twice, native)
//              NORMALSWORLDSPACE: posWS.xz * _DisplaceTex_ST.xy + uv4.zw * _DisplaceTex_ST.zw [+ _ScrollParams.zw * t]
//   mask     = 1 - min(|_DisplaceParam.w - posOS.y|, 1)
//   NORMALS / NORMALSWORLDSPACE: posOS += normalOS * disp.r * _DisplaceParam.x * mask       (vertex, tex lod 0)
//   OBJECTSPACE:                 posOS += (disp.rgb * 2 - 1) * _DisplaceParam.xyz * mask
//   UVWARP:                      uv = uv4.xy + (_DisplaceTex(dispUV).rg - 0.5) * _DisplaceParam.xy   (fragment)
//   C.rgb    = _ColMul.rgb [* vc.rgb (_VERTEXCOLOUR_ON)] [* (_SunColor + _SkyColor) (_FAKE_LIT_ON)]
//   C.a      = 1 - _ColMul.a [* vc.a]
//   a        = tex.a [* saturate((sceneEyeDepth - eyeDepth) * _InvFade)            (_DEPTHALPHAFADE_ON)]
//                    [* pow(saturate((NdV - _EdgeFadeParams.x) * _EdgeFadeParams.y), _EdgeFadeParams.z)  (_FAKE_EDGE_FADE_ON)]
//              NdV = saturate(dot(normalize(objectSpaceCameraPos - posOS), normalize(normalOS)))
//   alpha    = saturate(saturate((a * _AlphaMul - (C.a - _AlphaOffset)) / _ClipDist) * _PostAlphaMul)
//   rgb      = lerp(unity_FogColor.rgb, tex.rgb * C.rgb, fog),  fog = saturate(|posWS.xz - camPos.xz| * _FogRanges.x + _FogRanges.y)
// "Fake lit" reads no light direction or normal: it is only the time-of-day colour sum (_SunColor + _SkyColor).
// Globals _SunColor/_SkyColor/_FogRanges are set by SharedRenderParamsSO.BindGlobals (Assets/Recovery/States/P5LightC.cs,
// RestoredLighting.cs).
// Original dummy backup: Recovery/backups/shader_standins/clip/Particle_ClipTransparent.dummy.shader
Shader "DWC/FX/Transparent clip" {
	Properties {
		[Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 0
		_MainTex ("Particle Texture", 2D) = "white" {}
		_InvFade ("Depth alpha fade", Float) = 0.25
		_ClipDist ("Clip distance", Range(0.001, 16)) = 0.001
		_AlphaMul ("AlphaMul", Float) = 1
		_AlphaOffset ("AlphaOffset", Float) = 0
		[HDR] _ColMul ("Colour tint", Vector) = (1,1,1,1)
		_ScrollParams ("ScrollParams", Vector) = (0.5,0.5,0.5,0.5)
		[PerRendererData] _ScrollPhaseOffset ("ScrollPhaseOffset", Float) = 0
		[PerRendererData] _PostAlphaMul ("PostAlphaMul", Float) = 1
		[Toggle(_DEPTHALPHAFADE_ON)] _DepthAlphaFadeOn ("Depth Alpha fading Toggle", Float) = 0
		[Toggle(_VERTEXCOLOUR_ON)] _VertexColourOn ("VertexColour Toggle", Float) = 0
		[Toggle(_SCROLLPARAMS_ON)] _ScrollParamsOn ("ScrollParams Toggle", Float) = 0
		[Toggle(_FAKE_LIT_ON)] _FakeLitOn ("FakeLit Toggle", Float) = 0
		[Toggle(_FAKE_EDGE_FADE_ON)] _EdgeFadeOn ("Edge Fade Toggle", Float) = 0
		_EdgeFadeParams ("Edge fade Params, dot xy, mul z, sub w", Vector) = (1,1,1,0)
		[KeywordEnum(None, Normals, ObjectSpace, UVWarp, NormalsWorldSpace)] _DisplacementMode ("Displacement mode", Float) = 0
		_DisplaceTex ("Displacement Texture", 2D) = "white" {}
		_DisplaceParam ("Displacement Params", Vector) = (1,1,1,0)
	}
	SubShader {
		Tags { "RenderType"="Transparent" "Queue"="Transparent" "IgnoreProjector"="True" "RenderPipeline"="UniversalPipeline" }

		Pass {
			Name "TransparentClip"
			Tags { "LightMode"="UniversalForward" }
			Blend SrcAlpha OneMinusSrcAlpha
			ZWrite Off
			ZTest LEqual
			Cull [_Cull]

			HLSLPROGRAM
			#pragma target 3.5
			#pragma vertex vert
			#pragma fragment frag
			#pragma shader_feature_local _DEPTHALPHAFADE_ON
			#pragma shader_feature_local _VERTEXCOLOUR_ON
			#pragma shader_feature_local _SCROLLPARAMS_ON
			#pragma shader_feature_local _FAKE_LIT_ON
			#pragma shader_feature_local _FAKE_EDGE_FADE_ON
			#pragma shader_feature_local _DISPLACEMENTMODE_NONE _DISPLACEMENTMODE_NORMALS _DISPLACEMENTMODE_OBJECTSPACE _DISPLACEMENTMODE_UVWARP _DISPLACEMENTMODE_NORMALSWORLDSPACE

			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

			TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
			TEXTURE2D(_DisplaceTex); SAMPLER(sampler_DisplaceTex);

			CBUFFER_START(UnityPerMaterial)
				float4 _MainTex_ST;
				float4 _DisplaceTex_ST;
				float4 _DisplaceParam;
				float4 _ColMul;
				float4 _ScrollParams;
				float4 _EdgeFadeParams;
				float _InvFade;
				float _ClipDist;
				float _AlphaMul;
				float _PostAlphaMul;
				float _AlphaOffset;
				float _ScrollPhaseOffset;
			CBUFFER_END

			// game globals (SharedRenderParamsSO.BindGlobals, set per camera)
			float4 _SunColor;
			float4 _SkyColor;
			float4 _FogRanges;	// x = -1 / (fogEnd - fogStart), y = fogEnd / (fogEnd - fogStart)

			#if defined(_DISPLACEMENTMODE_NORMALS) || defined(_DISPLACEMENTMODE_OBJECTSPACE) || defined(_DISPLACEMENTMODE_NORMALSWORLDSPACE)
				#define CLIP_VERTEX_DISPLACE 1
			#endif

			struct Attributes {
				float4 positionOS : POSITION;
				float3 normalOS : NORMAL;
				float4 color : COLOR;
				float2 uv : TEXCOORD0;
			};

			struct Varyings {
				float4 positionCS : SV_POSITION;
				float4 uv : TEXCOORD0;		// xy main uv, zw displacement uv (UVWARP)
				float4 color : TEXCOORD1;	// rgb tint, a = 1 - _ColMul.a * vc.a (HDR, kept float)
				float3 misc : TEXCOORD2;	// x fog factor, y NdV (edge fade), z eye depth (depth fade)
			};

			Varyings vert(Attributes v)
			{
				Varyings o = (Varyings)0;
				float3 posOS = v.positionOS.xyz;

				float t = _ScrollPhaseOffset + _Time.y;
				float4 uv = v.uv.xyxy * _MainTex_ST.xyxy + _MainTex_ST.zwzw;
				float2 dispScroll = float2(0, 0);
			#if defined(_SCROLLPARAMS_ON)
				uv += _ScrollParams * t;
				dispScroll = _ScrollParams.zw * t;
			#endif

			#if defined(CLIP_VERTEX_DISPLACE)
				#if defined(_DISPLACEMENTMODE_NORMALSWORLDSPACE)
					float2 dispUV = TransformObjectToWorld(posOS).xz * _DisplaceTex_ST.xy + uv.zw * _DisplaceTex_ST.zw + dispScroll;
				#else
					float2 dispUV = uv.zw * _DisplaceTex_ST.xy + _DisplaceTex_ST.zw + dispScroll;
				#endif
				float4 disp = SAMPLE_TEXTURE2D_LOD(_DisplaceTex, sampler_DisplaceTex, dispUV, 0);
				float mask = 1 - min(abs(_DisplaceParam.w - posOS.y), 1);
				#if defined(_DISPLACEMENTMODE_OBJECTSPACE)
					posOS += (disp.xyz * 2 - 1) * _DisplaceParam.xyz * mask;
				#else
					posOS += v.normalOS * (disp.x * _DisplaceParam.x * mask);
				#endif
			#endif

			#if defined(_DISPLACEMENTMODE_UVWARP)
				uv.zw = uv.zw * _DisplaceTex_ST.xy + _DisplaceTex_ST.zw + dispScroll;
			#endif
				o.uv = uv;

				float3 posWS = TransformObjectToWorld(posOS);
				o.positionCS = TransformWorldToHClip(posWS);

				// custom horizontal-distance fog (always on natively); 1 = no fog
				float fog = saturate(length(posWS.xz - _WorldSpaceCameraPos.xz) * _FogRanges.x + _FogRanges.y);
				o.misc.x = any(_FogRanges.xy != 0) ? fog : 1;	// approx: _FogRanges never bound -> no fog instead of full fog colour

			#if defined(_FAKE_EDGE_FADE_ON)
				float3 camOS = TransformWorldToObject(_WorldSpaceCameraPos);
				o.misc.y = saturate(dot(normalize(camOS - posOS), normalize(v.normalOS)));
			#endif
			#if defined(_DEPTHALPHAFADE_ON)
				o.misc.z = -TransformWorldToView(posWS).z;
			#endif

				float4 c = _ColMul;
			#if defined(_VERTEXCOLOUR_ON)
				c *= v.color;
			#endif
			#if defined(_FAKE_LIT_ON)
				float3 amb = _SunColor.rgb + _SkyColor.rgb;
				c.rgb *= (dot(amb, float3(1, 1, 1)) > 0) ? amb : float3(1, 1, 1);	// approx: globals never bound (black) -> unlit
			#endif
				o.color = float4(c.rgb, 1 - c.a);
				return o;
			}

			float4 frag(Varyings i) : SV_Target
			{
				float2 uv = i.uv.xy;
			#if defined(_DISPLACEMENTMODE_UVWARP)
				float2 warp = SAMPLE_TEXTURE2D(_DisplaceTex, sampler_DisplaceTex, i.uv.zw).xy - 0.5;
				uv += warp * _DisplaceParam.xy;
			#endif
				float4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv);

				float a = tex.a;
			#if defined(_DEPTHALPHAFADE_ON)
				float2 screenUV = GetNormalizedScreenSpaceUV(i.positionCS);
				float sceneEye = LinearEyeDepth(SampleSceneDepth(screenUV), _ZBufferParams);
				a *= saturate((sceneEye - i.misc.z) * _InvFade);
			#endif
			#if defined(_FAKE_EDGE_FADE_ON)
				a *= pow(saturate((i.misc.y - _EdgeFadeParams.x) * _EdgeFadeParams.y), _EdgeFadeParams.z);
			#endif

				float alpha = saturate(saturate((a * _AlphaMul - (i.color.a - _AlphaOffset)) / _ClipDist) * _PostAlphaMul);
				float3 rgb = lerp(unity_FogColor.rgb, tex.rgb * i.color.rgb, i.misc.x);
				return float4(rgb, alpha);
			}
			ENDHLSL
		}
	}
}
