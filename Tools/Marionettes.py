# Blender 4.5 / metres / +Z up. Run from repository root with --background --factory-startup --python Tools/Marionettes.py.
import bpy, math, random
from contextlib import contextmanager
from math import sin,cos,pi,tau
from mathutils import Vector
from pathlib import Path
out=Path('Assets/Game/Darkroom/Resources/Night').resolve()
random.seed(1947)
bpy.ops.wm.read_factory_settings(use_empty=True)
bone='d7c8a9'; aged='987554'; iron='393836'; black='100e10'; brass='ac7938'; steel='878078'
teal='285153'; red='732627'; silk='c2a883'; eye='dfffca'
def part(name):
 global key,vs,fs,ms
 key=name;vs=[];fs=[];ms=[]
@contextmanager
def moving(name):
 global key,vs,fs,ms
 outer=(key,vs,fs,ms)
 part(name)
 yield
 finish()
 key,vs,fs,ms=outer
def finish():
 mesh=bpy.data.meshes.new(key);mesh.from_pydata(vs,[],fs)
 obj=bpy.data.objects.new(key,mesh);bpy.context.collection.objects.link(obj)
 colors=list(dict.fromkeys(ms))
 for c in colors:
  mat=bpy.data.materials.get('paint_'+c) or bpy.data.materials.new('paint_'+c)
  mat.diffuse_color=tuple((int(c[i:i+2],16)/255)**2.2 for i in (0,2,4))+(1,)
  mesh.materials.append(mat)
 for p,col in zip(mesh.polygons,ms):
  p.material_index=colors.index(col);p.use_smooth=True
 mesh.update()
def export(name):
 bpy.ops.export_scene.fbx(filepath=str(out/(name+'.fbx')),object_types={'MESH'},bake_space_transform=True,apply_scale_options='FBX_SCALE_ALL',add_leaf_bones=False,bake_anim=False,path_mode='STRIP')
 print('Exported',name,sum(len(o.data.polygons) for o in bpy.context.scene.objects))
 bpy.ops.wm.read_factory_settings(use_empty=True)
def surface(rings,col,reverse=False):
 start=len(vs);n=len(rings[0])
 for i,ring in enumerate(rings):
  vs.extend(ring)
  if i:
   for j in range(n):
    a=start+(i-1)*n+j;b=start+(i-1)*n+(j+1)%n
    f=(a,b,b+n,a+n)
    fs.append(f[::-1] if reverse else f);ms.append(col)
def circle(n):return [tau*j/n for j in range(n)]
def lathe(x,y,z,profile,col,n=32,fold=0):
 surface([[(x+r*cos(a)*(1+fold*cos(21*a)),y+d*sin(a)*(1+fold*cos(21*a)),z+h) for a in circle(n)] for h,r,d in profile],col)
