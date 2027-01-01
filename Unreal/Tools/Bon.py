from pathlib import Path
import numpy as np,struct,json,sys,io
root=Path(__file__).resolve().parents[1]
scene=Path(sys.argv[2]) if len(sys.argv)>2 else root/'Content/Salon/Salon.bin'
f=io.BytesIO(scene.read_bytes())
def num():return struct.unpack('<i',f.read(4))[0]
out=[f.read(76)]
bounds={}
while True:
 start=f.tell();k=num()
 if not k:break
 g=num()
 if k==1:f.read(24)
 elif k==2:f.read(24);f.read(num())
 else:
  assert k==3
  p=np.frombuffer(f.read(num()*32),'<f').reshape(-1,8)
  for j in range(num()):
   f.read(8);f.read(num());f.read(num()*4)
  if g in [3,11,14,15,16,17,18,24,25,26]:
   bounds.setdefault(g,[]).append(p[:,:3]);continue
 out.append(f.getvalue()[start:f.tell()])
for g,v in bounds.items():
 p=np.concatenate(v);print(g,p.min(0),p.max(0))
assert f.tell()==len(f.getvalue()) and {3,11,14,15,16,17,18}<=bounds.keys()
f=open(sys.argv[1],'rb')
f.seek(12);n=num();f.read(4);doc=json.loads(f.read(n));f.read(8);raw=f.read()
def read(i):
 a=doc['accessors'][i];v=doc['bufferViews'][a['bufferView']]
 return np.frombuffer(raw,{5126:'<f',5123:'<H',5125:'<I'}[a['componentType']],count=a['count']*dict(VEC2=2,VEC3=3,SCALAR=1)[a['type']],offset=v.get('byteOffset',0)+a.get('byteOffset',0))
def ints(*a):return struct.pack('<'+'i'*len(a),*a)
def axes(x):return x[:,[2,0,1]]*[-1,1,1]
for node in doc['nodes']:
 name=node['name']
 g=14 if name=='Head' else 11 if name in ('Jacket','Dress') else (17 if name.startswith(('Foot','Shin','Thigh')) else 15)+(name[-1]=='L')
 g={'Jaw':24,'LidR':25,'LidL':26}.get(name,g)
 for p in doc['meshes'][node['mesh']]['primitives']:
  a=p['attributes'];pos=axes(read(a['POSITION']).reshape(-1,3)+node['translation'])*100
  norm=axes(read(a['NORMAL']).reshape(-1,3));uv=read(a['TEXCOORD_0']).reshape(-1,2)
  idx=read(p['indices']).reshape(-1,3)[:,::-1].astype('<i')
  m=doc['materials'][p['material']];kind=m['name']
  rgb={'Glass':0x130f0e,'Thread':0x170f0e,'Void':0x060506,'Patina':0x644328,'Jade':0x598678}.get(kind,0xffffff)
  tex=('Bon'+kind+'_Diffuse').encode() if rgb==0xffffff else b''
  finish={'Steel':63,'Gunmetal':63,'Glass':64,'Jade':65,'Enamel':66}.get(kind,62)
  angle=np.deg2rad(-26)
  c,s=np.cos(angle),np.sin(angle)
  rot=np.array([[c,s,0],[-s,c,0],[0,0,1]])
  for group,points in [(g,pos),(3,pos@rot+[211,-195,0])]:
   if group==3:norm=norm@rot
   out.extend([ints(3,group,len(pos)),np.column_stack((points,norm,uv)).astype('<f').tobytes(),ints(1,rgb,finish,len(tex)),tex,ints(idx.size),idx.tobytes()])
scene.write_bytes(b''.join(out)+ints(0))


