// DWC/FX/PlayerIndicator: translated from the shipped D3D11 vertex/fragment bytecode (one pass "Unlit", one variant).
// Source: GGT_Data/StreamingAssets/aa/StandaloneWindows64/50e50377c63a17366e76e361da48bbc2.bundle.
// Native render state: SubShader LOD 100, Tags Queue=Overlay RenderType=Overlay, pass "Unlit" with no LightMode tag,
// Cull Back, ZTest Always, ZWrite Off, Blend SrcAlpha OneMinusSrcAlpha, ColorMask RGB, no stencil.
// Drawn always on top; the part of the mesh that lies behind scene geometry is detected with the depth texture:
//   behind = saturate((eyeDepth(frag) - LinearEyeDepth(sceneDepth) - _DepthFadeBehind.x) / _DepthFadeBehind.y)
//   rgb    = lerp(Tint.rgb * saturate(vc.g*0.75+0.25), Tint.rgb, behind)       (vc = vertex colour)
//   alpha  = saturate(_GBuffer1.a * lerp(1, _DepthFadeBehind.z * (1 - vc.r), behind) * vc.a * Tint.a)
// i.e. vertex G shades the visible part, vertex R hides it behind geometry (R=1 -> invisible behind),
// _DepthFadeBehind.z is the opacity kept behind geometry. _GBuffer1.a is the game's per-material _IDMask
// (DWC_PBRStandard writes _IDMask, DWC_PBRStandardNPC writes 0), so natively characters are masked out.
// _DepthFade (present on PlayerIndicatorSolidMAT) is not read by this shader.
// Original dummy backup: Recovery/backups/shader_standins/player_indicator/PlayerIndicator.dummy.shader
Shader "DWC/FX/PlayerIndicator" {
	Properties {
		[HDR] _TintColor ("_TintColor", Vector) = (1,1,1,0.15)
		_DepthFadeBehind ("Depth Fade Behind", Vector) = (0,1,0.5,0)
	}
	SubShader {
		Tags { "Queue" = "Overlay" "RenderType" = "Overlay" }
		LOD 100

		Pass {
			Name "Unlit"
			// approx: native pass has no LightMode tag (= SRPDefaultUnlit, drawn by the game's URP deferred renderer
			// in its forward/transparent stage); tagged explicitly here so URP forward draws it the same way.
			Tags { "LightMode" = "SRPDefaultUnlit" }
			Cull Back
			ZTest Always
			ZWrite Off
			Blend SrcAlpha OneMinusSrcAlpha
			ColorMask RGB

			HLSLPROGRAM
			#pragma target 3.5
			#pragma vertex vert
			#pragma fragment frag
			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

			// native $Globals: c2 _TintColor, c4 _DepthFadeBehind
			CBUFFER_START(UnityPerMaterial)
			float4 _TintColor;
			float4 _DepthFadeBehind;
			CBUFFER_END

			struct Attributes {
				float3 positionOS : POSITION;
				float4 color : COLOR;
			};

			struct Varyings {
				float4 positionCS : SV_POSITION;
				float4 color : COLOR0;        // x = 1 - vc.r, y = saturate(vc.g*0.75+0.25), z = vc.b (unused), w = vc.a
				float4 screenPos : TEXCOORD0; // xy,w = ComputeScreenPos(clip), z = linear eye depth
			};

			Varyings vert(Attributes v) {
				Varyings o;
				float3 positionWS = TransformObjectToWorld(v.positionOS);
				float4 clip = TransformWorldToHClip(positionWS);
				o.positionCS = clip;
				o.color.x = 1.0 - v.color.x;
				o.color.y = saturate(v.color.y * 0.75 + 0.25);
				o.color.z = v.color.z;
				o.color.w = v.color.w;
				o.screenPos.xy = clip.w * 0.5 + float2(clip.x, clip.y * _ProjectionParams.x) * 0.5;
				o.screenPos.z = -TransformWorldToView(positionWS).z;
				o.screenPos.w = clip.w;
				return o;
			}

			half4 frag(Varyings i) : SV_Target {
				float2 uv = i.screenPos.xy / i.screenPos.w;
				// approx: URP _CameraDepthTexture via SampleSceneDepth (point load) instead of the game's deferred depth
				// with its own sampler; only meaningful when the camera produces a depth texture that is copied before
				// this queue (URP Asset Depth Texture on, Depth Texture Mode After Opaques or Force Prepass).
				float sceneEye = 1.0 / (_ZBufferParams.z * SampleSceneDepth(uv) + _ZBufferParams.w);
				// approx: _GBuffer1.a (_IDMask) does not exist in URP forward; treated as 1, so the indicator is also
				// drawn over characters (natively it is masked out where _IDMask = 0, e.g. NPC/character materials).
				float idMask = 1.0;

				float behind = saturate((i.screenPos.z - sceneEye - _DepthFadeBehind.x) / _DepthFadeBehind.y);
				float behindAlpha = saturate(behind * (_DepthFadeBehind.z * i.color.x - 1.0) + 1.0);
				float alpha = saturate(idMask * (behindAlpha * i.color.w * _TintColor.w));

				float3 shaded = i.color.y * _TintColor.rgb;
				float3 rgb = behind * (_TintColor.rgb - _TintColor.rgb * i.color.y) + shaded;
				return half4(rgb, alpha);
			}
			ENDHLSL
		}
	}
}
