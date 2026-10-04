"""Read-only source audit and Blender review renders. Never saves over source GLBs.
blender -b --factory-startup --threads 4 --python audit_environment.py -- <project>
"""
import bpy
import hashlib
import json
import math
import sys
from pathlib import Path
from mathutils import Vector

root = Path(sys.argv[sys.argv.index('--') + 1]).resolve()
sources = root / 'Assets/_CircuiTrain/Art/Environment'
out = root / 'Docs/AssetReports/Environment'
out.mkdir(parents=True, exist_ok=True)
report = []
for path in sorted(sources.glob('*/*.glb')):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=str(path))
    meshes = [obj for obj in bpy.context.scene.objects if obj.type == 'MESH']
    points = [obj.matrix_world @ Vector(corner) for obj in meshes for corner in obj.bound_box]
    low = Vector([min(p[i] for p in points) for i in range(3)])
    high = Vector([max(p[i] for p in points) for i in range(3)])
    center, radius = (low + high) / 2, max((high-low).length/2, .1)
    textures = {node.image for obj in meshes for mat in obj.data.materials if mat and mat.use_nodes
                for node in mat.node_tree.nodes if node.type == 'TEX_IMAGE' and node.image}
    triangles = 0
    for obj in meshes:
        obj.data.calc_loop_triangles()
        triangles += len(obj.data.loop_triangles)
    asset_id = path.parent.name + '_' + path.stem.replace(' ', '_')
    entry = dict(assetId=asset_id, source=str(path.relative_to(root)).replace('\\','/'),
                 sourceSha256=hashlib.sha256(path.read_bytes()).hexdigest(), bytes=path.stat().st_size,
                 triangles=triangles, meshes=len(meshes), boundsMin=list(low), boundsMax=list(high),
                 dimensions=list(high-low), images=[dict(name=im.name, size=list(im.size)) for im in textures],
                 generationDate=None, generationDateStatus='Owner confirmation required; not inferred from modification time',
                 promptReference='Docs/Tripo_Studio_Pro_Prop_Prompts.md (verify exact item correspondence)',
                 optimizationStatus='Raw - not mobile approved', approvalState='Owner supplied source; derivative review pending')
    scene = bpy.context.scene
    scene.render.engine = 'CYCLES'
    scene.cycles.samples = 12
    scene.render.resolution_x = 640
    scene.render.resolution_y = 640
    scene.render.resolution_percentage = 100
    scene.world = bpy.data.worlds.new('ReviewWorld')
    scene.world.use_nodes = True
    scene.world.node_tree.nodes['Background'].inputs['Color'].default_value = (.14,.17,.22,1)
    scene.world.node_tree.nodes['Background'].inputs['Strength'].default_value = .5
    bpy.ops.object.camera_add(location=center+Vector((1.8,-2.4,1.3)).normalized()*radius*3.2)
    cam=bpy.context.object
    cam.rotation_euler=(center-cam.location).to_track_quat('-Z','Y').to_euler()
    cam.data.type='ORTHO'; cam.data.ortho_scale=radius*2.5
    scene.camera=cam
    for offset,power,size in [((1,-2,3),450,3),((-2,1,2),300,3)]:
        bpy.ops.object.light_add(type='AREA',location=center+Vector(offset)*radius)
        light=bpy.context.object; light.data.energy=power*radius*radius; light.data.shape='DISK'; light.data.size=size*radius
        light.rotation_euler=(center-light.location).to_track_quat('-Z','Y').to_euler()
    scene.render.filepath=str(out/(asset_id+'_raw.png'))
    bpy.ops.render.render(write_still=True)
    entry['blenderReviewImage']=str(Path(scene.render.filepath).relative_to(root)).replace('\\','/')
    report.append(entry)
    (out/'source_audit.json').write_text(json.dumps(report,indent=2),encoding='utf-8')
    print('AUDITED',asset_id,triangles,flush=True)
print('ENVIRONMENT_AUDIT_COMPLETE',len(report),flush=True)
