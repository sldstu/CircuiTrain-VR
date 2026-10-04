"""Render an inspectable contact sheet of optimized Blender assets."""
import bpy, sys, math
from pathlib import Path
from mathutils import Vector
root=Path(sys.argv[sys.argv.index('--')+1])
mode='rigged' if 'rigged' in sys.argv else 'optimized'
pose='--pose' in sys.argv
bpy.ops.wm.read_factory_settings(use_empty=True)
paths=sorted((root/'SourceArt/CharactersAndBosses').glob('*/'+mode+'.blend'))
for i,path in enumerate(paths):
    with bpy.data.libraries.load(str(path),link=False) as (source,target):
        target.objects=[n for n in source.objects if 'LOD0' in n or 'Rig' in n]
    objects=[o for o in target.objects if o]
    for o in objects: bpy.context.collection.objects.link(o)
    if pose:
        for o in objects:
            if o.type!='ARMATURE':continue
            o.animation_data_clear()
            for name,axis,angle in [('LeftLowerArm',0,.35),('Head',0,.12),('Chest',0,.06)]:
                bone=o.pose.bones.get(name)
                if bone:
                    bone.rotation_mode='XYZ'
                    bone.rotation_euler[axis]=angle
    mesh=next(o for o in objects if o.type=='MESH')
    height=max(v.co.z for v in mesh.data.vertices)
    parent=bpy.data.objects.new('Display_'+path.parent.name,None)
    bpy.context.collection.objects.link(parent)
    for o in objects:
        if o.parent not in objects: o.parent=parent
        o.hide_set(False)
    parent.scale=(2/height,)*3
    parent.location=(i%4*2.5,0,-(i//4)*2.65)
    bpy.ops.object.text_add(location=(i%4*2.5-.95,-1,-(i//4)*2.65-.23),rotation=(math.pi/2,0,0))
    text=bpy.context.object
    text.data.body=path.parent.name
    text.data.size=.12
scene=bpy.context.scene
scene.render.engine='CYCLES'
scene.cycles.samples=12
scene.cycles.use_denoising=True
scene.world=bpy.data.worlds.new('ReviewWorld')
scene.world.color=(.4,.4,.4)
for loc,power,size in [((1,-5,6),1400,6),((7,-4,-1),1000,6),((-3,-3,-2),700,6)]:
    bpy.ops.object.light_add(type='AREA',location=loc)
    light=bpy.context.object
    light.data.energy=power
    light.data.shape='DISK'
    light.data.size=size
    light.rotation_euler=(Vector((3,0,0))-light.location).to_track_quat('-Z','Y').to_euler()
rows=math.ceil(len(paths)/4)
center=Vector((3.75,0,1-(rows-1)*2.65/2))
bpy.ops.object.camera_add(location=center+Vector((0,-20,0)))
camera=bpy.context.object
camera.rotation_euler=(center-camera.location).to_track_quat('-Z','Y').to_euler()
camera.data.type='ORTHO'
camera.data.ortho_scale=10.5
scene.camera=camera
scene.render.resolution_x=2000
scene.render.resolution_y=max(600,rows*520)
scene.render.resolution_percentage=100
prefix=mode+('_pose' if pose else '')
scene.render.filepath=str(root/'Docs/AssetReports'/(prefix+'_front.png'))
bpy.ops.render.render(write_still=True)
camera.location=center+Vector((0,20,0))
camera.rotation_euler=(center-camera.location).to_track_quat('-Z','Y').to_euler()
scene.render.filepath=str(root/'Docs/AssetReports'/(prefix+'_back.png'))
bpy.ops.render.render(write_still=True)
