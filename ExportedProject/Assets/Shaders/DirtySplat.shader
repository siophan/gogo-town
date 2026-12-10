Shader "DWC/FX/Dirty Splat" {
	Properties {
		[HDR] _TintColor ("_TintColor", Vector) = (1,1,1,0.15)
		_MaskTexture ("Mask Texture", 2D) = "white" {}
		_AtlasTilesX ("Atlas Tiles X", Float) = 2
		_AtlasTilesY ("Atlas Tiles Y", Float) = 2
		_AtlasOffsetX ("Atlas offset X", Float) = 0
		_AtlasOffsetY ("Atlas offset Y", Float) = 0
		[Toggle(_PARTICLESUPPORT)] _particleSupport ("Is Particle Material?", Float) = 0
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