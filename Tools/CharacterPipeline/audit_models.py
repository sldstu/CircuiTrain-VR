"""Run with Blender --background --factory-startup --python audit_models.py -- <project>."""
import bpy, json, sys
from pathlib import Path
from mathutils import Vector

root = Path(sys.argv[sys.argv.index('--') + 1])
out = root / 'Docs/AssetReports'
out.mkdir(parents=True, exist_ok=True)
bpy.ops.object.select_all(action='SELECT')
bpy.ops.object.delete(use_global=False)
report = []
files = sorted((root / 'Assets/_CircuiTrain/Art/Characters').rglob('*.glb')) + sorted((root / 'Assets/_CircuiTrain/Art/Bosses').rglob('*.glb'))
for i, path in enumerate(files):
    before = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=str(path))
    objects = list(set(bpy.data.objects) - before)
    meshes = [o for o in objects if o.type == 'MESH']
    bounds = [o.matrix_world @ Vector(v) for o in meshes for v in o.bound_box]
    lo = Vector([min(v[k] for v in bounds) for k in range(3)])
    hi = Vector([max(v[k] for v in bounds) for k in range(3)])
    entry = {'id':path.stem, 'source':str(path.relative_to(root)), 'bytes':path.stat().st_size,
             'bounds':[list(lo),list(hi)], 'meshes':[], 'armatures':[], 'images':[]}
    for o in meshes:
        o.data.calc_loop_triangles()
        entry['meshes'].append({'name':o.name, 'vertices':len(o.data.vertices), 'triangles':len(o.data.loop_triangles), 'materials':[s.name for s in o.data.materials], 'groups':len(o.vertex_groups), 'uv_layers':len(o.data.uv_layers)})
    for o in objects:
        if o.type == 'ARMATURE':
            entry['armatures'].append({'name':o.name, 'bones':[b.name for b in o.data.bones]})
    images = {n.image for o in meshes for m in o.data.materials if m and m.use_nodes for n in m.node_tree.nodes if n.type == 'TEX_IMAGE' and n.image}
    entry['images'] = [{'name':im.name,'size':list(im.size),'channels':im.channels} for im in images]
    report.append(entry)
    # Audit one source at a time. Render reduced assets with render_review.py;
    # keeping all high-poly originals creates a redundant near-gigabyte scene.
    for o in objects:
        bpy.data.objects.remove(o, do_unlink=True)
    bpy.data.orphans_purge(do_recursive=True)

(out/'source_audit.json').write_text(json.dumps(report, indent=2))
print('AUDIT_COMPLETE',len(report),flush=True)
