import unreal as u
from pathlib import Path
root=Path(u.Paths.convert_relative_path_to_full(u.Paths.project_dir())).resolve()
src=root/'Intermediate/Print'
queue=[]
for file in [root/'Tools/Art/PosterSheet.png',src/'Plates.png',src/'Bindings.png',*src.glob('*.wav')]:
    task=u.AssetImportTask()
    task.filename=str(file)
    task.destination_path='/Game/Surfaces'
    task.automated=True
    task.replace_existing=True
    task.save=True
    queue.append(task)
u.AssetToolsHelpers.get_asset_tools().import_asset_tasks(queue)
for task in queue:
    name=Path(task.filename).stem
    a=u.EditorAssetLibrary.load_asset('/Game/Surfaces/'+name)
    assert a,name
    if isinstance(a,u.SoundWave):
        a.set_editor_property('looping',name in ('Hum','Rain'))
    else:
        if name=='PosterSheet':
            a.set_editor_property('power_of_two_mode',u.TexturePowerOfTwoSetting.PAD_TO_POWER_OF_TWO)
        a.set_editor_property('mip_gen_settings',u.TextureMipGenSettings.TMGS_SIMPLE_AVERAGE)
        a.set_editor_property('never_stream',True)
    assert u.EditorAssetLibrary.save_loaded_asset(a,False)
u.log('SALON_ASSETS_OK '+str(len(queue)))
