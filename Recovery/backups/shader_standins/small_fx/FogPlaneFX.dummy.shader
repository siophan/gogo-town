Shader "DWC/FX/Fog Plane" {
	Properties {
		[HDR] _TintColor ("_TintColor", Vector) = (1,1,1,0.15)
		_DepthFade ("Depth Fade", Float) = 4
		_CamFade ("Camera Fade", Float) = 0.25
		_FadePow ("Fade Pow", Float) = 1
		[Toggle(_VERTEXCOLOUR_ON)] _VertexColour ("Use VertexColour", Float) = 0
		[Toggle(_USETEXTURE_ON)] _Texturing ("Use Texturing (uv mask)", Float) = 0
		_MaskTexture ("Mask Texture", 2D) = "white" {}
		[Toggle(_USETEXTUREFX_ON)] _Texturing2 ("Use Texturing (FX)", Float) = 0
		_FXTexture ("FX Texture (r=col, g=depthbias)", 2D) = "white" {}
		_TexFXParams1 ("Texture FX1 scale/pan", Vector) = (0.95,0.96,-0.1,-1)
		_TexFXParams2 ("Texture FX2 scale/pan", Vector) = (1.05,1.06,0.1,1)
		[HDR] _TintColor2 ("_TintColor2 (texture)", Vector) = (1,0,0.5,0.15)
		[Toggle(_USEANGLEFADE_ON)] _AngleFade ("Use Angle Fade", Float) = 0
		_AngleFadePow ("Angle Fade Pow", Float) = 1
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