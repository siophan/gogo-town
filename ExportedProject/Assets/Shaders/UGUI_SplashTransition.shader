Shader "DWC/UI/UGUI Splash Transition" {
	Properties {
		[PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
		[HideInInspector] _StencilComp ("Stencil Comparison", Float) = 8
		[HideInInspector] _Stencil ("Stencil ID", Float) = 0
		[HideInInspector] _StencilOp ("Stencil Operation", Float) = 0
		[HideInInspector] _StencilWriteMask ("Stencil Write Mask", Float) = 255
		[HideInInspector] _StencilReadMask ("Stencil Read Mask", Float) = 255
		[HideInInspector] _ColorMask ("Color Mask", Float) = 15
		[Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Use Alpha Clip", Float) = 0
		[Toggle(COLOURMODE_OVERLAY)] _OverlayColours ("Colour Mode : Overlay", Float) = 0
		_LodBias ("LodBias", Float) = -0.5
		_ScaleBias ("Scale and Bias", Vector) = (1,1,0,0)
		_ColMul ("HDRMul", Float) = 1
		_MaskTransitionTex ("Channel Mask Texture", 2D) = "white" {}
		_MaskTransitionAlpha ("Mask Transition Alpha", Float) = 1
		_RedTransition ("R: Start X, End Y, Curve Z", Vector) = (0,0.33,0.1,0)
		_GreenTransition ("G: Start X, End Y, Curve Z", Vector) = (0.33,0.66,0.1,0)
		_BlueTransition ("B: Start X, End Y, Curve Z", Vector) = (0.66,1,0.1,0)
		_AlphaTransition ("A: Start X, End Y, Curve Z", Vector) = (-1,0,0.1,0)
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
            #pragma shader_feature_local COLOURMODE_OVERLAY
			#include "GGT_UICommon.cginc"
            float _OverlayColours;
            float _LodBias;
            float4 _ScaleBias;
            float _ColMul;
            sampler2D _MaskTransitionTex;
            float4 _MaskTransitionTex_ST;
            float _MaskTransitionAlpha;
            float4 _RedTransition;
            float4 _GreenTransition;
            float4 _BlueTransition;
            float4 _AlphaTransition;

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
