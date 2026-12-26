Shader "Darkroom/Emulsion"{
Properties {
 _Tint("Color",Color)=(1,1,1,1)
 _Kind("Finish",Float)=0
 _Base("Albedo",2D)="white"{}
 _Relief("Normal GL",2D)="bump"{}
 _Surface("Ambient Rough Metal",2D)="white"{}
 _ContactVolume("Indoor occlusion",3D)="black"{}
 _DepthAtlas("Baked point occlusion",2D)="white"{}
 _Shadows("Use depth",Float)=0
 _Mapped("Mapping",Float)=0
}
SubShader {Tags{"RenderType"="Opaque" "RenderPipeline"="UniversalPipeline"}
Pass{
HLSLPROGRAM
#pragma target 3.5
#pragma vertex vert
#pragma fragment frag
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
struct v2f{float4 pos:SV_POSITION;float3 world:TEXCOORD0;float3 n:TEXCOORD1;float3 local:TEXCOORD2;float2 uv:TEXCOORD3;float4 t:TEXCOORD4;};
v2f vert(float3 p:POSITION,float3 n:NORMAL,float2 uv:TEXCOORD0,float4 t:TANGENT){
 v2f o;o.local=p;o.pos=TransformObjectToHClip(p);o.world=TransformObjectToWorld(p);
 o.n=TransformObjectToWorldNormal(n);o.uv=uv;o.t=float4(TransformObjectToWorldDir(t.xyz),t.w*GetOddNegativeScale());return o;
}
CBUFFER_START(UnityPerMaterial)
float4 _Tint;float _Kind,_Shadows,_Mapped;
CBUFFER_END
TEXTURE2D(_Base);SAMPLER(sampler_Base);
TEXTURE2D(_Relief);SAMPLER(sampler_Relief);
TEXTURE2D(_Surface);SAMPLER(sampler_Surface);
TEXTURE2D(_DepthAtlas);SAMPLER(sampler_DepthAtlas);
TEXTURE3D(_ContactVolume);SAMPLER(sampler_ContactVolume);
float _RotorAngle;
float4 _Beam,_Eye;float _Fault,_LabPower,_Panic;
float hash(float2 p){float3 p3=frac(p.xyx*.1031);p3+=dot(p3,p3.yzx+33.33);return frac((p3.x+p3.y)*p3.z);}
float visibility(float3 q,int id,float3 n){
 if(_Shadows==0||id<0)return 1;
 if(_Fault>.55 && abs(q.x+2)<1 && id==4)return 1;
 q+=n*.022;
 float len=max(.01,length(q));
 float2 uv=float2(atan2(q.x,q.z)*.15915494,asin(clamp(q.y/len,-1.,1.))*.31830989)+.5;
 uv.y=(uv.y+id)*.125;
 float vis=0;
 [unroll]for(int k=0;k<4;k++){
   float2 sampleUV=uv+float2((k%2)-.5,floor(k*.5)-.5)*float2(.0021,.00052);
   float z=SAMPLE_TEXTURE2D_LOD(_DepthAtlas,sampler_DepthAtlas,sampleUV,0).r;
   vis+=smoothstep(-.032,.024,z-len+.018*len);
 }
 return .072+.232*vis;
}
float rotorShadow(float3 p,float3 source){
    float2 atFan=source.xz+(p.xz-source.xz)*(.286/max(.29,p.y-source.y))-float2(-.2,.44);
    float r=length(atFan);
    float a=atan2(atFan.y,atFan.x)+_RotorAngle;
    float blade=r*abs(sin(2.5*a))*.4;
    return (1-smoothstep(.04,.121,blade))*(1-smoothstep(.72,.86,r));
}
float3 lamp(float3 p,float3 n,float3 q,float3 col,float fall,int id){
 float3 d=q-p;float l=dot(d,d)+.04;float lambert=saturate(dot(n,d*rsqrt(l)));
 float shadow=visibility(-d,id,n);
 if((id==0 || id==3) && p.y>2.69)shadow*=1-.56*rotorShadow(p,q);
 return col*(.058+.942*lambert*shadow)/(1+l*fall);
}
float mottling(float2 p){
    float2 g=floor(p),f=frac(p);f=f*f*(3-2*f);
    return lerp(lerp(hash(g),hash(g+float2(1,0)),f.x),lerp(hash(g+float2(0,1)),hash(g+1),f.x),f.y);
}
float contact(float2 delta,float2 extent,float width){
    return smoothstep(0,width,length(max(abs(delta)-extent,0)));
}
float3 street(float3 p){
    float2 glass=p.xy;
    float2 runoff=glass*float2(88,5.6)+float2(0,_Time.y*.32);
    float drops=mottling(runoff)+.29*mottling(glass*117);
    float3 dir=normalize(p-_WorldSpaceCameraPos);
    float2 uv=float2(.69+atan2(dir.x,-dir.z)*.15915,.487+asin(dir.y)*.31831);
    uv+=(drops-.6)*float2(.003,.004);
    float3 city=SAMPLE_TEXTURE2D_LOD(_Base,sampler_Base,uv,1.35).rgb;
    float3 cool=pow(city,float3(1.63,1.38,1.22))*float3(.125,.196,.39);
    float2 haze=glass-float2(2.1,1.91);
    cool+=.008*float3(.95,.55,.18)/(.008+dot(haze,haze));
    cool+=.003+.007*pow(saturate(drops),5);
    return cool;
}
float4 frag(v2f i):SV_Target{
float3 p=i.world,n=normalize(i.n);float2 u=abs(n.y)>.6?p.xz:(abs(n.x)>.6?p.zy:p.xy);
float m=_Kind;float3 c=_Tint.rgb;
if(m==38)discard;
if(m==43){
    float facing=saturate(dot(n,normalize(_WorldSpaceCameraPos-p)));
    float intensity=(.55+.45*facing)*(1-_Fault*.88);
    return float4(float3(5.1,4.76,4.28)*intensity,1);
}
if(m==7 && p.z>8.85){
    float2 q=(p.xy-float2(-2,1.64))*float2(.84,.68);
    float mist=.67+.33*mottling(3*q);
    return float4(float3(.74,.87,.86)*mist*exp(-1.85*dot(q,q))+.022,1);
}
if(m==5 && p.z< -3.0)return float4(street(p),1);
if(m>=5 && m<10)return float4(c*(m-4),1);
float3 v=normalize(_WorldSpaceCameraPos-p);
float h=hash(floor(u*180));
float rough=.73,metal=0;
if(m>=20 && m<=32){
  float2 q=abs(n.x)>.6?float2(sign(n.x)*i.local.z,i.local.y):i.local.xy;
  float2 st=m<30?float2(.5,0)+(float2(fmod(m-20,3),2-floor((m-20)/3))+.5+q*.92)/6:
     float2(m==31?.5:0,m==32?0:.5)+(.5+q*.99)*.5;
  c=SAMPLE_TEXTURE2D(_Base,sampler_Base,st).rgb;
  rough=.33;
}
if(_Mapped>0){
 float2 uv=_Mapped==2?i.uv:(m==2?u.yx*.64:u*(m==1?.37:.56));
 float3 base=SAMPLE_TEXTURE2D(_Base,sampler_Base,uv).rgb;
 float3 map=SAMPLE_TEXTURE2D(_Relief,sampler_Relief,uv).xyz*2-1;
 float3 arm=SAMPLE_TEXTURE2D(_Surface,sampler_Surface,uv).rgb;
 if(_Mapped==2){
    c=base*lerp(.22,1.,arm.x);
    if(m==39)return float4(c*.91+float3(.38,.31,.23),1);
    float3 T=i.t.xyz;
    n=normalize(n+(.84*map.x*T+.84*map.y*cross(n,T)*i.t.w));
 }else{
    if(m==1)c=base*float3(.31,.38,.45);
    if(m==2)c=base*(.55+_Tint.rgb*3.8);
    if(m==3)c=lerp(base*float3(.70,.85,1),base*_Tint.rgb*1.5,.28);
    if(m==13){
        c=base*c*1.65;
        if(p.y>2.87)c=lerp(c,float3(.46,.456,.446),.62);
    }
    c*=arm.x;
    float3 vec=abs(n.y)>.6?float3(map.x,0,map.y):(abs(n.x)>.6?float3(0,map.y,map.x):float3(map.x,map.y,0));
    n=normalize(n+vec*.46);
 }
 rough=clamp(arm.g,.14,.95);metal=arm.b;
}
if(m==45){
    // Woven border, stepped diamonds and faded rosettes.
    float2 pos=abs(p.xz-float2(2.64,.056));
    float edge=min(.925-pos.x,1.99-pos.y);
    float2 q=frac(pos*float2(5.5,4.7)+.5)-.5;
    float diamond=abs(q.x)+abs(q.y);
    float medallion=length(q)+.058*cos(atan2(q.y,q.x)*8);
    float3 rust=float3(.171,.052,.026),indigo=float3(.021,.031,.034),oat=float3(.37,.253,.133);
    c=lerp(rust,indigo,smoothstep(.39,.46,diamond));
    c=lerp(c,oat,1-smoothstep(.008,.04,abs(medallion-.216)));
    c=lerp(c,oat,1-smoothstep(.006,.04,abs(diamond-.63)));
    if(edge<.158){
        float along=pos.x+pos.y-edge;
        c=lerp(indigo,oat,1-smoothstep(.004,.012,min(abs(edge-.034),abs(edge-.138))));
        if(edge>.047 && edge<.128)c=lerp(rust,oat,smoothstep(.52,.96,cos(along*88)*cos((edge-.086)*78)));
    }
    c*=.64+.53*mottling(p.xz*12);
    c*=.76+.41*h;rough=.98;
}
if(m==4){
 float2 k=abs(frac(u*5)-.5);
 c*=lerp(.98,.13,smoothstep(.457,.495,max(k.x,k.y)))*(.55+.4*mottling(u*5));
 rough=.29;
}
if(m==3){
 float2 q=u*float2(5,4);
 float pattern=abs(cos(q.x*3.14159)*cos(q.y*3.14159));
 c*=.98-.19*smoothstep(.71,.81,pattern)-.12*abs(sin(q.x*3.14159));
}
if(m==10 || m==11){rough=m==10?.35:.18;metal=.65;}
if(m==41 || m==42){
 float2 uv=i.local.xy+i.local.z*float2(.479,.59);
 float chip=mottling(uv*42)*.62+mottling(uv*143)*.38;
 float pits=smoothstep(.68,.81,chip);
 c=lerp(c*(.58+.59*chip),float3(.065,.024,.009),pits*.94);
 rough=m==42?.13:.49+.17*chip;
 metal=.48;
}
if(m==44||m==10||m==12||m==0){
    float patina=mottling(u*31)*.62+mottling(u*122)*.38;
    c*=.77+.34*patina;
    rough=m==44?.32+.27*patina:rough;
    if(m==10)c*=.9+.3*patina;
    if(m==12)c*=1-.09*abs(sin(u.y*1430));
}
float front=1-smoothstep(2.85,3.35,p.z);
float3 l=lerp(float3(.012,.011,.010),float3(.056,.067,.088),n.y*.45+.45);
float3 A=float3(-1.94,2.4,.45),B=float3(1.55,2.4,1.06);
float ceiling=smoothstep(2.82,3.04,p.y);
if(front>0){
 l+=front*(lamp(p,n,A,float3(2.69,2.53,2.35),1.91,0)
 +lamp(p,n,float3(-2.51,1.52,-.12),float3(2.57,1.71,.89),8.65,1)
 +lamp(p,n,float3(3.24,1.83,2.59),float3(.53,.43,.33),3.12,2)
 +lamp(p,n,B,float3(1.87,1.93,2.04),2.37,3)
 +lamp(p,n,float3(-1.85,2.44,2.08),float3(.31,.285,.255),4.4,4)
 +lamp(p,n,float3(1.54,2.23,-2.54),float3(.14,.52,.86),.74,6)
 +lamp(p,n,float3(-2.73,1.74,-2.62),float3(.17,.48,.89),.82,7)
 +lamp(p,n,float3(1.45,2.34,2.34),float3(.57,.043,.019),2.56,-1))*(1-_Fault*.88);
}
if(front<1)l+=(1-front)*lamp(p,n,float3(2.3,2.38,5.63),float3(3.61,.206,.091),1.09,5)*lerp(.10,1.,_LabPower);
// Cool slashes of light through the tilted blinds, fading across the room.
if(front>0){
 float stripes=smoothstep(.35,.76,sin((p.y+.285*p.z+.071*p.x)*68.));
 float spill=exp(-max(0.,p.z+2.9)*.71)*smoothstep(.15,.94,abs(p.x));
 l+=float3(.135,.192,.295)*spill*(.18+stripes*.82)*saturate(-n.z+.53*n.y+.6*abs(n.x));
 float3 rim=normalize(float3(.52,.61,-.58));
 l+=float3(.014,.019,.026)*max(0.,dot(n,rim));
}
l+=lamp(p,n,float3(-2,1.55,3.12),float3(.06,.17,.19),1.6,-1);
l+=lamp(p,n,float3(-2,2,8.7),float3(2.5,2.5,2.3),.67,-1);
if(m==41 || m==42){
 l+=float3(.88,.94,1.1)*pow(1-saturate(dot(n,v)),3)*.51;
 l+=float3(1.06,.53,.27)*saturate(dot(n,normalize(float3(-.6,.64,-.42))))*(.16+_Panic*.91);
}
float3 d=p-_Eye.xyz;float r=length(d);float cone=dot(d/max(.01,r),_Beam.xyz);
l+=_Beam.w*smoothstep(.87,.982,cone)*float3(1.1,1,.8)*saturate(dot(-normalize(d),n)+.1)*3/(1+r*r*.32);
float ao=saturate(min(min(4-abs(p.x),p.y),3.1-p.y)*4);
if(abs(n.y)>.6)ao=saturate(min(4-abs(p.x),abs(3-p.z))*3);
if(n.y>.9 && p.y<.03){
 float2 edge=max(abs(p.xz-float2(-1.65,.13))-float2(1.75,.43),0.);
 ao*=.2+.8*smoothstep(.0,.56,length(edge));
 ao*=.23+.77*smoothstep(.0,.5,abs(p.z-3.));
 ao*=.25+.75*contact(p.xz-float2(3.55,-.35),float2(.37,1.5),.45);
 ao*=.21+.79*contact(p.xz-float2(2,6.43),float2(1.94,.5),.51);
 ao*=.23+.77*contact(p.xz-float2(-2,2.67),float2(1,.21),.39);
 ao*=.08+.92*smoothstep(.21,.56,length(p.xz-float2(3.52,1.99)));
 ao*=.09+.91*smoothstep(.2,.52,length(p.xz-float2(-3.48,-2.23)));
 ao*=.18+.82*smoothstep(.15,.72,length(p.xz-float2(-2,8.06)));
}
if(p.y>.955 && p.y<.967 && n.y>.9 && p.z<.65){
    ao*=.24+.76*contact(p.xz-float2(-1.35,.1),float2(.29,.215),.119);
    ao*=.21+.79*contact(p.xz-float2(-2.14,.02),float2(.17,.089),.106);
    ao*=.24+.76*smoothstep(.12,.22,distance(p.xz,float2(-2.87,.17)));
}
if(p.y>.98 && p.y<1.002 && p.z>5.85 && n.y>.9){
    ao*=.13+.87*contact(p.xz-float2(2.23,6.32),float2(.66,.38),.196);
}
if(m==12)c*=.72+.39*hash(floor(u*460));
float3 cell=(p+n*.062+float3(4,0,3))/float3(8,3.125,10);
float occ=SAMPLE_TEXTURE3D_LOD(_ContactVolume,sampler_ContactVolume,cell,0).r;
float contactShade=1.-.77*smoothstep(.192,.66,occ);
if(p.z>6.83 || (m==41||m==42) || (_Fault>.55&&abs(p.x+2)<1.1&&abs(p.z-2.61)<.65))contactShade=1;
float3 reflected=reflect(-v,n);
float3 key=p.z>3?float3(2.3,2.38,5.63):(p.x<0?A:B);
float spec=pow(saturate(dot(reflected,normalize(key-p))),exp2(8-rough*6));
float fresnel=pow(1-saturate(dot(v,n)),4);
float3 specTint=lerp(float3(1,1,1),c,.7*metal);
float glint=pow(saturate(dot(reflected,normalize(_WorldSpaceCameraPos-p+float3(-.34,.31,0)))),42);
float3 gloss=specTint*(l*(spec*.42+.16*fresnel)+glint*(metal*.52+.04))*(1-rough)*(.66+.34*h);
float3 sheen=0;
if(front>0){
    float3 keydir=normalize(key-p);
    float broad=pow(saturate(dot(reflected,keydir)),32);
    float pin=pow(saturate(dot(reflected,keydir)),164);
    float wood=(m==2?1.:0.);
    sheen=(.044*broad+.178*pin)*float3(1,.945,.87)*(.22+metal+.41*wood+ceiling*.46)
        *(1-_Fault)*saturate(dot(n,keydir));
    if(p.y>.955 && p.y<.965 && n.y>.8)
        sheen+=float3(.034,.033,.031)*broad;
}
if(m>=20&&m<=32){
    float3 dir=normalize(key-p);
    float hot=pow(saturate(dot(reflected,dir)),69);
    sheen+=float3(.46,.43,.392)*hot;
}
if(ceiling>0 && front>0){
    float d2=min(dot(p.xz-A.xz,p.xz-A.xz),dot(p.xz-B.xz,p.xz-B.xz));
    l+=ceiling*(1.-_Fault)*.71*exp(-2.37*d2);
}
c=(c*l*lerp(.18,1,ao)+gloss*.58+sheen)*contactShade;
if(m==44 && max(_Tint.r,max(_Tint.g,_Tint.b))>.45)c+=_Tint.rgb*.04;
if(m==12&&abs(p.z-2.43)<.18)c*=.78;
if(m==1)c+=float3(.012,.036,.068)*fresnel*front;
return float4(c,saturate(.04*distance(p,_WorldSpaceCameraPos)));
}
ENDHLSL
}}}
