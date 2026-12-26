"""Photo studio furniture. Blender 4.5 in a fresh process, metres, front = -Y."""
import bpy
import sys
import random
from math import sin, cos, pi, tau, exp, copysign
from mathutils import Vector, Matrix
from pathlib import Path

if bpy.data.filepath or '--factory-startup' not in sys.argv:
    raise RuntimeError("Run as a new process with --factory-startup")
root=Path(__file__).resolve().parents[1]
out=root/'Builds'
out.mkdir(exist_ok=True)
bpy.ops.scene.new(type='EMPTY')
scene=bpy.context.scene
scene.name='Фотосалон | Мебель'
paint={'Oak':'77503a','Walnut':'4f2e21','Edge':'99704b','Gold':'bb9259','Shade':'281d19',
       'Enamel':'293b38','Hide':'583324','Trim':'895637','Velvet':'65726b','Brocade':'8f4535',
       'Braid':'b29662','Paper':'ddc9a1'}
rng=random.Random(23)
parts=[]
def finish(o,key,bevel=0):
    parts.append(o)
    name='shop_'+key
    m=bpy.data.materials.get(name) or bpy.data.materials.new(name)
    h=paint[key]
    m.diffuse_color=tuple((int(h[i:i+2],16)/255)**2.2 for i in [0,2,4])+(1,)
    o.data.materials.append(m)
    if bevel:
        b=o.modifiers.new('Roundover','BEVEL')
        b.width=bevel;b.segments=4;b.harden_normals=True
        o.modifiers.new('Weighted','WEIGHTED_NORMAL')
    return o

def box(p,d,c,b=.003):
    bpy.ops.mesh.primitive_cube_add(size=1,location=p)
    o=bpy.context.object
    o.data.transform(Matrix.Diagonal((*d,1)))
    return finish(o,c,b)

def solid(v,f,c):
    m=bpy.data.meshes.new(c)
    m.from_pydata(v,[],f)
    for face in m.polygons:face.use_smooth=True
    o=bpy.data.objects.new(c,m);scene.collection.objects.link(o)
    return finish(o,c)

def shell(rings,c,reverse=False):
    v=[];f=[];n=len(rings[0])
    for ring in rings:
        for i,p in enumerate(ring):
            a=len(v);v.append(p)
            if a>=n:
                b=a+1 if i+1<n else a-n+1
                face=(a-n,b-n,b,a)
                f.append(face[::-1] if reverse else face)
    return solid(v,f,c)

def tube(points,r,c,n=8):
    rings=[];pts=list(map(Vector,points));axis=Vector((0,0,1))
    for j,p in enumerate(pts):
        d=(pts[min(j+1,len(pts)-1)]-pts[max(0,j-1)]).normalized()
        if abs(d.dot(axis))>.96:axis=d.orthogonal()
        axis=(axis-d*d.dot(axis)).normalized()
        y=d.cross(axis)
        rings.append([p+r*(cos(i*tau/n)*axis+sin(i*tau/n)*y) for i in range(n)])
    return shell(rings,c)

def bead(p,r,c,depth=1,n=10):
    x,y,z=p
    return shell([[(x+r*cos(a)*cos(i*tau/n),y+r*depth*cos(a)*sin(i*tau/n),z+r*sin(a)) for i in range(n)]
                  for a in [pi*(j/6-.5) for j in range(7)]],c)

def lathe(x,y,profile,c,n=32):
    return shell([[(x+r*cos(j*tau/n),y+r*sin(j*tau/n),z) for j in range(n)] for z,r in profile],c)

def frame(x,y,z,w,h,b,c):
    for s in (-1,1):
        box((x+s*(w-b)/2,y,z),(b,b*.75,h-b*2),c,b*.22)
        box((x,y,z+s*(h-b)/2),(w,b*.75,b),c,b*.22)

def fluted(x,y,base,h):
    lathe(x,y,[(base+z*h,r) for z,r in [(0,.055),(.06,.055),(.07,.063),(.105,.063),(.11,.044),
          (.16,.037),(.83,.039),(.87,.053),(.94,.064),(1,.064)]],'Walnut')
    for j in range(9):
        a=pi*(1+j/8)
        tube([(x+.039*cos(a),y+.039*sin(a),base+k*h) for k in [.14,.835]],.0055,'Edge')
    for u in [.107,.87]:
        lathe(x,y,[(base+u*h-.009,.057),(base+u*h,.06),(base+u*h+.009,.055)],'Gold')

