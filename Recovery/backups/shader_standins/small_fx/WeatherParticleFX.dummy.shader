Shader "DWC/FX/Weather Particles" {
	Properties {
		[HDR] _TintColor ("_TintColor", Vector) = (1,1,1,0.15)
		_MaskTexture ("Mask Texture", 2D) = "white" {}
		_AtlasX ("Atlas X", Float) = 1
		_AtlasY ("Atlas Y", Float) = 1
		_ShaftWidth ("Shaft Width", Float) = 0.5
		_ShaftLength ("Shaft Length", Float) = 10
		_ScaleRand ("Scale random", Float) = 0
		_StretchVelocity ("Stretch Velocity", Float) = 1
		_VolScale3D ("Volume Scale 3D", Vector) = (2,2,2,1)
		_DepthFade ("Depth Fade", Float) = 4
		_EdgeFade ("Edge Fade", Float) = 4
		_CamFade ("Camera Fade", Float) = 0.25
		_LifeSpan ("Life Span X, Scale By Fade Y", Vector) = (0,0,0,0)
		_particleMovement ("ParticleMovement", Vector) = (0,-1,0,1)
		_particleChaos ("ParticleChaos", Vector) = (1,0,1,0)
		_particleSpin ("ParticleSpin", Vector) = (0,0,0,0)
		_alphaFade ("Alpha Fade Controller", Float) = 1
		[Toggle(_ATLAS_ON)] _Atlas ("Use Atlasing", Float) = 0
		[Toggle(_FAKELIGHTING_ON)] _FakeLighting ("Fake Lighting", Float) = 0
		[Toggle(_DEPTHFADE_ON)] _DoDepthFade ("Depth Fading", Float) = 0
		[Toggle(_VERTEXCOLOUR_ON)] _VertexColour ("VertexColour", Float) = 0
		[Toggle(_LOCALOBJECTSPACE_ON)] _LocalObjectSpace ("Object Space", Float) = 0
		[Toggle(_RANDOMISE_OS_ON)] _RandomiseOS ("Randomise Object Space", Float) = 0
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