// Soft additive glow for the light beam, fireflies and markers.
// Bright (HDR) colours get picked up by Bloom and bleed light around them.
Shader "Lumenvale/Glow"
{
    Properties
    {
        [HDR] _Color ("Color", Color) = (2, 1.6, 0.8, 1)
        _Softness ("Edge Softness (0 = solid)", Range(0, 6)) = 0
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "Glow"
            Tags { "LightMode" = "UniversalForward" }

            Blend One One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half _Softness;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
                float3 viewDirWS : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.viewDirWS = _WorldSpaceCameraPos.xyz - positionWS;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                // Fade towards the silhouette so shapes look like soft blobs of light.
                float facing = abs(dot(normalize(input.normalWS), normalize(input.viewDirWS)));
                float fade = pow(max(facing, 0.0001), _Softness);
                return half4(_Color.rgb * fade, 1.0);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
