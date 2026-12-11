Shader "DWC/UI/UGUI Map Overlay" {
	Properties {
		[PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
		[HideInInspector] _StencilComp ("Stencil Comparison", Float) = 8
		[HideInInspector] _Stencil ("Stencil ID", Float) = 0
		[HideInInspector] _StencilOp ("Stencil Operation", Float) = 0
		[HideInInspector] _StencilWriteMask ("Stencil Write Mask", Float) = 255
		[HideInInspector] _StencilReadMask ("Stencil Read Mask", Float) = 255
		[HideInInspector] _ColorMask ("Color Mask", Float) = 15
		_FXTex ("FX Texture", 2D) = "white" {}
		[Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Use Alpha Clip", Float) = 0
		[Toggle(WRITE_TEXTUREALPHA_ON)] _WriteTextureAlpha ("Use Texture Alpha", Float) = 0
		_LodBias ("LodBias", Float) = -0.5
		_ScaleBias ("Scale and Bias", Vector) = (1,1,0,0)
	}
	// Recovered from all eight original DXBC keyword variants and serialized pass state.
 SubShader {
  Tags {"Queue"="Transparent" "IgnoreProjector"="true" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="true"}
  Stencil {Ref [_Stencil] ReadMask [_StencilReadMask] WriteMask [_StencilWriteMask] CompFront [_StencilComp] PassFront [_StencilOp] CompBack Always PassBack Keep}
  Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
  Blend DstColor SrcColor
  ColorMask [_ColorMask]
  Pass {
   CGPROGRAM
   #pragma target 5.0
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
   #pragma multi_compile_local _ UNITY_UI_ALPHACLIP
   #pragma multi_compile_local _ WRITE_TEXTUREALPHA_ON
   #include "UnityCG.cginc"
   sampler2D _MainTex;sampler2D _FXTex;
   float4 _MainTex_ST,_MainTex_TexelSize,_ClipRect;
   struct appdata {float4 vertex:POSITION;float4 color:COLOR;float2 uv:TEXCOORD0;};
   struct v2f {float4 vertex:SV_POSITION;float4 color:COLOR;float2 uv:TEXCOORD0;float4 localPosition:TEXCOORD1;};
   v2f vert(appdata v){v2f o;o.vertex=UnityObjectToClipPos(float4(v.vertex.xyz,1));o.color=v.color;o.uv=v.uv;o.localPosition=v.vertex;return o;}
   float4 frag(v2f i):SV_Target {
    float2 uv=i.uv*_MainTex_ST.xy+_MainTex_ST.zw;
    float2 shifted=uv-_MainTex_TexelSize.xy*.5f;
    float2 cell=shifted/_MainTex_TexelSize.xy;
    float2 centre=frac(cell)-.5f;
    float2 footprint=(abs(ddx_coarse(cell))+abs(ddy_coarse(cell)))*3.5f;
    float2 sampleUV=shifted+(saturate(centre/footprint)-centre)*_MainTex_TexelSize.xy;
    float4 sampled=tex2Dlod(_MainTex,float4(sampleUV,0,0));
    float3 squared=sampled.rgb*sampled.rgb;
    float alpha=1;float3 colour;
    if(sampled.a>=1.0f){
     float2 fxUV=uv*_MainTex_TexelSize.zw*.5f;
     fxUV.x+=frac(_Time.y*.25f);
     float4 fx=tex2D(_FXTex,fxUV);
     colour=squared*fx.rgb*4.0f;
     #ifdef WRITE_TEXTUREALPHA_ON
     alpha=(saturate(1.0f-tex2D(_MainTex,uv).a)*.75f+.25f)*fx.a;
     #endif
    }else{
     colour=squared/(tex2D(_MainTex,uv).a*2.0f+.0001f);
     #ifdef WRITE_TEXTUREALPHA_ON
     alpha=sampled.a>0.0f?.8f:0.0f;
     #endif
    }
    #ifdef UNITY_UI_CLIP_RECT
    float2 inside=step(_ClipRect.xy,i.localPosition.xy)*step(i.localPosition.xy,_ClipRect.zw);alpha*=inside.x*inside.y;
    #endif
    #ifdef UNITY_UI_ALPHACLIP
    clip(alpha-.001f);
    #endif
    return float4(.5f+alpha*(colour*i.color.rgb-.5f),alpha);
   }
   ENDCG
  }
 }
}
