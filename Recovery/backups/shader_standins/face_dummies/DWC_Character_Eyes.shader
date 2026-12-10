Shader "Shader Graphs/DWC_Character_Eyes" {
	Properties {
		_Metallic ("Metallic", Range(0, 1)) = 0
		_Smoothnes ("Smoothnes", Range(0, 1)) = 0
		_VertexWarp_Scale ("VertexWarp_Scale", Vector) = (0,0,1,0)
		_VertexWarp_Pos ("VertexWarp_Pos", Vector) = (0,0,0,0)
		_VertexWarp_Rotate ("VertexWarp_Rotate", Float) = 0
		[NoScaleOffset] _EyeTexture ("EyeTexture", 2D) = "white" {}
		_ViewOffset ("ViewOffset", Float) = 0
		_ScleraColor ("_ScleraColor", Vector) = (0.9433962,0.8896926,0.8410466,1)
		_IrisColor ("_IrisColor", Vector) = (0.259434,1,0.9920995,1)
		_PupilColor ("_PupilColor", Vector) = (0,0,0,1)
		_EyebrowColour ("_EyebrowColour", Vector) = (0.1415094,0.08610714,0.08610714,1)
		_OffsetScalePupil ("OffsetScalePupil", Vector) = (-0.5,-0.5,1,0)
		_EyeParams ("EyeParams", Vector) = (0.3,0.55,1,1)
		_EyeColourOverride ("_EyeColourOverride", Vector) = (1,0,0,1)
		[Toggle(_DISABLERIGHTEYE)] _DISABLERIGHTEYE ("DisableRightEye", Float) = 0
		_CameraFacingNormals ("CameraFacingNormals", Float) = 0
		[HideInInspector] _WorkflowMode ("_WorkflowMode", Float) = 1
		[HideInInspector] _CastShadows ("_CastShadows", Float) = 0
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
		[HideInInspector] _ZWriteControl ("_ZWriteControl", Float) = 2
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