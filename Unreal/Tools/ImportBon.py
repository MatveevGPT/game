"""Run via UnrealEditor-Cmd -run=pythonscript for Bon."""
from pathlib import Path
import unreal as u

root=Path(u.Paths.convert_relative_path_to_full(u.Paths.project_dir())).resolve()
dest='/Game/Surfaces'
tools=u.AssetToolsHelpers.get_asset_tools()
library=u.EditorAssetLibrary
tasks=[]
files=sorted((root/'Intermediate/Nocturne').glob('Bon*'))
assert len(files)==18
for f in files:
    assert f.exists(), f
    task=u.AssetImportTask()
    task.filename=str(f)
    task.destination_path=dest
    task.automated=True
    task.replace_existing=True
    task.save=False
    if not library.does_asset_exist(dest+'/'+f.stem):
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
    assert library.save_loaded_asset(t,False)
