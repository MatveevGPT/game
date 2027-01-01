import fs from 'node:fs';
import assert from 'node:assert/strict';
const data=fs.readFileSync(new URL('../Content/Salon/Salon.bin',import.meta.url));
let offset=0;
function int(){offset+=4;return data.readInt32LE(offset-4)}
function float(){offset+=4;const v=data.readFloatLE(offset-4);assert(Number.isFinite(v));return v}
const vec=()=>[float(),float(),float()];
assert.equal(int(),507);
const surfaces=new Set();
function string(){const n=int();assert(n>=0&&n<=4096);const s=data.toString('utf8',offset,offset+n);offset+=n;return s}
const targets=Array.from({length:6},vec), walls=[], labels=[], triangles=Array(27).fill(0);
let meshes=0;
const preview=process.argv[2];
const w=1200,h=675,depth=new Float32Array(w*h),rgb=Buffer.alloc(w*h*3);
function project([x,y,z]){
    x+=236;y+=186;z-=161;
    const d=.946*x+.326*y;
    return [600+540*(.946*y-.326*x)/d,317-540*z/d,1/d];
}
function draw(a,b,c,col){
    if(Math.min(a[2],b[2],c[2])<=0)return;
    const u=b[0]-a[0],v=b[1]-a[1],s=c[0]-a[0],t=c[1]-a[1],det=u*t-v*s;
    if(Math.abs(det)<.01)return;
    const xmax=Math.min(w-1,Math.max(a[0],b[0],c[0])),ymax=Math.min(h-1,Math.max(a[1],b[1],c[1]));
    for(let y=Math.max(0,Math.ceil(Math.min(a[1],b[1],c[1])));y<=ymax;y++)
    for(let x=Math.max(0,Math.ceil(Math.min(a[0],b[0],c[0])));x<=xmax;x++){
        const k=((x-a[0])*t-(y-a[1])*s)/det,l=((y-a[1])*u-(x-a[0])*v)/det;
        if(k<0||l<0||k+l>1)continue;
        const z=a[2]*(1-k-l)+b[2]*k+c[2]*l,i=x+y*w;
        if(z<=depth[i])continue;
        depth[i]=z;
        for(let j=0;j<3;j++)rgb[i*3+j]=col[j];
    }
}
for(let kind;(kind=int());){
    const id=int();
    assert(id>=0&&id<=26 && id!==6);
    if(kind===1){
        const [x,y,z]=vec(),[a,b,c]=vec();
        if(z+c>22&&z-c<178)walls.push({id,x,y,z,a,b,c});
    }else if(kind===2){
        const pos=vec(),yaw=float(),size=float(),color=int();
        const s=string();labels.push(s);
        if(process.env.SALON_DETAIL)console.log(id,s,pos.map(Math.round),yaw,size.toFixed(1),color.toString(16));
    }else{
        assert.equal(kind,3);meshes++;
        const count=int(),p=[],colors=[];
        for(let i=0;i<count;i++){
            const pos=vec(),[nx,ny,nz]=vec();
            float();float();
            if(preview){
                p.push(pos);
                colors.push(.55+.55*Math.max(0,-nx*.5+ny*.32+nz*.78));
            }
        }
        for(let m=int();m--;){
            const color=int(),finish=int(),map=string(),n=int();
            surfaces.add(finish+' '+map);
            assert.equal(n%3,0);triangles[id]+=n/3;
            for(let i=0;i<n;i+=3){
                const a=int(),b=int(),c=int();
                assert(Math.min(a,b,c)>=0&&Math.max(a,b,c)<count);
                if(preview&&![2,3,9,11,12,13,14,15,16,17,18].includes(id)){
                    const col=[16,8,0].map(k=>Math.min(255,((color>>k)&255)*colors[a]));
                    const poly=[],face=[p[a],p[b],p[c]];
                    const dist=([x,y])=>.946*(x+236)+.326*(y+186)-3;
                    for(let j=0;j<3;j++){
                        const u=face[j],v=face[(j+1)%3],d=dist(u),e=dist(v);
                        if(d>=0)poly.push(project(u));
                        if((d>=0)!==(e>=0))poly.push(project(u.map((q,k)=>q+(v[k]-q)*d/(d-e))));
                    }
                    for(let j=2;j<poly.length;j++)draw(poly[0],poly[j-1],poly[j],col);
                }
            }
        }
    }
}
assert.equal(offset,data.length);
if(process.env.SALON_DETAIL)console.log([...surfaces]);
assert.equal(labels.length,27);
const atlas=new Set();
for (const row of fs.readFileSync(new URL('../Content/Salon/Plates.txt',import.meta.url),'utf8').trim().split(/\r?\n/)){
    const [name,...fields]=row.split('|');
    const [x,y,w,h,cmWidth,cmHeight]=fields.map(Number);
    assert(fields.length===6 && x>=0 && y>=0 && w>0 && h>0 && x+w<=4096 && y+h<=2048 && cmWidth>0 && cmHeight>0,name);
    assert(!atlas.has(name),name);
    atlas.add(name);
}
for(const name of [...labels,'Закрыто'])assert(atlas.has(name),name);
for(const name of [...surfaces].map(s=>s.split(' ')[1]).filter(Boolean)){
    assert(fs.existsSync(new URL('../Content/Surfaces/'+name+'.uasset',import.meta.url)),name);
}
for(const name of ['Выдача','Открыто','Свет','0 4'])assert(labels.includes(name),name);
console.log({meshes,triangles,labels:labels.length,targets,obstacles:walls.length});
assert(labels.includes('Открыто')&&triangles.slice(0,5).every(n=>n>0));
for(const g of [7,8,9,10,11,12,13,14,15,16,17,18,19,20,21,22,23,24,25,26])assert(triangles[g]>0);
for(const key of ['ClockTickWood','ClockTock','Hum','Rain','Steps','Motor','Click','Foley','Bindings','PosterSheet','Plates'])
    assert(fs.existsSync(new URL('../Content/Surfaces/'+key+'.uasset',import.meta.url)),key);
