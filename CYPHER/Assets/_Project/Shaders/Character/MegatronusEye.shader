// Realistic eye for MetaHuman-style eyeballs (sclera + iris in one UV square, iris centred at 0.5, 0.5).
// Iris sits below a wet cornea: view-dependent parallax refraction, pupil dilation, limbal ring,
// caustic brightening on the side away from the light, mirror-like cornea specular.
Shader "MEGATRONUS/Eye"
{
    Properties
    {
        _BaseMap ("Sclera + Iris", 2D) = "white" {}
        _BaseColor ("Tint", Color) = (1, 1, 1, 1)
        _IrisRadius ("Iris Radius (UV)", Range(0.05, 0.35)) = 0.16
        _PupilScale ("Pupil Dilation", Range(0.5, 2)) = 1
        _PupilRadius ("Pupil Radius (UV)", Range(0.01, 0.15)) = 0.055
        _IrisDepth ("Iris Depth (parallax)", Range(0, 0.15)) = 0.06
        _LimbalWidth ("Limbal Ring Width", Range(0, 0.1)) = 0.025
        _LimbalDarkness ("Limbal Ring Darkness", Range(0, 1)) = 0.6
        _ScleraShade ("Sclera Edge Shade", Range(0, 1)) = 0.35
        _CorneaSmoothness ("Cornea Smoothness", Range(0.5, 1)) = 0.96
        _CausticStrength ("Iris Caustic", Range(0, 2)) = 0.8
        _Cutoff ("Alpha Cutoff", Range(0, 1)) = 0.5
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            half _IrisRadius, _PupilScale, _PupilRadius, _IrisDepth, _LimbalWidth, _LimbalDarkness;
            half _ScleraShade, _CorneaSmoothness, _CausticStrength, _Cutoff;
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
            #pragma fragment EyeFrag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile _ _FORWARD_PLUS
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            half3 EyeLight(Light light, half3 N, half3 V, half3 albedo, half irisMask, half3 irisN)
            {
                half3 L = light.direction;
                half3 radiance = light.color * light.distanceAttenuation * light.shadowAttenuation;
                half3 diffuse = albedo * saturate((dot(N, L) + 0.15h) / 1.15h);
                // Light focused by the cornea lands on the far side of the iris.
                half caustic = pow(saturate(dot(irisN, -L) * 0.5h + 0.5h), 3.0h) * irisMask * _CausticStrength;
                diffuse += albedo * caustic;
                half3 H = SafeNormalize(L + V);
                half a = max(1.0h - _CorneaSmoothness, 0.01h);
                a *= a;
                half nl = saturate(dot(N, L)), nv = saturate(dot(N, V)) + 1e-4h;
                half spec = CharD_GGX(saturate(dot(N, H)), a) * CharV_SmithJoint(nl, nv, a)
                          * CharFresnel(0.025h, saturate(dot(V, H))) * nl;
                return (diffuse + spec.xxx) * radiance;
            }

            half4 EyeFrag(CharVaryings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                half3x3 tbn = CharTBN(i);
                half3 N = tbn[2];
                half3 V = GetWorldSpaceNormalizeViewDir(i.positionWS);

                float2 uv = i.uv;
                float2 d = uv - 0.5;
                float r = length(d);
                half irisMask = smoothstep(_IrisRadius + 0.006, _IrisRadius - 0.006, r);

                // Parallax: the iris plane sits behind the cornea bulge.
                half3 vTS = mul(tbn, V);
                float2 offset = -vTS.xy / max(vTS.z, 0.25h) * _IrisDepth * irisMask;
                float2 uvIris = uv + offset;
                float2 di = uvIris - 0.5;
                float ri = length(di);
                // Pupil dilation: radially remap inside the iris so the pupil grows without scaling the rim.
                float pupil = _PupilRadius * _PupilScale;
                float remapped = ri < pupil ? ri * (_PupilRadius / pupil)
                               : lerp(_PupilRadius, _IrisRadius, saturate((ri - pupil) / max(_IrisRadius - pupil, 1e-3)));
                float2 uvSample = lerp(uv, 0.5 + di / max(ri, 1e-4) * remapped, irisMask);

                half3 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uvSample).rgb * _BaseColor.rgb;
                half limbal = smoothstep(_IrisRadius - _LimbalWidth, _IrisRadius, ri) * irisMask;
                albedo *= 1.0h - limbal * _LimbalDarkness;
                // Sclera darkens towards the eyelids (ambient occlusion of the socket).
                albedo *= lerp(1.0h, 1.0h - _ScleraShade, smoothstep(0.25, 0.5, r) * (1.0h - irisMask));

                half3 irisN = normalize(mul(half3(-di * 2.0, 1.0), tbn));
                InputData input = CharInputData(i, N, i.positionCS);
                AmbientOcclusionFactor ao = GetScreenSpaceAmbientOcclusion(input.normalizedScreenSpaceUV);

                Light mainLight = GetMainLight(input.shadowCoord, input.positionWS, input.shadowMask);
                half3 color = EyeLight(mainLight, N, V, albedo, irisMask, irisN);
            #if defined(_ADDITIONAL_LIGHTS)
                uint lightCount = GetAdditionalLightsCount();
                InputData inputData = input;
            #if USE_FORWARD_PLUS
                for (uint li = 0; li < min(URP_FP_DIRECTIONAL_LIGHTS_COUNT, MAX_VISIBLE_LIGHTS); li++)
                    color += EyeLight(GetAdditionalLight(li, input.positionWS, input.shadowMask), N, V, albedo, irisMask, irisN);
            #endif
                LIGHT_LOOP_BEGIN(lightCount)
                    color += EyeLight(GetAdditionalLight(lightIndex, input.positionWS, input.shadowMask), N, V, albedo, irisMask, irisN);
                LIGHT_LOOP_END
            #endif

                half nv = saturate(dot(N, V));
                half fresnel = 0.025h + 0.975h * pow(1.0h - nv, 5.0h);
                color += SampleSH(N) * albedo * ao.indirectAmbientOcclusion;
                color += GlossyEnvironmentReflection(reflect(-V, N), 1.0h - _CorneaSmoothness, ao.indirectAmbientOcclusion) * max(fresnel, 0.04h);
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
