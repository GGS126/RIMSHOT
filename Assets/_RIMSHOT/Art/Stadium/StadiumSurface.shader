Shader "Rimshot/Stadium Surface"
{
    Properties
    {
        _StageTint ("Stage tint", Color) = (1, 1, 1, 1)
        _SongBeat ("Song beat", Float) = 0
        _Celebration ("Celebration", Range(0, 1)) = 0
        _Motion ("Audience motion", Range(0, 1)) = 0
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _StageTint;
                float _SongBeat;
                float _Motion;
                float _Celebration;
            CBUFFER_END

            struct Attributes
            {
                float4 position : POSITION;
                half4 color : COLOR;
                float4 motion : TEXCOORD0;
                float3 shoulder : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 position : SV_POSITION;
                half3 color : COLOR;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                float3 positionOS = input.position.xyz;
                half crowdShade = 1;
                if (input.motion.w > 0)
                {
                    float distanceSq = dot(positionOS.xz, positionOS.xz);
                    half far = smoothstep(34, 80, distanceSq);
                    crowdShade = lerp(1, .43, far);
                    float phase = _SongBeat * input.motion.y * 3.141593 + input.motion.x;
                    float wave = sin(phase);
                    float group = .72 + .28 * sin(input.motion.x * 2.13);
                    float excite = smoothstep(group - .45, group, _Celebration);
                    if (abs(input.motion.z) > 0)
                    {
                        float clap = smoothstep(0.22, 0.48, _Motion);
                        float cheer = excite;
                        float angle = lerp(0.09, -0.25 + 0.30 * wave, clap);
                        angle = input.motion.z * lerp(angle, 2.28 + 0.29 * wave, cheer);
                        float s, c;
                        sincos(angle, s, c);
                        float2 arm = positionOS.xy - input.shoulder.xy;
                        positionOS.xy = input.shoulder.xy + float2(c * arm.x - s * arm.y, s * arm.x + c * arm.y);
                        positionOS.z -= (0.08 + 0.04 * wave) * clap;
                    }
                    positionOS.y += .17 * excite * pow(max(0, wave), 2);
                    positionOS.y += (0.004 + 0.025 * _Motion) * (0.5 + 0.5 * wave) * (1 - .75 * far);
                    positionOS.x += 0.04 * _Motion * sin(phase * 0.64) * (1 - far);
                }
                output.position = TransformObjectToHClip(positionOS);
                output.color = input.color.rgb * _StageTint.rgb * crowdShade;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                return half4(input.color, 1);
            }
            ENDHLSL
        }
    }
}