assert(![...surfaces].some(key=>key.endsWith(" Street")));
assert(fs.existsSync(new URL('../Content/Surfaces/M_tapeArcade.uasset',import.meta.url)));
if(preview)fs.writeFileSync(preview,Buffer.concat([Buffer.from('P6\n1200 675\n255\n'),rgb]));
function blocked(x,y,phase,closed=false){
    if(phase>=5 && Math.hypot(Math.max(186-x,x-249,0),Math.max(-128-y,y-94,0))<24)return true;
    return walls.some(o=>{
        if(o.id===10&&!closed)return false;
        if((o.id===1&&phase>=5)||(o.id===2&&phase!==5)||(o.id===4&&phase>=2))return false;
        const dx=Math.max(0,Math.abs(x-o.x)-o.a),dy=Math.max(0,Math.abs(y-o.y)-o.b);
        return dx*dx+dy*dy<576;
    });
}
function visible(x,y,phase){
    if(phase===2&&(x<310||y<8))return false;
    const [a,b,c]=targets[phase];
    return !walls.some(o=>{
        if((o.id===1&&phase>=5)||(o.id===2&&phase!==5)||(o.id===4&&phase>=2))return false;
        const inside=(u,v,w,r)=>Math.abs(u-o.x)<=o.a+r&&Math.abs(v-o.y)<=o.b+r&&Math.abs(w-o.z)<=o.c+r;
        if(inside(a,b,c,1))return false;
        for(let i=0;i<232;i++){
            const t=i/232;
            if(inside(x+t*(a-x),y+t*(b-y),161+t*(c-161),0))return true;
        }
        return false;
    });
}
assert(blocked(315,148,2,true)&&!blocked(315,148,2,false));
assert(blocked(315,148,3,true)&&!blocked(315,148,4,false));
assert(!visible(314,-141,2));
assert(blocked(-312,0,0)&&blocked(300,-28,0)&&blocked(300,408,0));
assert(blocked(13,-165,0)&&!blocked(300,150,0));
assert(blocked(250,-200,4)&&!blocked(250,-200,5));
assert(blocked(287,-200,5)&&!blocked(287,-200,6));
assert(blocked(210,0,5) && !blocked(210,-200,5));
let start=[-236,-186];
for(let phase=0;phase<=6;phase++){
    const queue=[start],seen=new Set();
    assert(!blocked(...start,phase));
    let found=false;
    for(const [x,y] of queue){
        const key=x*10000+y;
        if(seen.has(key)||Math.abs(y)>400||x< -310||x>910||blocked(x,y,phase))continue;
        seen.add(key);
        const [a,b,c]=targets[phase]??[0,0,0];
        if(phase===6?x>636&&y<0:Math.hypot(x-a,y-b,161-c)<150&&(phase!==3||x>310)&&(phase!==4||x<=159)&&visible(x,y,phase)){
            start=[x,y];found=true;break;
        }
        queue.push([x+5,y],[x-5,y],[x,y+5],[x,y-5]);
    }
    assert(found,'Blocked phase '+phase);
    console.log('Reached',phase,start);
}


