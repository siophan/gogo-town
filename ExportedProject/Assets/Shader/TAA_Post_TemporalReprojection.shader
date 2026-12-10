Shader "TAA/Post/TemporalReprojection"
{
    Properties { _MainTex ("Base (RGB)", 2D) = "white" {} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex ReprojectionVertex
            #pragma fragment Resolve
            #pragma multi_compile_local_fragment _ AAQUALITY_MEDIUM AAQUALITY_HIGH
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            TEXTURE2D_X(_MainTex);
            TEXTURE2D_X(_CameraDepthTexture);
            TEXTURE2D_X(_GBuffer1);
            TEXTURE2D_X(_PrevTex);
            float4 _MainTex_TexelSize, _Corner, _Params1;
            float4x4 _PrevClipFromView;

            struct ReprojectionVaryings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float2 ray : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            ReprojectionVaryings ReprojectionVertex(Attributes input)
            {
                ReprojectionVaryings output;
                Varyings v=Vert(input);
                UNITY_TRANSFER_VERTEX_OUTPUT_STEREO(v,output);
                output.positionCS=v.positionCS;
                output.uv=v.texcoord;
                output.ray=(2*v.texcoord-1)*_Corner.xy;
                return output;
            }

            float3 Resolve(ReprojectionVaryings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 uv=input.uv;
                float rawDepth=SAMPLE_TEXTURE2D_X(_CameraDepthTexture,sampler_PointClamp,uv).r;
                float depth=LinearEyeDepth(rawDepth,_ZBufferParams);
                float4 previousClip=mul(_PrevClipFromView,float4(float3(input.ray,1)*depth,1));
                float2 previousUV=0.5*(previousClip.xy/previousClip.w)+0.5;
                float motion=length(uv-previousUV);
                float currentWeight=0.08+0.253*saturate(motion*2048);
                float previousMask=SAMPLE_TEXTURE2D_X(_GBuffer1,sampler_PointClamp,previousUV).a;
                float currentMask=SAMPLE_TEXTURE2D_X(_GBuffer1,sampler_PointClamp,uv).a;
                float support=saturate(_Params1.w/(motion*_Params1.z*depth+1.0/1024.0));
                float2 stepUV=_MainTex_TexelSize.xy*(0.666+0.334*((min(currentMask,previousMask)>=0.5)?support:0));
                float3 history=SAMPLE_TEXTURE2D_X(_PrevTex,sampler_LinearClamp,previousUV).rgb;
                float3 current=SAMPLE_TEXTURE2D_X(_MainTex,sampler_PointClamp,uv).rgb;
                float3 lower,upper;
                #if defined(AAQUALITY_MEDIUM) || defined(AAQUALITY_HIGH)
                    lower=upper=current;
                    float3 sum=0, sumSq=0;
                    [unroll] for(int y=-1;y<=1;y++)
                    {
                        [unroll] for(int x=-1;x<=1;x++)
                        {
                            float3 sampleColour=SAMPLE_TEXTURE2D_X(_MainTex,sampler_PointClamp,uv+float2(x,y)*stepUV).rgb;
                            lower=min(lower,sampleColour);
                            upper=max(upper,sampleColour);
                            sum+=sampleColour;
                            sumSq+=sampleColour*sampleColour;
                        }
                    }
                    #if defined(AAQUALITY_HIGH)
                        float3 mean=sum/9;
                        float3 deviation=0.9*sqrt(abs(sumSq/9-mean*mean));
                        lower=max(lower,mean-deviation);
                        upper=min(upper,mean+deviation);
                    #endif
                #else
                    float3 a=SAMPLE_TEXTURE2D_X(_MainTex,sampler_LinearClamp,uv-stepUV).rgb;
                    float3 b=SAMPLE_TEXTURE2D_X(_MainTex,sampler_LinearClamp,uv+stepUV).rgb;
                    float3 c=SAMPLE_TEXTURE2D_X(_MainTex,sampler_LinearClamp,uv+float2(stepUV.x,-stepUV.y)).rgb;
                    float3 d=SAMPLE_TEXTURE2D_X(_MainTex,sampler_LinearClamp,uv+float2(-stepUV.x,stepUV.y)).rgb;
                    lower=min(min(a,b),min(c,d));
                    upper=max(max(a,b),max(c,d));
                #endif
                return lerp(clamp(history,lower,upper),current,currentWeight);
            }
            ENDHLSL
        }
    }
}