def counter():
    box((0,0,.435),(3.48,.802,.81),'Walnut',.021)
    for z,w,d,h,c,b in [(.053,3.55,.873,.1,'Shade',.016),(.119,3.58,.881,.05,'Oak',.014),
            (.154,3.52,.855,.028,'Edge',.009),(.781,3.53,.85,.042,'Edge',.009),
            (.82,3.565,.884,.05,'Walnut',.012),(.85,3.614,.913,.022,'Gold',.006),
            (.877,3.653,.944,.04,'Walnut',.013),(.927,3.70,.98,.066,'Oak',.019)]:
        box((0,0,z),(w,d,h),c,b)
    for x in [-1.135,0,1.135]:
        box((x,-.402,.463),(.953,.045,.528),'Oak',.019)
        for w,h,y,b,c in [(1.025,.587,-.419,.036,'Walnut'),(.958,.522,-.43,.017,'Edge'),
                         (.912,.47,-.426,.008,'Gold')]:
            frame(x,y,.463,w,h,b,c)
        if x:
            for i in range(5):
                cx=x+(i-2)*.171
                pts=[(cx-.079,-.437,.247),(cx-.079,-.437,.536)]
                pts.extend((cx-.079*cos(a),-.437,.536+.128*sin(a)) for a in [j*pi/18 for j in range(1,19)])
                tube(pts+[(cx+.079,-.437,.247)],.009,'Walnut')
                bead((cx,-.443,.542),.017,'Gold',.41)
        else:
            box((0,-.441,.489),(.779,.028,.181),'Enamel',.013)
            frame(0,-.46,.489,.774,.178,.009,'Gold')
            for k in [-.356,.356]:
                for z in [.434,.544]:bead((k,-.46,z),.007,'Gold')
    for x in [-1.692,-.564,.564,1.692]:
        fluted(x,-.433,.145,.635)
    for s in [-1,1]:
        box((s*1.737,0,.452),(.045,.709,.541),'Oak',.019)
        for i in [-1,1]:
            box((s*1.763,i*.347,.455),(.022,.031,.512),'Edge',.007)
            box((s*1.763,0,.455+i*.264),(.022,.718,.025),'Edge',.007)
        for j in range(11):
            box((s*1.764,(j-5)*.057,.455),(.016,.017,.444),'Walnut',.006)
    for j in range(64):
        box(((j-31.5)*.053,-.449,.815),(.032,.026,.037),'Oak',.005)
    for x in [-1.6,-.54,.54,1.6]:
        tube([(x,-.408,.139),(x,-.547,.139),(x,-.575,.163),(x,-.575,.21)],.017,'Gold',16)
        bead((x,-.575,.21),.029,'Gold')
    tube([(-1.68,-.575,.21),(1.68,-.575,.21)],.018,'Gold',20)
    for x in [-1.68,1.68]:bead((x,-.575,.21),.022,'Gold')
    export('Counter')

def archive():
    # Shelf boards keep the original box and book positions.
    for s in [-1,1]:
        box((1.014*s,.011,1.187),(.096,.532,2.351),'Walnut',.011)
        fluted(1.014*s,-.253,.101,2.156)
    for i in range(5):
        h=.11+.46*i
        box((0,0,h),(2.058,.508,.055),'Oak',.006)
        box((0,-.262,h),(1.942,.031,.048),'Walnut',.008)
        box((0,-.278,h+.007),(1.951,.005,.005),'Gold',.002)
    for z,w,d,h,c in [(.044,2.177,.56,.088,'Walnut'),(2.293,2.137,.559,.086,'Oak'),
                      (2.341,2.181,.571,.021,'Edge'),(2.37,2.22,.604,.044,'Walnut')]:
        box((0,0,z),(w,d,h),c,.008)
    for j in range(39):box(((j-19)*.052,-.293,2.303),(.032,.024,.044),'Walnut',.004)
    export('ArchiveCase')

