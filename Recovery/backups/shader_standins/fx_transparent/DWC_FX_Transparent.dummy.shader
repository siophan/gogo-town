Shader "Shader Graphs/DWC_FX_Transparent" {
	Properties {
		[HDR] _Color ("Color", Vector) = (1,1,1,1)
		[Toggle(_USEDECAYALPHA)] _USEDECAYALPHA ("UseDecayAlpha", Float) = 0
		[Toggle(_USEDEPTHALPHA)] _USEDEPTHALPHA ("UseDepthAlpha", Float) = 0
		_DepthAlpha ("_DepthAlpha", Float) = 1
		[Toggle(_USEALBEDOMAP)] _USEALBEDOMAP ("UseAlbedoMap", Float) = 0
		_AlbedoMap ("_AlbedoMap", 2D) = "white" {}
		[Toggle(_USEVERTEXCOLOR)] _USEVERTEXCOLOR ("UseVertexColor", Float) = 1
		_AlbedoColor ("_AlbedoColor", Vector) = (1,1,1,1)
		[Toggle(_USEFAKELIGHTING)] _USEFAKELIGHTING ("UseFakeLighting", Float) = 0
		[Toggle(_USELIGHTINGNORMALMAP)] _USELIGHTINGNORMALMAP ("UseLightingNormalMap", Float) = 0
		[Normal] _NormalMap ("_NormalMap", 2D) = "bump" {}
		[HideInInspector] _QueueOffset ("_QueueOffset", Float) = 0
		[HideInInspector] _QueueControl ("_QueueControl", Float) = -1
		[HideInInspector] [NoScaleOffset] unity_Lightmaps ("unity_Lightmaps", 2DArray) = "" {}
		[HideInInspector] [NoScaleOffset] unity_LightmapsInd ("unity_LightmapsInd", 2DArray) = "" {}
		[HideInInspector] [NoScaleOffset] unity_ShadowMasks ("unity_ShadowMasks", 2DArray) = "" {}
	}
	//DummyShaderTextExporter
	SubShader{
		Tags { "RenderType"="Opaque" }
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

			float4 _Color;

			float4 frag(Vertex_Stage_Output input) : SV_TARGET
			{
				return _Color; // RGBA
			}

			ENDHLSL
		}
	}
	Fallback "Hidden/Shader Graph/FallbackError"
	//CustomEditor "UnityEditor.ShaderGraph.GenericShaderGraphMaterialGUI"
}