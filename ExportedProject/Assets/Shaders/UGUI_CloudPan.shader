Shader "DWC/UI/UGUI Cloud Pan" {
	Properties {
		[PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
		[HideInInspector] _StencilComp ("Stencil Comparison", Float) = 8
		[HideInInspector] _Stencil ("Stencil ID", Float) = 0
		[HideInInspector] _StencilOp ("Stencil Operation", Float) = 0
		[HideInInspector] _StencilWriteMask ("Stencil Write Mask", Float) = 255
		[HideInInspector] _StencilReadMask ("Stencil Read Mask", Float) = 255
		[HideInInspector] _ColorMask ("Color Mask", Float) = 15
		[Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Use Alpha Clip", Float) = 0
		_DistortTex ("Distort Texture", 2D) = "white" {}
		_DistortAmountXY ("Distort Amount", Vector) = (0.125,0.125,0,0)
		_LodBias ("LodBias", Float) = -0.5
		_PanSpeed ("Pan Speed", Vector) = (0.5,0,-0.66,0.1)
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

			#include "GGT_UICommon.cginc"
            sampler2D _DistortTex;
            float4 _DistortTex_ST;
            float4 _DistortAmountXY;
            float _LodBias;
            float4 _PanSpeed;

			fixed4 frag(ggt_v2f i) : SV_Target {
                fixed4 t = ggt_main(i, i.uv.xy + _Time.y * _PanSpeed.xy * 0.1 + (tex2D(_DistortTex, i.uv.xy + _Time.y * _PanSpeed.zw * 0.1).rg - 0.5) * _DistortAmountXY.xy);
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
