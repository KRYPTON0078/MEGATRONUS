// Hair cards (MetaHuman card LODs) for URP.
// Scheuermann / Kajiya-Kay anisotropic lighting with two shifted lobes (white primary, tinted
// secondary), wrapped diffuse, per-strand shift noise, and dithered alpha that TAA resolves into soft
// strands without transparency sorting. _FlowAxis picks which UV direction runs along the strands.
Shader "MEGATRONUS/Hair"
{
    Properties
    {
        _BaseMap ("Color (A = coverage)", 2D) = "white" {}
        _BaseColor ("Tint", Color) = (0.25, 0.17, 0.11, 1)
        _RootColor ("Root Darkening", Color) = (0.55, 0.5, 0.48, 1)
        _RootTipMap ("Root-Tip / Depth (R)", 2D) = "white" {}
        [Normal] _BumpMap ("Normal", 2D) = "bump" {}
        _Cutoff ("Alpha Cutoff", Range(0, 1)) = 0.35
        _DitherRange ("Soft Edge Range", Range(0, 0.5)) = 0.3
        [Enum(U,0,V,1)] _FlowAxis ("Strand Direction", Float) = 1
        _ShiftNoiseScale ("Shift Noise Scale", Float) = 40
        _PrimaryShift ("Primary Shift", Range(-1, 1)) = 0.08
        _SecondaryShift ("Secondary Shift", Range(-1, 1)) = -0.12
        _PrimaryExponent ("Primary Exponent", Range(8, 1024)) = 320
        _SecondaryExponent ("Secondary Exponent", Range(4, 512)) = 60
        _PrimaryColor ("Primary Specular", Color) = (0.35, 0.33, 0.3, 1)
        _SecondaryColor ("Secondary Specular", Color) = (0.45, 0.32, 0.22, 1)
        _Wrap ("Diffuse Wrap", Range(0, 1)) = 0.5
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "TransparentCutout" "Queue" = "AlphaTest" }
        Cull Off

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        TEXTURE2D(_RootTipMap); SAMPLER(sampler_RootTipMap);
        TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor, _RootColor;
            half _Cutoff, _DitherRange, _FlowAxis, _ShiftNoiseScale;
            half _PrimaryShift, _SecondaryShift, _PrimaryExponent, _SecondaryExponent;
            half4 _PrimaryColor, _SecondaryColor;
            half _Wrap;
        CBUFFER_END
        #define _ALPHATEST_ON 1
        #include "MegatronusCharacterCommon.hlsl"
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex CharVert
            #pragma fragment HairFrag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile _ _FORWARD_PLUS
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            half StrandSpec(half3 T, half3 H, half exponent)
            {
                half th = dot(T, H);
                half sinTH = sqrt(saturate(1.0h - th * th));
                return pow(sinTH, exponent) * smoothstep(-1.0h, 0.0h, th);
            }

            half3 HairLight(Light light, half3 N, half3 V, half3 T1, half3 T2, half3 albedo)
            {
                half3 L = light.direction;
                half3 radiance = light.color * light.distanceAttenuation * light.shadowAttenuation;
                half NdotL = dot(N, L);
                half3 diffuse = albedo * saturate((NdotL + _Wrap) / ((1.0h + _Wrap) * (1.0h + _Wrap)));
                half3 H = SafeNormalize(L + V);
                half vis = saturate(NdotL * 0.5h + 0.5h);
                half3 spec = _PrimaryColor.rgb * StrandSpec(T1, H, _PrimaryExponent)
                           + _SecondaryColor.rgb * albedo * 2.0h * StrandSpec(T2, H, _SecondaryExponent);
                return (diffuse + spec * vis) * radiance;
            }

            half4 HairFrag(CharVaryings i, bool front : SV_IsFrontFace) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv);
                half alpha = tex.a * _BaseColor.a;
                // Dithered coverage around the cutoff: TAA integrates it into soft, unsorted strands.
                half threshold = _Cutoff + (CharDither(i.positionCS.xy) - 0.5h) * _DitherRange;
                clip(alpha - threshold);

                half rootTip = SAMPLE_TEXTURE2D(_RootTipMap, sampler_RootTipMap, i.uv).r;
                half3 albedo = tex.rgb * _BaseColor.rgb * lerp(_RootColor.rgb, 1.0h, rootTip);

                half3x3 tbn = CharTBN(i);
                half side = front ? 1.0h : -1.0h;
                half3 nTS = UnpackNormal(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, i.uv));
                half3 N = normalize(mul(nTS, tbn)) * side;
                half3 strand = _FlowAxis > 0.5h ? tbn[1] : tbn[0];
                half noise = frac(sin(dot(floor(i.uv * _ShiftNoiseScale), float2(12.9898, 78.233))) * 43758.5453) - 0.5h;
                half3 T1 = normalize(strand + N * (_PrimaryShift + noise * 0.1h));
                half3 T2 = normalize(strand + N * (_SecondaryShift + noise * 0.1h));

                InputData input = CharInputData(i, N, i.positionCS);
                half3 V = input.viewDirectionWS;
                AmbientOcclusionFactor ao = GetScreenSpaceAmbientOcclusion(input.normalizedScreenSpaceUV);

                Light mainLight = GetMainLight(input.shadowCoord, input.positionWS, input.shadowMask);
                half3 color = HairLight(mainLight, N, V, T1, T2, albedo);
            #if defined(_ADDITIONAL_LIGHTS)
                uint lightCount = GetAdditionalLightsCount();
                InputData inputData = input;
            #if USE_FORWARD_PLUS
                for (uint li = 0; li < min(URP_FP_DIRECTIONAL_LIGHTS_COUNT, MAX_VISIBLE_LIGHTS); li++)
                    color += HairLight(GetAdditionalLight(li, input.positionWS, input.shadowMask), N, V, T1, T2, albedo);
            #endif
                LIGHT_LOOP_BEGIN(lightCount)
                    color += HairLight(GetAdditionalLight(lightIndex, input.positionWS, input.shadowMask), N, V, T1, T2, albedo);
                LIGHT_LOOP_END
            #endif

                color += SampleSH(N) * albedo * ao.indirectAmbientOcclusion * lerp(0.6h, 1.0h, rootTip);
                color = MixFog(color, input.fogCoord);
                return half4(color, 1.0h);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0
            HLSLPROGRAM
            #pragma vertex CharShadowVert
            #pragma fragment CharShadowFrag
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #pragma multi_compile_instancing
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On ColorMask R
            HLSLPROGRAM
            #pragma vertex CharDepthVert
            #pragma fragment CharDepthFrag
            #pragma multi_compile_instancing
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On
            HLSLPROGRAM
            #pragma vertex CharDepthVert
            #pragma fragment CharDepthNormalsFrag
            #pragma multi_compile_instancing
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/Lit"
}
