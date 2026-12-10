Shader "DWC/FX/Lightshafts" {
	Properties {
		[HDR] _TintColor ("_TintColor", Vector) = (1,1,1,0.15)
		_MaskTexture ("Mask Texture", 2D) = "white" {}
		_ShaftWidth ("Shaft Width", Float) = 0.5
		_ShaftLength ("Shaft Length", Float) = 10
		_DepthFade ("Depth Fade", Float) = 4
		_CamFade ("Camera Fade", Float) = 0.25
		_VolSize ("Volume Size", Vector) = (16,8,0,0)
		[Toggle(_LOCALMODE_ON)] _LocalMode ("Local Object Mode", Float) = 0
		[Toggle(_VERTEXCOLOUR_ON)] _VertexColour ("VertexColour", Float) = 0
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