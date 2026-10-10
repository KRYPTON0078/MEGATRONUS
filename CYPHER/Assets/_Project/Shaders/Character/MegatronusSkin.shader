// Realistic skin for MetaHuman-derived characters in URP.
// Pre-integrated subsurface scattering (curvature-driven, per-channel wrap so light bleeds red
// across the terminator), dual-lobe GGX specular (Jimenez), thin-region transmission (ears, nostrils),
// tiled pore detail normals and cavity occlusion.
// _MaskMap: R = cavity/AO, G = roughness, B = thickness (1 = thin / translucent), A = unused.
Shader "MEGATRONUS/Skin"
{
    Properties
    {
        _BaseMap ("Albedo", 2D) = "white" {}
        _BaseColor ("Tint", Color) = (1, 1, 1, 1)
        [Normal] _BumpMap ("Normal", 2D) = "bump" {}
        _BumpScale ("Normal Strength", Range(0, 2)) = 1
        _MaskMap ("Mask (R cavity, G roughness, B thickness)", 2D) = "white" {}
        _Roughness ("Roughness Scale", Range(0.2, 1.5)) = 1
        _CavityStrength ("Cavity Strength", Range(0, 1)) = 0.6
        [Normal] _DetailNormalMap ("Pore Detail Normal", 2D) = "bump" {}
        _DetailTiling ("Pore Tiling", Float) = 18
        _DetailStrength ("Pore Strength", Range(0, 1)) = 0.35
        _ScatterColor ("Scatter Color", Color) = (0.95, 0.32, 0.2, 1)
        _CurvatureScale ("Curvature Scale", Range(0, 0.2)) = 0.02
        _ScatterWidth ("Scatter Width", Range(0, 1)) = 0.55
        _TransmissionColor ("Transmission Color", Color) = (1, 0.25, 0.12, 1)
        _TransmissionStrength ("Transmission Strength", Range(0, 2)) = 0.6
        _SpecularF0 ("Specular F0", Range(0.01, 0.06)) = 0.028
        _Cutoff ("Alpha Cutoff", Range(0, 1)) = 0.5
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
        TEXTURE2D(_MaskMap); SAMPLER(sampler_MaskMap);
        TEXTURE2D(_DetailNormalMap); SAMPLER(sampler_DetailNormalMap);
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            half _BumpScale, _Roughness, _CavityStrength, _DetailTiling, _DetailStrength;
            half4 _ScatterColor;
            half _CurvatureScale, _ScatterWidth;
            half4 _TransmissionColor;
            half _TransmissionStrength, _SpecularF0, _Cutoff;
        CBUFFER_END
        #include "MegatronusCharacterCommon.hlsl"
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex CharVert
            #pragma fragment SkinFrag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile _ _LIGHT_LAYERS
            #pragma multi_compile _ _FORWARD_PLUS
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            // Per-channel wrapped diffuse: an analytic stand-in for the pre-integrated skin LUT.
            half3 SkinDiffuse(half NdotL, half curvature, half shadow)
            {
                half3 w = saturate(_ScatterColor.rgb * _ScatterWidth * saturate(curvature));
                half3 wrapped = saturate((NdotL + w) / ((1.0h + w) * (1.0h + w)));
                // Penumbra scattering: shadow edges warm slightly instead of going grey, without adding energy
                // (hair cards cast dense partial shadows over the scalp and forehead).
                half3 sh = shadow + shadow * (1.0h - shadow) * (_ScatterColor.rgb - 0.45h) * 0.35h;
                return wrapped * saturate(sh);
            }

            half3 SkinLight(Light light, half3 N, half3 V, half3 albedo, half rough, half thickness, half curvature)
            {
                half3 L = light.direction;
                half NdotL = dot(N, L);
                half atten = light.distanceAttenuation;
                half shadow = light.shadowAttenuation;
                half3 radiance = light.color * atten;

                half3 diffuse = albedo * SkinDiffuse(NdotL, curvature, shadow);

                half3 H = SafeNormalize(L + V);
                half nl = saturate(NdotL), nv = saturate(dot(N, V)) + 1e-4h, nh = saturate(dot(N, H)), vh = saturate(dot(V, H));
                half a1 = max(rough * rough, 0.02h);
                half a2 = max(a1 * 0.45h, 0.01h);
                half D = lerp(CharD_GGX(nh, a1), CharD_GGX(nh, a2), 0.15h);
                half spec = D * CharV_SmithJoint(nl, nv, a1) * CharFresnel(_SpecularF0, vh) * nl * shadow;

                half3 back = -(L + N * 0.3h);
                half trans = pow(saturate(dot(V, back)), 4.0h) * thickness * _TransmissionStrength;
                half3 transmission = trans * _TransmissionColor.rgb * albedo * lerp(0.3h, 1.0h, shadow);

                return (diffuse + spec.xxx + transmission) * radiance;
            }

            half4 SkinFrag(CharVaryings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                half4 albedoTex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv);
                half3 albedo = albedoTex.rgb * _BaseColor.rgb;
                half4 mask = SAMPLE_TEXTURE2D(_MaskMap, sampler_MaskMap, i.uv);

                half3 nTS = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, i.uv), _BumpScale);
                half3 dTS = UnpackNormalScale(SAMPLE_TEXTURE2D(_DetailNormalMap, sampler_DetailNormalMap, i.uv * _DetailTiling), _DetailStrength);
                nTS = normalize(half3(nTS.xy + dTS.xy, nTS.z * dTS.z));
                half3x3 tbn = CharTBN(i);
                half3 N = normalize(mul(nTS, tbn));
                half3 Ngeo = normalize(i.normalWS);

                InputData input = CharInputData(i, N, i.positionCS);
                half3 V = input.viewDirectionWS;
                half rough = saturate(mask.g * _Roughness);
                half cavity = lerp(1.0h, mask.r, _CavityStrength);
                half thickness = mask.b;
                half curvature = CharCurvature(i.positionWS, Ngeo) * _CurvatureScale;

                AmbientOcclusionFactor ao = GetScreenSpaceAmbientOcclusion(input.normalizedScreenSpaceUV);
                half occlusion = min(cavity, ao.indirectAmbientOcclusion);

                Light mainLight = GetMainLight(input.shadowCoord, input.positionWS, input.shadowMask);
                mainLight.color *= ao.directAmbientOcclusion;
                half3 color = SkinLight(mainLight, N, V, albedo, rough, thickness, curvature);

            #if defined(_ADDITIONAL_LIGHTS)
                uint lightCount = GetAdditionalLightsCount();
                InputData inputData = input;
            #if USE_FORWARD_PLUS
                for (uint li = 0; li < min(URP_FP_DIRECTIONAL_LIGHTS_COUNT, MAX_VISIBLE_LIGHTS); li++)
                {
                    Light l = GetAdditionalLight(li, input.positionWS, input.shadowMask);
                    color += SkinLight(l, N, V, albedo, rough, thickness, curvature);
                }
            #endif
                LIGHT_LOOP_BEGIN(lightCount)
                    Light l = GetAdditionalLight(lightIndex, input.positionWS, input.shadowMask);
                    color += SkinLight(l, N, V, albedo, rough, thickness, curvature);
                LIGHT_LOOP_END
            #endif

                // Ambient: SH diffuse (slightly softened by scattering) + environment specular.
                half3 ambientN = normalize(lerp(N, Ngeo, 0.35h));
                half3 indirectDiffuse = SampleSH(ambientN) * albedo * occlusion;
                half3 R = reflect(-V, N);
                half nv = saturate(dot(N, V));
                half fresnel = _SpecularF0 + (1.0h - _SpecularF0) * pow(1.0h - nv, 5.0h) * (1.0h - rough);
                half3 indirectSpec = GlossyEnvironmentReflection(R, rough, occlusion) * fresnel;
                color += indirectDiffuse + indirectSpec;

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
