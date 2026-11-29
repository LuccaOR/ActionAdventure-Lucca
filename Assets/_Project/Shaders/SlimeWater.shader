// Slime Slime Hunter — água do Lago do Vento: transparente, ondulação animada (normais por ruído),
// raso→fundo pelo ângulo de visão (fresnel), reflexo do céu/sol em faixas toon e espuma brilhante em listras.
Shader "SlimeHunter/Water"
{
    Properties
    {
        [MainColor] _BaseColor ("Cor Rasa", Color) = (0.35, 0.8, 0.85, 0.55)
        _DeepColor ("Cor Funda", Color) = (0.08, 0.3, 0.5, 0.9)
        _FoamColor ("Espuma", Color) = (0.9, 1, 1, 1)
        _WaveScale ("Escala das Ondas", Range(0.02, 1)) = 0.18
        _WaveSpeed ("Velocidade", Range(0, 3)) = 0.6
        _WaveStrength ("Força das Ondas", Range(0, 1)) = 0.35
        _FoamAmount ("Espuma", Range(0, 1)) = 0.35
        [HideInInspector] _BaseMap ("Textura", 2D) = "white" {}
        [HideInInspector] _EmissionColor ("Emissão", Color) = (0,0,0,0)
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-10" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Back

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half4 _DeepColor;
                half4 _FoamColor;
                half _WaveScale;
                half _WaveSpeed;
                half _WaveStrength;
                half _FoamAmount;
                half4 _EmissionColor;
            CBUFFER_END

            float WHash(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
            float WNoise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                float2 u = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(WHash(i), WHash(i + float2(1, 0)), u.x), lerp(WHash(i + float2(0, 1)), WHash(i + float2(1, 1)), u.x), u.y);
            }
            float Waves(float2 p, float t)
            {
                return WNoise(p + float2(t, t * 0.6)) * 0.6 + WNoise(p * 2.1 - float2(t * 0.8, t * 1.1)) * 0.4;
            }

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; half fogFactor : TEXCOORD1; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.fogFactor = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float t = _Time.y * _WaveSpeed;
                float2 p = i.positionWS.xz * _WaveScale;
                // Normal da superfície pelas derivadas do ruído (ondulação sem precisar de malha subdividida).
                float e = 0.15;
                float h0 = Waves(p, t), hx = Waves(p + float2(e, 0), t), hz = Waves(p + float2(0, e), t);
                half3 n = normalize(half3((h0 - hx) * _WaveStrength * 6.0, 1.0, (h0 - hz) * _WaveStrength * 6.0));

                half3 v = GetWorldSpaceNormalizeViewDir(i.positionWS);
                half fres = pow(1.0 - saturate(dot(n, v)), 3);
                half4 col = lerp(_BaseColor, _DeepColor, saturate(1.0 - fres * 1.4));

                Light light = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                half ndl = saturate(dot(n, light.direction)) * lerp(0.5, 1, light.shadowAttenuation);
                col.rgb *= lerp(0.6, 1.1, ndl);
                col.rgb += SampleSH(n) * 0.25 * fres;
                // Reflexo do sol em faixa dura (toon).
                half3 h = normalize(light.direction + v);
                half spec = smoothstep(0.985, 0.99, saturate(dot(n, h))) * light.shadowAttenuation;
                col.rgb += light.color * spec;
                // Espuma: cristas do ruído viram listras claras que andam.
                half foam = smoothstep(0.72 - _FoamAmount * 0.2, 0.78 - _FoamAmount * 0.2, Waves(p * 1.7 + 3.1, t * 1.3));
                col.rgb = lerp(col.rgb, _FoamColor.rgb, foam * 0.6);
                col.a = saturate(col.a + foam * 0.3 + fres * 0.2);
                col.rgb = MixFog(col.rgb, i.fogFactor);
                return col;
            }
            ENDHLSL
        }
    }
}
