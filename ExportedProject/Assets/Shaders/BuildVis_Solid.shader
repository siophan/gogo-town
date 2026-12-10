Shader "DWC/BuildVis Solid" {
	Properties {
		[HDR] _TintColor ("Base Color", Vector) = (0.5,0.6,0.7,1)
		[HDR] _SubColor ("Line Color", Vector) = (1,1,1,1)
		_MaskTexture ("Mask Texture", 2D) = "white" {}
		_DepthFadeBehind ("Depth Fade Behind", Vector) = (0,1,0.5,0)
		[Toggle(_CHEAPLIT_ON)] _CheapLit ("Is Cheap Lit", Float) = 0
		[Toggle(_VERTEXCOLOUR_ON)] _VertexColour ("Use VertexColour", Float) = 0
		[Toggle(_USETEXTURE_ON)] _Texturing ("Use Texturing", Float) = 0
		[Toggle(_LINESCROLL_ON)] _LineScroll ("Use Line Scroll (G=Phase)", Float) = 0
		_LineParams ("LineParams: x=speed y=repeat z=bais ", Vector) = (8,16,8,0)
		[Toggle(_EXTRASYMBOL_ON)] _ExtraSymbol ("Use Extra Symbol (B)", Float) = 0
		[HDR] _SymbolColor ("Symbol Color", Vector) = (1,1,1,1)
		[Toggle(_USEFADEPOSITION_ON)] _UseFadePos ("Use Fade Position (Code set)", Float) = 0
		_FadePosParams ("_FadePosParams", Vector) = (8,1,0,0)
	}
	//DummyShaderTextExporter
	SubShader{
		Tags { "RenderType" = "Opaque" }
		LOD 200

		Pass
		{
			HLSLPROGRAM
			#pragma vertex vert
			#pragma fragment frag

			float4x4 unity_ObjectToWorld;
			float4x4 unity_MatrixVP;

			struct Vertex_Stage_Input
			{
				float4 pos : POSITION;
			};

			struct Vertex_Stage_Output
			{
				float4 pos : SV_POSITION;
			};

			Vertex_Stage_Output vert(Vertex_Stage_Input input)
			{
				Vertex_Stage_Output output;
				output.pos = mul(unity_MatrixVP, mul(unity_ObjectToWorld, input.pos));
				return output;
			}

			float4 frag(Vertex_Stage_Output input) : SV_TARGET
			{
				return float4(1.0, 1.0, 1.0, 1.0); // RGBA
			}

			ENDHLSL
		}
	}
}