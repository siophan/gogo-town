Shader "Shader Graphs/DWC_PBRProjection_TriCol" {
	Properties {
		[Toggle(_USETRICOLORMASKING)] _USETRICOLORMASKING ("UseTriColorMasking", Float) = 0
		_TriColor1 ("TriColor1", Vector) = (1,0,0,1)
		_TriColor2 ("TriColor2", Vector) = (0,1,0,1)
		_TriColor3 ("TriColor3", Vector) = (0,0,1,1)
		[KeywordEnum(VertexAlpha, WorldUp, WorldUpONLY)] _LAYER2_BLENDTYPE ("Layer2_BlendType", Float) = 0
		[HDR] _Layer2_ColorMultiply ("_Layer2_ColorMultiply", Vector) = (1,1,1,0)
		_Layer2_Scale ("_Layer2_Scale", Float) = 0
		_Layer2_BlendHardness ("_Layer2_BlendHardness", Float) = 4
		[Toggle(_USEALBEDOMAP)] _USEALBEDOMAP ("UseAlbedoMap", Float) = 0
		[NoScaleOffset] _AlbedoMap ("_AlbedoMap", 2D) = "white" {}
		[NoScaleOffset] _AlbedoMap_L2 ("_AlbedoMap_L2", 2D) = "white" {}
		[Toggle(_USEVERTEXCOLOR)] _USEVERTEXCOLOR ("UseVertexColor", Float) = 0
		[HDR] _AlbedoColor ("_AlbedoColor", Vector) = (1,1,1,1)
		[Toggle(_USENORMALMAP)] _USENORMALMAP ("UseNormalMap", Float) = 0
		[NoScaleOffset] [Normal] _NormalMap ("_NormalMap", 2D) = "bump" {}
		_NormalUVScale ("NormalUVScale", Float) = 1
		[NoScaleOffset] [Normal] _NormalMap_L2 ("_NormalMap_L2", 2D) = "bump" {}
		[Toggle(_USEPBRPARAMS)] _USEPBRPARAMS ("UsePBRParams", Float) = 0
		[NoScaleOffset] _PBRParamsMap ("_PBRParamsMap", 2D) = "white" {}
		[NoScaleOffset] _PBRParamsMap_L2 ("_PBRParamsMap_L2", 2D) = "white" {}
		_Metal ("_Metal", Range(0, 1)) = 0
		_Smoothness ("_Smoothness", Range(0, 1)) = 0.333
		_AlphaClipping ("_AlphaClipping", Range(0, 1)) = 0.5
		[HideInInspector] _WorkflowMode ("_WorkflowMode", Float) = 1
		[HideInInspector] _CastShadows ("_CastShadows", Float) = 1
		[HideInInspector] _ReceiveShadows ("_ReceiveShadows", Float) = 1
		[HideInInspector] _Surface ("_Surface", Float) = 0
		[HideInInspector] _Blend ("_Blend", Float) = 0
		[HideInInspector] _AlphaClip ("_AlphaClip", Float) = 0
		[HideInInspector] _BlendModePreserveSpecular ("_BlendModePreserveSpecular", Float) = 0
		[HideInInspector] _SrcBlend ("_SrcBlend", Float) = 1
		[HideInInspector] _DstBlend ("_DstBlend", Float) = 0
		[HideInInspector] _SrcBlendAlpha ("_SrcBlendAlpha", Float) = 1
		[HideInInspector] _DstBlendAlpha ("_DstBlendAlpha", Float) = 0
		[ToggleUI] [HideInInspector] _ZWrite ("_ZWrite", Float) = 1
		[HideInInspector] _ZWriteControl ("_ZWriteControl", Float) = 0
		[HideInInspector] _ZTest ("_ZTest", Float) = 4
		[HideInInspector] _Cull ("_Cull", Float) = 2
		[HideInInspector] _AlphaToMask ("_AlphaToMask", Float) = 0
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