// Recovered from original DWC/Map/MapIconQuad DXBC and serialized pass state.
// Original programs and SHA manifest accompany this file; no validation-only rendering contract.
Shader "DWC/Map/MapIconQuad" {
 Properties { _MainTex("Icon Texture",2D)="white"{} }
 SubShader {
  Tags { "IgnoreProjector"="true" "Queue"="Transparent" "RenderType"="Transparent" }
  Cull Off ZWrite Off ZTest Always
  Blend SrcAlpha OneMinusSrcAlpha
  Pass {
   Name "ICON"
   CGPROGRAM
   #pragma target 3.5
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_instancing
   #include "UnityCG.cginc"
   sampler2D _MainTex; float4 _MainTex_ST;
   UNITY_INSTANCING_BUFFER_START(Props)
   UNITY_DEFINE_INSTANCED_PROP(float4,_Color)
   UNITY_INSTANCING_BUFFER_END(Props)
   struct appdata {float4 vertex:POSITION;float2 uv:TEXCOORD0;UNITY_VERTEX_INPUT_INSTANCE_ID};
   struct v2f {float4 position:SV_POSITION;float2 uv:TEXCOORD0;UNITY_VERTEX_INPUT_INSTANCE_ID};
   v2f vert(appdata v){
    UNITY_SETUP_INSTANCE_ID(v);v2f o;UNITY_TRANSFER_INSTANCE_ID(v,o);
    o.position=UnityObjectToClipPos(float4(v.vertex.xyz,1.0f));
    o.uv=v.uv*_MainTex_ST.xy+_MainTex_ST.zw;return o;
   }
   float4 frag(v2f i):SV_Target {
    UNITY_SETUP_INSTANCE_ID(i);float4 colour=UNITY_ACCESS_INSTANCED_PROP(Props,_Color);
    return tex2D(_MainTex,i.uv)*colour;
   }
   ENDCG
  }
  Pass {
   Name "PING"
   CGPROGRAM
   #pragma target 3.5
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_instancing
   #include "UnityCG.cginc"
   sampler2D _MainTex; float4 _MainTex_ST;
   UNITY_INSTANCING_BUFFER_START(PingProps)
   UNITY_DEFINE_INSTANCED_PROP(float4,_Color)
   UNITY_INSTANCING_BUFFER_END(PingProps)
   struct appdata {float4 vertex:POSITION;float2 uv:TEXCOORD0;UNITY_VERTEX_INPUT_INSTANCE_ID};
   struct v2f {float4 position:SV_POSITION;float2 uv:TEXCOORD0;UNITY_VERTEX_INPUT_INSTANCE_ID};
   v2f vert(appdata v){
    UNITY_SETUP_INSTANCE_ID(v);v2f o;UNITY_TRANSFER_INSTANCE_ID(v,o);
    float phase=frac(_Time.y*0.286000013f);v.vertex.xy*=min(phase*1.16686118f,1.0f);
    o.position=UnityObjectToClipPos(float4(v.vertex.xyz,1.0f));
    o.uv=v.uv*_MainTex_ST.xy+_MainTex_ST.zw;return o;
   }
   float4 frag(v2f i):SV_Target {
    UNITY_SETUP_INSTANCE_ID(i);float4 colour=UNITY_ACCESS_INSTANCED_PROP(PingProps,_Color);
    float phase=frac(_Time.y*0.286000013f);
    float fall=1.0f-(phase-0.286000013f)*1.75131357f;
    float wave=phase<0.286000013f?phase*3.49650335f:(phase<0.856999993f?fall:0.0f);
    float inverse=1.0f-wave;float alpha=1.0f-inverse*inverse;
    return float4(colour.rgb,alpha*tex2D(_MainTex,i.uv).a*colour.a);
   }
   ENDCG
  }
 }
}
