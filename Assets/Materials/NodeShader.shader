// Draws a NodePrimitive with the matrix its SceneNode hierarchy composed for it
// (MyTRSMatrix) instead of the object-to-world matrix Unity would supply, in the
// colour the primitive carries (MyColor). Lighting is the game's toon lighting, so
// the launcher arm matches the rest of the scene, casts shadows and writes depth,
// all through the same hand-built matrix.
Shader "Game/NodeShader"
{
    Properties
    {
        _ShadeTint ("Shade Tint", Color) = (0.56, 0.53, 0.86, 1)
        _BandSoftness ("Band Softness", Range(0.001, 0.5)) = 0.03
        _TopLight ("Sky Fill On Top Faces", Range(0, 1)) = 0.25
        _RimColor ("Rim Color (A = strength)", Color) = (1, 0.93, 0.8, 0.25)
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
            #define TOON_NODE_MATRIX
            #include "Assets/Art/Shaders/ToonCore.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0

            HLSLPROGRAM
            #pragma vertex ToonShadowVertex
            #pragma fragment ToonShadowFragment
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #define TOON_NODE_MATRIX
            #include "Assets/Art/Shaders/ToonCore.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On
            ColorMask R

            HLSLPROGRAM
            #pragma vertex ToonDepthVertex
            #pragma fragment ToonDepthFragment
            #define TOON_NODE_MATRIX
            #include "Assets/Art/Shaders/ToonCore.hlsl"
            ENDHLSL
        }
    }
}
