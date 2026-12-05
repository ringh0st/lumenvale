// Stylised rippling water. No textures needed: the ripples are drawn by maths,
// and far away the water fades into the sky colour so the level floats in mist.
Shader "Lumenvale/Water"
{
    Properties
    {
        _DeepColor ("Deep Color", Color) = (0.05, 0.16, 0.30, 1)
        _ShallowColor ("Shallow Color", Color) = (0.12, 0.42, 0.52, 1)
        [HDR] _SparkleColor ("Sparkle Color", Color) = (0.55, 0.85, 0.80, 1)
        _HorizonColor ("Horizon Color (match camera background)", Color) = (0.05, 0.08, 0.16, 1)
        _Scale ("Ripple Size", Float) = 0.55
        _Speed ("Ripple Speed", Float) = 0.7
        _Sparkle ("Sparkle Amount", Range(0, 1)) = 0.35
        _FadeStart ("Fade Start Distance", Float) = 16
        _FadeEnd ("Fade End Distance", Float) = 42
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "Queue" = "Geometry"
            "RenderPipeline" = "UniversalPipeline"
        }

        Pass
        {
            Name "Water"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _DeepColor;
                half4 _ShallowColor;
                half4 _SparkleColor;
                half4 _HorizonColor;
                float _Scale;
                float _Speed;
                float _Sparkle;
                float _FadeStart;
                float _FadeEnd;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float2 p = input.positionWS.xz * _Scale;
                float t = _Time.y * _Speed;

                // Three wobbly layers of waves folded into each other.
                float wave = 0.0;
                p += float2(sin(p.y * 1.7 + t), cos(p.x * 1.3 - t * 0.8)) * 0.6;
                wave += sin(p.x + p.y + t);
                p += float2(sin(p.y * 1.7 + t * 1.3), cos(p.x * 1.3 - t)) * 0.6;
                wave += sin(p.x - p.y * 0.7 + t * 1.1);
                p += float2(sin(p.y * 1.7 + t * 1.6), cos(p.x * 1.3 - t * 1.2)) * 0.6;
                wave += sin(p.x * 0.8 + p.y + t * 0.9);
                wave = wave / 6.0 + 0.5;

                float3 color = lerp(_DeepColor.rgb, _ShallowColor.rgb, smoothstep(0.2, 0.9, wave));
                float sparkle = smoothstep(1.0 - _Sparkle * 0.5, 1.0, wave);
                color += _SparkleColor.rgb * sparkle;

                float dist = length(input.positionWS.xz);
                float fade = smoothstep(_FadeStart, _FadeEnd, dist);
                color = lerp(color, _HorizonColor.rgb, fade);

                return half4(color, 1.0);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
