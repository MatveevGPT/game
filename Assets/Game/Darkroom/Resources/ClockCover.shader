Shader "Darkroom/ClockCover" {
SubShader { Tags { "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" }
Pass { Blend SrcAlpha OneMinusSrcAlpha ZWrite Off
HLSLPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
struct Data {float4 pos:SV_POSITION;float3 world:TEXCOORD0;float3 normal:TEXCOORD1;};
Data vert(float3 p:POSITION,float3 n:NORMAL){
    Data o;o.world=TransformObjectToWorld(p);o.pos=TransformWorldToHClip(o.world);
    o.normal=TransformObjectToWorldNormal(n);return o;
}
float4 frag(Data i):SV_Target{
    float3 n=normalize(i.normal),v=normalize(_WorldSpaceCameraPos-i.world);
    float edge=pow(1-saturate(dot(n,v)),4);
    float shine=pow(saturate(dot(reflect(-v,n),normalize(float3(-1,2.32,.12)-i.world))),90);
    return float4(.57,.53,.41,.018+.16*edge+.24*shine);
}
ENDHLSL
}}}
