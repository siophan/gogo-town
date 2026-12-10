Shader "DWC/UI/UGUI Map" {
	Properties {
		[PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
		[HideInInspector] _StencilComp ("Stencil Comparison", Float) = 8
		[HideInInspector] _Stencil ("Stencil ID", Float) = 0
		[HideInInspector] _StencilOp ("Stencil Operation", Float) = 0
		[HideInInspector] _StencilWriteMask ("Stencil Write Mask", Float) = 255
		[HideInInspector] _StencilReadMask ("Stencil Read Mask", Float) = 255
		[HideInInspector] _ColorMask ("Color Mask", Float) = 15
		[Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Use Alpha Clip", Float) = 0
		[Toggle(WRITE_TEXTUREALPHA_ON)] _WriteTextureAlpha ("Use Texture Alpha", Float) = 0
		[Toggle(DROPSHADOW_ALPHA_ON)] _DropShadow ("Use Drop Shadow from texture Alpha", Float) = 0
		_LodBias ("LodBias", Float) = -0.5
		_ScaleBias ("Scale and Bias", Vector) = (1,1,0,0)
	}
	// Recovered from all eight original DXBC variants and serialized pass state.
 SubShader {
  Tags {"Queue"="Transparent" "IgnoreProjector"="true" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="true"}
  Stencil {Ref [_Stencil] ReadMask [_StencilReadMask] WriteMask [_StencilWriteMask] CompFront [_StencilComp] PassFront [_StencilOp] CompBack Always PassBack Keep}
  Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
  Blend SrcAlpha OneMinusSrcAlpha
  ColorMask [_ColorMask]
  Pass {
   CGPROGRAM
   #pragma target 4.0
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
   #pragma multi_compile_local _ UNITY_UI_ALPHACLIP
   #pragma multi_compile_local _ DROPSHADOW_ALPHA_ON
   #include "UnityCG.cginc"
   sampler2D _MainTex;float4 _MainTex_ST,_MainTex_TexelSize,_ClipRect;
   struct appdata {float4 vertex:POSITION;float4 color:COLOR;float2 uv:TEXCOORD0;};
   struct v2f {float4 vertex:SV_POSITION;float4 color:COLOR;float2 uv:TEXCOORD0;float4 localPosition:TEXCOORD1;};
   v2f vert(appdata v){v2f o;o.vertex=UnityObjectToClipPos(float4(v.vertex.xyz,1));o.color=v.color;o.uv=v.uv;o.localPosition=v.vertex;return o;}
   float4 frag(v2f i):SV_Target {
    float2 uv=i.uv*_MainTex_ST.xy+_MainTex_ST.zw;
    float2 shifted=uv-_MainTex_TexelSize.xy*.5f;
    float2 cell=shifted*_MainTex_TexelSize.zw;
    float2 footprint=abs(ddx_coarse(cell))+abs(ddy_coarse(cell));
    float2 centre=frac(cell)-.5f;
    float2 sampleUV=shifted+(saturate(centre/footprint)-centre)*_MainTex_TexelSize.xy;
    float2 lod=log2(footprint)-.5f;
    float4 sampled=tex2Dlod(_MainTex,float4(sampleUV,0,min(lod.x,lod.y)));
    float3 colour=(sampled.rgb*.5f+.5f)*float3(.6f,.7f,1.0f);
    #ifdef DROPSHADOW_ALPHA_ON
    float total=0.0f;
    [loop]for(int n=1;n<6;n++){float2 neighbour=uv+((float)n*_MainTex_TexelSize.xy)*.333f;total+=saturate(tex2D(_MainTex,neighbour).a-sampled.a);}
    float light=1.0f-total*.2f;colour*=light*light*.8f+.2f;
    #endif
    float4 output=float4(colour,1.0f)*i.color;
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
