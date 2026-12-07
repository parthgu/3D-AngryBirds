// Gradient sky: horizon colour rising to the zenith colour, a soft glow around the
// sun, and a haze colour below the horizon so the world's edge never shows a seam.
Shader "Game/Sky"
{
    Properties
    {
        _TopColor ("Zenith", Color) = (0.29, 0.35, 0.66, 1)
        _MidColor ("Mid", Color) = (0.95, 0.66, 0.63, 1)
        _HorizonColor ("Horizon", Color) = (1, 0.79, 0.63, 1)
        _BelowColor ("Below Horizon", Color) = (0.9, 0.72, 0.62, 1)
        _MidHeight ("Mid Height", Range(0.02, 0.9)) = 0.22
        _SunDirection ("Direction To Sun", Vector) = (0.5, 0.4, 0.5, 0)
        [HDR] _SunColor ("Sun Glow", Color) = (1, 0.85, 0.6, 1)
        _SunSize ("Sun Glow Tightness", Range(1, 200)) = 24
        _SunDisc ("Sun Disc Size", Range(0.9, 1)) = 0.9975
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" }
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _TopColor;
                half4 _MidColor;
                half4 _HorizonColor;
                half4 _BelowColor;
                half4 _SunColor;
                float4 _SunDirection;
                half _MidHeight;
                half _SunSize;
                half _SunDisc;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 direction : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.direction = input.positionOS.xyz;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float3 dir = normalize(input.direction);
                half h = dir.y;

                half3 color;
                if (h >= 0.0)
                {
                    half3 low = lerp(_HorizonColor.rgb, _MidColor.rgb, smoothstep(0.0, _MidHeight, h));
                    color = lerp(low, _TopColor.rgb, smoothstep(_MidHeight * 0.6, 1.0, h));
                }
                else
                {
                    color = lerp(_HorizonColor.rgb, _BelowColor.rgb, smoothstep(0.0, -0.25, h));
                }

                half sunDot = saturate(dot(dir, normalize(_SunDirection.xyz)));
                color += _SunColor.rgb * pow(sunDot, _SunSize) * 0.6;
                color += _SunColor.rgb * smoothstep(_SunDisc, _SunDisc + 0.0006, sunDot);
                return half4(color, 1.0);
            }
            ENDHLSL
        }
    }
}
