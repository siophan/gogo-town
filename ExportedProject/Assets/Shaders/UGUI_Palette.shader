Shader "DWC/UI/UGUI Palette" {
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
		_TriColorMask ("TriCol Mask Texture", 2D) = "white" {}
		_LodBias ("LodBias", Float) = -0.5
		_ScaleBias ("Scale and Bias", Vector) = (1,1,0,0)
		_TriColorR ("Tri-Color R", Vector) = (1,1,1,1)
		_TriColorG ("Tri-Color G", Vector) = (1,1,1,1)
		_TriColorB ("Tri-Color B", Vector) = (1,1,1,1)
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
            sampler2D _TriColorMask;
            float4 _TriColorMask_ST;
            float _LodBias;
            float4 _ScaleBias;
            float4 _TriColorR;
            float4 _TriColorG;
            float4 _TriColorB;

			fixed4 frag(ggt_v2f i) : SV_Target {
                fixed4 t = ggt_main(i, i.uv.xy);
                half w = max(1, t.r + t.g + t.b);
                half3 pal = (t.r * _TriColorR.rgb + t.g * _TriColorG.rgb + t.b * _TriColorB.rgb) / w;
                half4 c;
                #ifdef COLOURMODE_OVERLAY
                c.rgb = ggt_overlay(pal, i.color.rgb);
                #else
                c.rgb = pal * i.color.rgb;
                #endif
                c.a = t.a * i.color.a;
				return ggt_finish(i, c);
			}
			ENDCG
		}
	}
	Fallback "UI/Default"
}
