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
lights=[(-1,2.32,.12),(-2.51,1.52,-.12),(3.24,1.83,2.59),(3.24,1.83,-2.59),(-1.85,2.44,2.08),(2.3,2.38,5.63),(1.54,2.23,-2.54),(-2.73,1.74,-2.62)]
w,h=512,256
dirs=[(sin(lon)*cos(lat),sin(lat),cos(lon)*cos(lat)) for y in range(h) for lat in [((y+.5)/h-.5)*pi] for x in range(w) for lon in [((x+.5)/w-.5)*2*pi]]
data=bytearray()
for pt in lights:
 d=[tree.ray_cast(pt,r,16)[3] or 16.0 for r in dirs]
 print('LIGHT',pt,round(min(d),2),round(sum(d)/len(d),2))
 data.extend(struct.pack('<%de'%len(d),*d))
Path("Assets/Game/Darkroom/Resources/Night/Lighting.bytes").write_bytes(data)
