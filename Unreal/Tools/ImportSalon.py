"""Run via UnrealEditor-Cmd -run=pythonscript after Lettering.py."""
from pathlib import Path
import unreal as u

root=Path(u.Paths.convert_relative_path_to_full(u.Paths.project_dir())).resolve()
src=root.parent/'Assets/Game/Darkroom/Resources/Night'
dest='/Game/Surfaces'
tools=u.AssetToolsHelpers.get_asset_tools()
library=u.EditorAssetLibrary
me=u.MaterialEditingLibrary
prop=u.MaterialProperty
files=[root/'Intermediate/Print/PTSerifMask.png',src/'Archive.png',src/'Street.jpg']
for f in sorted(src.glob('*.jpg')):
    if f.name.startswith(('old_linoleum','wall_clock_glass')) or 'emissive' in f.name:
        continue
    if f not in files: files.append(f)

tasks=[]
for f in files:
    assert f.exists(), f
    task=u.AssetImportTask()
    task.filename=str(f)
    task.destination_path=dest
    task.automated=True
    task.replace_existing=True
    task.save=False
    if not library.does_asset_exist(dest+'/'+f.stem) or f.stem=='PTSerifMask':
        tasks.append(task)
tools.import_asset_tasks(tasks)
for task in tasks:
    f=Path(task.filename)
    t=library.load_asset(dest+'/'+f.stem)
    assert t, f
    normal='_nor_gl' in f.stem
    mask=f.stem.endswith(('_arm','_arm_1k','_rough_1k','Mask'))
    mode=u.TextureCompressionSettings
    t.set_editor_property('compression_settings',mode.TC_NORMALMAP if normal else mode.TC_MASKS if mask else mode.TC_DEFAULT)
    t.set_editor_property('srgb',not (normal or mask))
    if normal: t.set_editor_property('flip_green_channel',True)
    if f.stem=='PTSerifMask':
        t.set_editor_property('never_stream',True)
    assert library.save_loaded_asset(t,False)

def material(name,pattern):
    path=dest+'/'+name
    m=library.load_asset(path) if library.does_asset_exist(path) else tools.create_asset(name,dest,u.Material,u.MaterialFactoryNew())
    me.delete_all_material_expressions(m)
    if pattern=='ink':
        m.set_editor_property('blend_mode',u.BlendMode.BLEND_MASKED)
        m.set_editor_property('two_sided',True)
        m.set_editor_property('opacity_mask_clip_value',.33)
    def node(cls,x,y,**attrs):
        result=me.create_material_expression(m,getattr(u,'MaterialExpression'+cls),x,y)
        for k,v in attrs.items(): result.set_editor_property(k,v)
        return result
    def connect(a,out,b,key):
        assert me.connect_material_expressions(a,out,b,key),(out,key)
    def output(a,pin,out=''):
        assert me.connect_material_property(a,out,getattr(prop,'MP_'+pin)),pin
    def multiply(a,b,y,first='',second=''):
        result=node('Multiply',-320,y)
        connect(a,first,result,'A')
        connect(b,second,result,'B')
        return result
    def sample(param,file,mode,y):
        return node('TextureSampleParameter2D',-990,y,parameter_name=param,
                    texture=library.load_asset(dest+'/'+file),sampler_type=getattr(u.MaterialSamplerType,'SAMPLERTYPE_'+mode))
    tint=node('VectorParameter',-650,-300,parameter_name='Tint',default_value=u.LinearColor(1,1,1,1))
    glow=node('ScalarParameter',-630,-70,parameter_name='Glow',default_value=0.0)
    color=tint
    if pattern=='ink':
        output(sample('Ink','PTSerifMask','MASKS',0),'OPACITY_MASK','R')
    elif pattern!='plain':
        tex=sample('Albedo','american_walnut_veneer_Diffuse','COLOR',-580)
        color=multiply(tex,tint,-400,'RGB')
    output(color,'BASE_COLOR')
    output(multiply(color,glow,-100),'EMISSIVE_COLOR')
    rough=node('ScalarParameter',-635,340,parameter_name='Rough',default_value=.65)
    metal=node('ScalarParameter',-635,540,parameter_name='Metal',default_value=0.)
    if pattern=='pbr':
        normal=sample('Relief','american_walnut_veneer_nor_gl','NORMAL',0)
        strength=node('ScalarParameter',-950,240,parameter_name='Bump',default_value=.65)
        flat=node('Constant3Vector',-950,-170,constant=u.LinearColor(0,0,1,1))
        blend=node('LinearInterpolate',-570,105)
        connect(flat,'',blend,'A')
        connect(normal,'RGB',blend,'B')
        connect(strength,'',blend,'Alpha')
        output(blend,'NORMAL')
        packed=sample('ARM','american_walnut_veneer_arm','MASKS',345)
        output(multiply(packed,rough,310,'G'),'ROUGHNESS')
        mx=node('Max',-310,550)
        connect(packed,'B',mx,'A')
        connect(metal,'',mx,'B')
        output(mx,'METALLIC')
        output(packed,'AMBIENT_OCCLUSION','R')
    else:
        output(rough,'ROUGHNESS')
        output(metal,'METALLIC')
    me.recompile_material(m)
    assert library.save_loaded_asset(m,False)
for key in ['ink','pbr','paper','plain']:
    material('M_'+key,key)
u.log('SALON_ASSETS_OK '+str(len(files)))