def ball(center,r,col,n=16):
 x,y,z=center;rx,ry,rz=r
 lathe(x,y,z,[(rz*sin(a),rx*cos(a),ry*cos(a)) for a in [pi*(i/(n//2)-.5) for i in range(n//2+1)]],col,n)
def hose(points,r,col,n=8):
 pts=list(map(Vector,points));rings=[];side=Vector((0,0,1))
 for i,p in enumerate(pts):
  f=(pts[min(i+1,len(pts)-1)]-pts[max(i-1,0)]).normalized()
  if abs(side.dot(f))>.98:side=f.orthogonal()
  side=(side-side.dot(f)*f).normalized();up=f.cross(side)
  radius=r[i] if isinstance(r,list) else r
  rings.append([p+radius*(side*cos(a)+up*sin(a)) for a in circle(n)])
 surface(rings,col)
def bar(a,b,r,c,n=10):
 a,b=Vector(a),Vector(b)
 hose([a,a.lerp(b,.04),a.lerp(b,.96),b],[0,r,r,0],c,n)
def hoop(x,y,z,w,h,thick,c,n=32,tilt=0):
 hose([(x+w*cos(a),y+tilt*cos(a),z+h*sin(a)) for a in [tau*i/n for i in range(n+1)]],thick,c)
def wire(a,b,sag,r,c):
 hose([Vector(a).lerp(Vector(b),i/14)+Vector((0,-.045*sin(pi*i/14),-sag*sin(pi*i/14))) for i in range(15)],r,c,6)
def ruff(z,r,c):
 surface([[(rr*cos(a),rr*sin(a),z+dz+.033*sin(23*a)*rr/r) for a in circle(184)] for rr,dz in [(.071,-.06),(r,-.025),(r+.008,-.021),(r,.003),(.087,.054),(.071,.04)]],c)
def optics(x,y,z,r,porcelain=False):
 ball((x,y+.018,z),(r*1.25,r*.65,r*1.16),black,32)
 for i,c in enumerate([aged if porcelain else brass,black,iron,brass]):
  hoop(x,y-.009*i,z,r*(1.17-.092*i),r*(1.09-.08*i),.011 if i==0 else .006,c)
 with moving('OpticL' if x<0 else 'OpticR'):
  ball((x,y-.025,z),(.78*r,.72*r,.78*r),silk if porcelain else '151416',32)
  ball((x,y-.025-.68*r,z),(.395*r,.102*r,.41*r),black,24)
  ball((x,y-.026-.78*r,z),(.112*r,.043*r,.112*r),eye,16)
  ball((x-.018,y-.022-.74*r,z+.021),(.006,.005,.006),'ffecbf',10)
  hoop(x,y-.025-.773*r,z,.401*r,.407*r,.0018,aged if porcelain else iron)
  for a in circle(24):
   bar((x+.305*r*cos(a),y-.025-.763*r,z+.31*r*sin(a)),(x+.391*r*cos(a),y-.025-.761*r,z+.402*r*sin(a)),.0009,brass if a>3 else iron,5)
 for a in circle(9):
  ball((x+1.16*r*cos(a),y-.012,z+1.09*r*sin(a)),(.0038,.004,.0038),steel,8)
def clockwork(x,y,z,r):
 bar((x,y+.02,z),(x,y-.01,z),r,iron,24)
 hoop(x,y-.013,z,r*.72,r*.72,r*.1,brass)
 for a in circle(14):
  bar((x+.86*r*cos(a),y,z+.86*r*sin(a)),(x+1.12*r*cos(a),y,z+1.12*r*sin(a)),.105*r,brass,6)
 ball((x,y-.015,z),(.25*r,.24*r,.25*r),steel)
def beak(lower):
 s=-1 if lower else 1
 rings=[]
 for i in range(25):
  t=i/24;w=.091*(1-t)**.65+.001
  rings.append([(w*cos(a),-.195-t*.333,1.906-.128*t-.066*t*t+s*(.008+w*(.61 if lower else .96)*max(-.09,sin(a)))) for a in circle(32)])
 surface(rings,aged if lower else 'b17d43',lower)
 for s in [-1,1]:
  hose([(s*(.091*(1-t)**.65+.001),-.195-t*.333,1.906-.128*t-.066*t*t+(-.006 if lower else .006)) for t in [i/24 for i in range(25)]],.004,iron)
  for j in range(8):
   t=.071*j
   bar((s*(.082-.06*t),-.20-t*.333,1.907-.152*t),(s*(.076-.06*t),-.20-t*.333,1.907-.152*t+(.018 if lower else -.018)),.005,bone,6)
part("Coat")
lathe(0,0,0,[(.67,.226,.173),(.69,.26,.187),(.77,.255,.172),(1,.19,.139),(1.2,.214,.16),(1.4,.288,.188),(1.49,.304,.17),(1.56,.205,.117),(1.582,.077,.064)],teal,96,.026)
for s in [-1,1]:
 hose([(s*.195,-.083,1.54),(s*.14,-.147,1.48),(s*.19,-.144,1.419),(s*.09,-.167,1.308),(0,-.166,1.17)],.032,brass)
 hose([(s*.005,-.169,1.24),(s*.012,-.149,1),(s*.062,-.17,.82),(s*.136,-.15,.68)],.009,aged)
 for j in range(5):ball((s*.062,-.161,1.28-j*.077),(.019,.016,.02),brass)
 with moving("LegL" if s<0 else "LegR"):
  x=s*.133
  for a,b,r,c in [(0.063,.44,.047,iron),(.4,.96,.066,steel),(.198,.417,.027,brass)]:bar((x,.035,a),(x,0,b),r,c)
  for j in range(8):bar((x,0,.4+j*.023),(x,0,.413+j*.023),.083,iron)
  clockwork(x,-.045,.435,.075)
  ball((x,-.06,.079),(.105,.198,.077),iron,24)
  for j in range(3):bar((x+j*.054-.054,-.15,.062),(x+j*.076-.076,-.319,.042),.028,brass)
 with moving("ArmL" if s<0 else "ArmR"):
  a=(s*.299,0,1.437);b=(s*.399,.005,1.062);c=(s*.357,-.163,.741)
  ball(a,(.126,.133,.119),brass,24)
  hose([a,(s*.346,0,1.343),(s*.401,0,1.139),b],[.113,.137,.099,.063],teal,32)
  clockwork(b[0],-.055,b[2],.067)
 with moving("WristL" if s<0 else "WristR"):
  for j in [-1,1]:bar((b[0]+j*.035,0,b[2]),(c[0]+j*.034,c[1],c[2]),.019,steel)
  wire(a,c,.16,.012,black)
  ball(c,(.072,.053,.106),iron)
  for j in range(4):
   tip=(c[0]+(j-1.5)*.043,-.208,.526+.012*abs(j-2))
   mid=(tip[0],-.184,.618)
   bar((c[0]+(j-1.5)*.032,-.17,.7),mid,.015,aged)
   ball(mid,(.018,.018,.018),steel,10);bar(mid,tip,.012,brass)
   bar(tip,(tip[0]-s*.016,-.257,.52),.009,steel)
 for j in range(5):wire((s*(.056+j*.011),-.076,1.79),(s*.165,-.094,1.5),.09+j*.027,.006,red if j==2 else iron)
for i in range(11):bar((0,0,1.55+i*.024),(0,0,1.573+i*.024),.078+.011*(i%2),brass if i%2 else iron)
ruff(1.539,.262,silk)
finish()
part("Skull")
ball((0,-.037,1.987),(.224,.208,.252),bone,48)
for s in [-1,1]:
 optics(.12*s,-.22,1.987,.088)
 clockwork(.198*s,-.083,1.856,.05)
 for i in range(4):
  hose([(s*(.18+i*.006),-.167,1.951),(s*(.161+i*.015),-.15,1.834),(s*(.133+i*.02),-.191,1.735-i*.026)],[.016,.021,.001],bone,9)
 for i in range(3):
  hose([(s*(.027+i*.028),-.154,2.188),(s*(.068+i*.015),-.18,2.155),(s*(.051+i*.035),-.195,2.131),(s*(.086+i*.026),-.212,2.076)],.0025,iron,4)
 for j in range(7):
  ball((s*(.044+j*.018),-.213+.003*j,2.122-.005*j),(.006,.006,.006),brass,8)
# Small riveted repair and branching fractures following the porcelain dome.
for u,v in [(-.38,.2),(.18,.75),(.88,.16)]:
 line=[]
 for j in range(24):
  a=u+.015*j+random.uniform(-.041,.041);b=v+.026*j
  line.append((.2246*sin(a)*cos(b),-.037-.2086*cos(a)*cos(b),1.987+.2526*sin(b)))
 hose(line,.00125,iron,5)
 for j in [5,13,16]:
  x,y,z=line[j]
  hose([(x,y,z),(x-.012,y-.001,z+.004),(x-.014,y,z+.016)],.00093,iron,4)
beak(False)
finish()
part('Mandible');beak(True);finish()
export('Archivist')

part('Bust')
lathe(0,0,0,[(-.54,.18,.124),(-.444,.235,.127),(-.401,.291,.132),(-.344,.192,.139),(-.23,.092,.084),(-.12,.073,.064)],red,88,.045)
for j in range(3):ruff(-.356+j*.043,.32-.037*j,aged if j==0 else silk)
for i in range(8):bar((0,0,-.243+i*.02),(0,0,-.224+i*.02),.073,brass if i%2 else iron)
finish()
part("Skull")
lathe(0,0,0,[(-.18,.06,.085),(-.15,.121,.136),(-.067,.168,.175),(.008,.188,.18),(.084,.17,.176),(.18,.161,.148),(.222,.074,.07),(.23,0,0)],bone,56)
ball((0,-.042,-.13),(.136,.161,.124),black,26)
for s in [-1,1]:
 optics(.087*s,-.171,.015,.063,True)
 ball((s*.128,-.136,-.063),(.047,.031,.047),red,22)
 ball((s*.171,0,-.021),(.042,.072,.097),aged,20)
 with moving("RingL" if s<0 else "RingR"):
  hoop(s*.2,-.045,-.145,.048,.077,.009,brass)
 for i in range(6):
  ball((s*(.164+i*.006),-.048+.025*i,.064+i*.021),(.044,.075,.107),black,16)
  hoop(s*.17,-.088+.013*i,.103,.069,.089,.009,iron)
 for i in range(8):
  a=i/7
  ball((s*(.02+a*.135),-.201+.032*a,.106+.027*sin(a*pi)),(.016,.01,.008),iron,10)
 for i in range(4):wire((s*(.123+.008*i),-.125,-.099),(s*.108,0,-.236),.05+.042*i,.004,iron)
 for i in range(3):hose([(s*(.078+i*.016),-.21,.001),(s*(.072+i*.019),-.198,-.056),(s*(.057+i*.029),-.183,-.108)],.004,iron)
ball((0,-.183,-.031),(.027,.047,.061),bone,24)
ball((0,-.22,-.059),(.031,.029,.024),aged,16)
for j in range(6):
 hoop(0,0,.136+.029*j,.168-.003*j,.155-.002*j,.04,red if j!=2 else brass,56,.036)
ball((0,.024,.258),(.163,.157,.082),red,30)
clockwork(0,-.198,.209,.049)
for i in range(11):
 t=(i-5)/5
 ball((.084*t,-.206+.037*t*t,-.106+.022*t*t),(.018,.014,.014),red)
 ball((.082*t,-.195+.037*t*t,-.122+.022*t*t),(.0088,.014,.021),silk,10)
finish()
part('Mandible')
ball((0,-.127,-.185),(.103,.091,.063),bone,32)
for i in range(11):
 t=(i-5)/5
 ball((.084*t,-.209+.032*t*t,-.172+.052*t*t),(.018,.012,.014),red)
 ball((.082*t,-.196+.032*t*t,-.155+.045*t*t),(.008,.009,.017),bone,12)
for s in [-1,1]:
 bar((s*.081,-.156,-.181),(s*.156,-.049,-.067),.02,brass)
 clockwork(s*.145,-.097,-.083,.035)
finish()
export('Oracle')
