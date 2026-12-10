// DWC/SkyReflectionRT: translated from the shipped vertex/fragment bytecode (one pass, no properties).
// Drawn by ReflectionDrawRenderGraph "Reflection Sky" with CommandBuffer.Blit(null, reflectionRT1, mat, 0) into a
// 64x64 R11G11B10 sphere-map buffer: uv in [0,1] maps to p = uv*3-1.5, the up-hemisphere direction is
// (p.x, sqrt(max(0, 1-|p|^2)), p.y); texels with |p| > 1 fade (edge) to a dim horizon/night colour.
// Globals come from SharedRenderParamsSO.BindGlobals (_RealSunDir, _SunDir, _SunColor, _SkyColor, _HorizonColor) and
// from the Reflection Sky pass itself (_cloudTexture, _cloudParams = TODParams.cloudTexture / cloudParams).
// Native render state: Cull Off, ZTest Always, ZWrite Off, Blend One Zero, no tags.
// Original dummy backup: Recovery/backups/shader_standins/sky/SkyReflectionRT.dummy.shader
Shader "DWC/SkyReflectionRT" {
	Properties {
	}
	SubShader {
		Pass {
			Cull Off
			ZTest Always
			ZWrite Off
			Blend One Zero

			CGPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			#include "UnityCG.cginc"

			// $Globals: c2 _cloudParams, c3 _RealSunDir, c4 _SunDir, c5 _SunColor, c6 _SkyColor, c7 _HorizonColor
			float4 _cloudParams;
			float3 _RealSunDir;
			float3 _SunDir;
			float3 _SunColor;
			float3 _SkyColor;
			float3 _HorizonColor;
			sampler2D _cloudTexture;

			struct appdata {
				float4 vertex : POSITION;
				float2 uv : TEXCOORD0;
			};

			struct v2f {
				float2 uv : TEXCOORD0;
				float4 pos : SV_POSITION;
			};

			v2f vert(appdata v) {
				v2f o;
				o.uv = v.uv;
				o.pos = UnityObjectToClipPos(v.vertex.xyz);
				return o;
			}

			float4 frag(v2f i) : SV_Target {
				float2 p = ((i.uv - 0.5) * 1.5 + 0.5) * 2.0 - 1.0;
				float y = sqrt(max(1.0 - dot(p, p), 0.0));
				float3 dir = float3(p.x, y, p.y);

				float sunDot = saturate(dot(dir, -_SunDir) * 0.5 + 0.5);
				float sunGlow = exp2(log2(max(sunDot, 0.0001)) * 16.0);
				sunGlow = (sunGlow + sunGlow) * (1.68 - _RealSunDir.y * _RealSunDir.y);

				float oneMinusY = 1.0 - y;
				float sunDot2 = sunDot * sunDot;
				float horizonY = oneMinusY * oneMinusY;
				float horizon = min(horizonY * (sunDot2 * sunDot2) * 4.0, 1.0);
				float cloudLod = horizonY * 16.0;

				float3 sky = lerp(_SkyColor, _HorizonColor, horizon);
				float3 skySq = sky * sky;
				sky = sunDot * (sky - skySq * 0.25) + skySq * 0.25;

				float upFade = min(y * 4.0, 1.0);
				float2 cloudUV = p / (y + 0.01) * _cloudParams.z - _cloudParams.x;
				float3 cloud = tex2Dlod(_cloudTexture, float4(cloudUV, 0.0, cloudLod)).rgb;

				float3 col;
				if (_cloudParams.w >= 0.9) {
					float sunDisc = max(sunDot - 0.99, 0.0) * 16384.0;
					float3 cloudLit = (saturate(cloud.r * cloud.r * 4.0) + 0.25) * _SunColor;
					cloudLit = upFade * cloudLit * 0.5;
					cloudLit = cloud.r * -cloudLit + cloudLit;
					float3 lit = sky * ((sunGlow * _SunColor) * upFade + 1.0) + upFade * (sunDisc * _SunColor) * 0.25;
					col = lit * saturate(1.0 - cloudLit) + cloudLit;
				} else {
					float3 glow = upFade * (sunGlow * _SunColor);
					col = cloud * (glow * 0.25 + sky);
				}

				float3 night = (_HorizonColor * 0.5) * (saturate(-_SunDir.y) * _SunColor);
				float edge = saturate(length(p * 0.5) * 4.2 - 2.0);
				return float4(edge * (night - col) + col, 1.0);
			}
			ENDCG
		}
	}
}
