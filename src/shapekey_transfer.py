import sys
import os
import io
import argparse
from pathlib import Path
from contextlib import redirect_stdout
import bpy

BasisShapekeyName = "Basis"

IgnoredShapekeys = [
	"arml",
	"hara",
	"munel",
	"munes",
	"munetare",
	"regfat",
	"regmeet",
]

# hack for suppressing some verbose output
stdout = io.StringIO()

parser = argparse.ArgumentParser()
parser.add_argument('-k', '--shapekeys', action='append')
parser.add_argument('command', choices=[ 'export', 'transfer' ])
parser.add_argument('source')
parser.add_argument('targets', nargs='+')

args = parser.parse_args(sys.argv[sys.argv.index("--") + 1:])

def select_shapekeys(object, shapekeys):
    for shapekey in object.data.shape_keys.key_blocks:
        if shapekey.name != BasisShapekeyName and ((shapekeys and shapekey.name not in shapekeys) or shapekey.name in IgnoredShapekeys):
            object.shape_key_remove(shapekey)
    if object.data.shape_keys is None:
        raise ValueError(f"No shapekeys selected for transfer.")

def transfer_shapekeys(source_object, target_file_path):
    import_model(target_file_path)
    
    for obj in bpy.context.selected_objects:
        if obj.type != 'MESH':
            obj.select_set(False)
    
    target_object = bpy.context.active_object
    
    source_object.select_set(True)
    with redirect_stdout(stdout):
        bpy.ops.object.precision_shape_key_transfer()
    source_object.select_set(False)

    return target_object

def import_model(path):
    assert_file(path)
    with redirect_stdout(stdout):
        bpy.ops.import_mesh.import_cm3d2_model(filepath=path, is_convert_bone_weight_names=False, scale=5)

def export_model(object, path):
    # bpy.ops.mesh.split_sharp()
    with redirect_stdout(stdout):
        bpy.ops.export_mesh.export_cm3d2_model(filepath=path, model_name=object.name, base_bone_name=object.parent.data['BaseBone'], bone_info_mode='ARMATURE_PROPERTY', is_backup=False, scale=0.2)

def assert_file(path):
    file = Path(path)
    if file.is_dir():
        raise TypeError(f"File {path} is a directory.")
    elif not file.exists():
        raise FileNotFoundError(f"File {path} does not exist.")

if Path(args.source).suffix == '.blend':
    bpy.ops.wm.open_mainfile(filepath=args.source)
else:
    # delete all existing objects
    bpy.ops.object.select_all(action='SELECT')
    bpy.ops.object.delete(use_global=False)

    import_model(args.source)

source_object = bpy.context.active_object

# remove all undesired shapekeys from source object
select_shapekeys(source_object, args.shapekeys)

if args.command == 'export':
    target_file_path = args.targets[0]
    target_file = Path(target_file_path)
    if target_file.exists():
        target_file.unlink()
    with redirect_stdout(stdout):
        if target_file.suffix == '.blend':
            bpy.ops.wm.save_mainfile(filepath=target_file_path)
        else:
            export_model(source_object, target_file_path)
if args.command == 'transfer':
    for target_file_path in args.targets:
        target_object = transfer_shapekeys(source_object, target_file_path)
        export_model(target_object, target_file_path)
