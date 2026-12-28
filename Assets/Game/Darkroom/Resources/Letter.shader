Shader "Darkroom/Letter"{
Properties{_MainTex("Atlas",2D)="white"{}}
SubShader{Tags{"RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent"}
Pass{ ZWrite Off ZTest LEqual Blend SrcAlpha OneMinusSrcAlpha Cull Back
HLSLPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
struct V{float4 p:SV_POSITION;float2 uv:TEXCOORD0;float4 c:COLOR;float3 world:TEXCOORD1;};
V vert(float3 p:POSITION,float2 uv:TEXCOORD0,float4 c:COLOR){V o;o.p=TransformObjectToHClip(p);o.uv=uv;o.c=c;o.world=TransformObjectToWorld(p);return o;}
TEXTURE2D(_MainTex);SAMPLER(sampler_MainTex);
float _Fault,_LabPower;
float4 frag(V i):SV_Target{
 float3 p=i.world;
 float3 a=p-float3(-1.94,2.4,.45), b=p-float3(-2.51,1.52,-.12);
 float3 key=float3(1,.92,.78)*(.12+.68/(1+dot(a,a))+.51/(1+3*dot(b,b)));
 key*=1.-_Fault*.73;
 if(p.z>3)key=float3(.28,.11,.08)*(.31+_LabPower);
 if(p.z< -2.7)key=float3(.42,.48,.54);
 float3 grain=frac(floor(p*650)*float3(.137,.139,.141));
 float wear=.76+.24*frac(dot(grain,grain.yzx+17.51));
 float coverage=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv).a;
 return float4(i.c.rgb*i.c.rgb*key*wear,i.c.a*coverage);
}
ENDHLSL
}}}
