// The realtime shadow falls off to the side of the table, so nothing darkens the floor right where
// the foot touches it and the table seems to hover. This draws a soft dark patch around the foot.
Shader "BlastParty/ContactShadow"
{
    Properties
    {
        _ShadowColor ("Shadow Color", Color) = (0.10, 0.06, 0.16, 1)
        _Strength ("Strength", Range(0, 1)) = 0.6
        _Softness ("Softness (world units)", Range(0.05, 2)) = 0.6
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Transparent-1"
        }

        Pass
        {
            Name "ContactShadow"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back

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
                float2 offsetWS : TEXCOORD0;
                float2 halfSizeWS : TEXCOORD1;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _ShadowColor;
                half _Strength;
                half _Softness;
            CBUFFER_END

            Varyings vert (Attributes input)
            {
                // Measured in world units so the soft edge stays even on a stretched quad.
                float2 size = float2(
                    length(TransformObjectToWorldDir(float3(1, 0, 0), false)),
                    length(TransformObjectToWorldDir(float3(0, 1, 0), false)));

                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.offsetWS = (input.uv - 0.5) * size;
                output.halfSizeWS = size * 0.5;
                return output;
            }

            half4 frag (Varyings input) : SV_Target
            {
                float2 beyondCore = max(abs(input.offsetWS) - (input.halfSizeWS - _Softness), 0);
                half fade = 1.0 - smoothstep(0.0, 1.0, length(beyondCore) / _Softness);
                return half4(_ShadowColor.rgb, fade * _Strength);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
