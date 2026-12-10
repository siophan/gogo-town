Shader "DWC/UI/UGUI Frontend Scroller Lighten" {
	Properties {
		[PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
		_Color ("Tint", Vector) = (1,1,1,1)
		[HideInInspector] _StencilComp ("Stencil Comparison", Float) = 8
		[HideInInspector] _Stencil ("Stencil ID", Float) = 0
		[HideInInspector] _StencilOp ("Stencil Operation", Float) = 0
		[HideInInspector] _StencilWriteMask ("Stencil Write Mask", Float) = 255
		[HideInInspector] _StencilReadMask ("Stencil Read Mask", Float) = 255
		[HideInInspector] _ColorMask ("Color Mask", Float) = 15
		[Toggle(_SCROLL_MAINTEX)] _ScrollMainTex ("Scroll MainTex", Float) = 0
		_ScrollMainParams ("Scroll MainTex Params xy = pan", Vector) = (0,0,0,0)
		[Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Use Alpha Clip", Float) = 0
		_LodBias ("LodBias", Float) = -1
		[Toggle(_SEPERATEALPHAMAP_ON)] _SeperateAlphaMap ("SeperateAlphaMap", Float) = 0
		_AlphaMap ("AlphaMap", 2D) = "white" {}
		_OverlayTexture ("Overlay Texture", 2D) = "white" {}
		_OverlayParams1 ("Overlay Pan xy zw", Vector) = (0,0,0,0)
		_OverlayParams2 ("Overlay Scale xy zw", Vector) = (0,0,0,0)
		_OverlayBlend ("Overlay Blend Params", Vector) = (12,1,1,1.5)
		[HideInInspector] _texcoord ("", 2D) = "white" {}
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
            #pragma shader_feature_local _SCROLL_MAINTEX
            #pragma shader_feature_local _SEPERATEALPHAMAP_ON
			#include "GGT_UICommon.cginc"
            float4 _Color;
            float _ScrollMainTex;
            float4 _ScrollMainParams;
            float _LodBias;
            float _SeperateAlphaMap;
            sampler2D _AlphaMap;
            float4 _AlphaMap_ST;
            sampler2D _OverlayTexture;
            float4 _OverlayTexture_ST;
            float4 _OverlayParams1;
            float4 _OverlayParams2;
            float4 _OverlayBlend;

			fixed4 frag(ggt_v2f i) : SV_Target {
            #define LIGHTEN

                float2 uv = i.uv.xy;
                #ifdef _SCROLL_MAINTEX
                uv += _Time.y * _ScrollMainParams.xy;
                #endif
                fixed4 t = ggt_main(i, uv);
                half4 c = t * i.color * _Color;
                float2 oscale = any(_OverlayParams2.xy) ? _OverlayParams2.xy : float2(1, 1);
                half4 o = tex2D(_OverlayTexture, i.uv.xy * oscale + _Time.y * _OverlayParams1.xy);
                #ifdef LIGHTEN
                c.rgb = max(c.rgb, o.rgb * o.a * 0.5);
                #else
                c.rgb *= lerp(1, o.rgb, o.a * 0.5);
                #endif
                #ifdef _SEPERATEALPHAMAP_ON
                c.a *= tex2D(_AlphaMap, i.uv.xy).r;
                #endif
				return ggt_finish(i, c);
			}
			ENDCG
		}
	}
	Fallback "UI/Default"
}
