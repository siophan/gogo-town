// DWC/FX/Fog Plane: translated from the shipped D3D11 vertex/fragment bytecode of pass "Unlit"
// (variants: none, _USETEXTUREFX_ON, _VERTEXCOLOUR_ON+_USEANGLEFADE_ON, all three).
// Source: GGT_Data/StreamingAssets/aa/StandaloneWindows64/50e50377c63a17366e76e361da48bbc2.bundle
// (Recovery/tools/shaders/shader_dump.py "DWC/FX/Fog Plane" Unlit; scratch dumps in rea-work/par2/shaders_smallfx/fog).
// Native render state: SubShader LOD 100, Tags Queue=Transparent RenderType=Transparent IgnoreProjector=true,
// pass "Unlit" with no LightMode, Cull Back, ZTest LEqual, ZWrite Off, Blend SrcAlpha OneMinusSrcAlpha, ColorMask RGB.
// A soft "depth fog" card: opaque where there is a lot of scene behind it, fading where it meets geometry/the camera.
//   col     = _TintColor (* vertex colour if _VERTEXCOLOUR_ON)
//   eye     = linear eye depth of the plane, scene = LinearEyeDepth(_CameraDepthTexture)
//   k       = _DepthFade
//   [_USETEXTUREFX_ON] fx = _FXTexture(uv0 * P1.xy + frac(P1.zw * t)).rg + _FXTexture(uv0 * P2.xy + frac(P2.zw * t)).rg
//                      k = |fx.g| * 4 + _DepthFade;  col = lerp(col, _TintColor2, |fx.r| * 0.5)   (P = _TexFXParams1/2)
//   a       = saturate((scene - eye) * k) * col.a * saturate((eye - near) * _CamFade)
//   a       = pow(a, _FadePow)
//   [_USEANGLEFADE_ON] a *= pow(min(|dot(normalOS, normalize(cameraOS - positionOS))|, 1), _AngleFadePow)
//   out     = (lerp(unity_FogColor.rgb, col.rgb, fog), min(a, 1))
//   fog     = saturate(|posWS - cameraWS| * _FogRanges.x + _FogRanges.y)   (1 = no fog)
// Globals that are not material properties:
//   _FogRanges     = (-1/(end-start), end/(end-start)) of RenderSettings linear fog, set by
//                    SharedRenderParamsSO.BindGlobals (Assets/Recovery/States/RestoredLighting.cs, P5LightC.cs)
//   unity_FogColor = RenderSettings.fogColor (URP built-in)
// _USETEXTURE_ON / _MaskTexture: no shipped variant contains _USETEXTURE_ON (stripped, no material uses it), so the
// mask texture is never read natively; the toggle is kept for binding and does nothing here.
// _TintColor/_TintColor2 are declared Color (native property type is an [HDR] Color, so Unity linearises them in Linear
// colour space; the exported dummy declared them Vector).
// Original dummy backup: Recovery/backups/shader_standins/small_fx/FogPlaneFX.dummy.shader
// approx: pass tagged LightMode UniversalForward (native pass has none = SRPDefaultUnlit; URP draws either).
// approx: scene depth comes from URP's _CameraDepthTexture (SampleSceneDepth, point load). It must be valid before the
//   transparent queue (URP Asset Depth Texture on, Copy Depth Mode After Opaques or Force Prepass); with no depth
//   texture (raw depth 0 = far) the plane is drawn at full alpha without the soft intersection.
// approx: _FogRanges falls back to (0, 1) = no fog when it was never set (all-zero), instead of full fog colour.
Shader "DWC/FX/Fog Plane" {
	Properties {
		[HDR] _TintColor ("_TintColor", Color) = (1,1,1,0.15)
		_DepthFade ("Depth Fade", Float) = 4
		_CamFade ("Camera Fade", Float) = 0.25
		_FadePow ("Fade Pow", Float) = 1
		[Toggle(_VERTEXCOLOUR_ON)] _VertexColour ("Use VertexColour", Float) = 0
		[Toggle(_USETEXTURE_ON)] _Texturing ("Use Texturing (uv mask)", Float) = 0
		_MaskTexture ("Mask Texture", 2D) = "white" {}
		[Toggle(_USETEXTUREFX_ON)] _Texturing2 ("Use Texturing (FX)", Float) = 0
		_FXTexture ("FX Texture (r=col, g=depthbias)", 2D) = "white" {}
		_TexFXParams1 ("Texture FX1 scale/pan", Vector) = (0.95,0.96,-0.1,-1)
		_TexFXParams2 ("Texture FX2 scale/pan", Vector) = (1.05,1.06,0.1,1)
		[HDR] _TintColor2 ("_TintColor2 (texture)", Color) = (1,0,0.5,0.15)
		[Toggle(_USEANGLEFADE_ON)] _AngleFade ("Use Angle Fade", Float) = 0
		_AngleFadePow ("Angle Fade Pow", Float) = 1
	}
	SubShader {
		Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
		LOD 100

		Pass {
			Name "Unlit"
			Tags { "LightMode" = "UniversalForward" }
			Cull Back
			ZTest LEqual
			ZWrite Off
			Blend SrcAlpha OneMinusSrcAlpha
			ColorMask RGB

			HLSLPROGRAM
			#pragma target 3.5
			#pragma vertex vert
			#pragma fragment frag
			#pragma shader_feature_local_vertex _VERTEXCOLOUR_ON
			#pragma shader_feature_local _USETEXTUREFX_ON
			#pragma shader_feature_local _USEANGLEFADE_ON
			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

			TEXTURE2D(_FXTexture); SAMPLER(sampler_FXTexture);

			// native $Globals: c2 _FogRanges (global), c3 _TintColor, c5 _DepthFade/_CamFade/_FadePow/_AngleFadePow,
			// c6 _TexFXParams1, c7 _TexFXParams2, c8 _TintColor2
			CBUFFER_START(UnityPerMaterial)
			float4 _TintColor;
			float _DepthFade;
			float _CamFade;
			float _FadePow;
			float _AngleFadePow;
			float4 _MaskTexture_ST;
			float4 _FXTexture_ST;
			float4 _TexFXParams1;
			float4 _TexFXParams2;
			float4 _TintColor2;
			CBUFFER_END

			// set by SharedRenderParamsSO.BindGlobals: x = -1/(fogEnd-fogStart), y = fogEnd/(fogEnd-fogStart)
			float4 _FogRanges;

			struct Attributes {
				float3 positionOS : POSITION;
				float4 color : COLOR;
				float2 uv : TEXCOORD0;
				float3 normalOS : NORMAL;
			};

			struct Varyings {
				float4 positionCS : SV_POSITION;
				float4 color : COLOR0;       // tint (* vertex colour)
				float4 screenPos : TEXCOORD0; // xy,w = screen position (ComputeScreenPos), z = linear eye depth
				float4 fog : TEXCOORD1;      // rgb = unity_FogColor, a = fog factor (1 = no fog)
				float4 fxUV : TEXCOORD3;     // xy = FX layer 1, zw = FX layer 2
				float angle : TEXCOORD4;     // |N.V| in object space
			};

			Varyings vert(Attributes v) {
				Varyings o;
				float3 positionWS = TransformObjectToWorld(v.positionOS);
				float4 clip = TransformWorldToHClip(positionWS);
				o.positionCS = clip;
			#if defined(_VERTEXCOLOUR_ON)
				o.color = v.color * _TintColor;
			#else
				o.color = _TintColor;
			#endif
				o.screenPos.xy = clip.w * 0.5 + float2(clip.x, clip.y * _ProjectionParams.x) * 0.5;
				o.screenPos.z = -TransformWorldToView(positionWS).z;
				o.screenPos.w = clip.w;

				// approx: an unset _FogRanges (0,0) would give fog = 0 (= full fog colour); treat it as "no fog"
				float2 fogRanges = (_FogRanges.x == 0.0 && _FogRanges.y == 0.0) ? float2(0.0, 1.0) : _FogRanges.xy;
				o.fog.rgb = unity_FogColor.rgb;
				o.fog.a = saturate(length(positionWS - _WorldSpaceCameraPos) * fogRanges.x + fogRanges.y);

				o.fxUV = 0;
			#if defined(_USETEXTUREFX_ON)
				o.fxUV.xy = v.uv * _TexFXParams1.xy + frac(_TexFXParams1.zw * _Time.y);
				o.fxUV.zw = v.uv * _TexFXParams2.xy + frac(_TexFXParams2.zw * _Time.y);
			#endif

				o.angle = 1;
			#if defined(_USEANGLEFADE_ON)
				float3 camOS = TransformWorldToObject(_WorldSpaceCameraPos);
				o.angle = min(abs(dot(v.normalOS, normalize(camOS - v.positionOS))), 1.0);
			#endif
				return o;
			}

			half4 frag(Varyings i) : SV_Target {
				float2 uv = i.screenPos.xy / i.screenPos.w;
				float sceneEye = LinearEyeDepth(SampleSceneDepth(uv), _ZBufferParams);
				float depthDiff = sceneEye - i.screenPos.z;

				float4 col = i.color;
				float depthMul = _DepthFade;
			#if defined(_USETEXTUREFX_ON)
				float2 fx = SAMPLE_TEXTURE2D(_FXTexture, sampler_FXTexture, i.fxUV.xy).rg
				          + SAMPLE_TEXTURE2D(_FXTexture, sampler_FXTexture, i.fxUV.zw).rg;
				depthMul = abs(fx.g) * 4.0 + _DepthFade;
				col = lerp(col, _TintColor2, abs(fx.r) * 0.5);
			#endif

				float a = saturate(depthDiff * depthMul) * col.a;
				float camFade = saturate((i.screenPos.z - _ProjectionParams.y) * _CamFade);
				a = pow(max(a * camFade, 0.0), _FadePow);
			#if defined(_USEANGLEFADE_ON)
				a *= pow(max(i.angle, 0.0), _AngleFadePow);
			#endif

				float3 rgb = lerp(i.fog.rgb, col.rgb, i.fog.a);
				return half4(rgb, min(a, 1.0));
			}
			ENDHLSL
		}
	}
}
