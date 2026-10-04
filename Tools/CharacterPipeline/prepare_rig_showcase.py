"""Inspect existing body rigs and prepare an editable three-character Blender demonstration."""
import argparse
import bpy
import hashlib
import json
import math
import sys
from pathlib import Path
from mathutils import Vector

parser = argparse.ArgumentParser()
parser.add_argument('--project', required=True)
args = parser.parse_args(sys.argv[sys.argv.index('--') + 1:])
root = Path(args.project).resolve()
target = root / 'SourceArt/RigReview'
target.mkdir(parents=True, exist_ok=True)
stem = 'Ohmar_Player_Volt_RigReview'
output = target / (stem + '.blend')
index = 2
while output.exists():
    output = target / (stem + '_' + str(index) + '.blend')
    index += 1
bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
scene.unit_settings.system = 'METRIC'
scene.render.fps = 30
scene.frame_start = 1
scene.frame_end = 120
report = []
rigs = []

def coordinates(obj):
    evaluated = obj.evaluated_get(bpy.context.evaluated_depsgraph_get())
    mesh = evaluated.to_mesh()
    result = [v.co.copy() for v in mesh.vertices]
    evaluated.to_mesh_clear()
    return result

for asset, display, xpos in [('manong_ohmar', 'Manong Ohmar', -2.1),
                              ('main_character', 'Main Character', 0),
                              ('engr_volt', 'Engr Volt', 2.1)]:
    source = root / 'SourceArt/CharactersAndBosses' / asset / 'rigged.blend'
    digest = hashlib.sha256(source.read_bytes()).hexdigest()
    with bpy.data.libraries.load(str(source), link=False) as (data_from, data_to):
        data_to.objects = list(data_from.objects)
        data_to.actions = list(data_from.actions)
    collection = bpy.data.collections.new(display)
    scene.collection.children.link(collection)
    objects = [o for o in data_to.objects if o is not None and o.type in {'MESH', 'ARMATURE', 'EMPTY'}]
    for obj in objects:
        collection.objects.link(obj)
    armatures = [o for o in objects if o.type == 'ARMATURE']
    if len(armatures) != 1:
        raise RuntimeError(f'{asset}: expected one body armature, got {len(armatures)}')
    rig = armatures[0]
    rig.name = asset + '_BodyRig'
    rig.show_in_front = True
    rig.data.display_type = 'OCTAHEDRAL'
    rig['Instructions'] = 'Space plays demo. Pose Mode: select bone and R to rotate. Alt R resets rotation. Existing production files are unchanged.'
    rigs.append(rig)
    meshes = [o for o in objects if o.type == 'MESH']
    checks = []
    for mesh in meshes:
        invalid = 0
        deform_ids = {g.index for g in mesh.vertex_groups if g.name in rig.data.bones and rig.data.bones[g.name].use_deform}
        for vertex in mesh.data.vertices:
            weights = [g.weight for g in vertex.groups if g.group in deform_ids and g.weight > 0]
            if not weights or len(weights) > 4 or abs(sum(weights) - 1) > 0.0001:
                invalid += 1
        bound = any(m.type == 'ARMATURE' and m.object == rig for m in mesh.modifiers)
        if invalid or not bound:
            raise RuntimeError(f'{asset}/{mesh.name}: invalid skinning ({invalid} vertices), bound={bound}')
        visible = mesh.name.endswith('LOD0')
        mesh.hide_set(not visible)
        mesh.hide_render = not visible
        checks.append({'mesh': mesh.name, 'vertices': len(mesh.data.vertices), 'invalidWeights': invalid, 'armatureBound': bound})
    originals = []
    for action in data_to.actions:
        action.name = asset + '_' + action.name
        action.use_fake_user = True
        originals.append(action.name)
    rig.animation_data_clear()
    rig.animation_data_create()
    action = bpy.data.actions.new(asset + '_BodyRig_Demonstration')
    action.use_fake_user = True
    rig.animation_data.action = action
    for frame in [1, 30, 60, 90, 120]:
        for bone in rig.pose.bones:
            bone.rotation_mode = 'XYZ'
            bone.rotation_euler = (0, 0, 0)
            bone.location = (0, 0, 0)
            bone.scale = (1, 1, 1)
        if frame == 30:
            rig.pose.bones['LeftLowerArm'].rotation_euler.x = .42
            rig.pose.bones['LeftUpperArm'].rotation_euler.z = -.12
        elif frame == 60:
            rig.pose.bones['RightLowerArm'].rotation_euler.x = .38
            rig.pose.bones['RightUpperArm'].rotation_euler.z = .12
        elif frame == 90:
            rig.pose.bones['Head'].rotation_euler.x = .14
            rig.pose.bones['LeftLowerLeg'].rotation_euler.x = .12
        for bone in rig.pose.bones:
            bone.keyframe_insert('rotation_euler', frame=frame, group=bone.name)
            bone.keyframe_insert('location', frame=frame, group=bone.name)
    lod0 = next(o for o in meshes if o.name.endswith('LOD0'))
    scene.frame_set(1)
    rest = coordinates(lod0)
    scene.frame_set(30)
    moved = coordinates(lod0)
    distances = [(a-b).length for a,b in zip(rest,moved)]
    if max(distances) < .003:
        raise RuntimeError(f'{asset}: pose does not deform the mesh')
    # Move only top-level objects; skinned meshes inherit their rig transform.
    for obj in objects:
        if obj.parent is None:
            obj.location.x += xpos
    report.append({'asset': asset, 'sourceBlend': str(source.relative_to(root)), 'sourceSha256': digest,
                   'bones': len(rig.data.bones), 'meshes': checks, 'preservedActions': originals,
                   'maxVertexDisplacementMeters': max(distances), 'movedVertices': sum(d > .001 for d in distances),
                   'status': 'Basic body rig verified; detailed finger and facial rigs not included'})
    bpy.ops.object.text_add(location=(xpos, -.12, -.18), rotation=(math.pi/2, 0, 0))
    label = bpy.context.object
    label.name = display + '_Label'
    label.data.body = display
    label.data.align_x = 'CENTER'
    label.data.size = .16

