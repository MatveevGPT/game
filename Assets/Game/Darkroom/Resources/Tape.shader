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
float4 level(float2 uv,float lod){return SAMPLE_TEXTURE2D_LOD(_MainTex,sampler_MainTex,saturate(uv),lod);}
float occlude(float z,float2 uv){
    float gap=z-level(uv,0).a;
    return smoothstep(.00035,.0028,gap)*(1-smoothstep(.003,.011,gap));
}
float4 frag(V i):SV_Target{
float2 uv=i.uv;float t=floor(_Time.y*24);float2 v=uv-.5;
float a=_Amount;float f=_Rip*a;
float band=smoothstep(.0,.035,.035-abs(uv.y-frac(t*.013)));
uv+=v*dot(v,v)*.042*a;
uv.x+=(grain(float2(floor(uv.y*210),t))-.5)*(.00044*a+band*.0016*a+f*.08);
float2 off=float2(.0005*a+.009*f,0);
float3 c=float3(readCam(uv+off).r,readCam(uv).g,readCam(uv-off).b);
// Small contact shadows sampled at two radii from the linear range in camera alpha.
float depth=level(uv,0).a;
float2 stepUV=float2(.0023,.0041)*clamp(.092/max(.001,depth),.57,2.);
float ao=occlude(depth,uv+float2(stepUV.x,0))+occlude(depth,uv-float2(stepUV.x,0))
        +occlude(depth,uv+float2(0,stepUV.y))+occlude(depth,uv-float2(0,stepUV.y));
stepUV*=1.83;
ao+=occlude(depth,uv+stepUV)+occlude(depth,uv-stepUV)
    +occlude(depth,uv+stepUV*float2(1,-1))+occlude(depth,uv-stepUV*float2(1,-1));
c*=1.-.085*ao;
// Multi-scale lens diffusion. Four displaced taps hide the coarsest mip grid.
float3 detail=c-level(uv,1.46).rgb;
c=max(0.,c+.25*clamp(detail,-.035,.035));
float3 small=level(uv,3.2).rgb;
float3 mid=level(uv,4.7).rgb;
float3 haze=(level(uv+float2(.021,0),6.0).rgb+level(uv-float2(.021,0),6.0).rgb
           +level(uv+float2(0,.034),6.0).rgb+level(uv-float2(0,.034),6.0).rgb)*.25;
c+=a*(.097*max(small-.27,0)+.16*max(mid-.15,0)+.24*max(haze-.093,0));
c=(c*(1.+c*.25))/(1.+c*.73);
float noise=grain(floor(uv*float2(880,490))+t*13.7)-.5;
c=pow(max(0.,c),1.055);
c=lerp(c,dot(c,float3(.27,.57,.16)).xxx,.25*a);
c*=1-a*(1.32*dot(v,v)+.012*(1+sin(uv.y*1550)));
c+=a*(.001+noise*.0024+noise*.032*sqrt(abs(c))+.0014*band);
float gray=dot(c,float3(.26,.64,.10));
c=lerp(c,c*float3(.901,.969,1.05)+float3(.001,.0014,.0022),a*.8);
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
