"""Rebuild only Ohmar's presentation meshes from the unchanged owner GLB.

Blender --background --python this_file -- --project <root>
The established body rig functions are reused; the original mobile assets stay intact.
"""
import argparse, ast, hashlib, json, sys
from pathlib import Path
import bpy, bmesh
from mathutils import Vector

parser = argparse.ArgumentParser()
parser.add_argument('--project', required=True)
cfg = parser.parse_args(sys.argv[sys.argv.index('--') + 1:])
root = Path(cfg.project)
asset = 'manong_ohmar'
source = root / 'Assets/_CircuiTrain/Art/Characters/manong_ohmar/manong_ohmar.glb'
output = source.parent / 'Detailed'
output.mkdir(exist_ok=True)
cache = root / 'SourceArt/CharactersAndBosses/manong_ohmar/Detailed'
cache.mkdir(parents=True, exist_ok=True)

# Load the existing rig implementation without executing its batch publishing loop.
tree = ast.parse((root / 'Tools/CharacterPipeline/rig_models.py').read_text())
nodes = [n for n in tree.body if isinstance(n, (ast.Import, ast.ImportFrom, ast.FunctionDef))
         or isinstance(n, ast.Assign) and any(isinstance(t, ast.Name) and t.id == 'profiles' for t in n.targets)]
scope = {}
exec(compile(ast.Module(body=nodes, type_ignores=[]), 'existing_body_rig', 'exec'), scope)
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=str(source))
obj = next(o for o in bpy.context.scene.objects if o.type == 'MESH')
scope['select'](obj)
world = obj.matrix_world.copy()
obj.parent = None
obj.matrix_world = world
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
points = [Vector(p) for p in obj.bound_box]
lo = Vector([min(v[k] for v in points) for k in range(3)])
hi = Vector([max(v[k] for v in points) for k in range(3)])
offset = Vector(((lo.x + hi.x) * .5, (lo.y + hi.y) * .5, lo.z))
for v in obj.data.vertices:
    v.co = (v.co - offset) * (1.70 / (hi.z - lo.z))
obj.data.calc_loop_triangles()
original_triangles = len(obj.data.loop_triangles)
textures = {}
for node in obj.data.materials[0].node_tree.nodes:
    if node.type != 'TEX_IMAGE' or not node.image:
        continue
    im = node.image
    role = 'BaseColor' if 'base' in im.name.lower() or 'color' in im.name.lower() else 'Normal' if 'normal' in im.name.lower() else 'ORM'
    im.scale(2048, 2048)
    im.filepath_raw = str(output / (asset + '_' + role + '.png'))
    im.file_format = 'PNG'
    im.save()
    textures[role] = str(Path(im.filepath_raw).relative_to(root))

bm = bmesh.new()
bm.from_mesh(obj.data)
bmesh.ops.remove_doubles(bm, verts=list(bm.verts), dist=.00004)
bmesh.ops.dissolve_degenerate(bm, dist=.000001, edges=list(bm.edges))
bm.to_mesh(obj.data)
bm.free()
lods = []
for level, budget in enumerate((18000, 6000, 2800)):
    if level:
        lod = lods[-1].copy()
        lod.data = lods[-1].data.copy()
        bpy.context.collection.objects.link(lod)
    else:
        lod = obj
    lod.name = asset + '_LOD' + str(level)
    lod.data.name = lod.name
    scope['select'](lod)
    lod.data.calc_loop_triangles()
    reduction = lod.modifiers.new('OhmarDetailReduction', 'DECIMATE')
    reduction.ratio = (budget - 16) / len(lod.data.loop_triangles)
    reduction.use_collapse_triangulate = True
    bpy.ops.object.modifier_apply(modifier=reduction.name)
    for face in lod.data.polygons:
        face.use_smooth = True
    lod.data.calc_loop_triangles()
    assert len(lod.data.loop_triangles) <= budget
    lods.append(lod)
    print('DETAIL_LOD', level, len(lod.data.loop_triangles), flush=True)

rig = scope['create_rig'](asset, 1.70, scope['profiles'][asset])
fallbacks = [scope['skin'](lod, rig, 1.70) for lod in lods]
clips = scope['animate'](rig, asset, scope['profiles'][asset], 1.70)
checks = []
for lod in lods:
    invalid = sum(not v.groups or len(v.groups) > 4 or abs(sum(g.weight for g in v.groups) - 1) > .0001 for v in lod.data.vertices)
    assert invalid == 0
    lod.data.calc_loop_triangles()
    checks.append(dict(mesh=lod.name, triangles=len(lod.data.loop_triangles), vertices=len(lod.data.vertices), invalid_weights=invalid))
scope['select'](rig)
for lod in lods:
    lod.select_set(True)
fbx = output / 'manong_ohmar_Detailed.fbx'
bpy.ops.export_scene.fbx(filepath=str(fbx), use_selection=True, object_types={'ARMATURE', 'MESH'},
    add_leaf_bones=False, axis_forward='-Z', axis_up='Y', apply_unit_scale=True, apply_scale_options='FBX_SCALE_UNITS',
    use_armature_deform_only=False, bake_anim=True, bake_anim_use_nla_strips=False, bake_anim_use_all_actions=True,
    bake_anim_simplify_factor=0, path_mode='STRIP', mesh_smooth_type='FACE')
for lod in lods[1:]:
    lod.hide_render = True
    lod.hide_set(True)
bpy.ops.wm.save_as_mainfile(filepath=str(cache / 'ohmar_detailed.blend'))
report = dict(source=str(source.relative_to(root)), source_sha256=hashlib.sha256(source.read_bytes()).hexdigest(),
    original_triangles=original_triangles, lods=checks, bones=len(rig.data.bones), clips=clips,
    fallback_vertices=fallbacks, textures=textures, output=str(fbx.relative_to(root)), height_m=1.70)
(root / 'Docs/AssetReports/manong_ohmar_detail.json').write_text(json.dumps(report, indent=2))
print('OHMAR_DETAIL_COMPLETE', flush=True)
