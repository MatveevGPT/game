# Blender 4.5: run from repository root after Darkroom / Export lighting geometry.
from mathutils.bvhtree import BVHTree
from math import sin,cos,pi
import struct
from pathlib import Path
src=open("Builds/Room.bin","rb")
v=[];t=[]
while b:=src.read(8):
 n,m=struct.unpack('<ii',b);base=len(v)
 v.extend(struct.iter_unpack('<fff',src.read(n*12)))
 t.extend((x+base,y+base,z+base) for x,y,z in struct.iter_unpack('<iii',src.read(m*4)))
tree=BVHTree.FromPolygons(v,t,all_triangles=True)
lights=[(-1.94,2.40,.45),(-2.51,1.52,-.12),(3.24,1.83,2.59),(1.55,2.40,1.06),(-1.85,2.44,2.08),(2.3,2.38,5.63),(1.54,2.23,-2.54),(-2.73,1.74,-2.62)]
lights.extend([(-2.83,2.13,4.66),(-1.78,2.31,7.91)])
w,h=1024,512
dirs=[(sin(lon)*cos(lat),sin(lat),cos(lon)*cos(lat)) for y in range(h) for lat in [((y+.5)/h-.5)*pi] for x in range(w) for lon in [((x+.5)/w-.5)*2*pi]]
data=bytearray()
for pt in lights:
 d=[tree.ray_cast(pt,r,16)[3] or 16.0 for r in dirs]
 print('LIGHT',pt,round(min(d),2),round(sum(d)/len(d),2))
 data.extend(struct.pack('<%de'%len(d),*d))
Path("Assets/Game/Darkroom/Resources/Night/Lighting.bytes").write_bytes(data)

# The open fraction of a short sphere of rays, in Unity world axes. Use a
# continuous volume so contacts also work on bevels and imported mechanisms.
# 62.5 mm voxels, 16 directions. Exclude the moving shelf in-game once it opens.
width,height,depth=128,50,192
volume=bytearray()
directions=[]
for i in range(16):
 y=(i+.5)/8-1
 a=2.39996323*i
 r=(1-y*y)**.5
 directions.append((r*cos(a),y,r*sin(a)))
cast=tree.ray_cast
for z in range(depth):
 for y in range(height):
  for x in range(width):
   pos=((x+.5)/16-4,(y+.5)/16,(z+.5)/16-3)
   occlusion=0.0
   for direction in directions:
    hit=cast(pos,direction,.58)[3]
    if hit is not None:
     occlusion+=(1-hit/.58)**2
   volume.append(round(255*occlusion/16))
 if z%32==0:print("Occlusion slice",z,flush=True)
Path("Assets/Game/Darkroom/Resources/Night/Contact.bytes").write_bytes(volume)

# Gather a diffuse bounce in a half-resolution probe grid. Shadow depth and
# coordinate convention are shared with Emulsion. RGB stores bounced energy,
# while the probe position (offset along the normal in the shader) selects a side.
import numpy as np
records=list(struct.iter_unpack('<i3f',Path("Builds/Reflectance.bin").read_bytes()))
albedo=np.repeat(np.asarray([r[1:] for r in records],np.float32),[r[0] for r in records],axis=0)
assert len(albedo)==len(t)
atlas=np.frombuffer(data,dtype='<f2').astype(np.float32).reshape((len(lights),h,w))
emission=[(2.45,2.21,1.72,3.8),(4.1,2.67,1.33,9.5),(.74,.67,.47,4.2),
          (.18,.21,.23,3.6),(.27,.26,.195,4.4),(4.73,.34,.127,2.05),
          (.35,.65,.95,1.1),(.26,.53,.76,1.3),
          (3.2,3.14,2.58,4.8),(2.76,2.32,1.58,4.2)]
nx,ny,nz=64,25,96
bounce=np.zeros((nz,ny,nx,3),dtype=np.float32)
samples=32
rays=[]
for k in range(samples):
 y=(k+.5)*2/samples-1
 a=2.39996323*k
 rays.append((cos(a)*(1-y*y)**.5,y,sin(a)*(1-y*y)**.5))
for z in range(nz):
 hits=[]
 for j in range(ny*nx):
  origin=((j%nx+.5)/8-4,(j//nx+.5)/8,(z+.5)/8-3)
  for direction in rays:
   q,n,i,d=tree.ray_cast(origin,direction,6)
   if q is not None and n.dot(direction)<0:
    hits.append((j,i,*q,*n,d))
 chunk=np.asarray(hits,np.float32)
 pos=chunk[:,2:5]
 norm=chunk[:,5:8]
 flux=np.zeros_like(pos)
 for lid,light in enumerate(lights):
  delta=pos-np.array(light,np.float32)
  r=np.maximum(.001,np.linalg.norm(delta,axis=1))
  diff=np.clip(-np.sum(delta*norm,axis=1)/r,0,1)
  tx=((np.arctan2(delta[:,0],delta[:,2])/(2*pi)+.5)*w).astype(int)%w
  ty=np.clip(((np.arcsin(np.clip(delta[:,1]/r,-1,1))/pi+.5)*h).astype(int),0,h-1)
  visible=(atlas[lid,ty,tx]+.016+.006*r>=r)
  intensity=visible*diff/(1+r*r*emission[lid][3])
  flux+=intensity[:,None]*np.array(emission[lid][:3],np.float32)
 contribution=flux*albedo[chunk[:,1].astype(int)]/(1+.08*chunk[:,8,None]**2)
 for c in range(3):
  bounce[z,:,:,c]=np.bincount(chunk[:,0].astype(int),weights=contribution[:,c],minlength=nx*ny).reshape(ny,nx)/samples
 if z%16==0:print("Bounce slice",z,flush=True)
for axis in [0,1,2]:
 pad=[(0,0)]*4;pad[axis]=(1,1)
 kernel=np.pad(bounce,pad,mode='edge')
 bounce=.5*bounce+.25*np.take(kernel,range(bounce.shape[axis]),axis=axis)+.25*np.take(kernel,range(2,bounce.shape[axis]+2),axis=axis)
print("Indirect light percentiles",np.percentile(bounce,[10,50,90,99]))
packed=np.zeros((nz,ny,nx,4),dtype=np.uint8)
packed[...,:3]=np.clip(bounce*1020+.5,0,255).astype(np.uint8)
packed[...,3]=255
Path("Assets/Game/Darkroom/Resources/Night/Bounce.bytes").write_bytes(packed.tobytes())
