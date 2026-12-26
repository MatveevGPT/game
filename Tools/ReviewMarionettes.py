# Run in a new Blender process with --factory-startup --background.
import bpy
from mathutils import Vector
from pathlib import Path
src=Path(__file__).resolve().parents[1]/'Assets/Game/Darkroom/Resources/Night'
if not bpy.app.background or bpy.data.filepath:
 raise RuntimeError("Run as a background job in a new Blender instance.")
bpy.ops.wm.read_factory_settings(use_empty=True)
for model in ['Archivist','Oracle']:
 bpy.ops.import_scene.fbx(filepath=str(src/(model+'.fbx')))
 for o in bpy.context.selected_objects:
  o.location.x += -.54 if model=='Archivist' else .51
  if model=='Oracle':
   o.location.z+=1.67
   o.scale*=1.53
  for mat in o.data.materials:
   h=mat.name[6:12]
   mat.diffuse_color=tuple((int(h[i:i+2],16)/255)**2.2 for i in (0,2,4))+(1,)
 bpy.ops.object.select_all(action='DESELECT')
for area in bpy.context.screen.areas:
 if area.type=='VIEW_3D':
  s=area.spaces.active;s.overlay.show_overlays=False;s.shading.type='SOLID';s.shading.color_type='MATERIAL';s.shading.show_cavity=True;s.shading.show_shadows=True
  r=s.region_3d;r.view_location=(0,0,1.53);r.view_distance=3.45;r.view_rotation=Vector((.25,1,-.07)).to_track_quat('-Z','Y')
  area.tag_redraw()



out=src.parents[4]/'Builds'
out.mkdir(exist_ok=True)
scene=bpy.context.scene
bpy.ops.object.camera_add(location=(.75,-4.75,1.96))
camera=bpy.context.object
camera.rotation_euler=(Vector((0,0,1.57))-camera.location).to_track_quat('-Z','Y').to_euler()
camera.data.lens=69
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
scene.render.filepath=str(out/'Marionettes.png')
bpy.ops.object.select_all(action='DESELECT')
bpy.ops.wm.save_as_mainfile(filepath=str(out/'Marionettes.blend'))
bpy.ops.render.render(write_still=True)
