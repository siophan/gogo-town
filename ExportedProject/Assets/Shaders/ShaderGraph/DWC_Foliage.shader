Shader "Shader Graphs/DWC_Foliage" {
	Properties {
		[KeywordEnum(Billboarding, Geometry, GeometryPlantGrow)] _FOLIAGEMODE ("FoliageMode", Float) = 0
		[NoScaleOffset] _Tex ("Tex", 2D) = "white" {}
		[NoScaleOffset] [Normal] _NormalMap ("NormalMap", 2D) = "bump" {}
		[Toggle(_USETWOSIDEDLIGHTING)] _USETWOSIDEDLIGHTING ("UseTwoSidedLighting", Float) = 0
		_AlphaClipping ("_AlphaClipping", Range(0, 1)) = 0.5
		[Toggle(_USEPBRPARAMS)] _USEPBRPARAMS ("UsePBRParams", Float) = 0
		[NoScaleOffset] _PBRParamsMap ("_PBRParamsMap", 2D) = "white" {}
		_Metal ("Metal", Range(0, 1)) = 0
		_Smoothness ("Smoothness", Range(0, 1)) = 0.5
		[Toggle(_USEVERTEXCOLOR)] _USEVERTEXCOLOR ("UseVertexColor", Float) = 0
		[Toggle(_USEFRESNELRIM)] _USEFRESNELRIM ("UseFresnelRim", Float) = 0
		[HDR] _AlbedoColor ("_AlbedoColor", Vector) = (1,1,1,1)
		_BillboardSize ("BillboardSize", Float) = 1
		_Inflate ("Inflate", Float) = 0.5
		[Toggle(_USEOBJECTSPACEWINDNORMALIZATION)] _USEOBJECTSPACEWINDNORMALIZATION ("UseObjectSpaceWindNormalization", Float) = 0
		_WindScale ("WindScale", Float) = 3
		_WindSpeed ("WindSpeed", Float) = 0.25
		_WindAmount ("WindAmount", Float) = 8
		_WindObjectSway ("WindObjectSway", Float) = 0
		[NoScaleOffset] _PlantTex ("PlantTex", 2D) = "white" {}
		_PlantDeath ("PlantDeath", Range(0, 1)) = 0
		_PlantDeathSmoothness ("PlantDeathSmoothness", Range(0, 1)) = 0.5
		_PlantDeathWilt ("PlantDeathWilt", Float) = 0.1
		_PlantDeathColor ("PlantDeathColor", Vector) = (0.735849,0.6496721,0.5657707,1)
		[HideInInspector] _WorkflowMode ("_WorkflowMode", Float) = 1
		[HideInInspector] _CastShadows ("_CastShadows", Float) = 1
		[HideInInspector] _ReceiveShadows ("_ReceiveShadows", Float) = 1
		[HideInInspector] _Surface ("_Surface", Float) = 0
		[HideInInspector] _Blend ("_Blend", Float) = 0
		[HideInInspector] _AlphaClip ("_AlphaClip", Float) = 1
		[HideInInspector] _BlendModePreserveSpecular ("_BlendModePreserveSpecular", Float) = 0
		[HideInInspector] _SrcBlend ("_SrcBlend", Float) = 1
		[HideInInspector] _DstBlend ("_DstBlend", Float) = 0
		[HideInInspector] _SrcBlendAlpha ("_SrcBlendAlpha", Float) = 1
		[HideInInspector] _DstBlendAlpha ("_DstBlendAlpha", Float) = 0
		[ToggleUI] [HideInInspector] _ZWrite ("_ZWrite", Float) = 1
		[HideInInspector] _ZWriteControl ("_ZWriteControl", Float) = 0
		[HideInInspector] _ZTest ("_ZTest", Float) = 4
		[HideInInspector] _Cull ("_Cull", Float) = 2
		[HideInInspector] _AlphaToMask ("_AlphaToMask", Float) = 1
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