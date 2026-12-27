# Run in a new Blender process with --factory-startup --background.
import bpy
from math import sin,pi,radians
from mathutils import Quaternion
from mathutils import Vector
from pathlib import Path
src=Path(__file__).resolve().parents[1]/'Assets/Game/Darkroom/Resources/Night'
if not bpy.app.background or bpy.data.filepath:
 raise RuntimeError("Run as a background job in a new Blender instance.")
bpy.ops.wm.read_factory_settings(use_empty=True)
tracks=[]
for model in ['Archivist','Oracle']:
 bpy.ops.import_scene.fbx(filepath=str(src/(model+'.fbx')))
 bpy.ops.object.transform_apply(location=False,rotation=True,scale=True)
 for o in bpy.context.selected_objects:
  o.location.x += -.54 if model=='Archivist' else .51
  if model=='Oracle':
   o.location.z+=1.67
   o.scale*=1.53
  tracks.append((o,model,o.location.copy(),o.scale.x))
  for mat in o.data.materials:
   h=mat.name[6:12]
   mat.diffuse_color=tuple((int(h[i:i+2],16)/255)**2.2 for i in (0,2,4))+(1,)
 bpy.ops.object.select_all(action='DESELECT')
for area in bpy.context.screen.areas:
 if area.type=='VIEW_3D':
  s=area.spaces.active;s.overlay.show_overlays=False;s.shading.type='SOLID';s.shading.color_type='MATERIAL';s.shading.show_cavity=True;s.shading.show_shadows=True
  r=s.region_3d;r.view_location=(0,0,1.53);r.view_distance=3.45;r.view_rotation=Vector((.25,1,-.07)).to_track_quat('-Z','Y')
  area.tag_redraw()
scene=bpy.context.scene
scene.frame_end=120
scene.render.fps=30
def rot(x,y=0,z=0):
 return Quaternion((0,0,1),radians(z))@Quaternion((0,1,0),radians(y))@Quaternion((1,0,0),radians(x))
def key(o,loc,q,f):
 o.rotation_mode='QUATERNION'
 o.location=loc
 o.rotation_quaternion=q
 o.keyframe_insert(data_path='rotation_quaternion',frame=f)
 o.keyframe_insert(data_path='location',frame=f)
for o,model,origin,size in tracks:
 name=o.name.split('.')[0]
 bird=model=='Archivist'
 sign=-1 if name.endswith('L') else 1
 for f in range(1,122,2):
  t=(f-1)*pi/60
  gaze=sin(t+.42)
  lean=sin(t-.24)
  snap=max(0,sin(2*t-.44))**4
  skull=rot(7*lean,(-19 if bird else 28)*lean,19*sin(t-.11))
  hinge=Vector((0,-.15,1.986) if bird else (0,-.05,0))
  q=Quaternion();delta=Vector((0,0,0))
  if name.startswith(('Arm','Wrist')):
   shoulder=Vector((sign*.299,0,1.437))
   elbow=Vector((sign*.399,.005,1.062))
   arm=rot(-31*(1+sin(t-.3*sign)),-sign*17)
   q=arm;delta=shoulder-arm@shoulder
   if name.startswith('Wrist'):
    q=arm@rot(-36-29*sin(t-.71*sign))
    delta=shoulder+arm@(elbow-shoulder)-q@elbow
  if name.startswith(('Skull','Optic','Mandible','Ring')):
   c=hinge;q=skull
   if name.startswith('Optic'):
    c=Vector((sign*.12,-.245,1.987) if bird else (sign*.087,-.196,.015))
    q=skull@rot(-6*gaze,0,-26*gaze)
   if name=='Mandible':
    c=Vector((0,-.19,1.9) if bird else (0,-.1,-.08))
    q=skull@rot(6+39*snap)
   if name.startswith('Ring'):
    c=Vector((sign*.2,-.045,-.068));q=skull@rot(14*sin(2*t),18*sin(t-.87))
   delta=hinge+skull@(c-hinge)-q@c
  key(o,origin+delta*size,q,f)
scene.frame_set(39)



out=src.parents[4]/'Builds'
out.mkdir(exist_ok=True)
scene=bpy.context.scene
bpy.ops.object.camera_add(location=(.75,-4.75,1.96))
camera=bpy.context.object
camera.rotation_euler=(Vector((0,0,1.57))-camera.location).to_track_quat('-Z','Y').to_euler()
camera.data.lens=60
scene.camera=camera
scene.render.engine='BLENDER_WORKBENCH'
scene.render.resolution_x=1280
scene.render.resolution_y=900
scene.render.resolution_percentage=100
s=scene.display.shading
s.light='STUDIO'
s.color_type='MATERIAL'
s.show_cavity=True
s.show_shadows=True
scene.render.filepath=str(out/'PuppetStudy.png')
bpy.ops.object.select_all(action='DESELECT')
bpy.ops.wm.save_as_mainfile(filepath=str(out/'PuppetStudy.blend'))
bpy.ops.render.render(write_still=True)
