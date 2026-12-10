Shader "DWC/UI/UGUI Map" {
	Properties {
		[PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
		[HideInInspector] _StencilComp ("Stencil Comparison", Float) = 8
		[HideInInspector] _Stencil ("Stencil ID", Float) = 0
		[HideInInspector] _StencilOp ("Stencil Operation", Float) = 0
		[HideInInspector] _StencilWriteMask ("Stencil Write Mask", Float) = 255
		[HideInInspector] _StencilReadMask ("Stencil Read Mask", Float) = 255
		[HideInInspector] _ColorMask ("Color Mask", Float) = 15
		[Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Use Alpha Clip", Float) = 0
		[Toggle(WRITE_TEXTUREALPHA_ON)] _WriteTextureAlpha ("Use Texture Alpha", Float) = 0
		[Toggle(DROPSHADOW_ALPHA_ON)] _DropShadow ("Use Drop Shadow from texture Alpha", Float) = 0
		_LodBias ("LodBias", Float) = -0.5
		_ScaleBias ("Scale and Bias", Vector) = (1,1,0,0)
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
            #pragma shader_feature_local WRITE_TEXTUREALPHA_ON
            #pragma shader_feature_local DROPSHADOW_ALPHA_ON
			#include "GGT_UICommon.cginc"
            float _WriteTextureAlpha;
            float _DropShadow;
            float _LodBias;
            float4 _ScaleBias;

			fixed4 frag(ggt_v2f i) : SV_Target {
                fixed4 t = ggt_main(i, i.uv.xy);
                half4 c;
                #ifdef COLOURMODE_OVERLAY
                c.rgb = ggt_overlay(t.rgb, i.color.rgb); c.a = t.a * i.color.a;
                #else
                c = t * i.color;
                #endif
                #ifdef SUPPORT_GRAYSCALE
                c.rgb = ggt_gray(c.rgb, 0);
                #endif
				return ggt_finish(i, c);
			}
			ENDCG
		}
	}
	Fallback "UI/Default"
}
