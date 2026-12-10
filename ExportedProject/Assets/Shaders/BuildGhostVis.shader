Shader "DWC/Building Ghost Visualisation" {
	Properties {
		[HDR] _TintColor ("_TintColor", Vector) = (0.4270608,1,0,0.5372549)
		_Texture0 ("Texture 0", 2D) = "white" {}
		_FadeMax ("FadeMax", Float) = 0
		_DepthFade ("DepthFade", Float) = 2
		_DepthOffset ("DepthOffset", Float) = 2
		_FadeMin ("FadeMin", Float) = 0.5
		_EdgeFade ("Edge Fade", Float) = 1
		[Toggle(_PLAYERDISTFADE_ON)] _PlayerDistFadeToggle ("Player distance fade?", Float) = 0
		_PlayerDistFade ("Distance from player to fade", Float) = 4
		_panX ("Pan X", Float) = 0.25
		_panY ("Pan Y", Float) = 0
		_rotationF ("Rotation G Channel", Float) = 0.7853982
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
	//CustomEditor "ASEMaterialInspector"
}