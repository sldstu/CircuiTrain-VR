"""Read supplied tool geometry and render review images without modifying sources.
Run: blender -b --factory-startup --threads 4 --python audit_tools.py -- <project>
"""
import bpy
import hashlib
import json
import sys
from pathlib import Path
from mathutils import Vector

root = Path(sys.argv[sys.argv.index('--') + 1]).resolve()
sources = root / 'Assets/_CircuiTrain/Prefabs/Tools'
out = root / 'Docs/AssetReports/Tools'
out.mkdir(parents=True, exist_ok=True)
paths = [next((sources / folder).glob('*.obj')) for folder in ('FlatHeadScrewdriver', 'PhillipsScrewdriver', 'Pliers')]
paths += [sources / name for name in ('Multimeter.glb', 'WireCutter.glb', 'WireCutter_Simple.glb')]
report = []
for path in paths:
    bpy.ops.wm.read_factory_settings(use_empty=True)
    if path.suffix == '.obj':
        bpy.ops.wm.obj_import(filepath=str(path))
    else:
        bpy.ops.import_scene.gltf(filepath=str(path))
    meshes = [obj for obj in bpy.context.scene.objects if obj.type == 'MESH']
    points = [obj.matrix_world @ Vector(corner) for obj in meshes for corner in obj.bound_box]
    low = Vector([min(p[i] for p in points) for i in range(3)])
    high = Vector([max(p[i] for p in points) for i in range(3)])
    center, radius = (low + high) / 2, max((high-low).length/2, .1)
    triangles = 0
    for obj in meshes:
        obj.data.calc_loop_triangles()
        triangles += len(obj.data.loop_triangles)
    images = {node.image for obj in meshes for mat in obj.data.materials if mat and mat.use_nodes
              for node in mat.node_tree.nodes if node.type == 'TEX_IMAGE' and node.image}
    asset_id = path.parent.name if path.suffix == '.obj' else path.stem
    report.append(dict(assetId=asset_id, source=path.relative_to(root).as_posix(),
                       sha256=hashlib.sha256(path.read_bytes()).hexdigest(), triangles=triangles,
                       dimensions=list(high-low), images=[dict(name=im.name, size=list(im.size)) for im in images],
                       licenseStatus='Source present in owner repository; license not supplied'))
    scene = bpy.context.scene
    scene.render.engine = 'CYCLES'
    scene.cycles.samples = 12
    scene.render.resolution_x = 640
    scene.render.resolution_y = 640
    scene.render.resolution_percentage = 100
    scene.world = bpy.data.worlds.new('ReviewWorld')
    scene.world.use_nodes = True
    scene.world.node_tree.nodes['Background'].inputs['Strength'].default_value = .6
    # Look approximately perpendicular to the tool's broad face.
    thin = min(range(3), key=lambda i: (high-low)[i])
    direction = Vector((.25, -.25, .25))
    direction[thin] = -1 if thin == 1 else 1
    bpy.ops.object.camera_add(location=center+direction.normalized()*radius*3.2)
    cam=bpy.context.object
    cam.rotation_euler=(center-cam.location).to_track_quat('-Z','Y').to_euler()
    cam.data.type='ORTHO'; cam.data.ortho_scale=radius*2.4
    cam.data.clip_end=radius*10
    scene.camera=cam
    for offset,power in [((1,-2,3),450),((-2,1,2),300)]:
        bpy.ops.object.light_add(type='AREA',location=center+Vector(offset)*radius)
        light=bpy.context.object; light.data.energy=power*radius*radius; light.data.size=3*radius
        light.rotation_euler=(center-light.location).to_track_quat('-Z','Y').to_euler()
    scene.render.filepath=str(out/(asset_id+'_source.png'))
    bpy.ops.render.render(write_still=True)
    (out/'source_audit.json').write_text(json.dumps(report,indent=2),encoding='utf-8')
    print('AUDITED',asset_id,triangles,flush=True)
