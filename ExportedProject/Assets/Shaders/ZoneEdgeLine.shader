Shader "DWC/Zone Edge Line" {
	Properties {
		[HDR] _TintColor ("Tint Color", Vector) = (0.4270608,1,0,0.5372549)
		_FadeMin ("Fade Min", Float) = 0.5
		_FadeMax ("Fade Max", Float) = 0
		_DepthFade ("Depth Fade", Float) = 2
		_DepthOffset ("Depth Offset", Float) = 2
		_SurfaceFade ("Surface Fade", Float) = 2
		_SurfaceOffset ("Surface Offset", Float) = 2
		[Toggle(_VERTEXCOLOUR_ON)] _VertexColour ("Vertex Colour", Float) = 0
		[Toggle(_EDGEFADE_ON)] _EdgeFade ("Edge Fade", Float) = 1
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