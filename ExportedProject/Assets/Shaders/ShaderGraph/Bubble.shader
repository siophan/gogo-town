Shader "Shader Graphs/Bubble" {
	Properties {
		[NoScaleOffset] _BubbleFieldTex ("BubbleFieldTex", 2D) = "white" {}
		[NoScaleOffset] _ReflectionTex ("ReflectionTex", 2D) = "white" {}
		_warpAmount ("warpAmount", Float) = 0.1
		_warpScale ("warpScale", Float) = 0.25
		_NormalScale ("NormalScale", Float) = 1
		[HDR] _TintColor ("TintColor", Vector) = (4,4,4,0)
		[HDR] _FillSolidColor ("FillSolidColor", Vector) = (0.7098039,0.4980392,1,0.2509804)
		[Toggle(_NORMALMAPPING)] _NORMALMAPPING ("NormalMapping", Float) = 0
		[Normal] _NormalMap ("NormalMap", 2D) = "bump" {}
		[HideInInspector] _QueueOffset ("_QueueOffset", Float) = 0
		[HideInInspector] _QueueControl ("_QueueControl", Float) = -1
		[HideInInspector] [NoScaleOffset] unity_Lightmaps ("unity_Lightmaps", 2DArray) = "" {}
		[HideInInspector] [NoScaleOffset] unity_LightmapsInd ("unity_LightmapsInd", 2DArray) = "" {}
		[HideInInspector] [NoScaleOffset] unity_ShadowMasks ("unity_ShadowMasks", 2DArray) = "" {}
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
	Fallback "Hidden/Shader Graph/FallbackError"
	//CustomEditor "UnityEditor.ShaderGraph.GenericShaderGraphMaterialGUI"
}