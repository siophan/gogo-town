Shader "Shader Graphs/DWC_ConstructionPreviewTopo" {
	Properties {
		_RimMul ("RimMul", Float) = 0.1
		[HDR] _EmissionColor ("_EmissionColor", Vector) = (0,0,0,0)
		[Toggle(_USETWOSIDEDLIGHTING)] _USETWOSIDEDLIGHTING ("UseTwoSidedLighting", Float) = 0
		_AlphaClipping ("_AlphaClipping", Range(0, 1)) = 0.5
		_HologramLineAnimSpeed ("HologramLineAnimSpeed", Float) = 1
		_HologramLineSize ("HologramLineSize", Float) = 1
		_Params_Time ("Params_Time", Vector) = (12,8,16,0)
		_Params_Scaling ("Params_Scaling", Vector) = (80,-110,220,0)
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