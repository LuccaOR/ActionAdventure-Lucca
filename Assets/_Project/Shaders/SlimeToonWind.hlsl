// Vento da folhagem do SlimeHunter/Toon (mesmo deslocamento em todas as passadas).
#ifndef SLIMEHUNTER_TOON_WIND_INCLUDED
#define SLIMEHUNTER_TOON_WIND_INCLUDED
float3 SH_Displace(float3 positionWS, float3 positionOS, float3 normalWS)
{
    if (_WindStrength <= 0.0) return positionWS;
    // Balanço maior em cima (positionOS.y) e com rajadas pelo ruído do mundo.
    float t = _Time.y * _WindSpeed;
    float gust = SH_Noise(positionWS.xz * 0.08 + t * 0.3);
    float h = saturate(positionOS.y * _WindHeight + _WindBase);
    float2 sway = float2(sin(t + positionWS.x * 0.35 + positionWS.z * 0.2), cos(t * 0.8 + positionWS.z * 0.3));
    return positionWS + float3(sway.x, 0, sway.y) * _WindStrength * (0.4 + gust) * h;
}
#endif
