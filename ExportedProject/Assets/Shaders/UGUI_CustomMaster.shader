Shader "DWC/UI/UGUI Custom Master" {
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
		_AlphaMap ("AlphaMap", 2D) = "white" {}
		_GrayscaleAmount ("GrayscaleAmount", Range(0, 1)) = 0
		[Toggle(_TRICOLOR_ON)] _TriColor ("Tri-Color masking", Float) = 0
		_TriColorG ("Tri-Color G", Vector) = (1,1,1,1)
		_TriColorB ("Tri-Color B", Vector) = (1,1,1,1)
		[Toggle(_SCREENUV_PARAMTEX)] _BackgroundScreenUV ("Background Screen UV", Float) = 1
		_UIParamTexture ("UI Param Texture", 2D) = "white" {}
		[Toggle(_RED_AS_BACKGROUNDFX)] _BackgroundFXMask ("BackgroundFXMask = Red", Float) = 0
		[Toggle(_BLUE_AS_SHADOWMASK)] _ShadowMask ("ShadowMask = Blue", Float) = 0
		[HDR] _BackgroundFXCol ("BackgroundFX Color", Vector) = (2,1.5,1,1)
		_BackgroundFXParams ("BG x=sineSpeed y=screenOffset z=fillWeight w=alphafx", Vector) = (0.75,8,2,1)
		[Toggle(_PAPEROVERLAY_ON)] _PaperOverlay ("PaperOverlay", Float) = 0
		[Toggle(_SEPERATEALPHAMAP_ON)] _SeperateAlphaMap ("SeperateAlphaMap", Float) = 0
		_PaperTexture ("Paper Texture", 2D) = "white" {}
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
            #pragma shader_feature_local _TRICOLOR_ON
            #pragma shader_feature_local _SCREENUV_PARAMTEX
            #pragma shader_feature_local _RED_AS_BACKGROUNDFX
            #pragma shader_feature_local _BLUE_AS_SHADOWMASK
            #pragma shader_feature_local _PAPEROVERLAY_ON
            #pragma shader_feature_local _SEPERATEALPHAMAP_ON
			#include "GGT_UICommon.cginc"
            float4 _Color;
            float _ScrollMainTex;
            float4 _ScrollMainParams;
            float _LodBias;
            sampler2D _AlphaMap;
            float4 _AlphaMap_ST;
            float _GrayscaleAmount;
            float _TriColor;
            float4 _TriColorG;
            float4 _TriColorB;
            float _BackgroundScreenUV;
            sampler2D _UIParamTexture;
            float4 _UIParamTexture_ST;
            float _BackgroundFXMask;
            float _ShadowMask;
            float4 _BackgroundFXCol;
            float4 _BackgroundFXParams;
            float _PaperOverlay;
            float _SeperateAlphaMap;
            sampler2D _PaperTexture;
            float4 _PaperTexture_ST;

			fixed4 frag(ggt_v2f i) : SV_Target {
                float2 uv = i.uv.xy;
                #ifdef _SCROLL_MAINTEX
                uv += _Time.y * _ScrollMainParams.xy;
                #endif
                fixed4 t = ggt_main(i, uv);
                half4 vc = i.color * _Color;
                // _UIParamTexture: R = soft diagonal stripes, G = halftone/diamond pattern (screen space)
                #ifdef _SCREENUV_PARAMTEX
                float2 puv = ggt_screen_uv(i, _BackgroundFXParams.y);
                #else
                float2 puv = i.uv.xy * 4;
                #endif
                half4 p = tex2D(_UIParamTexture, puv * _UIParamTexture_ST.xy + _UIParamTexture_ST.zw);
                half3 fill = vc.rgb * lerp(1, p.r, 0.6);
                #ifdef _RED_AS_BACKGROUNDFX
                float wave = 0.5 + 0.5 * sin(_Time.y * _BackgroundFXParams.x * 6.2831853 + puv.y);
                fill = lerp(fill, saturate(fill * _BackgroundFXCol.rgb), saturate(p.g * (0.25 + 0.15 * wave)) * _BackgroundFXParams.w);
                #endif
                half4 c;
                #ifdef _TRICOLOR_ON
                // R = tinted fill (vertex colour / selectable tint), G and B = fixed tri-colours
                half3 col = fill;
                col = lerp(col, _TriColorG.rgb, t.g);
                col = lerp(col, _TriColorB.rgb, t.b);
                c = half4(col, t.a * vc.a);
                #else
                c = half4(t.rgb * fill, t.a * vc.a);
                #endif
                #ifdef _BLUE_AS_SHADOWMASK
                c.rgb *= 1 - 0.4 * t.b;
                #endif
                #ifdef _SEPERATEALPHAMAP_ON
                c.a *= tex2D(_AlphaMap, i.uv.xy).r;
                #endif
                #ifdef _PAPEROVERLAY_ON
                c.rgb *= lerp(1, tex2D(_PaperTexture, ggt_screen_uv(i, 2)).rgb, 0.5);
                #endif
                c.rgb = ggt_gray(c.rgb, _GrayscaleAmount);
				return ggt_finish(i, c);
			}
			ENDCG
		}
	}
	Fallback "UI/Default"
}
