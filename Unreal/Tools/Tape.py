"""Build the UE5 camera pass from our Unity Tape.shader. Run with UnrealEditor-Cmd."""
from pathlib import Path
import unreal as u
root=Path(u.Paths.convert_relative_path_to_full(u.Paths.project_dir())).resolve()
src=(root/'Tools/Art/Tape.shader').read_text(encoding='utf-8-sig')
grain=src[src.index('float grain'):src.index('float3 readCam')]
warp=src[src.index('float2 uv=i.uv'):src.index('c=soften')].replace('i.uv','GetViewportUV(Parameters)').replace('_Time.y','Clock')
grade=src[src.index('float noise='):src.index('return float4(max')].replace('_ScreenParams.xy','View.ViewSizeAndInvSize.xy')
# Keep tape distortion but avoid animated displacements of the entire room.
warp=warp.replace('.00006*a+band*.00035*a+f*.08','f*.08')
assert '.00006*a' not in warp
warp=warp.replace('.0051*a','.0072*a')
grade=grade.replace('noise*.045','noise*.031').replace('noise*.0019','noise*.0014')
# Unlike the original pass, the chroma echo below can push a dark channel
# below zero under the red safelight. Keep fractional powers and grain finite.
assert 'pow(c,1.034)' in grade and 'sqrt(c)' in grade
grade=grade.replace('pow(c,1.034)','pow(max(c,0.),1.034)').replace('sqrt(c)','sqrt(max(c,0.))')
# Tape chroma trails to the right while luminance stays sharp and stable.
grade=grade.replace('float noise=',"""
float3 echo=readCam(uv-float2(.0028,0));
float3 bleed=echo-c;
c+=.19*a*(bleed-dot(bleed,float3(.299,.587,.114)));
c*=1.-a*(.012*(1.+cos(uv.y*1508.))+.024*band);
float noise=""")
# The input may be a sub-rect of a larger editor buffer. Work in viewport UVs.
code='struct Noise { '+grain+' }; Noise rng;\n'+"""
float2 px=View.ViewSizeAndInvSize.zw;
#define readCam(p) SceneTextureLookup(ViewportUVToSceneTextureUV(clamp(p,px*.5,1.-px*.5),14),14,true).rgb
"""+warp+"""
// Smooth a subpixel ridge along the tangent only. Keep the 24 Hz noise downstream.
float3 lum=float3(.26,.64,.1);
float nw=dot(readCam(uv-px),lum);
float ne=dot(readCam(uv+float2(px.x,-px.y)),lum);
float sw=dot(readCam(uv+float2(-px.x,px.y)),lum);
float se=dot(readCam(uv+px),lum);
float hi=max(max(nw,ne),max(sw,se)),lo=min(min(nw,ne),min(sw,se));
float2 tangent=float2(sw+se-nw-ne,nw+sw-ne-se);
tangent=clamp(tangent/(min(abs(tangent.x),abs(tangent.y))+.018+hi*.091),-4.,4.)*px;
float3 pair=(readCam(uv-tangent*.22)+readCam(uv+tangent*.22))*.5;
float3 crossBlur=(readCam(uv+float2(px.x,0))+readCam(uv-float2(px.x,0))
                 +readCam(uv+float2(0,px.y))+readCam(uv-float2(0,px.y)))*.25;
c=lerp(c,lerp(pair,crossBlur,.34),.74*smoothstep(.015,.095,hi-lo));
"""+grade+"""
#undef readCam
return max(0.,c);
"""
code=code.replace('=grain(', '=rng.grain(').replace('+(grain(', '+(rng.grain(').replace('=(grain(', '=(rng.grain(')
lib=u.EditorAssetLibrary
me=u.MaterialEditingLibrary
path='/Game/Surfaces/M_tapeArcade'
m=lib.load_asset(path) if lib.does_asset_exist(path) else u.AssetToolsHelpers.get_asset_tools().create_asset('M_tapeArcade','/Game/Surfaces',u.Material,u.MaterialFactoryNew())
me.delete_all_material_expressions(m)
m.set_editor_property('material_domain',u.MaterialDomain.MD_POST_PROCESS)
m.set_editor_property('blendable_location',u.BlendableLocation.BL_SCENE_COLOR_AFTER_TONEMAPPING)
def make(name,x,y,**attrs):
    node=me.create_material_expression(m,getattr(u,'MaterialExpression'+name),x,y)
    for k,v in attrs.items(): node.set_editor_property(k,v)
    return node
feeds={'Source':make('SceneTexture',-800,-400,scene_texture_id=u.SceneTextureId.PPI_POST_PROCESS_INPUT0),
       'Clock':make('Time',-800,-190)}
for j,k in enumerate(['_Amount','_Rip','_Event','_Panic']):
    feeds[k]=make('ScalarParameter',-800,j*160,parameter_name=k,default_value=float(j==0))
pins=[]
for k in feeds:
    p=u.CustomInput()
    p.set_editor_property('input_name',k)
    pins.append(p)
node=make('Custom',-345,-200,inputs=pins,code=code,output_type=u.CustomMaterialOutputType.CMOT_FLOAT3)
for k,v in feeds.items(): assert me.connect_material_expressions(v,'',node,k),k
assert me.connect_material_property(node,'',u.MaterialProperty.MP_EMISSIVE_COLOR)
me.recompile_material(m)
assert lib.save_loaded_asset(m,False)
u.log('SALON_ASSETS_OK Tape')

