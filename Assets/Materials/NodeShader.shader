// Draws a NodePrimitive with the matrix its SceneNode hierarchy composed for it
// (MyTRSMatrix), instead of the object-to-world matrix Unity would supply.
Shader "Unlit/NodeShader"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        LOD 200

        Pass
        {
            Name "Unlit"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            float4x4 MyTRSMatrix;
            half4 MyColor;

            Varyings vert(Attributes input)
            {
                Varyings output;
                float4 positionWS = mul(MyTRSMatrix, float4(input.positionOS.xyz, 1.0));
                output.positionCS = TransformWorldToHClip(positionWS.xyz);
                output.uv = input.uv;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                half4 col = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                col += MyColor;
                return col;
            }
            ENDHLSL
        }
    }
}
