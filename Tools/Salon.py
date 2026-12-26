# Blender 4.5. Run as a new process with --factory-startup --python Tools/Salon.py
import bpy, sys
from pathlib import Path
from mathutils import Vector, Matrix
from math import pi, sin, cos, radians
root=Path(__file__).resolve().parents[1]
folder=root/'Assets/Game/Darkroom/Resources/Night'
if bpy.data.filepath or '--factory-startup' not in sys.argv:
    raise RuntimeError('Start a new Blender process with --factory-startup')
bpy.ops.scene.new(type="EMPTY")
scene=bpy.context.scene
brass='a47b4c'; bronze='524033'; black='211f20'; pearl='c7bca0'; iron='393937'; ink='161c1b'
ivory='ebdec1'; red='872f1e'; green='375050'; wood='5f3823'
def material(obj,c,bevel=0):
    name='paint_'+c
    m=bpy.data.materials.get(name) or bpy.data.materials.new(name)
    m.diffuse_color=tuple((int(c[i:i+2],16)/255)**2.2 for i in [0,2,4])+(1,)
    obj.data.materials.append(m)
    if bevel:
        b=obj.modifiers.new('Rolled rim','BEVEL')
        b.width=bevel;b.segments=4;b.harden_normals=True
        obj.modifiers.new('Normals','WEIGHTED_NORMAL')
    return obj
def block(p,size,c,b=.003,t=0):
    bpy.ops.mesh.primitive_cube_add(size=1,location=p)
    obj=bpy.context.object
    obj.data.transform(Matrix.Diagonal((*size,1)))
    obj.rotation_euler.x=radians(t)
    return material(obj,c,b)
def roundel(p,r,h,c,angle=0,n=32):
    bpy.ops.mesh.primitive_cylinder_add(vertices=n,radius=r,depth=h,location=p,rotation=(radians(angle),0,0))
    return material(bpy.context.object,c,min(r*.1,h*.17))
def profile(rings,c):
    v=[];f=[];n=64
    for z,r in rings:
        for i in range(n):
            a=2*pi*i/n;k=len(v)
            v.append((r*cos(a),r*sin(a),z))
            if k>=n:
                j=k+1 if i+1<n else k+1-n
                f.append((k-n,j-n,j,k))
    geo=bpy.data.meshes.new('Spun');geo.from_pydata(v,[],f)
    for p in geo.polygons:p.use_smooth=True
    obj=bpy.data.objects.new('Spun',geo);scene.collection.objects.link(obj)
    return material(obj,c)
def lettering(label,p,s,c,tilt):
    bpy.ops.object.text_add(location=p,rotation=(radians(tilt),0,0))
    o=bpy.context.object;o.data.body=label;o.data.size=s;o.data.align_x='CENTER';o.data.align_y='CENTER'
    o.data.extrude=.00022;o.data.resolution_u=4;material(o,c)
def group(name):
    bpy.ops.object.select_all(action='DESELECT')
    parts=[o for o in scene.objects if o.type in ('MESH','FONT') and o.name not in ('Ledger','Rotor','Opaline')]
    for o in parts:o.select_set(True)
    bpy.context.view_layer.objects.active=parts[0]
    bpy.ops.object.convert(target='MESH')
    bpy.ops.object.join()
    obj=bpy.context.object;obj.name=name
    bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
    finished.append(name)
    return obj
finished=[]
def save(name):
    bpy.ops.object.select_all(action='DESELECT')
    for s in finished:bpy.data.objects[s].select_set(True)
    bpy.ops.export_scene.fbx(filepath=str(folder/(name+'.fbx')),use_selection=True,bake_space_transform=True,apply_scale_options='FBX_SCALE_ALL',add_leaf_bones=False,bake_anim=False,path_mode='STRIP')
    print('EXPORTED',name,finished,flush=True)
def register():
    block((0,0,.014),(.528,.424,.028),black,.009)
    block((0,0,.079),(.548,.44,.121),green,.019)
    block((0,0,.141),(.562,.451,.017),brass,.007)
    block((0,-.22,.082),(.506,.02,.081),ink,.007)
    block((0,-.231,.082),(.489,.012,.07),green,.004)
    block((0,-.24,.086),(.106,.021,.017),brass,.006)
    for x in [-.203,.203]:
        roundel((x,-.24,.082),.016,.01,brass,90)
        roundel((x,-.246,.082),.009,.004,iron,90)
        block((x,-.249,.082),(.003,.002,.011),black,.0004)
    for x in [-.244,.244]:
        block((x,-.038,.193),(.035,.317,.083),pearl,.016,13)
    block((0,-.044,.188),(.485,.319,.069),green,.021,13)
    block((0,.121,.258),(.529,.186,.244),pearl,.043)
    block((0,.115,.374),(.526,.194,.028),green,.012)
    block((.048,.025,.315),(.349,.035,.109),bronze,.013,8)
    block((.048,.006,.318),(.33,.015,.096),ink,.009,8)
    for j in range(6):
        x=-.078+j*.0515
        block((x,-.002,.316),(.046,.014,.072),black,.005,8)
        lettering('000400'[j],(x,-.011,.318),.057,'a1b6a2',98)
    for i in range(11):block((-.183+i*.013,.019,.317),(.006,.013,.067),bronze,.002,7)
    for j in range(5):
        for i in range(9):
            x=-.199+i*.049;y=-.167+.043*j;z=.204+.00985*j
            if i==3 or i==6:x+=.003
            roundel((x,y,z),.009,.027,black,13,16)
            roundel((x,y-.003,z+.013),.0188,.014,bronze,13,24)
            roundel((x,y-.004,z+.02),.0164,.006,red if i==8 else ivory if i<6 else black,13,24)
            lettering(str((i+1+j*9)%10),(x,y-.005,z+.0233),.018,black if i<6 else ivory,13)
    for s in [-1,1]:
        roundel((-.156+s*.069,.123,.417),.018,.117,brass,90)
        block((-.156+s*.069,.123,.403),(.014,.073,.109),green,.007)
    for c,r,w in [(black,.017,.168),(ivory,.049,.12)]:
        roll=roundel((-.156,.117,.459),r,w,c)
        roll.rotation_euler.y=pi/2
    block((-.156,.063,.425),(.114,.112,.002),ivory,.0007,67)
    for j in range(6):
        block((-.156,.048+j*.006,.395+j*.014),(.062+.019*sin(j),.002,.002),bronze,.0003,67)
    block((-.157,.027,.378),(.141,.011,.011),iron)
    group('Ledger');save('Ledger')
