Shader "DWC/FX/Transparent clip" {
	Properties {
		[Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 0
		_MainTex ("Particle Texture", 2D) = "white" {}
		_InvFade ("Depth alpha fade", Float) = 0.25
		_ClipDist ("Clip distance", Range(0.001, 16)) = 0.001
		_AlphaMul ("AlphaMul", Float) = 1
		_AlphaOffset ("AlphaOffset", Float) = 0
		[HDR] _ColMul ("Colour tint", Vector) = (1,1,1,1)
		_ScrollParams ("ScrollParams", Vector) = (0.5,0.5,0.5,0.5)
		[PerRendererData] _ScrollPhaseOffset ("ScrollPhaseOffset", Float) = 0
		[PerRendererData] _PostAlphaMul ("PostAlphaMul", Float) = 1
		[Toggle(_DEPTHALPHAFADE_ON)] _DepthAlphaFadeOn ("Depth Alpha fading Toggle", Float) = 0
		[Toggle(_VERTEXCOLOUR_ON)] _VertexColourOn ("VertexColour Toggle", Float) = 0
		[Toggle(_SCROLLPARAMS_ON)] _ScrollParamsOn ("ScrollParams Toggle", Float) = 0
		[Toggle(_FAKE_LIT_ON)] _FakeLitOn ("FakeLit Toggle", Float) = 0
		[Toggle(_FAKE_EDGE_FADE_ON)] _EdgeFadeOn ("Edge Fade Toggle", Float) = 0
		_EdgeFadeParams ("Edge fade Params, dot xy, mul z, sub w", Vector) = (1,1,1,0)
		[KeywordEnum(None, Normals, ObjectSpace, UVWarp, NormalsWorldSpace)] _DisplacementMode ("Displacement mode", Float) = 0
		_DisplaceTex ("Displacement Texture", 2D) = "white" {}
		_DisplaceParam ("Displacement Params", Vector) = (1,1,1,0)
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