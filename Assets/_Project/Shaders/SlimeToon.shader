// Slime Slime Hunter — cel/toon shading do cenário (direção de arte: toon 2–3 tons + rim light).
// Mesmas propriedades básicas do URP/Lit (_BaseMap, _BaseColor, _EmissionColor): trocar o shader de um material Lit
// mantém a cor. _WindStrength > 0 balança a folhagem (copas, juncos) — inclusive na sombra e no SSAO.
Shader "SlimeHunter/Toon"
{
    Properties
    {
        [MainTexture] _BaseMap ("Textura", 2D) = "white" {}
        [MainColor] _BaseColor ("Cor", Color) = (1,1,1,1)
        [HDR] _EmissionColor ("Emissão", Color) = (0,0,0,0)
        _ShadeColor ("Cor da Sombra (tinta)", Color) = (0.55, 0.6, 0.85, 1)
        _Bands ("Faixas de Luz", Range(1, 4)) = 3
        _BandSoftness ("Suavidade das Faixas", Range(0.01, 0.5)) = 0.08
        _RimColor ("Rim Light", Color) = (1, 0.97, 0.9, 1)
        _RimPower ("Rim Potência", Range(0.5, 8)) = 3.5
        _RimStrength ("Rim Força", Range(0, 1)) = 0.22
        _SpecStrength ("Brilho Especular", Range(0, 1)) = 0.15
        _WindStrength ("Vento (folhagem)", Range(0, 0.6)) = 0
        _WindSpeed ("Velocidade do Vento", Range(0, 4)) = 1.3
        _WindBase ("Vento: quanto a base mexe", Range(0, 1)) = 0.5
        _WindHeight ("Vento: ganho pela altura", Range(0, 5)) = 0.5
        // Compatibilidade com materiais que vieram do Lit (o Inspector não mostra).
        [HideInInspector] _Smoothness ("Smoothness", Float) = 0.5
        [HideInInspector] _Metallic ("Metallic", Float) = 0
        [HideInInspector] _Cutoff ("Cutoff", Float) = 0.5
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            half4 _EmissionColor;
            half4 _ShadeColor;
            half _Bands;
            half _BandSoftness;
            half4 _RimColor;
            half _RimPower;
            half _RimStrength;
            half _SpecStrength;
            half _WindStrength;
            half _WindSpeed;
            half _WindBase;
            half _WindHeight;
            half _Smoothness;
            half _Metallic;
            half _Cutoff;
        CBUFFER_END

        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);

        float3 SH_Displace(float3 positionWS, float3 positionOS, float3 normalWS);
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "SlimeHunterCommon.hlsl"

            #include "SlimeToonWind.hlsl"

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
                half fogFactor : TEXCOORD3;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(SHAttributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 n = TransformObjectToWorldNormal(v.normalOS);
                float3 p = SH_Displace(TransformObjectToWorld(v.positionOS.xyz), v.positionOS.xyz, n);
                o.positionWS = p;
                o.normalWS = n;
                o.positionCS = TransformWorldToHClip(p);
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                o.fogFactor = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half3 ToonLight(Light light, half3 n, half3 v, half3 albedo, half ao)
            {
                half ndl = dot(n, light.direction);
                half atten = light.shadowAttenuation * light.distanceAttenuation;
                half lit = SH_Toon(saturate(ndl) * atten, _Bands, _BandSoftness) * ao;
                half3 h = normalize(light.direction + v);
                half spec = step(0.92, saturate(dot(n, h))) * _SpecStrength * lit;
                return light.color * (albedo * lit + spec);
            }

            half4 frag(Varyings i) : SV_Target
            {
                half3 n = normalize(i.normalWS);
                half3 v = GetWorldSpaceNormalizeViewDir(i.positionWS);
                half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv);
                half3 albedo = tex.rgb * _BaseColor.rgb;

                InputData inputData = (InputData)0;
                inputData.positionWS = i.positionWS;
                inputData.normalWS = n;
                inputData.viewDirectionWS = v;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);

                half directAO = 1, indirectAO = 1;
                #if defined(_SCREEN_SPACE_OCCLUSION)
                    AmbientOcclusionFactor aoF = GetScreenSpaceAmbientOcclusion(inputData.normalizedScreenSpaceUV);
                    directAO = aoF.directAmbientOcclusion; indirectAO = aoF.indirectAmbientOcclusion;
                #endif

                float4 shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                Light mainLight = GetMainLight(shadowCoord, i.positionWS, half4(1,1,1,1));

                // Ambiente toon: a parte na sombra puxa para a cor de sombra (azulada), não para o preto.
                half3 ambient = SampleSH(n) * indirectAO;
                half3 color = albedo * ambient * lerp(_ShadeColor.rgb, 1, 0.35);
                color += ToonLight(mainLight, n, v, albedo, directAO);

                #if defined(_ADDITIONAL_LIGHTS)
                    uint count = GetAdditionalLightsCount();
                    LIGHT_LOOP_BEGIN(count)
                        Light l = GetAdditionalLight(lightIndex, i.positionWS, half4(1,1,1,1));
                        color += ToonLight(l, n, v, albedo, 1);
                    LIGHT_LOOP_END
                #endif

                half rim = pow(1.0 - saturate(dot(n, v)), _RimPower) * _RimStrength;
                color += _RimColor.rgb * rim * (0.35 + saturate(dot(n, mainLight.direction)));
                color += _EmissionColor.rgb;
                color = MixFog(color, i.fogFactor);
                return half4(color, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0
            HLSLPROGRAM
            #pragma vertex SH_ShadowVert
            #pragma fragment SH_ShadowFrag
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #pragma multi_compile_instancing
            #include "SlimeHunterCommon.hlsl"
            #include "SlimeToonWind.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On ColorMask R
            HLSLPROGRAM
            #pragma vertex SH_DepthVert
            #pragma fragment SH_DepthFrag
            #pragma multi_compile_instancing
            #include "SlimeHunterCommon.hlsl"
            #include "SlimeToonWind.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormals" }
            ZWrite On
            HLSLPROGRAM
            #pragma vertex SH_DepthNormalsVert
            #pragma fragment SH_DepthNormalsFrag
            #pragma multi_compile_instancing
            #include "SlimeHunterCommon.hlsl"
            #include "SlimeToonWind.hlsl"
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/Lit"
}
