Shader "Rimshot/Arena LED"
{
    Properties
    {
        _StageTint ("Accent", Color) = (0.16, 0.68, 1, 1)
        _SongBeat ("Beat", Float) = 0
        _Energy ("Energy", Range(0, 1)) = 0
        _Accent ("Strike", Range(0, 1)) = 0
        _Mode ("Mode", Range(0, 1)) = 0
        _Gain ("Brightness", Range(0, 1)) = 0.65
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _StageTint;
                float _SongBeat;
                half _Energy;
                half _Accent;
                half _Mode;
                half _Gain;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                float2 screen : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float screen : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                output.screen = input.screen.x;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 p = input.uv * 2 - 1;
                float2 aspect = float2(lerp(1.85, .7, input.screen), 1);
                float r = length(p * aspect);
                float travel = _SongBeat;
                float band = abs(frac(r * 1.62 - travel * .5) - .5);
                half rings = 1 - smoothstep(.025, .09, band);
                float diagonal = abs(p.x) * 1.5 + abs(p.y) - travel * .26;
                half chevrons = 1 - smoothstep(.06, .13, abs(frac(diagonal * 3) - .5));
                half frame = smoothstep(.89, .94, max(abs(p.x), abs(p.y)));
                half mask = lerp(smoothstep(.28, .78, r), 1, input.screen * .65);
                half pattern = lerp(rings, chevrons, _Mode);
                half glow = (.10 + .23 * _Energy + .20 * _Accent) * pattern * mask + frame * .16;
                half3 base = half3(.015, .027, .048) + _StageTint.rgb * .025;
                return half4(base + _StageTint.rgb * glow * _Gain, 1);
            }
            ENDHLSL
        }
    }
}
