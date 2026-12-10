// Shared lighting for the hand-written stand-ins of the game's Shader Graph lit family.
// The game renders these materials deferred: the GBuffer pass of the DWC graphs writes albedo, reflectivity
// (_Metal * 0.96 + 0.04), smoothness and a lighting buffer seeded with URP's indirect light, and the game's
// customised "Hidden/Universal Render Pipeline/StencilDeferred", pass "Deferred Directional Light (Lit)"
// (LIGHTQUALITY_HIGH, blend One SrcAlpha), adds sun, loxel/sky ambient and reflections and applies fog.
// GGTNativeLit is a forward translation of both (bytecode dumps: Recovery/tools/shaders/shader_dump.py).
//   ambient sky   _enviroReflection  sphere map of the sky (ReflectionDraw feature, EnviroReflectionDriver)
//   loxel light   _enviroGILX (rgb GI, w height), _enviroDirectLX (rgb), at (xz - _enviroLXParams.zw) * .xy
//                 (LXDraw feature, LXDriver)
// approx: point/spot lights (deferred punctual passes) are not added; screen-space occlusion is not applied.
#ifndef GGT_STANDIN_LIGHTING_INCLUDED
#define GGT_STANDIN_LIGHTING_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

TEXTURE2D(_enviroReflection);
TEXTURE2D(_enviroGILX);
TEXTURE2D(_enviroDirectLX);
SamplerState sampler_ggt_linear_clamp;
float4 _enviroLXParams;
float4 _FogRanges;

// time-of-day globals (TimeOfDayManager); kept for stand-ins that still read them
float4 _SkyColor, _HorizonColor;

// Direction -> sphere-map UV used by every _enviroReflection lookup in the deferred pass.
float2 GGTSphereUV(float3 d)
{
    float k = 0.5 * rsqrt(max(d.y + 1, 0.0001));
    return (d.xz * k + 0.5) * 0.666667 + 0.166667;
}

half3 GGTSampleLX(TEXTURE2D_PARAM(tex, smp), float2 xz)
{
    return SAMPLE_TEXTURE2D_LOD(tex, smp, (xz - _enviroLXParams.zw) * _enviroLXParams.xy, 0).rgb;
}

