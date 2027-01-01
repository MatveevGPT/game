"""Build the arcade from the unmodified v507 Salon export. Units are centimetres."""
import sys,struct,io,random
from pathlib import Path
from math import sin,cos,pi,hypot
from collections import defaultdict
import numpy as np
src,dst=map(Path,sys.argv[1:])
assert src.resolve()!=dst.resolve()
raw=src.read_bytes()
f=io.BytesIO(raw)
def ints(*v):return struct.pack('<%di'%len(v),*v)
def n():return struct.unpack('<i',f.read(4))[0]
def vec(*v):return struct.pack('<%df'%len(v),*v)
def wall(x,y,z,a,b,c):return ints(1,0)+vec(x,y,z,a,b,c)
assert n()==507
out=[raw[:16]+vec(-6,-57,98)+raw[28:40]+vec(616,200,143)+raw[52:76]]
f.seek(76)
# Stable record IDs in the v507 export. Keep the hidden moving paper slot
# and the moving shelf frame, both required by the runtime group table.
removed={17,18,19,24,31,57,262,437,449,453,454,455,464,475,478}
for lo,hi in [(32,44),(47,55),(186,227),(251,255),(265,270),(272,292),(294,321),(366,400),(441,448)]:
 removed.update(range(lo,hi+1))
