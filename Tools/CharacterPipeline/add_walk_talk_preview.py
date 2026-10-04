"""Add simple in-place walk and speaking body gestures to the three-rig review copy."""
import argparse
import bpy
import hashlib
import json
import math
import sys
from pathlib import Path
from mathutils import Quaternion, Vector

parser = argparse.ArgumentParser()
parser.add_argument('--project', required=True)
args = parser.parse_args(sys.argv[sys.argv.index('--') + 1:])
root = Path(args.project).resolve()
folder = root / 'SourceArt/RigReview'
source = folder / 'Ohmar_Player_Volt_RigReview.blend'
source_hash = hashlib.sha256(source.read_bytes()).hexdigest()
output = folder / 'Ohmar_Player_Volt_WalkTalk.blend'
counter = 2
while output.exists():
    output = folder / f'Ohmar_Player_Volt_WalkTalk_{counter}.blend'
    counter += 1
bpy.ops.wm.open_mainfile(filepath=str(source))
if bpy.context.object and bpy.context.object.mode != 'OBJECT':
    bpy.ops.object.mode_set(mode='OBJECT')
scene = bpy.context.scene
rigs = sorted([o for o in scene.objects if o.type == 'ARMATURE'], key=lambda o:o.name)
assert len(rigs) == 3

def reset(rig):
    for bone in rig.pose.bones:
        bone.rotation_mode = 'QUATERNION'
        bone.rotation_quaternion = (1,0,0,0)
        bone.location = (0,0,0)
        bone.scale = (1,1,1)

def rotate(rig, name, axis, angle):
    bone = rig.pose.bones[name]
    rest = bone.bone.matrix_local.to_quaternion()
    bone.rotation_quaternion = rest.inverted() @ Quaternion(axis,angle) @ rest

def animate_pose(rig, mode, local_frame, amount=1):
    reset(rig)
    if mode == 'walk':
        phase = 2*math.pi*(local_frame-1)/60
        for side, offset in [('Left',0),('Right',math.pi)]:
            swing = math.sin(phase+offset)
            thigh = -.26*swing*amount
            knee = .38*max(0,swing)*amount
            rotate(rig,side+'UpperLeg',(1,0,0),thigh)
            rotate(rig,side+'LowerLeg',(1,0,0),knee)
            rotate(rig,side+'Foot',(1,0,0),-(thigh+knee)*.6)
            rotate(rig,side+'UpperArm',(1,0,0),.18*swing*amount)
            rotate(rig,side+'LowerArm',(1,0,0),-.12*amount)
        rotate(rig,'Chest',(0,0,1),.025*math.sin(phase)*amount)
        rotate(rig,'Head',(0,0,1),-.015*math.sin(phase)*amount)
    else:
        phase = 2*math.pi*(local_frame-1)/120
        gesture = (1-math.cos(phase))/2
        rotate(rig,'LeftUpperArm',(1,0,0),-.15*gesture*amount)
        rotate(rig,'LeftLowerArm',(1,0,0),-.95*gesture*amount)
        rotate(rig,'RightUpperArm',(1,0,0),-.10*gesture*amount)
        rotate(rig,'RightLowerArm',(1,0,0),-.60*gesture*amount)
        rotate(rig,'Head',(1,0,0),.045*math.sin(phase*3)*amount)
        rotate(rig,'Chest',(0,0,1),.025*math.sin(phase)*amount)

def key(rig, frame):
    for bone in rig.pose.bones:
        bone.keyframe_insert('rotation_quaternion',frame=frame,group=bone.name)
        bone.keyframe_insert('location',frame=frame,group=bone.name)

def coords(mesh):
    evaluated = mesh.evaluated_get(bpy.context.evaluated_depsgraph_get())
    evaluated_mesh = evaluated.to_mesh()
    result = [v.co.copy() for v in evaluated_mesh.vertices]
    evaluated.to_mesh_clear()
    return result

