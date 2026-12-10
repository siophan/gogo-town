// DWC/FX/Fish Shadow: translated from the shipped D3D11 vertex/fragment bytecode (one unnamed pass, one variant).
// Source: GGT_Data/StreamingAssets/aa/StandaloneWindows64/50e50377c63a17366e76e361da48bbc2.bundle
// (Recovery/tools/shaders/shader_dump.py "DWC/FX/Fish Shadow" ""; scratch dumps in rea-work/par2/shaders_smallfx/fish).
// Native render state: SubShader Tags RenderPipeline=UniversalPipeline RenderType=Transparent (no Queue tag = 2000),
// pass with no name and no LightMode, Cull Back, ZTest GEqual, ZWrite Off, Blend Zero SrcColor (multiply), ColorMask RGB.
// Works like a projected decal: the mesh is drawn only where it lies BEHIND the scene (ZTest GEqual), the scene
// point under the pixel is rebuilt from _CameraDepthTexture and the effect fades with distance to it:
//   vertex   phase = _Time.y * _VertAnimParams.x
//            posOS.z += sin(posOS.x * _VertAnimParams.y + phase + cos(phase * 0.3479)) * _VertAnimParams.z
//                       * saturate((posOS.x + _VertAnimMask.y) * _VertAnimMask.x)          (fish tail wiggle)
//   fragment sceneWS = InvVP(screen uv, raw depth)
//            below   = sceneWS.y < objectOriginWS.y + 0.01 ? 1 : 0                          (only ground under the fish)
//            a       = (1 - saturate((|posWS - sceneWS| + R.x) / (R.y - R.x))) * below * _TintColor.a,  R = _DepthFadeRanges
//            out     = (lerp(1, _TintColor.rgb, a), a)  -> framebuffer.rgb *= out.rgb
// _MaskTexture, _VertAnimParams.w and _DepthFadeRanges.zw are not read natively.
// Note: the shipped FishShadow/OctoShadow materials have _TintColor.rgb > 1, so natively this brightens (x1.4..x2+)
// the ground under the fish rather than darkening it; reproduced as is.
// _TintColor is declared Color (native property type is an [HDR] Color, so Unity linearises it in Linear colour space;
// the exported dummy declared it Vector).
// Original dummy backup: Recovery/backups/shader_standins/small_fx/FishShadow.dummy.shader
// approx: Queue AlphaTest+51 (2501, first transparent-range queue) instead of the native Geometry queue: the native
//   pass is drawn by the game's URP deferred renderer after the G-buffer/lighting (depth available, ground already
//   drawn); in URP forward a Geometry-queue multiply/GEqual pass would be sorted among opaques. 2501 draws it after
//   all opaques and the skybox but before the water (Transparent).
// approx: depth comes from URP's _CameraDepthTexture (SampleSceneDepth, point load). Needs the camera to produce a
//   depth texture that is valid before the transparent queue (URP Asset Depth Texture on and Copy Depth Mode
//   After Opaques or Force Prepass). With no depth texture the effect is invisible (far depth -> a = 0).
Shader "DWC/FX/Fish Shadow" {
	Properties {
		[HDR] _TintColor ("_TintColor", Color) = (1,1,1,0.15)
		_MaskTexture ("Mask Texture", 2D) = "white" {}
		_DepthFadeRanges ("Depth Fade Ranges", Vector) = (0,0.1,0.6,1)
		_VertAnimMask ("Vertex Mask", Vector) = (1,1,1,1)
		_VertAnimParams ("Vertex Anim", Vector) = (1,1,1,1)
	}
	SubShader {
		Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "AlphaTest+51" }
		LOD 0

		Pass {
			// native pass has no LightMode tag (= SRPDefaultUnlit); kept explicit so URP forward draws it
			Tags { "LightMode" = "SRPDefaultUnlit" }
			Cull Back
			ZTest GEqual
			ZWrite Off
			Blend Zero SrcColor
			ColorMask RGB

			HLSLPROGRAM
			#pragma target 3.5
			#pragma vertex vert
			#pragma fragment frag
			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

			// native $Globals: c130 _TintColor, c131 _DepthFadeRanges, c132 _VertAnimParams, c133.xy _VertAnimMask
			CBUFFER_START(UnityPerMaterial)
			float4 _TintColor;
			float4 _MaskTexture_ST;
			float4 _DepthFadeRanges;
			float4 _VertAnimMask;
			float4 _VertAnimParams;
			CBUFFER_END

			struct Attributes {
				float3 positionOS : POSITION;
			};

			struct Varyings {
				float4 positionCS : SV_POSITION;
				float4 tint : COLOR0;          // _TintColor
				float4 positionWS : TEXCOORD0; // xyz = world position, w = object origin world y + 0.01
			};

			Varyings vert(Attributes v) {
				Varyings o;
				float phase = _Time.y * _VertAnimParams.x;
				float wave = sin(v.positionOS.x * _VertAnimParams.y + phase + cos(phase * 0.3479)) * _VertAnimParams.z;
				float mask = saturate((v.positionOS.x + _VertAnimMask.y) * _VertAnimMask.x);
				float3 posOS = float3(v.positionOS.xy, v.positionOS.z + wave * mask);
				float3 positionWS = TransformObjectToWorld(posOS);
				o.positionCS = TransformWorldToHClip(positionWS);
				o.tint = _TintColor;
				o.positionWS = float4(positionWS, GetObjectToWorldMatrix()._m13 + 0.01);
				return o;
			}

			half4 frag(Varyings i) : SV_Target {
				float2 uv = GetNormalizedScreenSpaceUV(i.positionCS);
				float depth = SampleSceneDepth(uv);
			#if !UNITY_REVERSED_Z
				depth = lerp(UNITY_NEAR_CLIP_VALUE, 1, depth);
			#endif
				float3 sceneWS = ComputeWorldSpacePosition(uv, depth, UNITY_MATRIX_I_VP);

				float below = sceneWS.y < i.positionWS.w ? 1.0 : 0.0;
				float dist = length(i.positionWS.xyz - sceneWS);
				float fade = saturate((dist + _DepthFadeRanges.x) / (_DepthFadeRanges.y - _DepthFadeRanges.x));
				float a = (1.0 - fade) * below * i.tint.a;
				return half4(a * (i.tint.rgb - 1.0) + 1.0, a);
			}
			ENDHLSL
		}
	}
}
