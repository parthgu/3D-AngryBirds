// Shared by Game/Toon and NodeShader, so the launcher arm (drawn with its own
// scene-node matrices) is lit exactly like everything else in the frame.
//
// Define TOON_VERTEX_COLOR to multiply the base colour by the mesh's vertex colour
// (used by Game/ToonParticle for debris).
//
// Define TOON_NODE_MATRIX before including this file to position vertices with
// MyTRSMatrix (composed by SceneNode / NodePrimitive) instead of Unity's
// object-to-world matrix.
#ifndef GAME_TOON_CORE_INCLUDED
#define GAME_TOON_CORE_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

CBUFFER_START(UnityPerMaterial)
    half4 _BaseColor;
    half4 _ShadeTint;
    half4 _RimColor;
    half4 _SpecColor;
    half4 _EmissionColor;
    half _RimPower;
    half _SpecSize;
    half _BandSoftness;
    half _CheckerScale;
    half _CheckerStrength;
    half _TopLight;
CBUFFER_END

#ifdef TOON_NODE_MATRIX
    // Set per renderer through a MaterialPropertyBlock by NodePrimitive.
    float4x4 MyTRSMatrix;
    half4 MyColor;
#endif

struct ToonAttributes
{
    float4 positionOS : POSITION;
    float3 normalOS : NORMAL;
#ifdef TOON_VERTEX_COLOR
    half4 color : COLOR;
#endif
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct ToonVaryings
{
    float4 positionCS : SV_POSITION;
    float3 positionWS : TEXCOORD0;
    half3 normalWS : TEXCOORD1;
    half fogFactor : TEXCOORD2;
#ifdef TOON_VERTEX_COLOR
    half4 color : COLOR;
#endif
    UNITY_VERTEX_INPUT_INSTANCE_ID
    UNITY_VERTEX_OUTPUT_STEREO
};

void ToonWorldSpace(float3 positionOS, float3 normalOS, out float3 positionWS, out float3 normalWS)
{
#ifdef TOON_NODE_MATRIX
    positionWS = mul(MyTRSMatrix, float4(positionOS, 1.0)).xyz;
    // Normals need the inverse transpose. For a rotation-and-scale matrix that is the
    // same matrix with each axis divided by its squared scale.
    float3x3 m = (float3x3)MyTRSMatrix;
    float3 scaleSq = float3(dot(m._m00_m10_m20, m._m00_m10_m20), dot(m._m01_m11_m21, m._m01_m11_m21), dot(m._m02_m12_m22, m._m02_m12_m22));
    normalWS = normalize(mul(m, normalOS / max(scaleSq, 1e-6)));
#else
    positionWS = TransformObjectToWorld(positionOS);
    normalWS = TransformObjectToWorldNormal(normalOS);
#endif
}

ToonVaryings ToonVertex(ToonAttributes input)
{
    ToonVaryings output = (ToonVaryings)0;
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_TRANSFER_INSTANCE_ID(input, output);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

    float3 positionWS;
    float3 normalWS;
    ToonWorldSpace(input.positionOS.xyz, input.normalOS, positionWS, normalWS);
    output.positionWS = positionWS;
    output.normalWS = normalWS;
    output.positionCS = TransformWorldToHClip(positionWS);
    output.fogFactor = ComputeFogFactor(output.positionCS.z);
#ifdef TOON_VERTEX_COLOR
    output.color = input.color;
#endif
    return output;
}

half4 ToonFragment(ToonVaryings input) : SV_Target
{
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

    half3 normalWS = normalize(input.normalWS);
    half3 viewWS = normalize(GetWorldSpaceViewDir(input.positionWS));

#ifdef TOON_NODE_MATRIX
    half3 albedo = MyColor.rgb;
#else
    half3 albedo = _BaseColor.rgb;
#endif
#ifdef TOON_VERTEX_COLOR
    // Mesh particles carry their colour per vertex.
    albedo *= input.color.rgb;
#endif

    // Optional world-space checker, used to give the ground a sense of scale.
    if (_CheckerStrength > 0.0)
    {
        float2 cell = floor(input.positionWS.xz / max(_CheckerScale, 0.01));
        half checker = fmod(abs(cell.x + cell.y), 2.0);
        albedo *= 1.0 - _CheckerStrength * checker;
    }

    Light mainLight = GetMainLight(TransformWorldToShadowCoord(input.positionWS));
    half ndl = dot(normalWS, mainLight.direction);

    // Two flat bands: lit and shade. Cast shadows fall into the shade band too.
    half band = smoothstep(-_BandSoftness, _BandSoftness, ndl) * mainLight.shadowAttenuation;

    half3 lit = albedo * mainLight.color;
    // Shade is tinted, never black, and a little brighter on faces that look at the sky.
    half3 shade = albedo * _ShadeTint.rgb * (1.0 + _TopLight * saturate(normalWS.y));
    half3 color = lerp(shade, lit, band);

    // Hard-edged highlight.
    half3 halfDir = normalize(mainLight.direction + viewWS);
    half spec = smoothstep(1.0 - _SpecSize, 1.0 - _SpecSize + 0.02, dot(normalWS, halfDir)) * band;
    color += _SpecColor.rgb * spec * _SpecColor.a;

    // Rim on the lit side picks the silhouette out of the background.
    half fresnel = pow(1.0 - saturate(dot(normalWS, viewWS)), _RimPower);
    half rim = smoothstep(0.5, 0.56, fresnel) * (0.35 + 0.65 * band);
    color += _RimColor.rgb * rim * _RimColor.a;

    color += _EmissionColor.rgb;
    color = MixFog(color, input.fogFactor);
    return half4(color, 1.0);
}

// ---- Shadow caster ----------------------------------------------------------

float3 _LightDirection;
float3 _LightPosition;

struct ToonShadowVaryings
{
    float4 positionCS : SV_POSITION;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

ToonShadowVaryings ToonShadowVertex(ToonAttributes input)
{
    ToonShadowVaryings output;
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_TRANSFER_INSTANCE_ID(input, output);

    float3 positionWS;
    float3 normalWS;
    ToonWorldSpace(input.positionOS.xyz, input.normalOS, positionWS, normalWS);

#if _CASTING_PUNCTUAL_LIGHT_SHADOW
    float3 lightDirectionWS = normalize(_LightPosition - positionWS);
#else
    float3 lightDirectionWS = _LightDirection;
#endif

    float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDirectionWS));
    output.positionCS = ApplyShadowClamping(positionCS);
    return output;
}

half4 ToonShadowFragment(ToonShadowVaryings input) : SV_Target
{
    return 0;
}

// ---- Depth only -------------------------------------------------------------

ToonShadowVaryings ToonDepthVertex(ToonAttributes input)
{
    ToonShadowVaryings output;
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_TRANSFER_INSTANCE_ID(input, output);

    float3 positionWS;
    float3 normalWS;
    ToonWorldSpace(input.positionOS.xyz, input.normalOS, positionWS, normalWS);
    output.positionCS = TransformWorldToHClip(positionWS);
    return output;
}

half4 ToonDepthFragment(ToonShadowVaryings input) : SV_Target
{
    return 0;
}

#endif
