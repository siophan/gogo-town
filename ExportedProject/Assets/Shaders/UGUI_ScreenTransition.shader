Shader "DWC/UI/UGUI Screen Transition" {
	Properties {
		[PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
		_Color ("Tint", Vector) = (1,1,1,1)
		[HideInInspector] _StencilComp ("Stencil Comparison", Float) = 8
		[HideInInspector] _Stencil ("Stencil ID", Float) = 0
		[HideInInspector] _StencilOp ("Stencil Operation", Float) = 0
		[HideInInspector] _StencilWriteMask ("Stencil Write Mask", Float) = 255
		[HideInInspector] _StencilReadMask ("Stencil Read Mask", Float) = 255
		[HideInInspector] _ColorMask ("Color Mask", Float) = 15
		[Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Use Alpha Clip", Float) = 0
		_TransWidth ("Transition Width", Float) = 0.05
		_LodBias ("LodBias", Float) = -1
		[KeywordEnum(Texture, Radial)] _TransMode ("Transition Mask Mode", Float) = 0
		_AlphaMap ("AlphaMap", 2D) = "white" {}
	}
	// Hand-written approximation (original source not recoverable); see GGT_UICommon.cginc.
	SubShader {
		Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="True" }
		Stencil {
			Ref [_Stencil]
			Comp [_StencilComp]
			Pass [_StencilOp]
			ReadMask [_StencilReadMask]
			WriteMask [_StencilWriteMask]
		}
		Cull Off
		Lighting Off
		ZWrite Off
		ZTest [unity_GUIZTestMode]
		Blend SrcAlpha OneMinusSrcAlpha
		ColorMask [_ColorMask]

		Pass {
			CGPROGRAM
			#pragma vertex ggt_vert
			#pragma fragment frag
			#pragma target 3.0
			#pragma multi_compile_local _ UNITY_UI_CLIP_RECT
			#pragma multi_compile_local _ UNITY_UI_ALPHACLIP
            #pragma shader_feature_local _TRANSMODE_TEXTURE _TRANSMODE_RADIAL
			#include "GGT_UICommon.cginc"
            float4 _Color;
            float _TransWidth;
            float _LodBias;
            float _TransMode;
            sampler2D _AlphaMap;
            float4 _AlphaMap_ST;

			fixed4 frag(ggt_v2f i) : SV_Target {
                fixed4 t = ggt_main(i, i.uv.xy);
                half4 c = t * _Color;
                c.rgb *= i.color.rgb;
                #ifdef _TRANSMODE_RADIAL
                half m = saturate(length(i.uv.xy - 0.5) * 1.4142);
                #else
                half m = tex2D(_AlphaMap, i.uv.xy).r;
                #endif
                // vertex alpha drives the transition: 0 = hidden, 1 = fully covered
                half w = max(_TransWidth, 1e-3);
                c.a *= saturate((i.color.a * (1 + w) - m) / w);
				return ggt_finish(i, c);
			}
			ENDCG
		}
	}
	Fallback "UI/Default"
}
