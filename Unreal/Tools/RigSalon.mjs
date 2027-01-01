// Convert the original Unity export, preserving untouched records verbatim.
import fs from 'node:fs';
import assert from 'node:assert/strict';
const b=fs.readFileSync(process.argv[2]);
assert.equal(b.readInt32LE(),507);
const out=[b.subarray(0,76)];
let o=76, removed=0;
function int(){o+=4;return b.readInt32LE(o-4)}
function text(){const n=int();o+=n;return b.toString('utf8',o-n,o)}
function word(i){const v=Buffer.alloc(4);v.writeInt32LE(i);return v}
const rig=new Set();
while(o<b.length){
    const start=o,k=int();
    if(!k){out.push(word(0));break}
    const id=int();
    assert(id<20,'Use a fresh export');
    if(k===1)o+=24;
    if(k===2){o+=24;text()}
    if(k!==3){out.push(b.subarray(start,o));continue}
    const n=int(),base=o;
    o+=32*n;
    const pos=j=>[0,4,8].map(t=>b.readFloatLE(base+32*j+t));
    const slots=int(),header=o;
    let clock=false;
    for(let j=0;j<slots;j++){
        const slot=o;int();int();
        if(text()==='wall_clock_diff_1k')clock=true;
        const count=int(),a=o;
        o+=count*4;
        if(!clock)continue;
        // The three hands sit in distinct depth planes ahead of the dial.
        const groups=new Map();
        for(let t=a;t<o;t+=12){
            const xs=[0,4,8].map(d=>pos(b.readInt32LE(t+d))[0]);
            const plane=(lo,hi)=>xs.every(x=>x>lo&&x<hi);
            const g=plane(281.14,281.22)?21:plane(281.31,281.40)?22:plane(280.969,281.05)?23:0;
            if(!groups.has(g))groups.set(g,[]);
            groups.get(g).push(b.subarray(t,t+12));
        }
        for(const [g,tris] of groups){
            if(g)rig.add(g);
            out.push(word(3),word(g),b.subarray(base-4,header-4),word(1),b.subarray(slot,a-4),word(tris.length*3),...tris);
        }
    }
    if(clock)continue;
    const record=b.subarray(start,o);
    const points=Array.from({length:n},(_,j)=>pos(j));
    if(!id&&n===16018&&points.every(([x,y,z])=>z>250&&z<285&&Math.abs(x-44)<85&&Math.abs(y+20)<85)){
        record.writeInt32LE(20,4);rig.add(20);
    }
    // Centre a single complete toggle, including screws and the moving lever.
    if((!id||id===8)&&points.every(([x,y,z])=>Math.abs(x-436)<10&&y>9&&y<15&&Math.abs(z-141)<8)){
        if(points.every(([x])=>x>436)){removed++;continue}
        const backing=points.some(([x])=>x>436);
        points.forEach(([x],j)=>b.writeFloatLE(backing?436+(x-436)*.52:x+4.55,base+32*j));
    }
    out.push(record);
}
assert.equal(removed,8);
assert.equal(rig.size,4);
assert.equal(o,b.length);
fs.writeFileSync(new URL('../Content/Salon/Salon.bin',import.meta.url),Buffer.concat(out));
