Shader "Darkroom/Emulsion"{
Properties { _Tint("Color",Color)=(1,1,1,1) _Kind("Finish",Float)=0 }
SubShader {Tags{"RenderType"="Opaque" "RenderPipeline"="UniversalPipeline"}
Pass{
HLSLPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
struct v2f{float4 pos:SV_POSITION;float3 world:TEXCOORD0;float3 n:TEXCOORD1;float3 local:TEXCOORD2;};
v2f vert(float3 p:POSITION,float3 n:NORMAL){v2f o;o.local=p;o.pos=TransformObjectToHClip(p);o.world=TransformObjectToWorld(p);o.n=TransformObjectToWorldNormal(n);return o;}
CBUFFER_START(UnityPerMaterial)
float4 _Tint;float _Kind;
CBUFFER_END
float4 _Beam,_Eye;float _Fault,_LabPower;
float hash(float2 p){float3 p3=frac(p.xyx*.1031);p3+=dot(p3,p3.yzx+33.33);return frac((p3.x+p3.y)*p3.z);}
float3 lamp(float3 p,float3 n,float3 q,float3 col,float fall){
float3 d=q-p;float l=dot(d,d)+.04;return col*(.18+.82*saturate(dot(n,d*rsqrt(l))))/(1+l*fall);}
float mottling(float2 p){
    float2 g=floor(p),f=frac(p);f=f*f*(3-2*f);
    return lerp(lerp(hash(g),hash(g+float2(1,0)),f.x),lerp(hash(g+float2(0,1)),hash(g+1),f.x),f.y);
}
float contact(float2 delta,float2 extent,float width){
    return smoothstep(0,width,length(max(abs(delta)-extent,0)));
}
// Original silver-gelatin landscapes. Each negative has its own skyline.
float negative(float2 uv,float seed){
    float2 q=uv+.5;
    float x=q.x+seed*3.47;
    float v=.55+.4*q.y-.27*mottling(float2(x*3,q.y*10));
    v+=.45*(1-smoothstep(.096,.102,length(q-float2(.21+.55*hash(seed.xx),.69))));
    float ridge=.24+.29*mottling(float2(x*4,5))+.07*mottling(float2(x*21,2));
    v=lerp(.24,v,smoothstep(ridge,ridge+.006,q.y));
    float tree=abs(frac(x*17)-.5);
    float treeline=.13+(.52*hash(float2(floor(x*17),7))+.04)*(1-tree*1.98);
    v=lerp(.042,v,smoothstep(treeline,treeline+.02,q.y));
    float dx=abs(q.x-.32-.39*hash(float2(seed,6)));
    if(dx<.115 && q.y<.39-dx*.81 && q.y>.11)v=(abs(q.y-.238)<.034 && abs(dx-.059)<.017)?.92:.065;
    if(q.y<.14)v=.095+.2*mottling(float2(x*6,q.y*160));
    if(fmod(seed,3)==0){
        // The water tower and its reflection.
        float2 k=q-float2(.545,.45);
        float low=abs(k.x);
        v=.44+.28*q.y+.22*mottling(float2(x*3,13*q.y));
        if(q.y<.27+.11*mottling(float2(x*12,2)))v=.142;
        if((low<.144 && k.y>.068 && k.y<.32-low*.49) ||
           (abs(low-(.09-k.y*.082))<.012 && k.y<.12 && k.y>-.25) ||
           (abs(k.y-.091)<.009 && low<.182))v=.036;
        if(q.y<.21)v=.18+.2*mottling(float2(x*4,q.y*125))-.137*step(low,.13);
    }else if(fmod(seed,3)==1){
        // An empty road converging on a single overexposed light.
        float dx2=abs(q.x-.47);
        v=.73-.36*mottling(q*float2(6,15));
        if(q.y<.42+.69*dx2+.059*mottling(q*20))v=.085;
        if(dx2<(.446-q.y)*.87)v=.24+.075*mottling(q*28);
        if(abs(dx2-(.45-q.y)*.782)<.006 && q.y<.45)v=.61;
        v+=.0017/(.001+dot(q-float2(.47,.45),q-float2(.47,.45)));
    }
    return v*(1-dot(uv,uv))*(.8+.4*hash(floor(q*300)));
}
float3 street(float2 q){
    float2 uv=q*float2(1.05,1.9);
    float2 grid=floor(uv*float2(5,3)),cell=frac(uv*float2(5,3));
    float sky=smoothstep(.8,2.7,q.y);
    float3 c=float3(.009,.027,.063)*(.55+sky);
    float roof=1.36+.84*hash(float2(floor(q.x*.74),2));
    if(q.y<roof){
        c*=.21;
        float2 pane=abs(cell-.5);
        float window=1-smoothstep(.15,.43,max(pane.x*1.35,pane.y));
        window*=.65+.35*smoothstep(.0,.08,pane.x);
        if(hash(grid)>.79)c+=window*lerp(float3(.045,.126,.184),float3(.42,.177,.058),hash(grid+2));
    }
    float2 r=q-float2(2.1,1.76);
    c+=float3(.92,.44,.17)*.009/(dot(r,r)+.001);
    float rain=mottling(q*float2(140,12));
    return c*(.76+.45*rain)+.012*pow(rain,4);
}
float3 maskFace(float3 local){
    float2 q=local.xy;
    q.y+=.038*sin(q.x*8);
    float pores=mottling(q*41);
    float value=.1+.75*saturate(-local.z*1.95)*saturate(.51-q.x+.74*q.y);
    value*=.61+.28*pores+.21*mottling(q*14);
    float2 k=float2(abs(q.x)-.185,q.y-.072);
    float socket=length(k*float2(.85,1.24));
    value*=smoothstep(.068,.176,socket);
    value*=.38+.62*smoothstep(.01,.08,abs(k.x+.018*sin(q.y*26))+.8*max(0.,q.y-.08)+.12*abs(q.y));
    value*=.14+.86*smoothstep(.012,.036,abs(q.x)+abs(q.y+.072)*.45);
    float mouth=length(float2(2.8*q.x,q.y+.245));
    value*=smoothstep(.086,.148,mouth+.014*pores);
    value+=.87*(1-smoothstep(.009,.021,length(k+float2(.014,.01))));
    return float3(.89,.82,.69)*value;
}
float4 frag(v2f i):SV_Target{
float3 p=i.world,n=normalize(i.n);float2 u=abs(n.y)>.6?p.xz:(abs(n.x)>.6?p.zy:p.xy);
float m=_Kind;float3 c=_Tint.rgb;
if(m==15)return float4(maskFace(i.local),1);
if(m==7 && p.z>8.85){
    float2 q=(p.xy-float2(-2,1.64))*float2(.84,.68);
    float mist=.67+.33*mottling(3*q);
    return float4(float3(.74,.87,.86)*mist*exp(-1.85*dot(q,q))+.022,1);
}
if(m==5 && p.z< -3.0)return float4(street(p.xy),1);
if(m>=20)c*=negative(abs(n.x)>.6?i.local.zy:i.local.xy,m);
float h=hash(floor(u*180));c*=.86+.25*h+.12*hash(floor(u*27));
if(m==1 || m==4){
float2 uv=u*(m==1?2.45:5);float2 k=abs(frac(uv)-.5);
float grout=smoothstep(.467,.495,max(k.x,k.y));
float t=fmod(abs(floor(uv.x)+floor(uv.y)),2);
c*=lerp((m==1?lerp(.21,1.,t):.94)*(.83+.25*hash(floor(uv))),.15,grout);
}
if(m==2){
    float2 g=u*float2(3,105);g.y+=6*mottling(u*2);
    c*=.51+.52*mottling(g)+.19*mottling(g*.21)+.085*sin(g.y*3);
}
if(m==3){
    float2 q=u*float2(5,4);
    float floret=abs(cos(q.x*3.14159)*cos(q.y*3.14159));
    c*=.78+.12*sin(62*u.x)-.24*smoothstep(.65,.85,floret)+.09*mottling(u*4);
}
if(m==1 || m==3 || m==4)c*=.58+.33*mottling(u*3)+.21*mottling(u*21);
if(m>=5 && m<10)return float4(c*(m-4),1);
float front=1-smoothstep(2.85,3.35,p.z);
float3 l=float3(.03,.034,.052);
l+=front*(lamp(p,n,float3(-1,2.38,.12),float3(2.3,1.52,.87),.83)
+lamp(p,n,float3(-2.51,1.54,.12),float3(5.2,2.65,.91),5.2)
+lamp(p,n,float3(3.43,1.8,2.67),float3(3.6,1.52,.53),2.85)
+lamp(p,n,float3(3.43,1.8,-2.67),float3(3.1,1.38,.49),2.85)
+lamp(p,n,float3(-1.85,2.44,2.08),float3(1.75,.97,.45),3.7)
+lamp(p,n,float3(2.95,1.65,-2.62),float3(.26,1.03,1.4),.53)
+lamp(p,n,float3(-2.78,1.85,-2.8),float3(.21,.56,.82),.54)
+lamp(p,n,float3(2.45,1.85,2.28),float3(1.65,.105,.04),.96))*(1-_Fault*.83);
l+=(1-front)*lamp(p,n,float3(2.3,2.18,5.77),float3(3.4,.155,.041),.88)*lerp(.13,1.,_LabPower);
l+=lamp(p,n,float3(-2,1.55,3.12),float3(.09,.32,.28),1.2);
l+=lamp(p,n,float3(-2,2,8.7),float3(3.2,2.66,1.9),.67);
// The walls cut spill from the corridor, the shelving blocks the fluorescent.
if(p.z<2.96){
    l*=.69+.29*smoothstep(.15,1.15,p.y);
    l*=.5+.5*smoothstep(.22,1.24,abs(p.x+3.99)+abs(p.z-2.95));
    if(p.z>2.26 && p.z<2.91 && p.x<-.97 && p.x> -3.04 && p.y<2.36){
        l*=.55+.45*smoothstep(0,.27,.46-frac((p.y-.11)/.46)*.46);
    }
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
c*=l*lerp(.26,1,ao);
float3 viewDir=-normalize(d);
float3 reflection=reflect(-viewDir,n);
if(m==1 || m==10 || m==11 || m==12 || m==4){
    float3 key=p.z>3?float3(2.3,2.24,5.91):float3(-1,2.36,.13);
    float spec=pow(saturate(dot(reflection,normalize(key-p))),m==1?21:48);
    float edgeLight=pow(1-saturate(dot(viewDir,n)),3);
    float gloss=m==10?.43:m==11?.64:m==12?.094:.048;
    c+=l*gloss*(spec+.4*edgeLight+.21*smoothstep(.93,.99,reflection.y))*(.62+.38*h);
    if(m==1)c+=float3(.012,.036,.068)*edgeLight*front;
}
return float4(c,1);
}
ENDHLSL
}}}
