Shader "DWC/UI/UGUI Map Icons" {
	Properties {
		[PerRendererData] _MainTex ("Icon RT Texture", 2D) = "black" {}
		[HideInInspector] _StencilComp ("Stencil Comparison", Float) = 8
		[HideInInspector] _Stencil ("Stencil ID", Float) = 0
		[HideInInspector] _StencilOp ("Stencil Operation", Float) = 0
		[HideInInspector] _StencilWriteMask ("Stencil Write Mask", Float) = 255
		[HideInInspector] _StencilReadMask ("Stencil Read Mask", Float) = 255
		[HideInInspector] _ColorMask ("Color Mask", Float) = 15
		[Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Use Alpha Clip", Float) = 0
	}
	// Recovered from all four original DXBC variants and serialized render state.
 SubShader {
  Tags {"Queue"="Transparent" "IgnoreProjector"="true" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="true"}
  Stencil {Ref [_Stencil] ReadMask [_StencilReadMask] WriteMask [_StencilWriteMask] CompFront [_StencilComp] PassFront [_StencilOp] CompBack Always PassBack Keep}
  Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
  Blend SrcAlpha OneMinusSrcAlpha
  ColorMask [_ColorMask]
  Pass {
   CGPROGRAM
   #pragma target 3.0
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
   #pragma multi_compile_local _ UNITY_UI_ALPHACLIP
   #include "UnityCG.cginc"
   sampler2D _MainTex;float4 _ClipRect;
   struct appdata {float4 vertex:POSITION;float4 color:COLOR;float2 uv:TEXCOORD0;};
   struct v2f {float4 vertex:SV_POSITION;float4 color:COLOR;float2 uv:TEXCOORD0;float4 localPosition:TEXCOORD1;};
   v2f vert(appdata v){v2f o;o.vertex=UnityObjectToClipPos(float4(v.vertex.xyz,1));o.color=v.color;o.uv=v.uv;o.localPosition=v.vertex;return o;}
   float4 frag(v2f i):SV_Target {
    float4 output=tex2D(_MainTex,i.uv)*i.color;
    #ifdef UNITY_UI_CLIP_RECT
    float2 inside=step(_ClipRect.xy,i.localPosition.xy)*step(i.localPosition.xy,_ClipRect.zw);output.a*=inside.x*inside.y;
    #endif
    #ifdef UNITY_UI_ALPHACLIP
    clip(output.a-.001f);
    #endif
    return output;
   }
   ENDCG
  }
 }
}
