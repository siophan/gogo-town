// Shared lighting for the hand-written stand-ins of the game's Shader Graph lit family.
// Same sun/sky terms as Assets/Shaders/GGT_VertexColorLit.shader (translated from the game's customised
// Hidden/Universal Render Pipeline/StencilDeferred, pass "Deferred Directional Light (Lit)"), with the
// smoothness taken from the material instead of a constant.
// approx: ambient (native HIGH/ULTRA uses loxel GI textures that are not restored); no specular, no fog.
#ifndef GGT_STANDIN_LIGHTING_INCLUDED
#define GGT_STANDIN_LIGHTING_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

// time-of-day globals (TimeOfDayManager)
float4 _SkyColor, _HorizonColor;

half3 GGTStandInLit(half3 albedo, float3 n, float3 positionWS, half smoothness)
{
    Light l = GetMainLight(TransformWorldToShadowCoord(positionWS));
    float3 viewDir = GetWorldSpaceNormalizeViewDir(positionWS);
    half pr = 1 - smoothness;
    half rough = max(pr * pr, 0.0078125);
    half ndl = saturate(dot(n, l.direction));
    half sun = lerp(min(sqrt(4 * ndl), 1), ndl, 0.75 * (1 - rough));
    sun *= ((1 - rough) * 0.75 + 1.25) * 0.5;
    half ndv = saturate(dot(n, viewDir));
    sun *= 1 + rough * ((rough - ndv) * (rough - ndv) * 4 - 0.5);
    half3 sky = saturate(n.y * 0.5 + 0.5) * 1.5 * lerp(_HorizonColor.rgb, _SkyColor.rgb, 0.5 * saturate(n.y * 0.5 + 0.125));
    return albedo * 0.96 * (l.color * (sun * l.shadowAttenuation) + sky + SampleSH(n));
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
