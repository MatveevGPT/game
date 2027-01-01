"""Public domain, natalie / PDSounds #216, https://commons.wikimedia.org/wiki/File:Clock_ticking.ogg"""
from pathlib import Path
import unreal as u
root=Path(u.Paths.convert_relative_path_to_full(u.Paths.project_dir()))
for name in ('ClockTickWood','ClockTock'):
    task=u.AssetImportTask()
    task.filename=str(root/'Tools/Art/Clock'/(name+'.wav'))
    task.destination_path='/Game/Surfaces'
    task.automated=True
    task.replace_existing=True
    task.save=True
    u.AssetToolsHelpers.get_asset_tools().import_asset_tasks([task])
    assert u.EditorAssetLibrary.load_asset('/Game/Surfaces/'+name)

