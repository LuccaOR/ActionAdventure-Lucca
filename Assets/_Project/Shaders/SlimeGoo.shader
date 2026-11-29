// Slime Slime Hunter — corpo de slime: gelatina com tremor (vértices), luz "translúcida" (wrap + subsurface falso),
// núcleo brilhante visto de frente, brilho especular duro de anime, fresnel na borda e contorno (inverted hull).
// Usa _BaseColor (os inimigos trocam a cor de aviso por MaterialPropertyBlock) e _EmissionColor.
Shader "SlimeHunter/SlimeGoo"
{
    Properties
    {
        [MainTexture] _BaseMap ("Textura", 2D) = "white" {}
        [MainColor] _BaseColor ("Cor", Color) = (0.4, 1, 0.45, 1)
        [HDR] _EmissionColor ("Emissão", Color) = (0,0,0,0)
        _CoreStrength ("Brilho do Núcleo", Range(0, 1.5)) = 0.45
        _Translucency ("Translucidez", Range(0, 1)) = 0.6
        _FresnelColor ("Cor da Borda", Color) = (0.85, 1, 0.9, 1)
        _FresnelPower ("Borda Potência", Range(0.5, 8)) = 2.5
        _FresnelStrength ("Borda Força", Range(0, 1.5)) = 0.55
        _Gloss ("Brilho (tamanho)", Range(0.8, 0.999)) = 0.965
        _Wobble ("Tremor", Range(0, 0.15)) = 0.035
        _WobbleSpeed ("Velocidade do Tremor", Range(0, 10)) = 3.2
        _OutlineColor ("Contorno", Color) = (0.05, 0.12, 0.08, 1)
        _OutlineWidth ("Largura do Contorno", Range(0, 0.02)) = 0.004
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
            half _CoreStrength;
            half _Translucency;
            half4 _FresnelColor;
            half _FresnelPower;
            half _FresnelStrength;
            half _Gloss;
            half _Wobble;
            half _WobbleSpeed;
            half4 _OutlineColor;
            half _OutlineWidth;
            half _Smoothness;
            half _Metallic;
            half _Cutoff;
        CBUFFER_END

        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);

        // Tremor de gelatina: ondas que sobem pelo corpo, defasadas por objeto (cada slime treme diferente).
        float3 SH_Displace(float3 positionWS, float3 positionOS, float3 normalWS)
        {
            float3 origin = TransformObjectToWorld(float3(0, 0, 0));
            float phase = dot(origin, float3(1.7, 0.3, 2.3));
            float scale = length(TransformObjectToWorld(float3(1, 0, 0)) - origin);
            float w = sin(_Time.y * _WobbleSpeed + positionOS.y * 5.0 + phase)
                    + 0.5 * sin(_Time.y * _WobbleSpeed * 1.7 + positionOS.x * 6.0 + phase * 1.3);
            return positionWS + normalWS * (w * _Wobble * scale);
        }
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
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "SlimeHunterCommon.hlsl"

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
                half fogFactor : TEXCOORD3;
            };

            Varyings vert(SHAttributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                float3 n = TransformObjectToWorldNormal(v.normalOS);
                float3 p = SH_Displace(TransformObjectToWorld(v.positionOS.xyz), v.positionOS.xyz, n);
                o.positionWS = p;
                o.normalWS = n;
                o.positionCS = TransformWorldToHClip(p);
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                o.fogFactor = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half3 GooLight(Light light, half3 n, half3 v, half3 albedo)
            {
                half atten = light.shadowAttenuation * light.distanceAttenuation;
                half ndl = dot(n, light.direction);
                // Wrap: a luz "atravessa" a gelatina e clareia o lado de trás.
                half wrap = saturate((ndl + _Translucency) / (1.0 + _Translucency));
                half lit = SH_Toon(wrap * lerp(1, atten, 0.8), 2, 0.12);
                // Contra-luz: luz passando por dentro do slime.
                half back = pow(saturate(dot(v, -light.direction)), 4) * _Translucency * atten;
                half3 h = normalize(light.direction + v);
                half spec = smoothstep(_Gloss, _Gloss + 0.01, saturate(dot(n, h))) * atten;
                return light.color * (albedo * (lit + back * 0.8) + spec * 0.9);
            }

            half4 frag(Varyings i) : SV_Target
            {
                half3 n = normalize(i.normalWS);
                half3 v = GetWorldSpaceNormalizeViewDir(i.positionWS);
                half3 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb * _BaseColor.rgb;

                InputData inputData = (InputData)0;
                inputData.positionWS = i.positionWS;
                inputData.normalWS = n;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);

                Light mainLight = GetMainLight(TransformWorldToShadowCoord(i.positionWS), i.positionWS, half4(1,1,1,1));
                half3 color = albedo * SampleSH(n) * 0.9;
                color += GooLight(mainLight, n, v, albedo);
                #if defined(_ADDITIONAL_LIGHTS)
                    uint count = GetAdditionalLightsCount();
                    LIGHT_LOOP_BEGIN(count)
                        Light l = GetAdditionalLight(lightIndex, i.positionWS, half4(1,1,1,1));
                        color += GooLight(l, n, v, albedo);
                    LIGHT_LOOP_END
                #endif

                half facing = saturate(dot(n, v));
                // Núcleo: o centro (visto de frente) brilha com a própria cor, como gosma com luz dentro.
                color += albedo * pow(facing, 3) * _CoreStrength;
                half fres = pow(1.0 - facing, _FresnelPower) * _FresnelStrength;
                color = lerp(color, _FresnelColor.rgb * (albedo + 0.35), saturate(fres));
                color += _EmissionColor.rgb;
                color = MixFog(color, i.fogFactor);
                return half4(color, 1);
            }
            ENDHLSL
        }

        // Contorno de anime: casca virada para dentro, empurrada pelas normais em espaço de tela.
        Pass
        {
            Name "Outline"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Front
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "SlimeHunterCommon.hlsl"

            struct Varyings { float4 positionCS : SV_POSITION; half fogFactor : TEXCOORD0; };

            Varyings vert(SHAttributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                float3 n = TransformObjectToWorldNormal(v.normalOS);
                float3 p = SH_Displace(TransformObjectToWorld(v.positionOS.xyz), v.positionOS.xyz, n);
                float4 cs = TransformWorldToHClip(p);
                float3 nCS = mul((float3x3)UNITY_MATRIX_VP, n);
                cs.xy += normalize(nCS.xy + 1e-5) * _OutlineWidth * cs.w * 2.0;
                o.positionCS = cs;
                o.fogFactor = ComputeFogFactor(cs.z);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                if (_OutlineWidth <= 0.0) discard;
                return half4(MixFog(_OutlineColor.rgb * _BaseColor.rgb * 2.0, i.fogFactor), 1);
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
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/Lit"
}