def export(name):
    bpy.ops.object.select_all(action='DESELECT')
    for o in parts:o.select_set(True)
    bpy.context.view_layer.objects.active=parts[0]
    bpy.ops.object.convert(target='MESH')
    # Give each board a different cut and keep grain parallel to its long axis.
    for o in parts:
        geo=o.data
        uv=geo.uv_layers.active or geo.uv_layers.new()
        size=o.dimensions
        along=max(range(3),key=lambda j:size[j])
        a,b=rng.uniform(-1,1),rng.uniform(-1,1)
        if geo.materials[0].name in ('shop_Oak','shop_Walnut','shop_Edge'):
            for poly in geo.polygons:
                normal=max(range(3),key=lambda j:abs(poly.normal[j]))
                axes=[i for i in range(3) if i!=normal]
                if along==axes[0]:axes.reverse()
                for loop in poly.loop_indices:
                    co=geo.vertices[geo.loops[loop].vertex_index].co
                    uv.data[loop].uv=(co[axes[0]]*.92+a,co[axes[1]]*.61+b)
        uv.name='Grain'
    bpy.ops.object.join()
    obj=bpy.context.object
    bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
    obj.name=name
    bpy.ops.export_scene.fbx(filepath=str(root/'Assets/Game/Darkroom/Resources/Night'/(name+'.fbx')),
        use_selection=True,bake_space_transform=True,apply_scale_options='FBX_SCALE_ALL',
        add_leaf_bones=False,bake_anim=False,path_mode='STRIP')
    print(name,len(obj.data.polygons),'faces',flush=True)
    parts.clear()

def show(label,eye,focus):
    cam.location=eye
    q=(Vector(focus)-Vector(eye)).to_track_quat('-Z','Y')
    cam.rotation_euler=q.to_euler()
    for area in bpy.context.screen.areas:
        if area.type!='VIEW_3D':continue
        s=area.spaces.active;s.overlay.show_overlays=False;s.shading.type='SOLID'
        s.shading.color_type='MATERIAL';s.shading.show_cavity=True;s.shading.show_shadows=True
        v=s.region_3d;v.view_location=focus;v.view_distance=(Vector(eye)-Vector(focus)).length*.91;v.view_rotation=q
        area.tag_redraw()
    scene.render.filepath=str(out/(label+'.png'))
    bpy.ops.render.render(write_still=True)

bpy.ops.object.camera_add()
cam=bpy.context.object;scene.camera=cam;cam.data.lens=48
scene.render.engine='BLENDER_WORKBENCH'
scene.render.resolution_x=1200;scene.render.resolution_y=720;scene.render.resolution_percentage=100
s=scene.display.shading;s.light='STUDIO';s.color_type='MATERIAL';s.show_cavity=True;s.show_shadows=True
def signed(x,e):
    return copysign(abs(x)**e,x)

def stuffed(center,size,c,seed,loose=False):
    # Squared upholstery with puckering along piping and a shallow worn seat.
    w,d,h=[k*.5 for k in size]
    def pt(t,a):
        x=signed(cos(a),.33)*signed(cos(t),.45)
        y=signed(sin(a),.33)*signed(cos(t),.45)
        z=signed(sin(t),.52)
        edge=max(abs(x),abs(y))
        ripple=(sin(x*21+y*9+seed)+.5*sin(y*31+x*13)+.46*sin(x*58-y*20))*.004
        z=h*z+ripple*edge**3
        if loose:
            z+=.018*x*y+.008*sin(x*3+y*2+seed)
            x*=1-.09*(1-y*y)
            y*=1-.075*(1-x*x)
        elif z>0:z-=.024*exp(-3*x*x-3*(y+.17)**2)
        return (w*x,d*y,z)
    mesh=shell([[pt(pi*(j/36-.5),tau*i/88) for i in range(88)] for j in range(37)],c)
    objects=[mesh]
    for t in ([0] if loose else [-.63,.65]):
        seam=[pt(t,tau*i/128) for i in range(129)]
        objects.append(tube(seam,.0045,'Braid' if loose else 'Trim',6))
    for obj in objects:
        obj.location=center
        if loose:obj.rotation_euler=(1.03 if seed==2 else 1.16,.33 if seed==2 else -.19, -.22 if seed==2 else .25)

