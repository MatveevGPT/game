Shader "Darkroom/Emulsion"{
Properties {
 _Tint("Color",Color)=(1,1,1,1)
 _Kind("Finish",Float)=0
 _Base("Albedo",2D)="white"{}
 _Relief("Normal GL",2D)="bump"{}
 _Surface("Ambient Rough Metal",2D)="white"{}
 _IndirectVolume("First bounce",3D)="black"{}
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
TEXTURE3D(_IndirectVolume);SAMPLER(sampler_IndirectVolume);
TEXTURE3D(_ContactVolume);SAMPLER(sampler_ContactVolume);
TEXTURE2D(_FloorView);SAMPLER(sampler_FloorView);
float4x4 _FloorVP;
float _RotorAngle,_EnvelopeTaken;
float4 _Beam,_Eye,_Visitor;float _Fault,_LabPower,_Panic;
float hash(float2 p){float3 p3=frac(p.xyx*.1031);p3+=dot(p3,p3.yzx+33.33);return frac((p3.x+p3.y)*p3.z);}
float visibility(float3 q,int id,float3 n){
 if(_Shadows==0||id<0)return 1;
 if(_Fault>.55 && abs(q.x+2)<1 && id==4)return 1;
 q+=n*.009;
 float len=max(.01,length(q));
 float2 uv=float2(atan2(q.x,q.z)*.15915494,asin(clamp(q.y/len,-1.,1.))*.31830989)+.5;
 uv.y=(uv.y+id)*.1;
 // Broader penumbra only where a pendant's blocker is away from the receiver.
 float blocker=SAMPLE_TEXTURE2D_LOD(_DepthAtlas,sampler_DepthAtlas,uv,0).r;
 float radius=.86+min(2.4,.85*max(0.,len-blocker-.012)/max(.15,blocker));
 float2 scale=radius*float2(.001,.0002);
 float vis=0;
 static const float2 disk[8]={float2(-.73,.26),float2(.24,-.62),float2(.83,.43),float2(-.24,-.18),
    float2(.51,-.14),float2(-.67,-.71),float2(-.16,.81),float2(.06,.27)};
 [unroll]for(int k=0;k<8;k++){
   float2 sampleUV=uv+disk[k]*scale;
   sampleUV.y=clamp(sampleUV.y,id*.1+.0001,(id+1)*.1-.0001);
   float z=SAMPLE_TEXTURE2D_LOD(_DepthAtlas,sampler_DepthAtlas,sampleUV,0).r;
   vis+=smoothstep(-.012,.011,z-len+.008*len);
 }
 return .012+.1235*vis;
}
float rotorShadow(float3 p,float3 source){
    float2 atFan=source.xz+(p.xz-source.xz)*(.286/max(.29,p.y-source.y))-float2(-.2,.44);
    float r=length(atFan);
    float a=atan2(atFan.y,atFan.x)+_RotorAngle;
    float blade=r*abs(sin(2.5*a))*.4;
    return (1-smoothstep(.04,.121,blade))*(1-smoothstep(.72,.86,r));
}
// Soft silhouettes of the moving visitor on receivers outside the baked set.
float bodyShadow(float3 p,float3 q){
    float3 ray=q-p;
    float t=saturate(dot(_Visitor.xz-p.xz,ray.xz)/max(.001,dot(ray.xz,ray.xz)));
    float3 local=p+ray*t-_Visitor.xyz;
    float width=lerp(.29,.175,smoothstep(1.48,1.71,local.y));
    float d=length(float3(local.xz,max(0.,local.y-2.013)))-width;
    float spread=.032+.13*t;
    return smoothstep(-spread,spread,d);
}
float3 lamp(float3 p,float3 n,float3 q,float3 col,float fall,int id){
 float3 d=q-p;float l=dot(d,d)+.04;float lambert=saturate(dot(n,d*rsqrt(l)));
 float shadow=visibility(-d,id,n);
 if((id==9||id==8) && _Visitor.w>.5 && distance(p.xz,_Visitor.xz)>.42)
    shadow*=.06+.94*bodyShadow(p,q);
 if(id==9 && p.y>2.48)shadow=lerp(shadow,.38,.72);
 if((id==0 || id==3) && p.y>2.69)shadow*=1-.56*rotorShadow(p,q);
 return col*(.009+.991*lambert*shadow)/(1+l*fall);
}
// GGX lobe filtered by the angular size of the light, with correlated
// Smith visibility. Incident energy follows the same attenuation as diffuse.
float3 highlightBRDF(float3 p,float3 n,float3 v,float3 F0,float rough,float3 q,float3 flux,float fall,float radius){
    float3 d=q-p;
    float r2=max(.002,dot(d,d));
    float3 L=d*rsqrt(r2),H=normalize(v+L);
    float nl=saturate(dot(n,L)),nv=max(.04,saturate(dot(n,v))),nh=saturate(dot(n,H));
    float alpha2=max(.001,pow(rough,4)+radius*radius/r2);
    float t=1.+(alpha2-1.)*nh*nh;
    float D=alpha2/(3.14159*t*t);
    float G=.5/max(.001,nl*sqrt(nv*nv*(1-alpha2)+alpha2)+nv*sqrt(nl*nl*(1-alpha2)+alpha2));
    float3 F=F0+(1-F0)*pow(1-saturate(dot(H,v)),5);
    return min(4.,D*G*F*nl)*flux/(1+r2*fall);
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
    float stream=hash(floor(float2(glass.x*38,4)));
    float2 runoff=glass*float2(88,5.6)+float2(0,_Time.y*(.15+.46*stream));
    float drops=mottling(runoff)+.29*mottling(glass*117);
    float3 dir=normalize(p-_WorldSpaceCameraPos);
    float2 uv=float2(.69+atan2(dir.x,-dir.z)*.15915,.487+asin(dir.y)*.31831);
    uv+=(drops-.6)*float2(.003,.004);
    float3 city=SAMPLE_TEXTURE2D_LOD(_Base,sampler_Base,uv,1.35).rgb;
    float sky=saturate(dot(city,float3(.26,.64,.1)));
    float3 cool=lerp(city,sky.xxx,.69)*float3(.087,.139,.194);
    float2 lattice=glass*float2(49,33);
    float2 tile=floor(lattice);
    float2 bead=frac(lattice)-.25-.5*float2(hash(tile),hash(tile+7.13));
    float size=hash(tile+18.7);
    bead*=1.6-.99*hash(tile+32.4);
    float r=length(bead*float2(1.1,1.42));
    float drop=(1.-smoothstep(.092,.16,r))*step(.53,size);
    cool*=1.-drop*.62;
    cool+=float3(.09,.15,.22)*drop*smoothstep(.03,.113,bead.y);
    float2 tracks=float2(frac(glass.x*38)-.5,frac(glass.y*1.35+stream*17+_Time.y*(.13+.14*stream))-.5);
    tracks.x+=.097*sin(36*glass.y+stream*15.);
    float wet=step(.73,stream)*(1.-smoothstep(.028,.071,abs(tracks.x)))*smoothstep(-.02,.0,tracks.y)*(1.-smoothstep(.02,.33,tracks.y));
    cool=lerp(cool,cool*.55+.014,wet);
    cool+=float3(.07,.1,.132)*wet*(1-smoothstep(.0,.009,tracks.y));
    float2 haze=glass-float2(2.1,1.91);
    cool+=.008*float3(.95,.55,.18)/(.008+dot(haze,haze));
    cool+=.002+.005*pow(saturate(drops),5);
    return cool;
}
float4 frag(v2f i):SV_Target{
float3 p=i.world,n=normalize(i.n);float2 u=abs(n.y)>.6?p.xz:(abs(n.x)>.6?p.zy:p.xy);
float m=_Kind;float3 c=_Tint.rgb;
if(m==38)discard;
if(m==58)return float4(float3(.28,.231,.158)*(1+_Panic*5),.04*distance(p,_WorldSpaceCameraPos));
if(m==43 || m==53){
    float facing=saturate(dot(n,normalize(_WorldSpaceCameraPos-p)));
    float intensity=(.39+.61*facing);
    float3 bulb=float3(5.1,4.76,4.28)*(1-_Fault*.97);
    if(m==43 && p.x>0)bulb=float3(.085,.096,.095)*(1-_Fault*.91);
    if(m==53)bulb=p.z<6?float3(8.7,9.,8.5):float3(6.,5.46,4.42);
    return float4(bulb*intensity,.04*distance(p,_WorldSpaceCameraPos));
}
if(m==54){
    float frosted=.31+.55*mottling(u*4)+.14*mottling(u*103);
    frosted*=.41+.59*smoothstep(.04,.44,abs(p.x+2.17+.073*p.y)+.08*mottling(u*13));
    float2 q=(p.xy-float2(-2,1.67))*float2(1.6,.72);
    return float4(float3(.14,.226,.277)*frosted*exp(-dot(q,q)),.04*distance(p,_WorldSpaceCameraPos));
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
bool weathered=m==4||m==10||m==11||m==12||m==41||m==42||m==44||m==47||m==51||m==52||m>=55;
float damage=0;
if(weathered && _Mapped>0){
    // Use the luminance of the scan for tarnish, preserving the underlying paint.
    float2 st=u*.73+p.yx*.039;
    if(m==41||m==42||m==56)st=i.local.xy+i.local.z*float2(.52,.38);
    float3 field=SAMPLE_TEXTURE2D(_Base,sampler_Base,st).rgb;
    float3 micro=SAMPLE_TEXTURE2D(_Relief,sampler_Relief,st).rgb*2.-1.;
    float3 mask=SAMPLE_TEXTURE2D(_Surface,sampler_Surface,st).rgb;
    damage=saturate((.305-field.g)*3.2+(.89-mask.r)*.81);
    float3 bend=abs(n.y)>.6?float3(micro.x,0,micro.y):(abs(n.x)>.6?float3(0,micro.y,micro.x):float3(micro.xy,0));
    n=normalize(n+bend*((m==11||m==52||m==51||m==4)?.047:.23));
    c*=lerp(1.09,.49,damage)*mask.r;
    if(m==57){
       float edge=1.-smoothstep(.0,.018,min(abs(abs(i.local.x)-.5),abs(abs(i.local.y)-.5)));
       c*=.81+.27*mask.r+.21*damage*edge;
       rough=.82;
    }
}
if(_Mapped>0 && !weathered && m!=45 && m!=48){
 float2 uv=(_Mapped==2||m==46)?i.uv:(m==2?u.yx*.64:u*(m==1?.285:.56));
 float3 base=SAMPLE_TEXTURE2D(_Base,sampler_Base,uv).rgb;
 float3 map=SAMPLE_TEXTURE2D(_Relief,sampler_Relief,uv).xyz*2-1;
 float3 arm=SAMPLE_TEXTURE2D(_Surface,sampler_Surface,uv).rgb;
 if(m==46){
    float3 T=normalize(i.t.xyz);
    float3 B=cross(n,T)*i.t.w;
    c=base*(.21+_Tint.rgb*2.88)*arm.x;
    n=normalize(n+.34*(T*map.x+B*map.y));
    arm.g=.18+.24*arm.g;
 }else if(_Mapped==2){
    c=base*lerp(.22,1.,arm.x);
    if(m==39){
       float power=p.z>3.?lerp(.029,.36,_LabPower):1.-.84*_Fault;
       return float4((c*.79+float3(.61,.55,.45))*power,.04*distance(p,_WorldSpaceCameraPos));
    }
    float3 T=i.t.xyz;
    n=normalize(n+(.84*map.x*T+.84*map.y*cross(n,T)*i.t.w));
 }else{
    if(m==1){
        c=base*float3(.65,.75,.73);
        arm.g=clamp(.17+.37*arm.g,.23,.54);
    }
    if(m==2)c=base*(.55+_Tint.rgb*3.8);
    if(m==3)c=base*float3(1.36,1.55,1.36);
    if(m==13){
        c=base*c*1.65;
        if(p.x<0 && p.z>3.04 && abs(n.x)>.7)c=lerp(c,float3(.45,.418,.329),.52);
        if(p.y>2.87)c=lerp(c,float3(.46,.456,.446),.62);
    }
    c*=arm.x;
    float3 vec=abs(n.y)>.6?float3(map.x,0,map.y):(abs(n.x)>.6?float3(0,map.y,map.x):float3(map.x,map.y,0));
    n=normalize(n+vec*.46);
 }
 rough=clamp(arm.g,.14,.95);metal=arm.b;
}
if(m==46){
    // Scratches follow the cut of each board. Varnish thins at hand level.
    float2 g=i.uv;
    float pore=mottling(g*float2(391,21));
    float wear=mottling(g*float2(91,13));
    float scratch=smoothstep(.88,.961,pore)*smoothstep(.34,.59,wear);
    float edge=step(.921,p.y)*step(p.y,.967)*step(p.z,.665)*smoothstep(.23,.36,-p.z);
    c*=.69+.38*wear+.2*pore;
    c=lerp(c,float3(.515,.326,.175),.16*scratch+.13*edge*wear);
    rough=clamp(rough+.137*pore-.085*edge,.21,.6);
}
if(m==48){
    // The seams around the arms and cushions have different grain directions.
    float3 weight=pow(abs(n),5);weight/=max(.001,dot(weight,float3(1,1,1)));
    float3 hidePos=p*1.35;
    float3 leather=SAMPLE_TEXTURE2D(_Base,sampler_Base,hidePos.zy).rgb*weight.x
        +SAMPLE_TEXTURE2D(_Base,sampler_Base,hidePos.xz).rgb*weight.y
        +SAMPLE_TEXTURE2D(_Base,sampler_Base,hidePos.xy).rgb*weight.z;
    float3 reliefX=SAMPLE_TEXTURE2D(_Relief,sampler_Relief,hidePos.zy).rgb*2.-1.;
    float3 reliefY=SAMPLE_TEXTURE2D(_Relief,sampler_Relief,hidePos.xz).rgb*2.-1.;
    float3 reliefZ=SAMPLE_TEXTURE2D(_Relief,sampler_Relief,hidePos.xy).rgb*2.-1.;
    float3 grainNormal=weight.x*float3(0,reliefX.y,reliefX.x)
          +weight.y*float3(reliefY.x,0,reliefY.y)+weight.z*float3(reliefZ.xy,0);
    float2 grain=p.zy+p.x*float2(.51,.83);
    float3 mask=SAMPLE_TEXTURE2D(_Surface,sampler_Surface,grain*1.35).rgb;
    float rubbed=smoothstep(.35,.8,mottling(grain*7));
    rough=clamp(.24+.54*mask.g-.154*rubbed,.25,.78);
    c=lerp(c,leather*float3(1.59,1.66,2.38),.53)*(.78+.46*rubbed)*mask.r;
    n=normalize(n+grainNormal*.49);
}
if(m==49||m==50){
    float2 st=i.local.xy+i.local.z*float2(.18,.72);
    float2 yarn=st*float2(418,533);
    float thread=cos(yarn.x)*cos(yarn.y);
    float2 q=frac((st+float2(.011,-.038))*float2(8.7,7.2))-.5;
    float r=length(q),a=atan2(q.y,q.x);
    float petal=abs(r-.221-.073*cos(6*a));
    float jacquard=1-smoothstep(.011,.041,min(petal,abs(r-.09)));
    jacquard+=smoothstep(.906,.983,cos(q.x*6.28)*cos(q.y*6.28));
    if(m==50)c=lerp(c,float3(.43,.279,.119),saturate(jacquard)*.91);
    else c*=.89+.15*step(.47,frac((st.x+.17*st.y)*31));
    c*=.79+.18*thread+.27*hash(floor(st*392));
    rough=.93;
}
if(m==47){
    float age=mottling(u*53)*.67+mottling(u*214)*.33;
    c*=.64+.57*age;metal=.82;rough=.21+.28*age;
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
    // Mix worn pile under the dyes so the pattern breaks up at fibre scale.
    float2 pileUV=p.xz*float2(.632,.531);
    float3 pile=SAMPLE_TEXTURE2D(_Base,sampler_Base,pileUV).rgb;
    float3 threadNormal=SAMPLE_TEXTURE2D(_Relief,sampler_Relief,pileUV).rgb*2.-1.;
    float3 pileMask=SAMPLE_TEXTURE2D(_Surface,sampler_Surface,pileUV).rgb;
    c=lerp(c,pile,.22)*(.32+.68*saturate(pile.g*18.))*pileMask.r;
    c*=.88+.34*mottling(p.xz*4.4);
    n=normalize(n+float3(threadNormal.x,0,threadNormal.y)*.45);
    rough=clamp(pileMask.g,.75,1.);
}
if(m==51||m==52||m==55||m==13||m==3){
 float grit=mottling(54*u)*.43+mottling(178*u)*.26+mottling(8*u)*.31;
 float tide=mottling(u*float2(11,2))*.64+mottling(2.7*u)*.36;
 float dirt=smoothstep(.53,.82,tide*.5+grit*.5);
 if(m==52){
    c*=.24-.17*dirt;metal=.93;rough=.115+.24*dirt;
 }else if(m==51){
    float ring=length(p.xz-float2(.794,6.255));
    float bath=1-smoothstep(1.027,1.154,p.y);
    float stain=smoothstep(.49,.69,grit*.73+tide*.27+.12*bath);
    float corrosion=exp(-61*abs(ring-.07))+.59*exp(-95*abs(p.y-1.071-.012*tide));
    stain=saturate(stain*(.12+.55*bath)+corrosion*(.39+.61*grit));
    c=lerp(c,float3(.094,.036,.014),stain);
    rough=.14+.08*grit;
 }else{
    float streak=smoothstep(.44,.76,mottling(u*float2(68,3))*.41+tide*.59);
    float damp=saturate((.54-p.y)*1.6+.5*streak);
    c*=1.08-.31*dirt-.29*damp+.14*(grit-.5);
    c=lerp(c,float3(.114,.077,.038),.5*damp*dirt);
    rough=(m==55?.26:.51)+.22*grit;
 }
}
if(m==4){
 float2 k=abs(frac(u*5)-.5);
 c*=lerp(.98,.34,smoothstep(.457,.495,max(k.x,k.y)))*(.55+.4*mottling(u*5));
 float glaze=mottling(floor(u*5));
 float2 edge=smoothstep(.403,.478,k)*(1-smoothstep(.473,.5,k));
 edge*=sign(frac(u*5)-.5);
 n=normalize(n+(abs(n.y)>.6?float3(edge.x,0,edge.y):(abs(n.x)>.6?float3(0,edge.y,edge.x):float3(edge,0)))*.136);
 c*=.84+.25*glaze;
 rough=.175+.111*glaze;
}
if(m==3){
 float fade=mottling(u*2.7)*.55+mottling(u*14.3)*.45;
 float seam=1-smoothstep(.001,.006,abs(frac(u.x*1.89+.12)-.5));
 c*=.83+.24*fade-.24*seam;
}
if(m==10){rough=.36;metal=.77;}
if(m==11){rough=.16;metal=.015;c*=.36;}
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
if(m==56){
    float2 g=i.uv;
    float crease=abs(g.x-.5);
    float runs=mottling(g*float2(81,8));
    float spills=mottling(g*9)*.54+.31*runs+.15*mottling(g*148);
    float seam=1.-smoothstep(.002,.006,abs(crease-.483));
    float stain=smoothstep(.41,.69,spills+.31*(.5-g.y));
    c=lerp(c*1.23,float3(.036,.024,.013),stain);
    c*=.77+.34*runs+.21*hash(floor(g*520))+.31*seam;
    rough=.36+.38*runs;
}
if(m==44||m==10||m==47||m==52){
    float pit=smoothstep(.61,.91,damage);
    c=lerp(c,float3(.093,.049,.024),pit*.43);
    rough=clamp(rough+.24*damage-.076,.13,.86);
}
float front=1-smoothstep(2.85,3.35,p.z);
float3 cellLight=(p+.123*n+float3(4,0,3))/float3(8,3.125,12);
float3 bounced=SAMPLE_TEXTURE3D_LOD(_IndirectVolume,sampler_IndirectVolume,cellLight,0).rgb*.25;
float corridor=step(p.x,-.075)*smoothstep(2.94,3.18,p.z);
float gain=lerp(lerp(.075,1.,_LabPower),1.-.86*_Fault,front);
gain=lerp(gain,1,corridor);
float3 l=lerp(float3(.002,.003,.004),float3(.007,.012,.014),n.y*.45+.45);
l+=bounced*gain*.86;
float3 wallLight=float3(-2.83,2.13,4.66),pendant=float3(-1.78,2.31,7.91);
float3 A=float3(-1.94,2.4,.45),B=float3(1.55,2.4,1.06);
float ceiling=smoothstep(2.82,3.04,p.y);
if(front>0){
 float shade=smoothstep(.57,.93,dot(normalize(p-float3(-2.51,1.52,-.12)),normalize(float3(.24,-1,.16))));
 float down=1.-.8*smoothstep(2.32,2.98,p.y);
 l+=front*(lamp(p,n,A,float3(3.14,2.91,2.33),4.15,0)*down
 +lamp(p,n,float3(-2.51,1.52,-.12),float3(4.1,2.67,1.33),9.5,1)*(.13+.87*shade)
 +lamp(p,n,float3(3.24,1.83,2.59),float3(.74,.67,.47),4.2,2)
 +lamp(p,n,B,float3(.084,.096,.112),3.6,3)
 +lamp(p,n,float3(-1.85,2.44,2.08),float3(.27,.26,.195),4.4,4)
 +lamp(p,n,float3(1.54,2.23,-2.54),float3(.35,.65,.95),1.1,6)
 +lamp(p,n,float3(-2.73,1.74,-2.62),float3(.26,.53,.76),1.3,7)
 +lamp(p,n,float3(1.45,2.34,2.34),float3(.76,.051,.022),4.2,-1))*(1-_Fault*.91);
 // The glass wall lights sit just ahead of the plaster. Fade their local pools
 // before they can reach the middle of the room.
 float3 cage=float3(3.62,1.62,p.z>0?2.581:-2.581);
 l+=front*(1-_Fault)*lamp(p,n,cage,float3(2.67,2.55,1.97),7.8,-1)*smoothstep(2.82,3.8,p.x);
}
if(front<1 && p.x>=-.075){
 l+=(1-front)*lamp(p,n,float3(2.3,2.38,5.63),float3(4.73,.34,.127),2.05,5)*lerp(.051,1.,_LabPower);
 l+=lamp(p,n,float3(3.51,1.76,5.79),float3(.47,.52,.53),4.33,-1)*lerp(.12,1.,_LabPower);
 l+=lamp(p,n,float3(.64,1.81,5.77),float3(.38,.47,.52),4.45,-1)*_LabPower;
}
if(corridor>0){
 float shade=.29+.71*smoothstep(.07,.46,abs(normalize(p-wallLight).y));
 l+=corridor*(lamp(p,n,wallLight,float3(3.2,3.14,2.58),4.8,8)*shade
    +lamp(p,n,pendant,float3(2.76,2.32,1.58),4.2,9)
    +lamp(p,n,float3(-2,1.65,8.805),float3(.25,.43,.57),2.3,-1));
}
// Cool slashes of light through the tilted blinds, fading across the room.
if(front>0){
 float stripes=smoothstep(.35,.76,sin((p.y+.285*p.z+.071*p.x)*68.));
 float spill=exp(-max(0.,p.z+2.9)*.71)*smoothstep(.15,.94,abs(p.x));
 l+=float3(.35,.52,.73)*spill*(.068+stripes*.932)*saturate(-n.z+.53*n.y+.6*abs(n.x));
 float3 rim=normalize(float3(.52,.61,-.58));
 l+=float3(.014,.019,.026)*max(0.,dot(n,rim));
 float pool=distance(p.xz,float2(-.61,-.04));
 if(p.y<1.8)l+=float3(.51,.43,.328)*exp(-pool*pool*3.4)*saturate(n.y)*(1-_Fault);
}
l+=lamp(p,n,float3(-2,1.55,3.12),float3(.06,.17,.19),1.6,-1);
if(m==41 || m==42){
 l+=float3(.88,.94,1.1)*pow(1-saturate(dot(n,v)),3)*lerp(.36,.041,corridor);
 l+=float3(1.06,.53,.27)*saturate(dot(n,normalize(float3(-.6,.64,-.42))))*(.072+_Panic*.91);
}
float3 d=p-_Eye.xyz;float r=length(d);float cone=dot(d/max(.01,r),_Beam.xyz);
l+=_Beam.w*smoothstep(.87,.982,cone)*float3(.94,1.,1.04)*saturate(dot(-normalize(d),n)+.1)*1.6/(1+r*r*.51)
    *(.29+.71*smoothstep(.969,.996,cone)+.12*exp(-690*abs(cone-.962)));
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
float3 cell=(p+n*.062+float3(4,0,3))/float3(8,3.125,12);
float occ=SAMPLE_TEXTURE3D_LOD(_ContactVolume,sampler_ContactVolume,cell,0).r;
float contactShade=1.-.77*smoothstep(.192,.66,occ);
if((m==41||m==42) || (_Fault>.55&&abs(p.x+2)<1.1&&abs(p.z-2.61)<.65))contactShade=1;
float3 reflected=reflect(-v,n);
if(m==49||m==50)l+=float3(.138,.141,.156)*pow(1-saturate(dot(v,n)),2);
float3 key=corridor>.5?lerp(wallLight,pendant,smoothstep(5.54,6.52,p.z)):p.z>3?float3(2.3,2.38,5.63):A;
float fresnel=pow(1-saturate(dot(v,n)),4);
float3 f0=lerp(float3(.038,.038,.038),clamp(c,.08,.77),metal);
float3 gloss=0;
float3 sheen=0;
if(front>0){
    gloss=highlightBRDF(p,n,v,f0,rough,A,float3(3.14,2.91,2.33),4.15,.115)
         +highlightBRDF(p,n,v,f0,rough,float3(-2.51,1.52,-.12),float3(3.32,2.21,1.26),9.5,.083)
         +highlightBRDF(p,n,v,f0,rough,float3(3.62,1.62,sign(p.z)*2.581),float3(1.34,1.25,1.05),7.8,.098);
    gloss*=front*(1-_Fault*.92);
}
if(corridor>0){
    gloss+=corridor*(highlightBRDF(p,n,v,f0,rough,wallLight,float3(3.2,3.14,2.58),4.8,.102)
                  +highlightBRDF(p,n,v,f0,rough,pendant,float3(2.76,2.32,1.58),4.2,.068));
}else if(front<1){
    gloss+=highlightBRDF(p,n,v,f0,rough,float3(2.3,2.38,5.63),float3(4.73,.34,.127),2.05,.17)*_LabPower;
}
if(_Beam.w>0)gloss+=highlightBRDF(p,n,v,f0,rough,_Eye.xyz,float3(.82,.93,1.),.51,.045)*smoothstep(.88,.982,cone);
if(m==51||m==52||m==4||m==55||m==11){
 float3 sky=corridor>.5?float3(.054,.075,.082):float3(.163,.19,.207);
 float3 soft=sky*(.041+.68*smoothstep(.01,.21,reflected.y));
 if(m==52||m==11){
    float3 R=reflected;
    float stripe=smoothstep(.867,.972,abs(R.x+.27*R.z))*smoothstep(-.58,.22,R.y);
    float ceilingStrip=smoothstep(.93,.989,dot(R,normalize(float3(-.6,.89,-.8))));
    soft=soft*.36+float3(.59,.66,.72)*stripe*.29+ceilingStrip*.74;
 }
 float highlight=pow(saturate(dot(reflected,normalize(key-p))),88.);
 float bar=smoothstep(.946,.99,dot(normalize(reflected.yz),normalize(float2(2.5-p.y,6.8-p.z))));
 float3 fill=normalize(float3(.64,1.81,5.77)-p);
 float catchLight=pow(saturate(dot(reflected,fill)),56);
 float3 env=soft+float3(1,.89,.73)*highlight*1.72;
 if(m==52)env+=float3(.86,.95,1.)*pow(saturate(dot(reflected,v)),72)*_Beam.w;
 if(corridor<.5 && p.z>3.)env+=float3(.74,.081,.034)*bar*_LabPower+sky*catchLight*4;
 sheen+=env*(.048+.34*fresnel+.49*metal)*(.36+.64*gain)*(1.-rough);
 if(m==11)sheen*=.36;
}
if(m>=20&&m<=32){
    float3 dir=normalize(key-p);
    float hot=pow(saturate(dot(reflected,dir)),69);
    sheen+=float3(.32,.294,.236)*hot;
    if(corridor>.5){
        float3 glass=p+reflected*((8.83-p.z)/max(.001,reflected.z));
        float window=1-smoothstep(.36,.63,abs(glass.x+2));
        sheen+=float3(.061,.08,.096)*window*(1-smoothstep(.76,1.01,abs(glass.y-1.6)))*fresnel;
    }
}
if(ceiling>0 && front>0){
    float d2=dot(p.xz-A.xz,p.xz-A.xz);
    float lift=1.03*exp(-3.43*d2)+.11*exp(-.82*d2);
    l+=ceiling*(1.-_Fault)*lift*float3(1,.992,.962);
}
if(front>0 && (m==46||m==47||m==48||m==10||m==40||m==1)){
    // Project the reflection ray onto the real shop window. The broad sky
    // reflection stays anchored to the room when the camera moves.
    float3 glass=p+reflected*((-2.95-p.z)/min(-.001,reflected.z));
    float window=(1-smoothstep(3.41,4.52,abs(glass.x)))*smoothstep(.52,.96,glass.y)
        *(1-smoothstep(2.15,3.24,glass.y))*step(reflected.z,-.001);
    float blur=1.-rough;
    float blinds=.83+.17*cos(32*glass.y)*blur;
    float3 environment=float3(.109,.169,.261)*(window*blinds+.06);
    float3 R0=lerp(float3(.037,.037,.037),c,metal);
    float3 F=R0+(1-R0)*fresnel;
    float power=exp2(9.-6.*rough);
    float bulb=pow(saturate(dot(reflected,normalize(A-p))),power)
              +.08*pow(saturate(dot(reflected,normalize(B-p))),power);
    float desk=pow(saturate(dot(reflected,normalize(float3(-2.51,1.52,-.12)-p))),power);
    float3 bounceSpec=environment*2.7+float3(1,.927,.822)*bulb*1.53+float3(.61,.348,.155)*desk;
    sheen+=F*bounceSpec*(.32+.71*blur)*gain;
    if(m==47||m==10){
        sheen+=c*float3(.23,.221,.192)*(.08+.76*smoothstep(.08,.42,reflected.y))*gain;
    }
}
if(p.z<2.96){
    // Soft local pool cast by the angled shade across the negative sleeves.
    float3 fromShade=p-float3(-2.51,1.52,-.12);
    float beam=smoothstep(.71,.972,dot(normalize(fromShade),normalize(float3(.28,-1,.18))));
    l+=beam*float3(2.14,1.56,.86)*saturate(n.y)*exp(-1.24*dot(fromShade,fromShade))*(1-_Fault);
}
c=(c*l*lerp(.18,1,ao)+gloss*.78+sheen)*contactShade;
if(m==44||m==57||m==10||m==47){
    float3 D=normalize(A-p);
    float3 H=normalize(D+v);
    float shine=pow(saturate(dot(n,H)),exp2(10.-rough*5.));
    c+=front*gain*shine*(.066+.21*metal)*saturate(dot(n,D))*float3(1.,.876,.69)*(1.-damage*.74);
}
if(m==12&&abs(p.z-2.43)<.18)c*=.78;
if(front>0 && _Panic<.1){
    // Only the part of the sight line between the camera and the first surface
    // can scatter light. Foreground furniture therefore occludes the glow.
    float3 ray=p-_WorldSpaceCameraPos;
    float invLen=rcp(max(.0001,dot(ray,ray)));
    float3 da=A-_WorldSpaceCameraPos,db=B-_WorldSpaceCameraPos;
    da-=ray*saturate(dot(ray,da)*invLen);
    db-=ray*saturate(dot(ray,db)*invLen);
    c+=float3(.074,.079,.065)*(exp(-dot(da,da)*7.3)+.038*exp(-dot(db,db)*8.3))*(1-_Fault)*front;
}
if(m==46 && p.y>.952 && p.y<.965 && n.y>.93 && p.z<.63){
    float edge=contact(p.xz-float2(-.57,-.06),float2(.183,.123),.021);
    float stack=contact(p.xz-float2(-.13,.18),float2(.145,.178),.045);
    c*=.29+.71*lerp(edge,1.,_EnvelopeTaken)*stack;
}
if(m==1 && _WorldSpaceCameraPos.y>0){
    // Project the mirrored eye onto the wax. Fine ripples disrupt the reflected image.
    float4 projected=mul(_FloorVP,float4(p,1));
    float2 uv=projected.xy/max(.001,projected.w)*.5+.5;
    float wax=.63*mottling(p.xz*4.3)+.37*mottling(p.xz*19.);
    float2 distortion=(n.xz*.052+float2(wax-.5,mottling(p.xz*7.9)-.5)*.009);
    float3 room=SAMPLE_TEXTURE2D_LOD(_FloorView,sampler_FloorView,uv+distortion,.88+2.01*wax).rgb;
    float reflectance=(.108+.47*fresnel)*(.39+1.01*wax);
    c=c*.86+min(room,1.18)*reflectance*contactShade*lerp(.24,1.,ao);
    if(_Visitor.w>.5){
        float2 delta=p.xz-_Visitor.xz;
        c*=.19+.81*smoothstep(.05,.46,length(delta*float2(.85,1.1)));
    }
}
if(corridor>0){
    float3 beam=p-_WorldSpaceCameraPos;
    float3 s=wallLight-_WorldSpaceCameraPos;
    float3 e=pendant-_WorldSpaceCameraPos;
    float inv=rcp(max(dot(beam,beam),.0001));
    s-=beam*saturate(dot(beam,s)*inv);
    e-=beam*saturate(dot(beam,e)*inv);
    c+=corridor*float3(.073,.081,.077)*(exp(-dot(s,s)*8.9)+exp(-dot(e,e)*9.4));
}
float range=distance(p,_WorldSpaceCameraPos);
c=lerp(c,float3(.03,.043,.039),min(.32,.0038*range*range)*lerp(.54,1.,corridor));
return float4(c,saturate(.04*distance(p,_WorldSpaceCameraPos)));
}
ENDHLSL
}}}