i=0
while True:
 off=f.tell();k=n()
 if not k:break
 i+=1;g=n()
 if k==1:f.read(24)
 elif k==2:f.read(24);f.read(n())
 else:
  assert k==3
  nv=n();pos=f.tell();f.seek(nv*32,1)
  for _ in range(n()):
   f.read(8);f.read(n());f.seek(n()*4,1)
 if i==31:assert raw[off:f.tell()].decode('utf8','ignore').endswith('Проявочная')
 if i==185:assert g==1
 if i==449:assert b'vintage_video_camera' in raw[off:f.tell()]
 if i in removed or g==4:continue
 if g==1 and k==1:
  out.append(ints(1,1)+vec(251,-200,120,31,111,120))
  continue
 if g==20 and k==3:
  # The brass straps originally shared both faces of each tilted blade.
  verts=np.frombuffer(raw,'<f',count=nv*8,offset=pos).reshape(-1,8).copy()
  f.seek(pos+32*nv)
  slots=[]
  for _ in range(n()):
   color=n();finish=n();tex=f.read(n());indices=f.read(n()*4)
   if color==0x5f3823:
    ids=np.unique(np.frombuffer(indices,'<i'))
    x,y,z=verts[ids,:3].T
    dx=x-44;dy=y+20
    angle=np.radians(12+72*np.rint((np.degrees(np.arctan2(dx,-dy))-12)/72))
    v=dx*np.cos(angle)+dy*np.sin(angle)
    mid=268.6-v*np.tan(np.radians(9))
    assert np.max(abs(z-mid))<.84
    verts[ids,2]=mid+.79*(z-mid)
    verts[ids,6]=(dx*np.sin(angle)-dy*np.cos(angle))/90
    verts[ids,7]=v/42
    tex=b'american_walnut_veneer_Diffuse'
    color=0xc89970
   else:
    tex=b''
    finish=70
   slots.append(ints(color,finish,len(tex))+tex+ints(len(indices)//4)+indices)
  out.extend([raw[off:pos],verts.tobytes(),ints(len(slots)),*slots])
  continue
 if i in (465,466):
  p=np.frombuffer(raw,'<f',count=nv*8,offset=pos).reshape(-1,8).copy()
  p[:,0]+=91
  out.extend((raw[off:pos],p.tobytes(),raw[pos+nv*32:f.tell()]))
 else:out.append(raw[off:f.tell()])
assert i>800 and len(raw)==f.tell()
out.append(wall(4,342,51,95,43,51))
R=random.Random(38491)
batches=defaultdict(list)
def frame(x=0,y=0,z=0,turn=False,group=0):
 global origin,rot,G
 origin=np.array([x,y,z]);rot=np.array([[0,1,0],[-1,0,0],[0,0,1]]) if turn else np.eye(3);G=group
frame()
def face(P,m):
 # Convex quad, CCW outside, planar material coordinates in cm
 batches[G,m].append(P)
def box(x,y,z,d,w,h,m):
 a=x-d/2;b=x+d/2;l=y-w/2;r=y+w/2;u=z+h/2;v=z-h/2
 p=[(a,l,v),(b,l,v),(b,r,v),(a,r,v),(a,l,u),(b,l,u),(b,r,u),(a,r,u)]
 for ids in ((0,3,2,1),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)):
  face([p[j] for j in ids],m)
def flush():
 for (g,m),P in batches.items():
  p=np.array(P)@rot+origin
  a=p[:,1]-p[:,0];b=p[:,3]-p[:,0];N=np.cross(a,b)
  N/=np.linalg.norm(N,axis=1)[:,None]
  U=a/np.linalg.norm(a,axis=1)[:,None];V=np.cross(N,U)
  uv=np.einsum('ijk,ilk->ijl',p,np.stack([U,V],axis=1))/74
  v=np.concatenate([p,np.repeat(N[:,None,:],4,axis=1),uv],axis=-1).astype('<f')
  assert np.isfinite(v).all()
  ix=(np.arange(len(P))[:,None]*4+[0,1,2,0,2,3]).astype('<i')
  rgb,finish=m if isinstance(m,tuple) else (m,0)
  t=b'dirty_concrete_Diffuse' if finish in (10,44,57) else b''
  out.extend([ints(3,g,len(P)*4),v.tobytes(),ints(1,rgb,finish,len(t)),t,ints(ix.size),ix.tobytes()])
 batches.clear()
def roundel(x,y,z,rings,m,front=False,N=20):
 def point(i,t,r):
  a=i*2*pi/N
  return (x-t,y+cos(a)*r,z-sin(a)*r) if front else (x+cos(a)*r,y+sin(a)*r,z+t)
 for (a,r),(b,s) in zip(rings,rings[1:]):
  for i in range(N):face([point(i,a,r),point(i+1,a,r),point(i+1,b,s),point(i,b,s)],m)
def cap(x,y,z,r,h,m,front=False,N=16):
 roundel(x,y,z,[(0,r),(h*.77,r),(h,r*.87),(h,.01)],m,front,N)
def line(x,y,z,Y,Z,w,m,top=False):
 dy=Y-y;dz=Z-z;f=.5*w/hypot(dy,dz)
 def point(u,v):return (v,u,x) if top else (x,u,v)
 face([point(a+dz*t,b-dy*t) for a,b,t in [(y,z,-f),(Y,Z,-f),(Y,Z,f),(y,z,f)]],m)
symbols=[[[(-.95,-.8),(0,1),(.95,-.8),(-.95,-.8)]],[[(-1,0),(0,1),(1,0),(0,-1),(-1,0)]],[[(-.83,-.83),(.83,.83)],[(.83,-.83),(-.83,.83)]]]
def icon(x,y,z,index,r,m,top=False):
 for path in symbols[index]:
  for (a,b),(c,d) in zip(path,path[1:]):
   line(x,y+a*r,z+b*r,y+c*r,z+d*r,.19*r,m,top)
glyph={
 'А':'0e11111f111111','Б':'1f10101e11111e','В':'1e11111e11111e','Г':'1f101010101010',
 'Е':'1f10101e10101f','З':'1e01010e01011e','И':'11111315191111','К':'11121418141211',
 'Л':'0f090909090911','Н':'1111111f111111','О':'0e11111111110e','Р':'1e11111e101010',
 'Т':'1f040404040404','У':'1111110f01010e','С':'0f10101010100f','П':'1f111111111111',
 'М':'111b1515111111',' ':'00000000000000','0':'0e11131519110e','4':'02060a121f0202'}
def text(x,y,z,word,s,m,top=False):
 for j,c in enumerate(word):
  for row,mask in enumerate(bytes.fromhex(glyph[c])):
   for col in range(5):
    if mask&(16>>col):
     u=y+((j-len(word)/2)*6+col+1)*s;v=z+(3-row)*s
     if top:face([(v+s*a,u+s*b,x) for a,b in [(-.47,-.47),(.47,-.47),(.47,.47),(-.47,.47)]],m)
     else:face([(x,u+s*a,v+s*b) for a,b in [(-.47,.47),(.47,.47),(.47,-.47),(-.47,-.47)]],m)
black=0x100f10;rubber=(0x262428,44);iron=(0x837665,10);gold=(0xca954a,10);paper=0xdeca9a
palette=[0xe28644,0x71b9ae,0xcd4642,0xc0ad74]
def cabinet(k):
 accent=palette[k];bright=(accent,8);paint=(accent,44);body=([0x643423,0x264544,0x55242b,0x434037][k],44)
 name=['ОРБИТА','КВАНТ','ВЕКТОР','ПУСК'][k]
 # Continuous shaped cabinet walls with a projecting control deck, black
 # T-moulding and coloured edge inserts. Rear panel is inset from the wall.
 profile=[(5,-35),(83,-35),(95,-48),(103,-48),(108,-31),(117,-28),(168,-28),(174,-41),(196,-41),(202,-34),(202.1,43.8)]
 for sign in (-1,1):
  y=sign*38
  for (z,a),(Z,b) in zip(profile,profile[1:]):
   for yy,order in [(y+1.5*sign,sign),(y-1.5*sign,-sign)]:
    face([(a,yy,z),(b,yy,Z),(44,yy,Z),(44,yy,z)][::order],body)
   if sign>0:face([(a,36.5,z),(a,39.5,z),(b,39.5,Z),(b,36.5,Z)][::-1],rubber)
   if sign<0:face([(a,-39.5,z),(a,-36.5,z),(b,-36.5,Z),(b,-39.5,Z)][::-1],rubber)
   if Z<202.1:
    face([(a+1,sign*39.54,z),(b+1,sign*39.54,Z),(b+2,sign*39.54,Z),(a+2,sign*39.54,z)][::sign],paint)
  for j in range(4):
   xx=6*j-21;yy=39.56*sign
   face([(xx,yy,18),(xx+31,yy,149),(xx+35,yy,149),(xx+4,yy,18)][::sign],gold if j==0 else paint)
  for z in [12,78,99,180,196]:
   cap(-28,sign*33,z,.7,.5,iron,True)
 box(42,0,102,4,74,198,rubber)
 box(4,0,4,75,77,8,black)
 box(4,0,48,76,73,86,body)
 box(-34.5,0,48,1.3,70,76,rubber)
 for z in (16,78,81):box(-35.25,0,z,.3,69,1.2,paint)
 box(-36,0,49,2,34,41,iron)
 box(-37.1,0,49,1,32,39,black)
 for y in (-10,10):
  box(-38,y,58,2,8,14,iron)
  box(-39.25,y,59,.8,6,6,(0xa02f1d,8))
  box(-39.73,y,59,.2,.91,4,black)
  box(-38,y,38,2,8,7,rubber);box(-39.2,y,38,.5,6,4,black)
 cap(-37.7,0,48,1.55,1.1,gold,True)
 for j in range(7):
  for s in (-1,1):box(-35.31,25*s,39+j*2,.24,10,.88,black)
 box(-3,0,96,89,73,14,rubber)
 box(-48,0,98,1.5,73,8,body)
 box(-48.9,0,100,.32,71,1.1,paint)
 box(-32,0,103.3,30,72,.72,body)
 for y in [-32,32]:
  for x in [-44,-25]:cap(x,y,103.7,.58,.21,iron)
 cap(-36,-16,103.7,5.3,.83,black)
 for j in range(3):cap(-36,-16,104.51+j*.54,3.8-.65*j,.64,rubber)
 cap(-36,-16,106,1.08,7,iron)
 roundel(-36,-16,113,[(3.55*sin(t*pi/16),max(.025,3.55*cos(t*pi/16))) for t in range(-8,9)],(0xa41f16,64))
 for j in range(3):
  x=-38+2*j;y=8+7.5*j
  cap(x,y,103.7,3.23,1.26,black);cap(x,y,104.9,2.52,1.32,accent if j!=1 else paper)
 box(8,0,138,63,73,69,rubber)
 box(-23.6,0,143,.77,55,43,(0x101c1b,64))
 for y in (-31.8,31.8):box(-25.5,y,143,4,9.3,57,black)
 for z in [113,168]:box(-25.5,0,z,4,73,7,black)
 box(-25.5,0,107,4,73,6,rubber)
 for j in range(17):box(-27.6,0,107+(j-8)*.29,.21,28,.12,black)
 for z in [118,168]:box(-27.64,0,z,.36,72,.62,paint)
 box(1,0,186,82,73,30,rubber)
 box(-40.4,0,185,1,71,19,body)
 for z in [176,194]:box(-41,0,z,.39,71,.52,gold)
 text(-41.12,8,185,name,1.34,(0xf8d189,8))
 if k<3:icon(-41.18,-25,185,k,6.1,bright)
 else:text(-41.18,-25,185,'04',1.05,bright)
 for x in (-30,-24,-18,-12,-6,0,6,12,18,24,30):box(x,0,201.5,3.4,72,.88,black)
 if k<3:icon(-24.08,0,143,k,9.5,(accent,67+k))
 else:text(-24.08,0,143,'ПУСК',1.14,(accent,65))
 flush()
for k,y in enumerate([75,200,325]):
 frame(640,y);cabinet(k);out.append(wall(638,y,101,47,40,101))
frame(-152,307,turn=True);cabinet(3);out.append(wall(-152,305,101,40,47,101))
frame()
text(279.92,148,262,'ИГРОВОЙ ЗАЛ'.replace('Й','И'),1.98,(0xffd18f,8))
line(279.91,158,271,160,270,.55,(0xffd18f,8))
line(279.91,160,270,162,271,.55,(0xffd18f,8))
# Hand carved grooves with an irregular exposed wood edge
for j,index in enumerate([1,2,0]):
 for path in symbols[index]:
  for (a,b),(c,d) in zip(path,path[1:]):
   y=-88+(j-1)*11
   u=y+4*a;v=-22+4*b;w=y+4*c;t=-22+4*d
   for height,offset,width,m in [(96.07,0,.78,0xe7b87b),(96.10,.08,.56,0x21100c),(96.12,.13,.19,black)]:
    line(height,u+offset,v,w+offset,t,width,m,True)
   line(96.08,u+.4,v+.4,w+R.uniform(-1,1),t+R.uniform(-1,1),.115,paper,True)
flush()
def cartridge(x,y,z,accent,hero=False):
 box(x,y,z+1.3,13.3,19,2.6,rubber if not hero else (0xa53921,44))
 box(x,y,z+1.06,13.5,19.1,.22,black)
 box(x-6.64,y,z+1.34,.4,14,.86,black)
 for i in range(24):box(x-6.86,y+(i-11.5)*.51,z+1.29,.08,.28,.59,gold)
 box(x+.4,y,z+2.67,9.3,13,.18,black)
 box(x+.4,y,z+2.79,8.64,12.42,.09,accent)
 for side in (-1,1):
  for j in range(8):box(x+2+j*.51,y+side*8,z+2.68,.22,2.5,.18,black)
  cap(x-4.9,y+8*side,z+2.61,.39,.11,iron,N=8)
 if hero:
  text(z+2.88,y,x+.83,'ПУСК',.44,black,True)
  for j in range(3):box(x-2+j*.45,y,z+2.89,.23,11,.05,palette[j])
 else:icon(z+2.88,y,x+.44,R.randrange(3),3,black,True)
def cd(x,y,z):
 roundel(x,y,z,[(0,6),(.2,6),(.2,.8),(0,.8),(0,6)],(0xced4bd,10),N=40)
 roundel(x,y,z,[(.22,5.7),(.22,2.23)],R.choice(palette),N=40)
 for r in [2.4,2.58,5.39]:roundel(x,y,z,[(.24,r),(.24,r-.08)],paper,N=40)
frame(group=4);cartridge(-6,-57,96.04,paper,True);flush()
frame()
for i in range(3):cartridge(0,-201,96.05+i*2.9,palette[i])
for x,y in [(-18,-192),(-21,-173),(23,-59),(-11,-321)]:cd(x,y,96.05)
cartridge(16,-324,96.05,palette[1])
cartridge(224,341,88.25,palette[0]);cd(245,344,88.25)
flush()
# Each bay has its own stock, with selected covers turned towards the aisle.
def display(y,z,angle,title,tone):
 global rot
 frame(231,y,z,group=1)
 a=angle*pi/180
 rot=np.array([[cos(a),sin(a),0],[-sin(a),cos(a),0],[0,0,1]])
 box(0,0,8.8,2,17,17.6,black)
 box(-1.06,0,8.8,.18,16.4,17.1,tone)
 box(-1.2,0,15,.15,16.3,3.4,rubber)
 text(-1.32,0,15,title,.34,paper)
 # Pressed label, reflective perimeter, printed logo and centre hole
 cap(-1.18,0,7,6,.18,(0xb9bec2,70),True,36)
 cap(-1.4,0,7,5.43,.13,0x24232a,True,36)
 cap(-1.56,0,7,5.1,.1,tone,True,36)
 icon(-1.72,0,7,['ОРБИТА','КВАНТ','ВЕКТОР'].index(title),3.9,paper)
 cap(-1.75,0,7,1.34,.2,iron,True)
 cap(-2,0,7,.74,.1,black,True)
 flush()
def case(x,y,z,angle,lean,tone):
 global rot
 a=angle*pi/180;b=lean*pi/180
 frame(x,y,z+abs(sin(b))*.72,group=1)
 rot=np.array([[cos(a),-sin(a),0],[sin(a),cos(a),0],[0,0,1]])@np.array([[1,0,0],[0,cos(b),-sin(b)],[0,sin(b),cos(b)]])
 box(7,0,6.6,14,1.38,13.2,black)
 box(-.04,0,6.6,.16,1.29,12.48,tone)
 for h in [1.2,2,10.8]:box(-.15,0,h,.12,1.22,.36,paper)
 for j in range(6):box(-.15,0,3.7+j*.85,.12,R.uniform(.36,.99),.44,black)
 flush()
for row,z in enumerate([13.86,59.86,105.86,151.86,197.86]):
 for col,y in enumerate(range(-276,-123,38)):
  k=['SCPSS','PSCCP','CPSPS','SSCPS','PCSSP'][row][col]
  if k=='P':
   idx=(row*2+col)%3
   display(y+R.uniform(-4,4),z,R.uniform(-19,19),['ОРБИТА','КВАНТ','ВЕКТОР'][idx],palette[idx])
  elif k=='C':
   for layer in range(R.randrange(2,7)):
    frame(235+R.uniform(-1,1),y+R.uniform(-1,1),z+layer*2.92,group=1)
    a=R.uniform(-.15,.15)
    rot=np.array([[cos(a),-sin(a),0],[sin(a),cos(a),0],[0,0,1]])
    cartridge(0,0,0,R.choice(palette));flush()
   frame(group=1);cd(252,y+R.uniform(-6,6),z);flush()
  else:
   count=R.randrange(7,17);tilt=R.choice([0,0,9,14])
   for j in range(count):
    lean=tilt if j<4 else 0
    case(R.uniform(224,231),y-11+j*1.52-13.2*sin(lean*pi/180),z,0,-lean,R.choice(palette+[0x32393c,paper]))
   if count<12:
    edge=y-11+count*1.52+13.2*sin(13*pi/180)
    case(227,edge,z,0,13,R.choice(palette))
    case(227,edge+1.53,z,0,13,black)
dst.write_bytes(b''.join(out)+ints(0))
print('Arcade',dst,dst.stat().st_size)


