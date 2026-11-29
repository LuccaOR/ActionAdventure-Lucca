// Slime Slime Hunter — skybox estilizado: degradê de três cores, sol com halo seguindo a luz direcional
// e nuvens toon (ruído em faixas duras) andando devagar.
Shader "SlimeHunter/Sky"
{
    Properties
    {
        _TopColor ("Topo", Color) = (0.25, 0.5, 0.95, 1)
        _HorizonColor ("Horizonte", Color) = (0.85, 0.93, 1, 1)
        _BottomColor ("Embaixo", Color) = (0.35, 0.45, 0.4, 1)
        _SunColor ("Sol", Color) = (1, 0.92, 0.7, 1)
        _SunSize ("Tamanho do Sol", Range(0.001, 0.1)) = 0.025
        _CloudColor ("Nuvens", Color) = (1, 1, 1, 1)
        _CloudShade ("Sombra das Nuvens", Color) = (0.7, 0.78, 0.92, 1)
        _CloudCover ("Cobertura", Range(0, 1)) = 0.45
        _CloudSpeed ("Velocidade das Nuvens", Range(0, 0.1)) = 0.01
    }

    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _TopColor, _HorizonColor, _BottomColor, _SunColor, _CloudColor, _CloudShade;
                half _SunSize, _CloudCover, _CloudSpeed;
            CBUFFER_END

            float SHash(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
            float SNoise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                float2 u = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(SHash(i), SHash(i + float2(1, 0)), u.x), lerp(SHash(i + float2(0, 1)), SHash(i + float2(1, 1)), u.x), u.y);
            }

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 dir : TEXCOORD0; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.dir = v.positionOS.xyz;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 d = normalize(i.dir);
                half y = d.y;
                half3 col = y > 0 ? lerp(_HorizonColor.rgb, _TopColor.rgb, pow(saturate(y), 0.55))
                                  : lerp(_HorizonColor.rgb, _BottomColor.rgb, saturate(-y * 3.0));

                // Sol: disco duro + halo.
                float3 sunDir = _MainLightPosition.xyz;
                half sd = saturate(dot(d, sunDir));
                half disc = smoothstep(1.0 - _SunSize, 1.0 - _SunSize * 0.85, sd);
                col += _SunColor.rgb * (disc * 2.0 + pow(sd, 64) * 0.5 + pow(sd, 8) * 0.12);

                // Nuvens toon: projeta a direção num "teto" e usa ruído em duas faixas.
                if (y > 0.02)
                {
                    float2 uv = d.xz / (y + 0.15) * 0.9 + _Time.y * _CloudSpeed * float2(1, 0.4);
                    half n = SNoise(uv * 2.0) * 0.55 + SNoise(uv * 4.3 + 7.1) * 0.3 + SNoise(uv * 9.1) * 0.15;
                    half c = smoothstep(1.0 - _CloudCover, 1.0 - _CloudCover + 0.05, n);
                    half shade = smoothstep(1.0 - _CloudCover + 0.12, 1.0 - _CloudCover + 0.18, n);
                    half3 cloud = lerp(_CloudShade.rgb, _CloudColor.rgb, 1.0 - shade * 0.6);
                    col = lerp(col, cloud, c * saturate(y * 6.0) * 0.95);
                }
                return half4(col, 1);
            }
            ENDHLSL
        }
    }
}
