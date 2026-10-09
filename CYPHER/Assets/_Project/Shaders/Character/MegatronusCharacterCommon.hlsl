#ifndef MEGATRONUS_CHARACTER_COMMON_INCLUDED
#define MEGATRONUS_CHARACTER_COMMON_INCLUDED

// Shared vertex plumbing, BRDF helpers and the shadow / depth / depth-normals passes for the
// MEGATRONUS character shaders (skin, eye, hair). The including shader must declare its
// UnityPerMaterial CBUFFER (with _BaseMap_ST and _Cutoff) and TEXTURE2D(_BaseMap) first.

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

struct CharAttributes
{
    float4 positionOS : POSITION;
    float3 normalOS   : NORMAL;
    float4 tangentOS  : TANGENT;
    float2 uv         : TEXCOORD0;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct CharVaryings
{
    float4 positionCS : SV_POSITION;
    float2 uv         : TEXCOORD0;
    float3 positionWS : TEXCOORD1;
    half3  normalWS   : TEXCOORD2;
    half4  tangentWS  : TEXCOORD3; // w = bitangent sign
    half   fogFactor  : TEXCOORD4;
    UNITY_VERTEX_INPUT_INSTANCE_ID
    UNITY_VERTEX_OUTPUT_STEREO
};

CharVaryings CharVert(CharAttributes v)
{
    CharVaryings o = (CharVaryings)0;
    UNITY_SETUP_INSTANCE_ID(v);
    UNITY_TRANSFER_INSTANCE_ID(v, o);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    VertexPositionInputs p = GetVertexPositionInputs(v.positionOS.xyz);
    VertexNormalInputs n = GetVertexNormalInputs(v.normalOS, v.tangentOS);
    o.positionCS = p.positionCS;
    o.positionWS = p.positionWS;
    o.normalWS = n.normalWS;
    o.tangentWS = half4(n.tangentWS, v.tangentOS.w * GetOddNegativeScale());
    o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
    o.fogFactor = ComputeFogFactor(p.positionCS.z);
    return o;
}

half3x3 CharTBN(CharVaryings i)
{
    half3 n = normalize(i.normalWS);
    half3 t = normalize(i.tangentWS.xyz - n * dot(i.tangentWS.xyz, n));
    half3 b = cross(n, t) * i.tangentWS.w;
    return half3x3(t, b, n);
}

InputData CharInputData(CharVaryings i, half3 normalWS, float4 positionCS)
{
    InputData d = (InputData)0;
    d.positionWS = i.positionWS;
    d.positionCS = positionCS;
    d.normalWS = normalWS;
    d.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.positionWS);
    d.shadowCoord = TransformWorldToShadowCoord(i.positionWS);
    d.fogCoord = i.fogFactor;
    d.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(positionCS);
    d.shadowMask = half4(1, 1, 1, 1);
    d.bakedGI = SampleSH(normalWS);
    return d;
}

// --- BRDF helpers -------------------------------------------------------------------------
half CharD_GGX(half NdotH, half a)
{
    half a2 = a * a;
    half d = (NdotH * a2 - NdotH) * NdotH + 1.0h;
    return a2 / max(PI * d * d, 1e-6h);
}

half CharV_SmithJoint(half NdotL, half NdotV, half a)
{
    half gv = NdotL * (NdotV * (1.0h - a) + a);
    half gl = NdotV * (NdotL * (1.0h - a) + a);
    return 0.5h / max(gv + gl, 1e-5h);
}

half CharFresnel(half F0, half VdotH)
{
    half f = pow(1.0h - VdotH, 5.0h);
    return F0 + (1.0h - F0) * f;
}

// Screen-space surface curvature (1 / radius), the input of pre-integrated skin scattering.
half CharCurvature(float3 positionWS, half3 normalWS)
{
    float dn = length(fwidth(normalWS));
    float dp = length(fwidth(positionWS));
    return (half)(dn / max(dp, 1e-5));
}

// Interleaved gradient noise, jittered per frame so TAA resolves dithered alpha into smooth coverage.
half CharDither(float2 pixel)
{
    float frame = fmod(_Time.y * 60.0, 64.0);
    pixel += 5.588238 * floor(frame);
    return frac(52.9829189 * frac(dot(pixel, float2(0.06711056, 0.00583715))));
}

// --- ShadowCaster / DepthOnly / DepthNormals ---------------------------------------------
float3 _LightDirection;
float3 _LightPosition;

struct CharDepthVaryings
{
    float4 positionCS : SV_POSITION;
    float2 uv         : TEXCOORD0;
    half3  normalWS   : TEXCOORD1;
    UNITY_VERTEX_INPUT_INSTANCE_ID
    UNITY_VERTEX_OUTPUT_STEREO
};

CharDepthVaryings CharShadowVert(CharAttributes v)
{
    CharDepthVaryings o = (CharDepthVaryings)0;
    UNITY_SETUP_INSTANCE_ID(v);
    UNITY_TRANSFER_INSTANCE_ID(v, o);
    float3 posWS = TransformObjectToWorld(v.positionOS.xyz);
    float3 nWS = TransformObjectToWorldNormal(v.normalOS);
#if _CASTING_PUNCTUAL_LIGHT_SHADOW
    float3 lightDir = normalize(_LightPosition - posWS);
#else
    float3 lightDir = _LightDirection;
#endif
    float4 posCS = TransformWorldToHClip(ApplyShadowBias(posWS, nWS, lightDir));
#if UNITY_REVERSED_Z
    posCS.z = min(posCS.z, UNITY_NEAR_CLIP_VALUE);
#else
    posCS.z = max(posCS.z, UNITY_NEAR_CLIP_VALUE);
#endif
    o.positionCS = posCS;
    o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
    return o;
}

CharDepthVaryings CharDepthVert(CharAttributes v)
{
    CharDepthVaryings o = (CharDepthVaryings)0;
    UNITY_SETUP_INSTANCE_ID(v);
    UNITY_TRANSFER_INSTANCE_ID(v, o);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
    o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
    o.normalWS = TransformObjectToWorldNormal(v.normalOS);
    return o;
}

void CharAlphaClip(float2 uv)
{
#if defined(_ALPHATEST_ON)
    clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv).a * _BaseColor.a - _Cutoff);
#endif
}

half4 CharShadowFrag(CharDepthVaryings i) : SV_Target
{
    UNITY_SETUP_INSTANCE_ID(i);
    CharAlphaClip(i.uv);
    return 0;
}

half4 CharDepthFrag(CharDepthVaryings i) : SV_Target
{
    UNITY_SETUP_INSTANCE_ID(i);
    CharAlphaClip(i.uv);
    return i.positionCS.z;
}

half4 CharDepthNormalsFrag(CharDepthVaryings i, bool front : SV_IsFrontFace) : SV_Target
{
    UNITY_SETUP_INSTANCE_ID(i);
    CharAlphaClip(i.uv);
    half3 n = NormalizeNormalPerPixel(i.normalWS) * (front ? 1.0h : -1.0h);
    return half4(n, 0.0h);
}

#endif