// albedo, metal, smoothness, giMul (_IDMask) and emission are what the GBuffer pass would have written.
half3 GGTNativeLit(half3 albedo, float3 n, float3 positionWS, half metal, half smoothness, half giMul, half3 emission)
{
    float3 V = GetWorldSpaceNormalizeViewDir(positionWS);
    half reflectivity = metal * 0.96 + 0.04;
    half3 diffuse = albedo * (1 - reflectivity);
    half pr = 1 - smoothness;
    half rough = max(pr * pr, 0.0078125);
    half ndv = saturate(dot(n, V));
    half fresnel = (1 - ndv) * (1 - ndv);
    fresnel *= fresnel;
    half grazing = saturate(reflectivity + smoothness);
    float3 R = reflect(-V, n);

    // ---- GBuffer pass: lighting buffer = (SH * diffuse + environment specular) * _IDMask + emission
    half3 envEnc = DecodeHDREnvironment(SAMPLE_TEXTURECUBE_LOD(unity_SpecCube0, samplerunity_SpecCube0, R, pr * (1.7 - 0.7 * pr) * 6), unity_SpecCube0_HDR);
    half3 spec0 = lerp(half3(0.04, 0.04, 0.04), albedo, metal);
    half3 gbuffer3 = (SampleSH(n) * diffuse + lerp(spec0, grazing, fresnel) * envEnc / (rough * rough + 1)) * giMul + emission;

    // ---- deferred directional pass
    Light l = GetMainLight(TransformWorldToShadowCoord(positionWS));
    half ndl = saturate(dot(n, l.direction));
    half sun = lerp(min(sqrt(4 * ndl), 1), ndl, 0.75 * (1 - rough));
    sun *= ((1 - rough) * 0.75 + 1.25) * 0.5;
    sun *= 1 + rough * ((rough - ndv) * (rough - ndv) * 4 - 0.5);
    float s = sun * l.shadowAttenuation;
    half3 sunLight = max(1 - exp(-s * l.color), 0) * l.color;

    // ambient: sky sphere (mip 3) occluded by the loxel height, loxel GI and direct loxel light
    half3 sky = SAMPLE_TEXTURE2D_LOD(_enviroReflection, sampler_ggt_linear_clamp, GGTSphereUV(n), 3).rgb;
    float3 offsetPos = n * (1 - n.y) + positionWS;
    half4 gilx = SAMPLE_TEXTURE2D_LOD(_enviroGILX, sampler_ggt_linear_clamp, (offsetPos.xz - _enviroLXParams.zw) * _enviroLXParams.xy, 0);
    float hd = positionWS.y - gilx.w + 1;
    float giW = exp(-2 * hd * hd);
    float t = saturate((dot(n, float3(offsetPos.x, gilx.w, offsetPos.z) - positionWS) + 1) * 0.25);
    giW *= t * t;
    float occ = saturate(1 - (gilx.w - offsetPos.y) * 0.25);
    float lowA = saturate(5 - 2.85 * positionWS.y), lowB = saturate(1.2 - 0.5 * positionWS.y);
    float directW = (n.y * (2 * lowA - 1) * 0.25 + 0.25) * lowB;
    half3 ambient = sky * (occ * occ) + gilx.rgb * giW
        + GGTSampleLX(TEXTURE2D_ARGS(_enviroDirectLX, sampler_ggt_linear_clamp), offsetPos.xz) * directW;

    // reflections: sky sphere above the horizon, loxel GI below, blended by the reflected direction
    float3 Rb = lerp(R, V, 0.9 * rough * rough);
    float skyBlend = saturate((Rb.y + 0.25) * (0.5 / (rough * 0.3 + 0.03)) + 0.5);
    float2 reachXZ = positionWS.xz + Rb.xz * ((0.75 * (1 - rough) + 0.25) * 8);
    half3 skyRefl = 0, groundRefl = 0;
    if (skyBlend > 0)
        skyRefl = SAMPLE_TEXTURE2D_LOD(_enviroReflection, sampler_ggt_linear_clamp, GGTSphereUV(Rb), pr * 3).rgb
            + GGTSampleLX(TEXTURE2D_ARGS(_enviroDirectLX, sampler_ggt_linear_clamp), reachXZ) * directW;
    if (skyBlend < 1)
        groundRefl = GGTSampleLX(TEXTURE2D_ARGS(_enviroGILX, sampler_ggt_linear_clamp), reachXZ) * 0.0625;
    half3 specColor = metal * (4 * albedo - 0.02) + 0.02;
    half3 F = lerp(specColor, grazing, fresnel);
    half reflW = (occ * occ + rough * rough * 0.5) / (rough * rough + 1);
    half3 directional = reflW * F * lerp(groundRefl, skyRefl, skyBlend) + ambient * diffuse + diffuse * sunLight;

    // fog (blend One SrcAlpha): lerp(fog colour, lighting buffer + directional, factor)
    float fog = saturate(length(positionWS.xz - _WorldSpaceCameraPos.xz) * _FogRanges.x + _FogRanges.y);
    return lerp(unity_FogColor.rgb, gbuffer3 + directional, fog);
}

// Older entry point used by the face stand-ins (no metal, no emission, _IDMask 1).
half3 GGTStandInLit(half3 albedo, float3 n, float3 positionWS, half smoothness)
{
    return GGTNativeLit(albedo, n, positionWS, 0, smoothness, 1, 0);
}

// Object-space view direction, as the graphs compute it for _ViewOffset (orthographic cameras use the
// camera forward axis projected onto the view vector).
float3 GGTObjectViewDir(float3 positionOS)
{
    float3 positionWS = TransformObjectToWorld(positionOS);
    float3 v = _WorldSpaceCameraPos.xyz - positionWS;
    float3 fwd = -float3(UNITY_MATRIX_V[0].z, UNITY_MATRIX_V[1].z, UNITY_MATRIX_V[2].z);
    if (unity_OrthoParams.w != 0) v = dot(v, fwd) * fwd;
    return normalize(TransformWorldToObjectDir(v, false));
}

#endif
