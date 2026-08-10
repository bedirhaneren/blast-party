// The playfield floor is painted into the background image, so there is no lit geometry for
// the ball, the crates or the table to drop a shadow onto - everything reads as floating.
// This draws nothing but the shadow that lands on it, tinting the painted floor underneath,
// which puts every object back in contact with the ground without covering the artwork.
Shader "BlastParty/ShadowCatcher"
{
    Properties
    {
        _ShadowColor ("Shadow Color", Color) = (0.10, 0.06, 0.16, 1)
        _Strength ("Strength", Range(0, 1)) = 0.45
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
            Name "ShadowCatcher"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _SHADOWS_SOFT

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _ShadowColor;
                half _Strength;
            CBUFFER_END

            Varyings vert (Attributes input)
            {
                Varyings output;
                VertexPositionInputs positions = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = positions.positionCS;
                output.positionWS = positions.positionWS;
                return output;
            }

            half4 frag (Varyings input) : SV_Target
            {
                #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
                    float4 shadowCoord = ComputeScreenPos(input.positionCS);
                #else
                    float4 shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                #endif

                half attenuation = MainLightRealtimeShadow(shadowCoord);

                // Past the shadow distance the attenuation is already 1, so the plane fades to
                // fully transparent on its own and needs no extra distance falloff.
                half alpha = (1.0 - attenuation) * _Strength;
                return half4(_ShadowColor.rgb, alpha);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
