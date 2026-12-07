// Flat-colour particles and markers drawn as crisp shapes worked out from the UVs,
// so effects match the toy look without any textures. Colour comes from the vertex
// (particle colour) times _Color.
Shader "Game/Particle"
{
    Properties
    {
        [HDR] _Color ("Color", Color) = (1, 1, 1, 1)
        [KeywordEnum(Disc, Square, Ring, Soft)] _Shape ("Shape", Float) = 0
        _RingWidth ("Ring Width", Range(0.01, 0.5)) = 0.12
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma shader_feature_local _SHAPE_DISC _SHAPE_SQUARE _SHAPE_RING _SHAPE_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half _RingWidth;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv * 2.0 - 1.0;
                output.color = input.color * _Color;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                half d = length(input.uv);
                half aa = fwidth(d) * 1.5 + 0.001;
                half alpha = 1.0;
            #if defined(_SHAPE_SQUARE)
                alpha = 1.0;
            #elif defined(_SHAPE_RING)
                alpha = smoothstep(1.0, 1.0 - aa, d) * smoothstep(1.0 - _RingWidth * 2.0 - aa, 1.0 - _RingWidth * 2.0, d);
            #elif defined(_SHAPE_SOFT)
                alpha = saturate(1.0 - d);
                alpha *= alpha;
            #else
                alpha = smoothstep(1.0, 1.0 - aa, d);
            #endif
                return half4(input.color.rgb, input.color.a * alpha);
            }
            ENDHLSL
        }
    }
}
