Shader "DWC/FX/Bubble Billboard Particles" {
	Properties {
		[HDR] _TintColor ("_TintColor", Vector) = (1,1,1,0.15)
		_MaskTexture ("Mask Texture", 2D) = "white" {}
		_ShaftWidth ("Shaft Width", Float) = 0.5
		_ShaftLength ("Shaft Length", Float) = 10
		_DepthFade ("Depth Fade", Float) = 4
		_particleAnim ("Anim: xy lifeTime range", Vector) = (0.5,1,0,1)
		_particleMovement ("Move: xyz dest, w range", Vector) = (0,-1,0,1)
		_particleChaos ("ParticleChaos", Vector) = (1,0,1,0)
		_particleSquash ("Squash and stretch", Vector) = (0,0,0,0)
		_alphaFade ("Alpha Fade Controller", Float) = 1
		[Toggle(_VERTEXCOLOUR_ON)] _VertexColour ("VertexColour", Float) = 0
		[Toggle(_LOCALSPACE_ON)] _LocalSpace ("Local Object Space", Float) = 0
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