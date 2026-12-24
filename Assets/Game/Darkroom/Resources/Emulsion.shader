Shader "Darkroom/Emulsion"{
Properties { _Tint("Color",Color)=(1,1,1,1) _Kind("Finish",Float)=0 }
SubShader {Tags{"RenderType"="Opaque" "RenderPipeline"="UniversalPipeline"}
Pass{
HLSLPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
struct v2f{float4 pos:SV_POSITION;float3 world:TEXCOORD0;float3 n:TEXCOORD1;};
v2f vert(float3 p:POSITION,float3 n:NORMAL){v2f o;o.pos=TransformObjectToHClip(p);o.world=TransformObjectToWorld(p);o.n=TransformObjectToWorldNormal(n);return o;}
CBUFFER_START(UnityPerMaterial)
float4 _Tint;float _Kind;
CBUFFER_END
float4 _Beam,_Eye;float _Fault,_LabPower;
float hash(float2 p){float3 p3=frac(p.xyx*.1031);p3+=dot(p3,p3.yzx+33.33);return frac((p3.x+p3.y)*p3.z);}
float3 lamp(float3 p,float3 n,float3 q,float3 col,float fall){
float3 d=q-p;float l=dot(d,d)+.04;return col*(.18+.82*saturate(dot(n,d*rsqrt(l))))/(1+l*fall);}
float4 frag(v2f i):SV_Target{
float3 p=i.world,n=normalize(i.n);float2 u=abs(n.y)>.6?p.xz:(abs(n.x)>.6?p.zy:p.xy);
float m=_Kind;float3 c=_Tint.rgb;
float h=hash(floor(u*180));c*=.86+.25*h+.12*hash(floor(u*27));
if(m==1 || m==4){
float2 uv=u*(m==1?2.45:5);float2 k=abs(frac(uv)-.5);
float grout=smoothstep(.467,.495,max(k.x,k.y));
float t=fmod(abs(floor(uv.x)+floor(uv.y)),2);
c*=lerp((m==1?lerp(.21,1.,t):.94)*(.83+.25*hash(floor(uv))),.15,grout);
}
if(m==2)c*=.70+.26*hash(floor(u*float2(6,130)+sin(u.x*4)))+.16*sin(71*u.y+sin(u.x*3)*2);
if(m==3)c*=.88+.12*sin(55*u.x)+.055*cos(109*u.x+sin(28*u.y));
if(m>=5)return float4(c*(m-4),1);
float front=1-smoothstep(2.85,3.35,p.z);
float3 l=float3(.052,.055,.079);
l+=front*(lamp(p,n,float3(-1,2.52,.88),float3(2.6,1.66,.85),.48)
+lamp(p,n,float3(2.95,1.65,-2.62),float3(.26,1.03,1.4),.53)
+lamp(p,n,float3(-2.78,1.85,-2.8),float3(.21,.56,.82),.54)
+lamp(p,n,float3(2.45,1.85,2.28),float3(1.65,.105,.04),.96))*(1-_Fault*.83);
l+=(1-front)*lamp(p,n,float3(2.3,2.18,5.77),float3(4.5,.12,.038),.64)*lerp(.13,1.,_LabPower);
l+=lamp(p,n,float3(-2,1.55,3.12),float3(.09,.32,.28),1.2);
l+=lamp(p,n,float3(-2,2,8.7),float3(3.2,2.66,1.9),.67);
float3 d=p-_Eye.xyz;float r=length(d);float cone=dot(d/max(.01,r),_Beam.xyz);
l+=_Beam.w*smoothstep(.87,.982,cone)*float3(1.1,1,.8)*saturate(dot(-normalize(d),n)+.1)*3/(1+r*r*.32);
float ao=saturate(min(min(4-abs(p.x),p.y),3.1-p.y)*4);
if(abs(n.y)>.6)ao=saturate(min(4-abs(p.x),abs(3-p.z))*3);
if(n.y>.9 && p.y<.03){
 float2 edge=max(abs(p.xz-float2(-1.65,.13))-float2(1.75,.43),0.);
 ao*=.2+.8*smoothstep(.0,.56,length(edge));
 ao*=.23+.77*smoothstep(.0,.5,abs(p.z-3.));
}
c*=l*lerp(.26,1,ao);
if(m==1)c+=.045*l*pow(saturate(1-abs(normalize(d).y)),3);
return float4(c,1);
}
ENDHLSL
}}}
