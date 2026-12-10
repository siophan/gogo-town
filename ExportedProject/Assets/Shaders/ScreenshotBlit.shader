Shader "DWC/ScreenshotBlit"
{
    SubShader
    {
        Pass
        {
            Cull Off
            ZWrite Off
            ZTest Always

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"

            sampler2D _CustomBlitTex;
            float4 _CustomBlitOffsetScale;

            struct VertexData
            {
                float4 position : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float2 uv : TEXCOORD0;
                float4 position : SV_POSITION;
            };

            Varyings Vert(VertexData input)
            {
                Varyings output;
                output.position = UnityObjectToClipPos(input.position);
                output.uv = input.uv;
                return output;
            }

            float4 Frag(Varyings input) : SV_Target
            {
                float2 uv = input.uv * _CustomBlitOffsetScale.xy + _CustomBlitOffsetScale.zw;
                return tex2D(_CustomBlitTex, uv);
            }
            ENDHLSL
        }
    }
}
