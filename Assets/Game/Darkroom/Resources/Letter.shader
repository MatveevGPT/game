Shader "Darkroom/Letter"{
Properties{_MainTex("Atlas",2D)="white"{}}
SubShader{Tags{"RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent"}
Pass{ ZWrite Off ZTest LEqual Blend SrcAlpha OneMinusSrcAlpha Cull Back
HLSLPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
struct V{float4 p:SV_POSITION;float2 uv:TEXCOORD0;float4 c:COLOR;};
V vert(float3 p:POSITION,float2 uv:TEXCOORD0,float4 c:COLOR){V o;o.p=TransformObjectToHClip(p);o.uv=uv;o.c=c;return o;}
TEXTURE2D(_MainTex);SAMPLER(sampler_MainTex);
float4 frag(V i):SV_Target{return float4(i.c.rgb*i.c.rgb,i.c.a*SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv).a);}
ENDHLSL
}}}
