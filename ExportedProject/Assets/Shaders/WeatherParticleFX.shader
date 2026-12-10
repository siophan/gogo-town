// DWC/FX/Weather Particles: translated from the shipped D3D11 vertex/fragment bytecode of pass "Unlit"
// (16 shipped variants over _ATLAS_ON _DEPTHFADE_ON _FAKELIGHTING_ON _LOCALOBJECTSPACE_ON _RANDOMISE_OS_ON;
// _RANDOMISE_OS_ON only ever ships together with _LOCALOBJECTSPACE_ON; _VERTEXCOLOUR_ON is in no variant).
// Source: GGT_Data/StreamingAssets/aa/StandaloneWindows64/50e50377c63a17366e76e361da48bbc2.bundle
// (Recovery/tools/shaders/shader_dump.py "DWC/FX/Weather Particles" Unlit; scratch dumps in rea-work/par2/shaders_smallfx/wp).
// Native render state: SubShader LOD 100, Tags Queue=Transparent RenderType=Transparent IgnoreProjector=true
// DisableBatching=true, pass "Unlit" with no LightMode, Cull Off, ZTest LEqual, ZWrite Off,
// Blend SrcAlpha OneMinusSrcAlpha, ColorMask RGB.
// Drawn on a static MeshRenderer mesh (e.g. P_Wildlife_Firefly_*), not a ParticleSystem: every quad is one particle.
// Vertex inputs read: POSITION.xyz, COLOR.xyz (per-particle random numbers, not a colour), TEXCOORD0.xy (quad corner).
// No other TEXCOORD channel / custom vertex stream is read.
// Vertex shader (t = _Time.y [+ dot(objectOriginWS, 0.18761) if _LOCALOBJECTSPACE_ON && _RANDOMISE_OS_ON],
// r = COLOR.xyz * 2 - 1, c = uv * 2 - 1, V = _VolScale3D.xyz, M = _particleMovement, C = _particleChaos):
//   off(t)  = cos(r * t * C.w) * C.xyz + M.xyz * t ;  vel = off(t) - off(t - unity_DeltaTime.x * M.w)
//   p       = (pos.x + c.x, pos.y - c.y, pos.z) * V + off(t)   (- objectOriginWS in world mode)
//   life    = frac(COLOR.y * 62.1977) + _LifeSpan.x * t ; p += floor(life) * V * 2.77328 ; l = frac(life) * 2 - 1
//   p       = frac(p / 16V) * 16V - 8V          (wrap into a 16V box around the object)
//   edge    = saturate((1-|p.x/8V.x|)(1-|p.y/8V.y|)(1-|p.z/8V.z|) * _EdgeFade)        (|..| clamped to 1)
//   alpha   = saturate((_alphaFade - COLOR.x * 0.8) * 5) * _TintColor.a * edge * (1 - |l|^3)
//   size    = (1 - _ScaleRand * (1 - frac(COLOR.y * 62.167 + 0.5367))) * lerp(1, alpha, _LifeSpan.y)
//   W, L    = size * _ShaftWidth, size * _ShaftLength
//   axis    = lerp((0, L, 0), vel, _StretchVelocity) ; len = max(|axis|, L)
//   spin    = lerp(1, cos(_particleSpin.xy * t + COLOR.xz * 16), _particleSpin.w)
//   world mode (default): p += objectOriginWS, pOS = WorldToObject(p) ; object mode (_LOCALOBJECTSPACE_ON): pOS = p
//   dirOS   = normalize(WorldToObject3x3(axis))
//   pOS    += dirOS * len * spin.y * (saturate(1 - uv.y) - 0.5)                           (stretch along motion)
//   pOS    += normalize(cross(dirOS, normalize(cameraOS - pOS))) * c.x * W * spin.x      (camera-facing width)
//   colour  = _TintColor.rgb  [* (_SunColor.rgb^2 + _SkyColor.rgb) if _FAKELIGHTING_ON]
//   uv      = uv  [_ATLAS_ON: round(frac(COLOR.xz * (131.679, 92.9812)) * A) / A + uv / A, A = (_AtlasX, _AtlasY)]
// Fragment:
//   c   = _MaskTexture(uv) * (colour, alpha)            (no _MaskTexture_ST)
//   a   = c.a [* saturate((sceneEye - eye) * _DepthFade) if _DEPTHFADE_ON] * saturate((eye - near) * _CamFade)
//   out = (c.rgb, a)
// Globals that are not material properties (only with _FAKELIGHTING_ON):
//   _SunColor, _SkyColor = time-of-day sun/sky colours, set by SharedRenderParamsSO.BindGlobals
//                          (Assets/Recovery/States/RestoredLighting.cs, P5LightC.cs); not URP's main light.
// _TintColor is declared Color (native property type is an [HDR] Color, so Unity linearises it in Linear colour space;
// the exported dummy declared it Vector).
// Original dummy backup: Recovery/backups/shader_standins/small_fx/WeatherParticleFX.dummy.shader
// approx: pass tagged LightMode UniversalForward (native pass has none = SRPDefaultUnlit; URP draws either).
// approx: depth fade uses URP's _CameraDepthTexture (SampleSceneDepth, point load); without a valid depth texture
//   before the transparent queue the depth fade is effectively off (raw depth 0 = far).
Shader "DWC/FX/Weather Particles" {
	Properties {
		[HDR] _TintColor ("_TintColor", Color) = (1,1,1,0.15)
		_MaskTexture ("Mask Texture", 2D) = "white" {}
		_AtlasX ("Atlas X", Float) = 1
		_AtlasY ("Atlas Y", Float) = 1
		_ShaftWidth ("Shaft Width", Float) = 0.5
		_ShaftLength ("Shaft Length", Float) = 10
		_ScaleRand ("Scale random", Float) = 0
		_StretchVelocity ("Stretch Velocity", Float) = 1
		_VolScale3D ("Volume Scale 3D", Vector) = (2,2,2,1)
		_DepthFade ("Depth Fade", Float) = 4
		_EdgeFade ("Edge Fade", Float) = 4
		_CamFade ("Camera Fade", Float) = 0.25
		_LifeSpan ("Life Span X, Scale By Fade Y", Vector) = (0,0,0,0)
		_particleMovement ("ParticleMovement", Vector) = (0,-1,0,1)
		_particleChaos ("ParticleChaos", Vector) = (1,0,1,0)
		_particleSpin ("ParticleSpin", Vector) = (0,0,0,0)
		_alphaFade ("Alpha Fade Controller", Float) = 1
		[Toggle(_ATLAS_ON)] _Atlas ("Use Atlasing", Float) = 0
		[Toggle(_FAKELIGHTING_ON)] _FakeLighting ("Fake Lighting", Float) = 0
		[Toggle(_DEPTHFADE_ON)] _DoDepthFade ("Depth Fading", Float) = 0
		[Toggle(_VERTEXCOLOUR_ON)] _VertexColour ("VertexColour", Float) = 0
		[Toggle(_LOCALOBJECTSPACE_ON)] _LocalObjectSpace ("Object Space", Float) = 0
		[Toggle(_RANDOMISE_OS_ON)] _RandomiseOS ("Randomise Object Space", Float) = 0
	}
	SubShader {
		Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" "DisableBatching" = "True" }
		LOD 100

		Pass {
			Name "Unlit"
			Tags { "LightMode" = "UniversalForward" }
			Cull Off
			ZTest LEqual
			ZWrite Off
			Blend SrcAlpha OneMinusSrcAlpha
			ColorMask RGB

			HLSLPROGRAM
			#pragma target 3.5
			#pragma vertex vert
			#pragma fragment frag
			#pragma shader_feature_local_vertex _ATLAS_ON
			#pragma shader_feature_local_vertex _FAKELIGHTING_ON
			#pragma shader_feature_local_vertex _LOCALOBJECTSPACE_ON
			#pragma shader_feature_local_vertex _RANDOMISE_OS_ON
			#pragma shader_feature_local_fragment _DEPTHFADE_ON
			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

			TEXTURE2D(_MaskTexture); SAMPLER(sampler_MaskTexture);

			// native $Globals: c2 _TintColor, c3.xy _AtlasX/_AtlasY, c4 _LifeSpan, c6 _DepthFade/_CamFade/_EdgeFade/
			// _ShaftWidth, c7.xyz _ShaftLength/_ScaleRand/_StretchVelocity, c8 _VolScale3D.xyz/_alphaFade,
			// c9 _particleMovement, c10 _particleChaos, c11 _particleSpin, c12 _SunColor, c13 _SkyColor (globals)
			CBUFFER_START(UnityPerMaterial)
			float4 _TintColor;
			float4 _MaskTexture_ST;
			float _AtlasX;
			float _AtlasY;
			float _ShaftWidth;
			float _ShaftLength;
			float _ScaleRand;
			float _StretchVelocity;
			float _DepthFade;
			float _EdgeFade;
			float4 _VolScale3D;
			float _CamFade;
			float _alphaFade;
			float4 _LifeSpan;
			float4 _particleMovement;
			float4 _particleChaos;
			float4 _particleSpin;
			CBUFFER_END

			// time-of-day globals, set by SharedRenderParamsSO.BindGlobals
			float4 _SunColor;
			float4 _SkyColor;

			struct Attributes {
				float3 positionOS : POSITION;
				float4 color : COLOR;
				float2 uv : TEXCOORD0;
			};

			struct Varyings {
				float4 positionCS : SV_POSITION;
				float4 color : COLOR0;
				float2 uv : TEXCOORD0;
				float4 screenPos : TEXCOORD1; // xy,w = screen position (ComputeScreenPos), z = linear eye depth
			};

			float3 ParticleOffset(float3 rnd, float t)
			{
				return cos(rnd * t * _particleChaos.w) * _particleChaos.xyz + _particleMovement.xyz * t;
			}

			Varyings vert(Attributes v) {
				Varyings o;
				float4x4 o2w = GetObjectToWorldMatrix();
				float4x4 w2o = GetWorldToObjectMatrix();
				float3 originWS = float3(o2w._m03, o2w._m13, o2w._m23);

				float t = _Time.y;
			#if defined(_LOCALOBJECTSPACE_ON) && defined(_RANDOMISE_OS_ON)
				t += dot(originWS, float3(0.18761, 0.18761, 0.18761));
			#endif
				float tPrev = t - unity_DeltaTime.x * _particleMovement.w;

				float3 rnd = v.color.xyz * 2.0 - 1.0;
				float3 offNow = ParticleOffset(rnd, t);
				float3 vel = offNow - ParticleOffset(rnd, tPrev);

				float2 corner = v.uv * 2.0 - 1.0;
				float3 vol = _VolScale3D.xyz;
				float3 p = float3(v.positionOS.x + corner.x, v.positionOS.y - corner.y, v.positionOS.z) * vol;
			#if !defined(_LOCALOBJECTSPACE_ON)
				p -= originWS;
			#endif
				p += offNow;

				float life = frac(v.color.y * 62.1977) + _LifeSpan.x * t;
				float cycle = floor(life);
				float lifeS = (life - cycle) * 2.0 - 1.0;
				p += cycle * vol * 2.77328;

				float3 box = vol * 16.0;
				float3 halfBox = vol * 8.0;
				p = frac(p / box) * box - halfBox;
				float3 e = 1.0 - min(abs(p / halfBox), 1.0);
				float edge = saturate(e.x * e.y * e.z * _EdgeFade);
			#if !defined(_LOCALOBJECTSPACE_ON)
				p += originWS;
			#endif

				float alpha = saturate((_alphaFade - v.color.x * 0.8) * 5.0) * _TintColor.a * edge;
				float absL = abs(lifeS);
				alpha *= 1.0 - absL * absL * absL;

				float sizeScale = _LifeSpan.y * (alpha - 1.0) + 1.0;
				float randScale = _ScaleRand * (frac(v.color.y * 62.167 + 0.5367) - 1.0) + 1.0;
				float width = randScale * _ShaftWidth * sizeScale;
				float shaft = randScale * _ShaftLength * sizeScale;

				float3 axis = _StretchVelocity * (vel - float3(0, shaft, 0)) + float3(0, shaft, 0);
				float axisLen = max(length(axis), shaft);
				axis += offNow * 1e-6;

				float2 spin = _particleSpin.w * (cos(_particleSpin.xy * t + v.color.xz * 16.0) - 1.0) + 1.0;
				float sideOffset = corner.x * width * spin.x;
				float alongOffset = axisLen * spin.y * (saturate(1.0 - v.uv.y) - 0.5);

				float3 dirOS = normalize(mul((float3x3)w2o, axis));
			#if defined(_LOCALOBJECTSPACE_ON)
				float3 posOS = p;
			#else
				float3 posOS = mul(w2o, float4(p, 1.0)).xyz;
			#endif
				posOS += alongOffset * dirOS;
				float3 camOS = mul(w2o, float4(_WorldSpaceCameraPos, 1.0)).xyz;
				float3 toCam = normalize(camOS - posOS);
				posOS += sideOffset * normalize(cross(dirOS, toCam));

				float3 positionWS = TransformObjectToWorld(posOS);
				float4 clip = TransformWorldToHClip(positionWS);
				o.positionCS = clip;

				float3 rgb = _TintColor.rgb;
			#if defined(_FAKELIGHTING_ON)
				rgb *= _SunColor.rgb * _SunColor.rgb + _SkyColor.rgb;
			#endif
				o.color = float4(rgb, alpha);

			#if defined(_ATLAS_ON)
				float2 atlas = float2(_AtlasX, _AtlasY);
				o.uv = round(frac(v.color.xz * float2(131.679, 92.9812)) * atlas) / atlas + v.uv / atlas;
			#else
				o.uv = v.uv;
			#endif

				o.screenPos.xy = clip.w * 0.5 + float2(clip.x, clip.y * _ProjectionParams.x) * 0.5;
				o.screenPos.z = -TransformWorldToView(positionWS).z;
				o.screenPos.w = clip.w;
				return o;
			}

			half4 frag(Varyings i) : SV_Target {
				float4 c = SAMPLE_TEXTURE2D(_MaskTexture, sampler_MaskTexture, i.uv) * i.color;
				float a = c.a;
			#if defined(_DEPTHFADE_ON)
				float sceneEye = LinearEyeDepth(SampleSceneDepth(i.screenPos.xy / i.screenPos.w), _ZBufferParams);
				a *= saturate((sceneEye - i.screenPos.z) * _DepthFade);
			#endif
				a *= saturate((i.screenPos.z - _ProjectionParams.y) * _CamFade);
				return half4(c.rgb, a);
			}
			ENDHLSL
		}
	}
}
