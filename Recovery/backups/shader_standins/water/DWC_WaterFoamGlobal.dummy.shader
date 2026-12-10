Shader "Shader Graphs/DWC_WaterFoamGlobal" {
	Properties {
		_Pan1xy2zw ("_Pan1xy2zw", Vector) = (0.1,0.15,0.15,0.1)
		_Scale1xy2zw ("_Scale1xy2zw", Vector) = (0.1,0.15,0.15,0.1)
		[NoScaleOffset] _WaterMap ("_WaterMap", 2D) = "white" {}
		_PanSideOn ("_PanSideOn", Float) = 0.5
		_ScaleSideOn ("_ScaleSideOn", Float) = 0.125
		[Toggle(_USEVERTEXCOLORS)] _USEVERTEXCOLORS ("_UseVertexColors", Float) = 0
		[Toggle(_SUPPORTSWATERFALL)] _SUPPORTSWATERFALL ("_SupportsWaterfall", Float) = 0
		_SideOnSpatialVariations ("_SideOnSpatialVariations", Vector) = (1.570796,-4,0,0)
		[HDR] _AlbedoColor ("_AlbedoColor", Vector) = (0.4764151,0.8057319,1,1)
		[HDR] _TransColor ("_TransColor", Vector) = (0.2216981,1,0.6094397,1)
		_Metal ("_Metal", Range(0, 1)) = 0
		_NormalWeight ("_NormalWeight", Float) = 1
		_HeightWeight ("_HeightWeight", Float) = 1
		_SubDistort ("_SubDistort", Float) = 0.05
		_Smoothness ("_Smoothness", Range(0, 1)) = 0.333
		_AlphaClipping ("_AlphaClipping", Range(0, 1)) = 0.5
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