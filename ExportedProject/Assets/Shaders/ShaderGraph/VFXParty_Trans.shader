// VFXParty_Trans: translated from the shipped D3D11 bytecode of the 'Universal Forward' pass (Shader Graph Unlit target,
// transparent; Recovery/tools/shaders/shader_dump.py). Particle shader of the VFXParty atlas materials
// (VFXParty_AnimAtlas_Transparent_{Unlit,FakeLit}[_Zalpha]): sprinkler spray FXWaterSpray, PFX_WaterSplash_*, emotes, ...
// Particle vertex streams (ParticleSystemRenderer m_VertexStreams 00010304052226 =
// Position, Normal, Color, UV, UV2, Custom1.xyzw, Custom2.xyzw):
//   TEXCOORD0.xy = UV (TEXCOORD0.zw = UV2 is passed natively but never read: no flipbook frame blending)
//   TEXCOORD1    = Custom1 (vector): x dissolve, y edge softness, z brightness, w soft-particle distance
//   TEXCOORD2    = Custom2 (colour): rgb second colour, a its strength
// Texture channels: R shade, G dissolve noise, B second-colour mask, A alpha.
//   col   = lerp(tex.r * vc.rgb, c2.rgb, tex.b * c2.a) * c1.z
//   s     = clamp(c1.y, 0, 0.5)
//   erode = smoothstep(s, 1 - s, (1 - tex.g) + lerp(s - 1, 1 - s, c1.x))
//   alpha = saturate(tex.a - erode) * vc.a
//           [* saturate((sceneEyeDepth - clipW) / c1.w)                                        _USESOFTPARTICLES]
//   rgb   = col [* (saturate(dot(-_SunDir, n)) * _SunColor.rgb + _enviroReflection(sphereUV(n), mip 3))  _USEFAKELIGHTING]
//   sceneEyeDepth: LinearEyeDepth(_CameraDepthTexture); orthographic: |view z| of the reconstructed scene point.
// Native state: Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha; ZWrite Off; ZTest LEqual; Cull Off;
// queue Transparent; no LightMode tag (SRPDefaultUnlit). FOG_LINEAR and _SCREEN_SPACE_OCCLUSION variants are
// byte-identical to the plain ones natively: no fog, no SSAO. The ShadowCaster pass writes solid quads (no clip).
// Globals: _SunDir / _SunColor (SharedRenderParamsSO, Recovery/States/RestoredLighting.cs, P5LightC.cs);
//          _enviroReflection (ReflectionDraw feature, declared in GGT_StandInLighting.hlsl).
// approx: the native graph's own sampler for _enviroReflection is replaced by sampler_ggt_linear_clamp.
// approx: the MotionVectors / DepthNormalsOnly / GBuffer passes are not translated (transparent queue: unused in URP).
// Original dummy backup: Recovery/backups/shader_standins/fx_transparent/VFXParty_Trans.dummy.shader
Shader "Shader Graphs/VFXParty_Trans" {
	Properties {
		[NoScaleOffset] Texture2D_F593E37E ("MainTex", 2D) = "white" {}
		[Toggle(_USEFAKELIGHTING)] _USEFAKELIGHTING ("UseFakeLighting", Float) = 0
		[Toggle(_USESOFTPARTICLES)] _USESOFTPARTICLES ("UseSoftParticles", Float) = 0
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

		TEXTURE2D(Texture2D_F593E37E); SAMPLER(samplerTexture2D_F593E37E);
		CBUFFER_START(UnityPerMaterial)
			float4 Texture2D_F593E37E_TexelSize;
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
			#pragma shader_feature_local_fragment _USEFAKELIGHTING
			#pragma shader_feature_local_fragment _USESOFTPARTICLES
			#include "../GGT_StandInLighting.hlsl"
			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

			float3 _SunDir;
			float4 _SunColor;

			struct Attributes {
				float4 positionOS : POSITION;
				float3 normalOS : NORMAL;
				float4 uv0 : TEXCOORD0;
				float4 custom1 : TEXCOORD1;
				float4 custom2 : TEXCOORD2;
				float4 color : COLOR;
			};
			struct Varyings {
				float4 positionCS : SV_POSITION;
				float2 uv : TEXCOORD0;
				float4 custom1 : TEXCOORD1;
				float4 custom2 : TEXCOORD2;
				float4 color : TEXCOORD3;
				float3 positionWS : TEXCOORD4;
				float3 normalWS : TEXCOORD5;
			};

			Varyings vert(Attributes v)
			{
				Varyings o;
				float3 positionWS = TransformObjectToWorld(v.positionOS.xyz);
				o.positionCS = TransformWorldToHClip(positionWS);
				o.positionWS = positionWS;
				o.normalWS = TransformObjectToWorldNormal(v.normalOS);
				o.uv = v.uv0.xy;
				o.custom1 = v.custom1;
				o.custom2 = v.custom2;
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
				float4 tex = SAMPLE_TEXTURE2D_BIAS(Texture2D_F593E37E, samplerTexture2D_F593E37E, i.uv, _GlobalMipBias.x);
				float3 col = lerp(tex.r * i.color.rgb, i.custom2.rgb, tex.b * i.custom2.w) * i.custom1.z;

				float s = clamp(i.custom1.y, 0, 0.5);
				float x = (1 - tex.g) + lerp(s - 1, 1 - s, i.custom1.x);
				float t = saturate((x - s) / (1 - 2 * s));
				float alpha = saturate(tex.a - t * t * (3 - 2 * t));
				#if defined(_USESOFTPARTICLES)
					// native: fragment depth is the clip-space w of the world position (unity_MatrixVP row 4)
					float clipW = mul(UNITY_MATRIX_VP, float4(i.positionWS, 1)).w;
					alpha *= saturate((FXSceneEyeDepth(i.positionCS) - clipW) / i.custom1.w);
				#endif
				alpha *= i.color.a;

				#if defined(_USEFAKELIGHTING)
					float3 n = normalize(i.normalWS);
					float3 fakeLight = saturate(dot(-_SunDir, n)) * _SunColor.rgb
						+ SAMPLE_TEXTURE2D_LOD(_enviroReflection, sampler_ggt_linear_clamp, GGTSphereUV(n), 3).rgb;
					col *= fakeLight;
				#endif
				return half4(col, alpha);
			}
			ENDHLSL
		}

		Pass {
			Name "ShadowCaster"
			Tags { "LightMode"="ShadowCaster" }
			ZWrite On
			ZTest LEqual
			ColorMask 0
			Cull Off
			HLSLPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			#pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
			float3 _LightDirection;
			float3 _LightPosition;
			struct V { float4 pos : SV_POSITION; };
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
				return o;
			}
			half4 frag(V i) : SV_Target { return 0; }
			ENDHLSL
		}
	}
}
