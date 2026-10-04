"""Publish a small, non-operating identification prop from the supplied multimeter.
Blender background invocation: --python prepare_multimeter.py -- <project>
The source GLB remains untouched. The display cover is geometry, not a measurement.
"""
import bpy
import bmesh
import hashlib
import json
import math
import sys
from pathlib import Path
from mathutils import Vector, Matrix

root = Path(sys.argv[sys.argv.index('--') + 1]).resolve()
source = root / 'Assets/_CircuiTrain/Prefabs/Tools/Multimeter.glb'
out = root / 'Assets/_CircuiTrain/Art/Tools/Multimeter'
report = root / 'Docs/AssetReports/Tools'
out.mkdir(parents=True, exist_ok=True)
report.mkdir(parents=True, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=str(source))
objects = [o for o in bpy.context.scene.objects if o.type == 'MESH']
if len(objects) != 1:
    raise RuntimeError('Multimeter source changed; review its mesh layout first.')
obj = objects[0]
bpy.ops.object.select_all(action='DESELECT')
obj.select_set(True)
bpy.context.view_layer.objects.active = obj
world = obj.matrix_world.copy()
obj.parent = None
obj.matrix_world = world
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
points = [v.co.copy() for v in obj.data.vertices]
low = Vector([min(p[i] for p in points) for i in range(3)])
high = Vector([max(p[i] for p in points) for i in range(3)])
center = (low + high) / 2
scale = .20 / (high.y-low.y)
rotation = Matrix.Rotation(math.pi / 2, 3, 'X')
for v in obj.data.vertices:
    v.co = rotation @ ((v.co-center) * scale)
obj.name = 'MultimeterIdentification'
obj.data.calc_loop_triangles()
before = len(obj.data.loop_triangles)
bm = bmesh.new(); bm.from_mesh(obj.data)
bmesh.ops.remove_doubles(bm, verts=list(bm.verts), dist=.00001)
bm.to_mesh(obj.data); bm.free()
obj.data.calc_loop_triangles()
mod = obj.modifiers.new('MobileReduction', 'DECIMATE')
mod.ratio = min(1, 460 / len(obj.data.loop_triangles))
mod.use_collapse_triangulate = True
bpy.ops.object.modifier_apply(modifier=mod.name)
mod = obj.modifiers.new('ExplicitTriangles','TRIANGULATE')
bpy.ops.object.modifier_apply(modifier=mod.name)
# Export only the source base-color texture; Unity supplies conservative URP surface values.
material = obj.data.materials[0]
principled = next(n for n in material.node_tree.nodes if n.type == 'BSDF_PRINCIPLED')
link = principled.inputs['Base Color'].links[0]
im = link.from_node.image
im.filepath_raw = str(out/'Multimeter_BaseColor.png'); im.file_format = 'PNG'; im.save()
obj.data.materials.clear(); obj.data.materials.append(material)
for poly in obj.data.polygons: poly.material_index = 0
# Cover the baked LCD digits on the visual derivative. No operational meter mode,
# leads, units, readings, or verification procedure are represented by this prop.
bpy.ops.mesh.primitive_cube_add(size=1, location=(0,-.020,.059))
screen = bpy.context.object; screen.name = 'BlankDisplay'
screen.dimensions = (.073,.002,.042)
bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
blank = bpy.data.materials.new('BlankDisplay'); blank.diffuse_color = (.25,.34,.29,1)
screen.data.materials.append(blank)
for o in bpy.context.scene.objects: o.select_set(o in (obj,screen))
bpy.context.view_layer.objects.active = obj
bpy.ops.export_scene.fbx(filepath=str(out/'Multimeter_Identification.fbx'), use_selection=True,
                        object_types={'MESH'}, axis_forward='-Z', axis_up='Y',
                        add_leaf_bones=False, bake_anim=False, path_mode='STRIP')
triangles = 0
for o in (obj,screen): o.data.calc_loop_triangles(); triangles += len(o.data.loop_triangles)
if triangles > 500: raise RuntimeError('Small tool exceeds 500 triangle budget.')
(report/'multimeter_derivative.json').write_text(json.dumps(dict(
    source=source.relative_to(root).as_posix(), sourceSha256=hashlib.sha256(source.read_bytes()).hexdigest(),
    output=(out/'Multimeter_Identification.fbx').relative_to(root).as_posix(),
    originalTriangles=before, triangles=triangles, textureSize=list(im.size), lengthMetres=.20,
    use='Purpose identification only; not operational measurement', display='Opaque geometry covers source baked digits',
    licenseStatus='Unresolved source license; owner repository asset',
    acceptance='Internal derivative; target-scene review and device validation required'), indent=2),encoding='utf-8')
print('MULTIMETER_DERIVATIVE',triangles,flush=True)