for image in bpy.data.images:
    if image.source == 'FILE' and not image.packed_file:
        path = Path(bpy.path.abspath(image.filepath))
        if not path.exists():
            candidates = list((root / 'Assets/_CircuiTrain/Art/Characters').rglob(path.name))
            if len(candidates) != 1:
                raise RuntimeError('Cannot resolve texture: ' + str(path))
            image.filepath = str(candidates[0])
            image.reload()
        image.pack()

bpy.ops.object.camera_add(location=(0, -11, 2.8))
camera = bpy.context.object
camera.name = 'Rig Review Camera'
camera.rotation_euler = (Vector((0,0,.85))-camera.location).to_track_quat('-Z','Y').to_euler()
camera.data.type = 'ORTHO'
camera.data.ortho_scale = 7.1
scene.camera = camera
scene.world = bpy.data.worlds.new('RigReviewWorld')
scene.world.use_nodes = True
scene.world.node_tree.nodes['Background'].inputs['Color'].default_value = (.15,.17,.22,1)
scene.world.node_tree.nodes['Background'].inputs['Strength'].default_value = .5
for location, energy, size in [((-3,-4,5),900,5),((4,-2,3),650,4)]:
    bpy.ops.object.light_add(type='AREA',location=location)
    light = bpy.context.object
    light.data.energy = energy
    light.data.shape = 'DISK'
    light.data.size = size
    light.rotation_euler = (Vector((0,0,1))-light.location).to_track_quat('-Z','Y').to_euler()
scene.render.engine = 'CYCLES'
scene.cycles.samples = 24
scene.render.resolution_x = 1500
scene.render.resolution_y = 800
scene.render.resolution_percentage = 100
scene.frame_set(30)
scene.render.filepath = str(output.with_suffix('.png'))
bpy.ops.render.render(write_still=True)
scene.frame_set(1)
bpy.ops.object.select_all(action='DESELECT')
for rig in rigs:
    rig.select_set(True)
bpy.context.view_layer.objects.active = rigs[0]
bpy.ops.object.mode_set(mode='POSE')
for screen in bpy.data.screens:
    for area in screen.areas:
        if area.type == 'VIEW_3D':
            space = area.spaces.active
            space.shading.type = 'MATERIAL'
            space.overlay.show_floor = False
            space.region_3d.view_rotation = camera.rotation_euler.to_quaternion()
            space.region_3d.view_distance = 7.5
            space.region_3d.view_location = (0,0,.85)
            space.region_3d.view_perspective = 'ORTHO'
        elif area.type == 'DOPESHEET_EDITOR':
            area.spaces.active.dopesheet.show_only_selected = False
note = bpy.data.texts.new('READ ME - Rig Review')
note.write('Manong Ohmar, Main Character and Engr Volt\n\nAll three reuse verified 20-bone body rigs and skin weights.\nSpace: play or pause the four-second body demonstration.\nPose Mode: select a bone, press R to rotate; Escape cancels.\nOriginal Idle, Talk and Acknowledge actions are retained in this file.\nThis is a review copy. Production rig files and Unity exports were not overwritten.\nThese are basic body rigs; detailed fingers, facial expressions and lip sync are separate work.\nThe player body shown here is an authoring reference; gameplay remains hands-only.\n')
bpy.ops.wm.save_as_mainfile(filepath=str(output))
for entry in report:
    source = root / entry['sourceBlend']
    assert hashlib.sha256(source.read_bytes()).hexdigest() == entry['sourceSha256']
output.with_suffix('.json').write_text(json.dumps({'scene':str(output.relative_to(root)), 'rigs':report},indent=2),encoding='utf-8')
print('RIG_REVIEW_SAVED', output, flush=True)
