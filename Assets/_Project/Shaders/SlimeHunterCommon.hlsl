// Slime Slime Hunter — peças comuns dos shaders (URP 17, Forward+).
// Cada shader define, ANTES de incluir este arquivo:
//   - o CBUFFER UnityPerMaterial com _BaseMap_ST, _BaseColor (+ o que precisar)
//   - float3 SH_Displace(float3 positionWS, float3 positionOS, float3 normalWS)  (deslocamento de vértice)
// Este arquivo dá as passadas ShadowCaster / DepthOnly / DepthNormals com o MESMO deslocamento,
// para a sombra e o SSAO acompanharem o vento e o tremor da gosma.
#ifndef SLIMEHUNTER_COMMON_INCLUDED
#define SLIMEHUNTER_COMMON_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

// Ruído barato (valor) para vento, nuvens e espuma.
float SH_Hash(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
float SH_Noise(float2 p)
{
    float2 i = floor(p), f = frac(p);
    float a = SH_Hash(i), b = SH_Hash(i + float2(1, 0)), c = SH_Hash(i + float2(0, 1)), d = SH_Hash(i + float2(1, 1));
    float2 u = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
}
float SH_Fbm(float2 p) { return SH_Noise(p) * 0.5 + SH_Noise(p * 2.03) * 0.3 + SH_Noise(p * 4.01) * 0.2; }

// Degraus do toon: 'bands' faixas com borda suave de 'soft'.
half SH_Toon(half x, half bands, half soft)
{
    x = saturate(x);
    half scaled = x * bands;
    half f = floor(scaled);
    half t = smoothstep(0.5 - soft, 0.5 + soft, frac(scaled));
    return saturate((f + t) / bands);
}

struct SHAttributes
{
    float4 positionOS : POSITION;
    float3 normalOS   : NORMAL;
    float2 uv         : TEXCOORD0;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

// ---------- ShadowCaster ----------
float3 _LightDirection;
float3 _LightPosition;

struct SHShadowVaryings { float4 positionCS : SV_POSITION; };

SHShadowVaryings SH_ShadowVert(SHAttributes v)
{
    SHShadowVaryings o;
    UNITY_SETUP_INSTANCE_ID(v);
    float3 n = TransformObjectToWorldNormal(v.normalOS);
    float3 p = SH_Displace(TransformObjectToWorld(v.positionOS.xyz), v.positionOS.xyz, n);
#if _CASTING_PUNCTUAL_LIGHT_SHADOW
    float3 l = normalize(_LightPosition - p);
#else
    float3 l = _LightDirection;
#endif
    float4 cs = TransformWorldToHClip(ApplyShadowBias(p, n, l));
    o.positionCS = ApplyShadowClamping(cs);
    return o;
}
half4 SH_ShadowFrag(SHShadowVaryings i) : SV_Target { return 0; }

// ---------- DepthOnly ----------
struct SHDepthVaryings { float4 positionCS : SV_POSITION; };
SHDepthVaryings SH_DepthVert(SHAttributes v)
{
    SHDepthVaryings o;
    UNITY_SETUP_INSTANCE_ID(v);
    float3 n = TransformObjectToWorldNormal(v.normalOS);
    o.positionCS = TransformWorldToHClip(SH_Displace(TransformObjectToWorld(v.positionOS.xyz), v.positionOS.xyz, n));
    return o;
}
half4 SH_DepthFrag(SHDepthVaryings i) : SV_Target { return 0; }

// ---------- DepthNormals (usado pelo SSAO) ----------
struct SHDNVaryings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; };
SHDNVaryings SH_DepthNormalsVert(SHAttributes v)
{
    SHDNVaryings o;
    UNITY_SETUP_INSTANCE_ID(v);
    float3 n = TransformObjectToWorldNormal(v.normalOS);
    o.positionCS = TransformWorldToHClip(SH_Displace(TransformObjectToWorld(v.positionOS.xyz), v.positionOS.xyz, n));
    o.normalWS = n;
    return o;
}
half4 SH_DepthNormalsFrag(SHDNVaryings i) : SV_Target
{
    return half4(NormalizeNormalPerPixel(i.normalWS), 0.0);
}

#endif
