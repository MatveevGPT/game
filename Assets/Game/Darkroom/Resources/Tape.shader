Shader "Darkroom/Tape"{
Properties{_MainTex("Scene",2D)="white"{} _Amount("Tape",Float)=1 _Rip("Rip",Float)=0}
SubShader{Tags{"RenderPipeline"="UniversalPipeline"}
Pass{ Cull Off ZTest Always ZWrite Off
HLSLPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
struct V{float4 p:SV_POSITION;float2 uv:TEXCOORD0;};
V vert(float3 p:POSITION,float2 uv:TEXCOORD0){V o;o.p=float4(p.xy*2,0,1);o.p.y*=_ProjectionParams.x;o.uv=uv;return o;}
TEXTURE2D(_MainTex);SAMPLER(sampler_MainTex);
float _Amount,_Rip,_Panic,_Event;
float grain(float2 p){float3 q=frac(p.xyx*.1031);q+=dot(q,q.yzx+33.33);return frac((q.x+q.y)*q.z);}
float3 readCam(float2 uv){return SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,saturate(uv)).rgb;}
float4 frag(V i):SV_Target{
float2 uv=i.uv;float t=floor(_Time.y*24);float2 v=uv-.5;
float a=_Amount;float f=_Rip*a;
float band=smoothstep(.0,.035,.035-abs(uv.y-frac(t*.013)));
uv+=v*dot(v,v)*.042*a;
uv.x+=(grain(float2(floor(uv.y*210),t))-.5)*(.00094*a+band*.008*a+f*.08);
float2 off=float2(.00067*a+.009*f,0);
float3 c=float3(readCam(uv+off).r,readCam(uv).g,readCam(uv-off).b);
float3 halo=max(0.,readCam(uv+.005)+readCam(uv-.005)+readCam(uv+float2(-.006,.005))+readCam(uv+float2(.006,-.005))-.95);
c+=halo*.041*a;
// Low-frequency amber bloom around the practical lights.
float3 spread=readCam(uv+float2(.021,0))+readCam(uv-float2(.021,0))
    +readCam(uv+float2(0,.034))+readCam(uv-float2(0,.034));
c+=max(spread-1.,0)*float3(.032,.023,.014)*a;
float noise=grain(floor(uv*float2(880,490))+t*13.7)-.5;
c=pow(max(0.,c),1.035);
c=lerp(c,dot(c,float3(.27,.57,.16)).xxx,.1*a);
c*=1-a*(1.22*dot(v,v)+.027*(1+sin(uv.y*1550)));
c+=a*(.001+noise*.004+noise*.048*sqrt(abs(c))+.008*band);
float gray=dot(c,float3(.26,.64,.10));
c=lerp(c,c*float3(.97,.91,.86)+float3(.002,.003,.006),a*.8);
if(_Panic>0 && a>0){
    // The window, the counter, the safelight, a silver print and a lost signal.
    float3 dye=_Event<.5?float3(.51,.81,1.05):
               _Event<1.5?float3(1.22,.84,.48):
               _Event<2.5?float3(1.55,.105,.043):
               _Event<3.5?float3(.85,1.05,.95):float3(.92,.9,.82);
    float silver=pow(saturate((gray-.009)*1.48),_Event>2.5?1.52:1.28);
    float grainLevel=.006+.036*sqrt(silver);
    float3 image=dye*(silver+noise*grainLevel);
    if(_Event>3.5)image*=.89+.11*sin(uv.y*1018.);
    c=lerp(c,image,_Panic*(_Event>1.5?.96:.81)*a);
}
return float4(max(0.,c),1);}
ENDHLSL
}}}