report = []
for rig in rigs:
    asset = rig.name.removesuffix('_BodyRig')
    actions = []
    for mode, end, label in [('walk',61,'WalkInPlace'),('talk',121,'TalkingGesture')]:
        action = bpy.data.actions.new(asset+'_'+label)
        action.use_fake_user = True
        rig.animation_data.action = action
        for frame in range(1,end+1,3):
            animate_pose(rig,mode,frame)
            key(rig,frame)
        actions.append(action.name)
    combined = bpy.data.actions.new(asset+'_WalkThenTalk')
    combined.use_fake_user = True
    rig.animation_data.action = combined
    for frame in range(1,301,3):
        if frame <= 121:
            animate_pose(rig,'walk',frame,min(1,(frame-1)/15))
        elif frame < 151:
            animate_pose(rig,'walk',121,max(0,1-(frame-121)/29))
        elif frame <= 271:
            animate_pose(rig,'talk',frame-150)
        else:
            reset(rig)
        key(rig,frame)
    reset(rig)
    key(rig,300)
    mesh = next(o for o in scene.objects if o.type=='MESH' and o.name==asset+'_LOD0')
    scene.frame_set(1)
    baseline = coords(mesh)
    measurements = {}
    for frame,label in [(31,'walk'),(211,'talk')]:
        scene.frame_set(frame)
        moved = coords(mesh)
        distances = [(a-b).length for a,b in zip(baseline,moved)]
        assert max(distances) > .005, f'{asset}: {label} has no deformation'
        measurements[label] = {'maxVertexDisplacementMeters':max(distances),'verticesMoved':sum(d>.001 for d in distances)}
    report.append({'asset':asset,'actions':actions+[combined.name],'checks':measurements})

scene.frame_start = 1
scene.frame_end = 300
scene.render.fps = 30
scene.sync_mode = 'FRAME_DROP'
scene.timeline_markers.clear()
scene.timeline_markers.new('WALK IN PLACE',frame=1)
scene.timeline_markers.new('SETTLE',frame=122)
scene.timeline_markers.new('TALKING GESTURES',frame=151)
scene.timeline_markers.new('REST',frame=272)
note = bpy.data.texts.new('READ ME - Walking and Talking')
note.write('SPACE plays and pauses. This 10-second preview repeats.\nFrames 1-121: walk in place. Frames 151-271: talking body gestures.\nEach character also has separate WalkInPlace and TalkingGesture actions.\nTalking uses body motion only; there are no mouth or lip-sync controls.\nThese are simple FK preview animations; foot planting and final choreography need polish.\nThe player full body is shown for asset review; game presentation remains hands-only.\n')
for screen in bpy.data.screens:
    for area in screen.areas:
        if area.type == 'VIEW_3D':
            area.spaces.active.overlay.show_overlays = False
            area.spaces.active.shading.type = 'MATERIAL'
scene.cycles.samples = 16
scene.render.resolution_x = 1200
scene.render.resolution_y = 640
for frame,label in [(16,'Walking'),(211,'Talking')]:
    scene.frame_set(frame)
    scene.render.filepath = str(output.with_name(output.stem+'_'+label+'.png'))
    bpy.ops.render.render(write_still=True)
scene.frame_set(1)
bpy.ops.object.select_all(action='DESELECT')
for rig in rigs:
    rig.select_set(True)
bpy.context.view_layer.objects.active = next(r for r in rigs if r.name.startswith('manong_ohmar'))
bpy.ops.wm.save_as_mainfile(filepath=str(output))
assert hashlib.sha256(source.read_bytes()).hexdigest()==source_hash
output.with_suffix('.json').write_text(json.dumps({'source':str(source.relative_to(root)), 'sourceSha256':source_hash,
    'scene':str(output.relative_to(root)), 'fps':30,'frames':[1,300], 'rigs':report},indent=2),encoding='utf-8')
print('WALK_TALK_SAVED',output,flush=True)