def fixture():
    profile([(.022,0),(.022,.082),(.024,.121),(.036,.149),(.051,.155),(.053,.151),(.082,.107),(.116,.071),(.118,0)],bronze)
    profile([(.037,.148),(.039,.157),(.047,.157),(.049,.15)],brass)
    roundel((0,0,.24),.012,.29,bronze)
    for i in range(5):roundel((0,0,.123+.013*i),.027,.007,brass)
    profile([(.342,.014),(.357,.064),(.368,.083),(.382,.111),(.401,.112),(.406,0)],bronze)
    profile([(-.172,.001),(-.17,.046),(-.158,.075),(-.137,.098),(-.11,.115),(-.073,.121),(-.041,.116),(-.023,.099),(-.008,.099),(.008,.123),(.028,.116),(.029,0)],'fff7ec')
    profile([(-.021,.096),(-.019,.103),(-.009,.103),(-.005,.098)],brass)
    group('Opaline');save('Opaline')
def rotor():
    profile([(-.164,0),(-.15,.048),(-.12,.071),(-.09,.076),(-.074,.133),(-.032,.152),(.067,.154),(.09,.148),(.105,.114),(.141,.071),(.15,0)],iron)
    for z in [-.073,.068,.084]:roundel((0,0,z),.152,.008,brass)
    for i in range(5):
        a=i*2*pi/5
        for x,r,z in [(.21,.006,0),(.29,.012,.013),(.32,.009,.013)]:
            roundel((x*cos(a),x*sin(a),z),r,.037,brass)
        for x,w,d,c in [(.22,.203,.053,brass),(.525,.563,.137,wood),(.784,.026,.13,brass)]:
            o=block((x*cos(a),x*sin(a),0),(w,d,.016),c,.006,9)
            o.rotation_euler.z=a
    group('Rotor');save('Rotor')
def camera(pos,target):
    cam.location=pos;rot=(Vector(target)-cam.location).to_track_quat('-Z','Y')
    cam.rotation_euler=rot.to_euler()
    for area in bpy.context.screen.areas:
        if area.type=='VIEW_3D':
            s=area.spaces.active;s.overlay.show_overlays=False;s.shading.type='SOLID';s.shading.color_type='MATERIAL';s.shading.show_cavity=True
            r=s.region_3d;r.view_location=target;r.view_distance=(Vector(pos)-Vector(target)).length*.91;r.view_rotation=rot
            area.tag_redraw()
bpy.ops.object.camera_add()
cam=bpy.context.object;scene.camera=cam;cam.data.lens=53
scene.render.engine='BLENDER_WORKBENCH'
scene.render.resolution_x=1140;scene.render.resolution_y=720;scene.render.resolution_percentage=100
s=scene.display.shading;s.light='STUDIO';s.color_type='MATERIAL';s.show_cavity=True;s.show_shadows=True
def step():
    try:
        job=next(jobs)
    except StopIteration:
        return None
    finished.clear()
    if job==register:
        job();camera((.83,-1.24,.77),(0,0,.24))
    else:
        job()
        if job==fixture:
            bpy.data.objects['Opaline'].location=(-.61,.12,.43)
            camera((.93,-1.96,.79),(-.22,0,.26))
        else:
            bpy.data.objects['Rotor'].location=(.31,.45,1.19)
            camera((1.46,-3.39,1.52),(.05,0,.69))
    scene.render.filepath=str(root/'Builds'/(job.__name__+'.png'))
    bpy.ops.render.render(write_still=True)
    if job==rotor:
        o=bpy.data.objects['Rotor']
        for f in [1,241]:
            o.rotation_euler.z=f*pi/120;o.keyframe_insert(data_path='rotation_euler',frame=f)
        scene.frame_set(1)
        bpy.ops.wm.save_as_mainfile(filepath=str(root/'Builds/Salon.blend'))
        if not bpy.app.background:bpy.ops.screen.animation_play()
        return None
    return 3.0
jobs=iter([register,fixture,rotor])
if bpy.app.background:
    while step():pass
else:
    bpy.app.timers.register(step,first_interval=1)
