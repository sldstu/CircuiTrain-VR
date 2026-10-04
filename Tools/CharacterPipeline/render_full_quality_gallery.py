"""Render every original character and boss individually at full source geometry and texture quality."""
import argparse
import bpy
import hashlib
import json
import math
import sys
from pathlib import Path
from mathutils import Vector
from bpy_extras.object_utils import world_to_camera_view

parser = argparse.ArgumentParser()
parser.add_argument('--project',required=True)
args = parser.parse_args(sys.argv[sys.argv.index('--')+1:])
root=Path(args.project).resolve()
out=root/'SourceArt/FullQualityGallery'
out.mkdir(parents=True,exist_ok=True)
names=[('manong_ohmar','Manong Ohmar'),('aling_kuryenta','Aling Kuryenta'),('engr_volt','Engr Volt'),
       ('kuya_jouel','Kuya Jouel'),('maam_amparo',"Ma'am Amparo"),('main_character','Main Character'),
       ('madame_short','Madame Short'),('lord_overload','Lord Overload'),('revvy','Revvy'),
       ('the_floater','The Floater'),('the_phantom_phase','The Phantom Phase'),('archibald_the_arc','Archibald the Arc')]
files=list((root/'Assets/_CircuiTrain/Art/Characters').rglob('*.glb'))+list((root/'Assets/_CircuiTrain/Art/Bosses').rglob('*.glb'))
report=[]
for index,(asset,label) in enumerate(names):
    source=next(p for p in files if p.stem==asset)
    source_hash=hashlib.sha256(source.read_bytes()).hexdigest()
    receipt=out/(asset+'.json')
    render_path=out/(asset+'.png')
    if receipt.exists() and render_path.exists():
        entry=json.loads(receipt.read_text(encoding='utf-8'))
        if entry.get('sourceSha256')==source_hash and entry.get('renderVersion')==2:
            report.append(entry)
            print('GALLERY_CACHED',index+1,asset,flush=True)
            continue
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=str(source))
    imported=list(bpy.context.scene.objects)
    meshes=[o for o in imported if o.type=='MESH']
    points=[o.matrix_world@Vector(c) for o in meshes for c in o.bound_box]
    low=Vector([min(p[k] for p in points) for k in range(3)])
    high=Vector([max(p[k] for p in points) for k in range(3)])
    width,height=high.x-low.x,high.z-low.z
    center=(high+low)/2
    triangles=0
    for mesh in meshes:
        mesh.data.calc_loop_triangles()
        triangles+=len(mesh.data.loop_triangles)
    textures={n.image for mesh in meshes for mat in mesh.data.materials if mat and mat.use_nodes for n in mat.node_tree.nodes if n.type=='TEX_IMAGE' and n.image}
    scene=bpy.context.scene
    scene.render.engine='CYCLES'
    scene.cycles.samples=48
    scene.cycles.use_denoising=True
    scene.cycles.adaptive_threshold=.025
    scene.cycles.max_bounces=6
    scene.cycles.transparent_max_bounces=8
    scene.render.resolution_x=960
    scene.render.resolution_y=1152
    scene.render.resolution_percentage=100
    scene.render.film_transparent=True
    scene.render.image_settings.file_format='PNG'
    scene.render.image_settings.color_mode='RGBA'
    scene.world=bpy.data.worlds.new('GalleryWorld')
    scene.world.use_nodes=True
    background=scene.world.node_tree.nodes['Background']
    background.inputs['Color'].default_value=(.22,.25,.32,1)
    background.inputs['Strength'].default_value=.4
    scale=max(height,width,.1)
    for offset,power,size,color in [((-2,-3,3),500,3,(1,.9,.8)),((2,-2,1),300,2.5,(.8,.9,1)),((0,2,2),650,2,(.8,.86,1))]:
        bpy.ops.object.light_add(type='AREA',location=center+Vector(offset)*scale)
        light=bpy.context.object
        light.data.energy=power*scale*scale
        light.data.shape='DISK'
        light.data.size=size*scale
        light.data.color=color
        light.rotation_euler=(center-light.location).to_track_quat('-Z','Y').to_euler()
    bpy.ops.object.camera_add(location=center+Vector((0,-4,.10))*scale)
    camera=bpy.context.object
    camera.rotation_euler=(center-camera.location).to_track_quat('-Z','Y').to_euler()
    camera.data.type='ORTHO'
    camera.data.ortho_scale=max(width*1.18,height*(960/1152)*1.16)
    scene.camera=camera
    bpy.context.view_layer.update()
    for _ in range(5):
        projected=[world_to_camera_view(scene,camera,p) for p in points]
        required=max(max(abs(p.x-.5),abs(p.y-.5))/.44 for p in projected)
        if required<=1:
            break
        camera.data.ortho_scale*=required*1.015
        bpy.context.view_layer.update()
    scene.render.filepath=str(render_path)
    bpy.ops.render.render(write_still=True)
    assert hashlib.sha256(source.read_bytes()).hexdigest()==source_hash
    entry={'id':asset,'label':label,'source':str(source.relative_to(root)),'sourceSha256':source_hash,
           'triangles':triangles,'textures':[{'name':im.name,'size':list(im.size)} for im in textures],
           'render':str(render_path.relative_to(root)),'renderSize':[960,1152],'samples':48,
           'renderVersion':2,'geometry':'Original unreduced source','group':'Characters' if index<6 else 'Bosses'}
    receipt.write_text(json.dumps(entry,indent=2),encoding='utf-8')
    report.append(entry)
    (out/'gallery_manifest.json').write_text(json.dumps(report,indent=2),encoding='utf-8')
    print('GALLERY_RENDERED',index+1,'of',len(names),asset,triangles,flush=True)
(out/'gallery_manifest.json').write_text(json.dumps(report,indent=2),encoding='utf-8')
print('FULL_QUALITY_GALLERY_COMPLETE',len(report),flush=True)
