Shader "DWC/UI/UGUI Common FX" {
	Properties {
		[PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
		[HDR] _Color ("Tint", Vector) = (1,1,1,1)
		[HideInInspector] _StencilComp ("Stencil Comparison", Float) = 8
		[HideInInspector] _Stencil ("Stencil ID", Float) = 0
		[HideInInspector] _StencilOp ("Stencil Operation", Float) = 0
		[HideInInspector] _StencilWriteMask ("Stencil Write Mask", Float) = 255
		[HideInInspector] _StencilReadMask ("Stencil Read Mask", Float) = 255
		[HideInInspector] _ColorMask ("Color Mask", Float) = 15
		[Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Use Alpha Clip", Float) = 0
		[Toggle(USE_TEXCOORD_ZW)] _UseTexCoordZW ("Use Texcoord ZW", Float) = 0
		[Toggle(USE_ZW_AS_TEXCOORD_SCREEN)] _ZWAsTexCoordScreen ("ZW as Texcoord Screen", Float) = 0
		[Toggle(USE_MAINTC_ON_FXM)] _UseMainTCOnFXM ("Use main texcoords on FXM", Float) = 0
		[Toggle(USE_FXT_ALPHA)] _UseFXTAlpha ("Use FXT alpha", Float) = 0
		[Toggle(USE_POLARCOORDS)] _UsePolarCoords ("Use Polar Coords", Float) = 0
		_LodBias ("LodBias", Float) = -1
		_FXMap ("FXM: FX Map", 2D) = "white" {}
		_FXMapScrollParams ("FXM: xy:Scroll, z:distort FXT", Vector) = (0,0,0,0)
		_FXTexture ("FXT: FX Texture", 2D) = "black" {}
		_FXTextureScrollParams ("FXT: xy:Scroll, z:blendType, w:premul", Vector) = (0,0,0,0)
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
            #pragma shader_feature_local USE_TEXCOORD_ZW
            #pragma shader_feature_local USE_ZW_AS_TEXCOORD_SCREEN
            #pragma shader_feature_local USE_MAINTC_ON_FXM
            #pragma shader_feature_local USE_FXT_ALPHA
            #pragma shader_feature_local USE_POLARCOORDS
			#include "GGT_UICommon.cginc"
            float4 _Color;
            float _UseTexCoordZW;
            float _ZWAsTexCoordScreen;
            float _UseMainTCOnFXM;
            float _UseFXTAlpha;
            float _UsePolarCoords;
            float _LodBias;
            sampler2D _FXMap;
            float4 _FXMap_ST;
            float4 _FXMapScrollParams;
            sampler2D _FXTexture;
            float4 _FXTexture_ST;
            float4 _FXTextureScrollParams;

			fixed4 frag(ggt_v2f i) : SV_Target {
                fixed4 t = ggt_main(i, i.uv.xy);
                half4 c = t * i.color * _Color;
                float2 fxuv = i.uv.xy;
                #if defined(USE_ZW_AS_TEXCOORD_SCREEN)
                fxuv = ggt_screen_uv(i, 1);
                #elif defined(USE_TEXCOORD_ZW)
                fxuv = i.uv.zw;
                #endif
                #ifdef USE_POLARCOORDS
                float2 d = fxuv - 0.5;
                fxuv = float2(atan2(d.y, d.x) / 6.2831853 + 0.5, pow(saturate(length(d) * 2), 1));
                #endif
                half4 fxm = tex2D(_FXMap, i.uv.xy * _FXMap_ST.xy + _FXMap_ST.zw + _Time.y * _FXMapScrollParams.xy);
                fxuv = fxuv * _FXTexture_ST.xy + _FXTexture_ST.zw + _Time.y * _FXTextureScrollParams.xy
                     + (fxm.rg - 0.5) * _FXMapScrollParams.z;
                half4 fx = tex2D(_FXTexture, fxuv);
                #ifdef USE_FXT_ALPHA
                c.rgb *= fx.rgb; c.a *= fx.a;
                #else
                c.rgb += fx.rgb * fx.a * c.a;
                #endif
				return ggt_finish(i, c);
			}
			ENDCG
		}
	}
	Fallback "UI/Default"
}