def chester():
    for s in [-1,1]:
        for y in [-.288,.265]:
            lathe(s*.767,y,[(0,.042),(.009,.051),(.024,.051),(.035,.035),(.059,.04),(.092,.066),
                (.109,.062),(.118,.054),(.146,.057)],'Walnut')
            lathe(s*.767,y,[(.007,.051),(.022,.052),(.024,.05)],'Gold')
    box((0,0,.159),(1.755,.735,.078),'Walnut',.019)
    box((0,0,.243),(1.784,.781,.152),'Hide',.044)
    for z in [.191,.298]:
        tube([(-.84,-.389,z),(.84,-.389,z)],.005,'Trim')
    for j in range(45):bead(((j-22)*.037,-.393,.219),.006,'Gold',.67,8)
    box((0,.313,.598),(1.776,.217,.782),'Hide',.084)
    # Diamond pleats are sculpted into the surface, including gathers around each tack.
    def back(x,z):
        u=x/.229;v=(z-.509)/.1145
        a=abs(sin((u+v*.5)*pi));b=abs(sin((u-v*.5)*pi))
        depth=.049*(a*b)**.4-.046*exp(-6*(a*a+b*b))
        wrinkle=.003*sin(67*u+14*v)*exp(-6*b)+.003*cos(56*u-17*v)*exp(-6*a)
        return x,.129+.19*(z-.48)-depth+wrinkle,z
    vs=[back(-.801+1.602*i/176,.382+.561*j/62) for j in range(63) for i in range(177)]
    faces=[(k,k+1,k+178,k+177) for k in range(62*177) if k%177!=176]
    solid(vs,faces,'Hide')
    for j in range(4):
        for i in range(-3,4-j%2):
            x=(i+.5*(j%2))*.229
            p=back(x,.509+j*.1145)
            bead((x,p[1]-.041,p[2]),.014,'Trim',.9,12)
    box((0,.243,.941),(1.79,.279,.136),'Hide',.067)
    tube([(-.844,.108,.939),(.844,.108,.939)],.005,'Trim')
    for s in [-1,1]:
        box((s*.787,0,.506),(.215,.78,.563),'Hide',.084)
        # Rolled arm with a raised welt and hand-set nail heads.
        x=s*.808
        box((x,-.008,.757),(.28,.83,.209),'Hide',.095)
        loop=[(x+.093*cos(tau*j/48),-.427,.751+.071*sin(tau*j/48)) for j in range(49)]
        tube(loop,.006,'Trim')
        for j in range(17):
            a=2*pi*j/17
            bead((x+.079*cos(a),-.429,.751+.06*sin(a)),.0056,'Gold',.69,8)
        for k in [-1,1]:
            for j in range(11):bead((s*.79+.057*k,-.395,.309+j*.032),.0062,'Gold',.7,8)
        stuffed((s*.334,-.124,.384),(.668,.59,.177),'Hide',s)
    export('Settee')

def throws():
    stuffed((-.427,-.092,.66),(.457,.437,.181),'Velvet',2,True)
    stuffed((.464,-.103,.643),(.423,.38,.153),'Brocade',3,True)
    export('ThrowPillows')

def stand():
    lathe(0,0,[(.056,.139),(.092,.163),(.122,.129),(.157,.071),(.196,.078),(.23,.05),
        (.357,.077),(.476,.051),(.519,.062),(.577,.037),(.709,.036),(.791,.095),(.825,.092),
        (.858,.061),(.911,.054),(.995,.121),(1.04,.157)],'Walnut',48)
    for z,r in [(.16,.078),(.52,.066),(.848,.08),(1.035,.172)]:
        lathe(0,0,[(z-.008,r),(z,r+.003),(z+.008,r)],'Gold')
    for j in range(3):
        a=j*tau/3
        tube([(r*sin(a),r*cos(a),z) for r,z in [(.07,.09),(.139,.099),(.196,.076),(.222,.027)]],.026,'Walnut',16)
        bead((.221*sin(a),.221*cos(a),.026),.025,'Gold')
    box((0,0,1.049),(.467,.467,.04),'Walnut',.019)
    box((0,0,1.078),(.49,.49,.032),'Oak',.014)
    export('FlowerStand')

def make():
    if '--chairs' in sys.argv:
        chester()
        show("Upholstery",(1.42,-2.62,1.29),(0,0,.49))
        yield 8
        throws()
        show("Settee",(.98,-2.61,1.22),(0,0,.53))
        yield 8
        stand()
        bpy.data.objects['FlowerStand'].location=(-1.257,0,0)
        show("Furniture",(1.24,-3.28,1.46),(-.307,0,.49))
        bpy.ops.wm.save_as_mainfile(filepath=str(out/'Furniture.blend'))
        return
    counter()
    show("Counter",(3.15,-5.27,2.28),(0,0,.49))
    yield 11
    archive()
    bpy.data.objects['ArchiveCase'].location=(-.38,2.03,0)
    show("Casework",(2.69,-5.7,2.13),(0,.68,1.11))
    bpy.ops.wm.save_as_mainfile(filepath=str(out/'Casework.blend'))
jobs=make()
def advance():
    return next(jobs,None)
if bpy.app.background:
    for _ in jobs:pass
else:
    bpy.app.timers.register(advance,first_interval=.6)
