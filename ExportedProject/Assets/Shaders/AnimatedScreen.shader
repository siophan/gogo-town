// DWC/FX/Animated Screen: translated from the shipped D3D11 vertex/fragment bytecode of pass "Unlit"
// (variants: none, _VERTEXCOLOUR_ON, _LAYER2_ON+_LAYER3_ON[+_LAYER4_ON][+_ANIMLINEAR_ON]).
// Source: GGT_Data/StreamingAssets/aa/StandaloneWindows64/50e50377c63a17366e76e361da48bbc2.bundle
// (Recovery/tools/shaders/shader_dump.py "DWC/FX/Animated Screen" Unlit; scratch dumps in rea-work/par2/shaders_smallfx/anim).
// Native render state: SubShader LOD 100, Tags Queue=Transparent RenderType=Transparent IgnoreProjector=true,
// pass "Unlit" with no LightMode, Cull Back, ZTest LEqual, ZWrite On, Blend One Zero (opaque output in the
// transparent queue), ColorMask RGBA.
// Per layer n (1..4), all in the vertex shader (Pn = _LayerNParams, An = _LayerNAnimParams, t = _Time.y):
//   anim  = _AnimTex.SampleLevel(float2(frac(An.z * t) + An.x, An.y), 0).xy      (row An.y of the anim strip, U scrolls)
//   anim  = anim * 2 - 1                                                       (unless _ANIMLINEAR_ON: 0..1 kept)
//   uvN   = uv0 * Pn.xy + frac(Pn.zw * t) + anim * An.w
// Fragment:
//   c = L1(uv1); c = lerp(c, L2, L2.a) [_LAYER2_ON]; c = lerp(c, L3, L3.a) [_LAYER3_ON]; c = lerp(c, L4, L4.a) [_LAYER4_ON]
//   out = c * _TintColor (* vertex colour if _VERTEXCOLOUR_ON)                   (lerps are on all four channels)
// Texture _ST (tiling/offset) is not applied natively; the Params vectors do that job.
// _TintColor is declared Color (native property type is an [HDR] Color, so Unity linearises it in Linear colour space;
// the exported dummy declared it Vector).
// Only the layer combinations above ship natively; the other toggle combinations follow the same rules.
// Original dummy backup: Recovery/backups/shader_standins/small_fx/AnimatedScreen.dummy.shader
// approx: pass tagged LightMode UniversalForward (native pass has none = SRPDefaultUnlit; URP draws either).
Shader "DWC/FX/Animated Screen" {
	Properties {
		[HDR] _TintColor ("_TintColor", Color) = (1,1,1,1)
		[Toggle(_VERTEXCOLOUR_ON)] _VertexColour ("Use VertexColour", Float) = 0
		_AnimTex ("Anim Tex", 2D) = "black" {}
		[Toggle(_ANIMLINEAR_ON)] _AnimIsLinear ("Use 0...1 anim space", Float) = 0
		_Layer1Tex ("Layer 1 Tex", 2D) = "white" {}
		_Layer1Params ("L1 Param: xy=TC scale, zw=TC scroll", Vector) = (1,1,0,0)
		_Layer1AnimParams ("L1 Anim: xy=UV pos, z=U speed, w=anim scale", Vector) = (0,0.875,1,1)
		[Toggle(_LAYER2_ON)] _Layer2 ("Use Layer 2", Float) = 0
		_Layer2Tex ("Layer 2 Tex", 2D) = "white" {}
		_Layer2Params ("L2 Param: xy=TC scale, zw=TC scroll", Vector) = (1,1,0,0)
		_Layer2AnimParams ("L2 Anim: xy=UV pos, z=U speed, w=anim scale", Vector) = (0,0.625,1,1)
		[Toggle(_LAYER3_ON)] _Layer3 ("Use Layer 3", Float) = 0
		_Layer3Tex ("Layer 3 Tex", 2D) = "white" {}
		_Layer3Params ("L3 Param: xy=TC scale, zw=TC scroll", Vector) = (1,1,0,0)
		_Layer3AnimParams ("L3 Anim: xy=UV pos, z=U speed, w=anim scale", Vector) = (0,0.375,1,1)
		[Toggle(_LAYER4_ON)] _Layer4 ("Use Layer 4", Float) = 0
		_Layer4Tex ("Layer 4 Tex", 2D) = "white" {}
		_Layer4Params ("L4 Param: xy=TC scale, zw=TC scroll", Vector) = (1,1,0,0)
		_Layer4AnimParams ("L4 Anim: xy=UV pos, z=U speed, w=anim scale", Vector) = (0,0.125,1,1)
	}
	SubShader {
		Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
		LOD 100

		Pass {
			Name "Unlit"
			Tags { "LightMode" = "UniversalForward" }
			Cull Back
			ZTest LEqual
			ZWrite On
			Blend One Zero

			HLSLPROGRAM
			#pragma target 3.5
			#pragma vertex vert
			#pragma fragment frag
			#pragma shader_feature_local_vertex _VERTEXCOLOUR_ON
			#pragma shader_feature_local_vertex _ANIMLINEAR_ON
			#pragma shader_feature_local _LAYER2_ON
			#pragma shader_feature_local _LAYER3_ON
			#pragma shader_feature_local _LAYER4_ON
			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

			TEXTURE2D(_AnimTex);   SAMPLER(sampler_AnimTex);
			TEXTURE2D(_Layer1Tex); SAMPLER(sampler_Layer1Tex);
			TEXTURE2D(_Layer2Tex); SAMPLER(sampler_Layer2Tex);
			TEXTURE2D(_Layer3Tex); SAMPLER(sampler_Layer3Tex);
			TEXTURE2D(_Layer4Tex); SAMPLER(sampler_Layer4Tex);

			// native $Globals: c2 _TintColor, c3/c4 Layer1 Params/AnimParams, c5/c6 Layer2, c7/c8 Layer3, c9/c10 Layer4
			CBUFFER_START(UnityPerMaterial)
			float4 _TintColor;
			float4 _AnimTex_ST;
			float4 _Layer1Tex_ST, _Layer2Tex_ST, _Layer3Tex_ST, _Layer4Tex_ST;
			float4 _Layer1Params, _Layer1AnimParams;
			float4 _Layer2Params, _Layer2AnimParams;
			float4 _Layer3Params, _Layer3AnimParams;
			float4 _Layer4Params, _Layer4AnimParams;
			CBUFFER_END

			struct Attributes {
				float3 positionOS : POSITION;
				float4 color : COLOR;
				float2 uv : TEXCOORD0;
			};

			struct Varyings {
				float4 positionCS : SV_POSITION;
				float4 color : COLOR0;
				float4 uv12 : TEXCOORD1; // xy = layer 1, zw = layer 2
				float4 uv34 : TEXCOORD2; // xy = layer 3, zw = layer 4
			};

			float2 LayerUV(float2 uv, float4 params, float4 animParams)
			{
				float2 animUV = float2(frac(animParams.z * _Time.y) + animParams.x, animParams.y);
				float2 anim = SAMPLE_TEXTURE2D_LOD(_AnimTex, sampler_AnimTex, animUV, 0).xy;
			#if !defined(_ANIMLINEAR_ON)
				anim = anim * 2.0 - 1.0;
			#endif
				return uv * params.xy + frac(params.zw * _Time.y) + anim * animParams.w;
			}

			Varyings vert(Attributes v) {
				Varyings o;
				o.positionCS = TransformObjectToHClip(v.positionOS);
			#if defined(_VERTEXCOLOUR_ON)
				o.color = v.color * _TintColor;
			#else
				o.color = _TintColor;
			#endif
				o.uv12 = float4(LayerUV(v.uv, _Layer1Params, _Layer1AnimParams), v.uv);
				o.uv34 = float4(v.uv, v.uv);
			#if defined(_LAYER2_ON)
				o.uv12.zw = LayerUV(v.uv, _Layer2Params, _Layer2AnimParams);
			#endif
			#if defined(_LAYER3_ON)
				o.uv34.xy = LayerUV(v.uv, _Layer3Params, _Layer3AnimParams);
			#endif
			#if defined(_LAYER4_ON)
				o.uv34.zw = LayerUV(v.uv, _Layer4Params, _Layer4AnimParams);
			#endif
				return o;
			}

			half4 frag(Varyings i) : SV_Target {
				float4 c = SAMPLE_TEXTURE2D(_Layer1Tex, sampler_Layer1Tex, i.uv12.xy);
			#if defined(_LAYER2_ON)
				float4 l2 = SAMPLE_TEXTURE2D(_Layer2Tex, sampler_Layer2Tex, i.uv12.zw);
				c = lerp(c, l2, l2.a);
			#endif
			#if defined(_LAYER3_ON)
				float4 l3 = SAMPLE_TEXTURE2D(_Layer3Tex, sampler_Layer3Tex, i.uv34.xy);
				c = lerp(c, l3, l3.a);
			#endif
			#if defined(_LAYER4_ON)
				float4 l4 = SAMPLE_TEXTURE2D(_Layer4Tex, sampler_Layer4Tex, i.uv34.zw);
				c = lerp(c, l4, l4.a);
			#endif
				return half4(c * i.color);
			}
			ENDHLSL
		}
	}
}
