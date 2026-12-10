Shader "DWC/FX/Animated Screen" {
	Properties {
		[HDR] _TintColor ("_TintColor", Vector) = (1,1,1,1)
		[Toggle(_VERTEXCOLOUR_ON)] _VertexColour ("Use VertexColour", Float) = 0
		_AnimTex ("Anim Tex", 2D) = "black" {}
		[Toggle(_ANIMLINEAR_ON)] _AnimIsLinear ("Use 0...1 anim space", Float) = 0
		_Layer1Tex ("Layer 1 Tex", 2D) = "white" {}
		_Layer1Params ("L1 Param: xy=TC scale, zw=TC scroll", Vector) = (1,1,0,0)
		_Layer1AnimParams ("L1 Anim: xy=UV pos, z=U speed, w=anim scale", Vector) = (0,0.875,1,1)
		[Toggle(_LAYER2_ON)] _Layer2 ("Use Layer 2", Float) = 0
		_Layer2Tex ("Layer 2 Tex", 2D) = "white" {}
		_Layer2Params ("L2 Param: xy=TC scale, zw=TC scroll", Vector) = (1,1,0,0)
		_Layer2AnimParams ("L2 Anim: xy=UV pos, z=U speed, w=anim scale", Vector) = (0,0.625,1,1)
		[Toggle(_LAYER3_ON)] _Layer3 ("Use Layer 3", Float) = 0
		_Layer3Tex ("Layer 3 Tex", 2D) = "white" {}
		_Layer3Params ("L3 Param: xy=TC scale, zw=TC scroll", Vector) = (1,1,0,0)
		_Layer3AnimParams ("L3 Anim: xy=UV pos, z=U speed, w=anim scale", Vector) = (0,0.375,1,1)
		[Toggle(_LAYER4_ON)] _Layer4 ("Use Layer 4", Float) = 0
		_Layer4Tex ("Layer 4 Tex", 2D) = "white" {}
		_Layer4Params ("L4 Param: xy=TC scale, zw=TC scroll", Vector) = (1,1,0,0)
		_Layer4AnimParams ("L4 Anim: xy=UV pos, z=U speed, w=anim scale", Vector) = (0,0.125,1,1)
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