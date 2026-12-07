// Game/Toon for mesh particles: the same lighting, tinted by the particle's colour,
// so debris from any block material can share one particle system.
Shader "Game/ToonParticle"
{
    Properties
    {
        _BaseColor ("Base Color", Color) = (1, 1, 1, 1)
        _ShadeTint ("Shade Tint", Color) = (0.56, 0.53, 0.86, 1)
        _BandSoftness ("Band Softness", Range(0.001, 0.5)) = 0.03
        _TopLight ("Sky Fill On Top Faces", Range(0, 1)) = 0.25
        _RimColor ("Rim Color (A = strength)", Color) = (1, 0.93, 0.8, 0.15)
        _RimPower ("Rim Power", Range(0.5, 8)) = 2.5
        _SpecColor ("Highlight Color (A = strength)", Color) = (1, 1, 1, 0)
        _SpecSize ("Highlight Size", Range(0, 0.5)) = 0.05
        [HDR] _EmissionColor ("Emission", Color) = (0, 0, 0, 1)
        _CheckerScale ("Checker Scale", Float) = 4
        _CheckerStrength ("Checker Strength", Range(0, 0.5)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex ToonVertex
            #pragma fragment ToonFragment
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog
            #define TOON_VERTEX_COLOR
            #include "ToonCore.hlsl"
            ENDHLSL
        }
    }
}
