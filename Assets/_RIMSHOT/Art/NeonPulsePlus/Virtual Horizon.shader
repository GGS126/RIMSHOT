Shader "Rimshot/Virtual Horizon" {
 SubShader { Tags {"RenderPipeline"="UniversalPipeline" "Queue"="Background" "RenderType"="Background"} Pass {
 ZWrite Off
 Cull Front
 HLSLPROGRAM
 #pragma vertex Vert
 #pragma fragment Frag
 #pragma multi_compile_instancing
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 struct A{float4 p:POSITION;UNITY_VERTEX_INPUT_INSTANCE_ID};struct V{float4 p:SV_POSITION;float3 d:TEXCOORD0;UNITY_VERTEX_OUTPUT_STEREO};
 V Vert(A a){V v=(V)0;UNITY_SETUP_INSTANCE_ID(a);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(v);v.p=TransformObjectToHClip(a.p.xyz);v.d=a.p.xyz;return v;}
 half4 Frag(V v):SV_Target{UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(v);float3 d=normalize(v.d);float h=exp(-abs(d.y)*7);float l=pow(saturate(dot(d,normalize(float3(-1,.12,.7)))),12);float r=pow(saturate(dot(d,normalize(float3(1,.18,.8)))),12);return half4(half3(.003,.005,.014)+h*half3(.008,.015,.029)+l*half3(.002,.018,.024)+r*half3(.018,.002,.016),1);}
 ENDHLSL
 } }
}
