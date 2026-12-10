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

			struct Fragment_Stage_Input
			{
				float2 uv : TEXCOORD0;
			};

			float4 frag(Fragment_Stage_Input input) : SV_TARGET
			{
				return _MainTex.Sample(sampler_MainTex, input.uv.xy);
			}

			ENDHLSL
		}
	}
}