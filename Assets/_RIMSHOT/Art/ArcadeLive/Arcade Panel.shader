Shader "Rimshot/Arcade Panel"
{
 Properties { _StageTint("Tint",Color)=(.3,.8,1,1) _SongBeat("Beat",Float)=0 _Energy("Energy",Float)=0 _Accent("Accent",Float)=0 _Gain("Gain",Float)=1 }
 SubShader { Tags{"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"} Pass {
 HLSLPROGRAM
 #pragma vertex Vert
 #pragma fragment Frag
 #pragma multi_compile_instancing
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 CBUFFER_START(UnityPerMaterial)
 half4 _StageTint;float _SongBeat,_Energy,_Accent,_Gain;
 CBUFFER_END
 struct A{float4 p:POSITION;float2 uv:TEXCOORD0;UNITY_VERTEX_INPUT_INSTANCE_ID};
 struct V{float4 p:SV_POSITION;float2 uv:TEXCOORD0;UNITY_VERTEX_OUTPUT_STEREO};
 V Vert(A a){V v=(V)0;UNITY_SETUP_INSTANCE_ID(a);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(v);v.p=TransformObjectToHClip(a.p.xyz);v.uv=a.uv;return v;}
 half4 Frag(V v):SV_Target{UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(v);float column=floor(v.uv.x*24);float h=.15+.65*(.5+.5*sin(column*1.75+_SongBeat*.55));float cell=step(.18,frac(v.uv.x*24))*step(.12,frac(v.uv.y*15));float bar=step(v.uv.y,h)*cell;half3 tint=lerp(half3(.1,.58,.7),half3(1,.52,.16),v.uv.x);return half4(half3(.012,.018,.024)+tint*bar*(.5+.12*_Accent)*max(.5,_Gain),1);}
 ENDHLSL
 }}
}
