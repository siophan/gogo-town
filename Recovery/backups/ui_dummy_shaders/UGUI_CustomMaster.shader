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
	//DummyShaderTextExporter
	SubShader{
		Tags { "RenderType"="Opaque" }
		LOD 200

		Pass
		{
			HLSLPROGRAM
			#pragma vertex vert
			#pragma fragment frag

			float4x4 unity_ObjectToWorld;
			float4x4 unity_MatrixVP;
			float4 _MainTex_ST;

			struct Vertex_Stage_Input
			{
				float4 pos : POSITION;
				float2 uv : TEXCOORD0;
			};

			struct Vertex_Stage_Output
			{
				float2 uv : TEXCOORD0;
				float4 pos : SV_POSITION;
			};

			Vertex_Stage_Output vert(Vertex_Stage_Input input)
			{
				Vertex_Stage_Output output;
				output.uv = (input.uv.xy * _MainTex_ST.xy) + _MainTex_ST.zw;
				output.pos = mul(unity_MatrixVP, mul(unity_ObjectToWorld, input.pos));
				return output;
			}

			Texture2D<float4> _MainTex;
			SamplerState sampler_MainTex;
			float4 _Color;

			struct Fragment_Stage_Input
			{
				float2 uv : TEXCOORD0;
			};

			float4 frag(Fragment_Stage_Input input) : SV_TARGET
			{
				return _MainTex.Sample(sampler_MainTex, input.uv.xy) * _Color;
			}

			ENDHLSL
		}
	}
}