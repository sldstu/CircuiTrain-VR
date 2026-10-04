"""Rebuild fragmented Tripo boss surfaces and bake source detail onto a mobile mesh."""
import bpy, sys, json, math, time
from pathlib import Path
from mathutils import Vector
import numpy as np
root=Path(sys.argv[sys.argv.index('--')+1])
names=sys.argv[sys.argv.index('--')+2:]
sys.path.insert(0,str(root/'Tools/CharacterPipeline'))
sys.argv=['rebake_bosses.py','--','--project',str(root),'--only','__helpers__']
from optimize_models import decimate, triangles, select
for asset in names:
    start=time.time()
    info_path=root/'Docs/AssetReports'/(asset+'_optimization.json')
    info=json.loads(info_path.read_text())
    source_path=root/info['source'];target=source_path.parent/'Mobile'
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=str(source_path))
    source=next(o for o in bpy.context.scene.objects if o.type=='MESH')
    select(source)
    world=source.matrix_world.copy();source.parent=None;source.matrix_world=world
    bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
    lo=Vector([min(v.co[k] for v in source.data.vertices) for k in range(3)])
    hi=Vector([max(v.co[k] for v in source.data.vertices) for k in range(3)])
    h=info['height_m'];scale=h/(hi.z-lo.z)
    offset=Vector(((lo.x+hi.x)/2,(lo.y+hi.y)/2,lo.z))
    for v in source.data.vertices:v.co=(v.co-offset)*scale
    source.name='HighPolyBakeSource'
    low=source.copy();low.data=source.data.copy();bpy.context.collection.objects.link(low)
    low.name=asset+'_LOD0';low.data.name=low.name
    select(low)
    low.data.remesh_voxel_size=h/220
    low.data.use_remesh_preserve_volume=True
    bpy.ops.object.voxel_remesh()
    smooth=low.modifiers.new('SurfaceCleanup','SMOOTH');smooth.factor=.35;smooth.iterations=2
    bpy.ops.object.modifier_apply(modifier=smooth.name)
    decimate(low,2800)
    bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.uv.smart_project(angle_limit=math.radians(66),island_margin=.012)
    bpy.ops.object.mode_set(mode='OBJECT')
    material=bpy.data.materials.new(asset+'_Baked');material.use_nodes=True
    low.data.materials.clear();low.data.materials.append(material)
    material.node_tree.nodes.clear()
    output=material.node_tree.nodes.new('ShaderNodeOutputMaterial')
    bsdf=material.node_tree.nodes.new('ShaderNodeBsdfPrincipled')
    material.node_tree.links.new(bsdf.outputs['BSDF'],output.inputs['Surface'])
    original=source.data.materials[0]
    nodes=original.node_tree.nodes
    original_output=next(n for n in nodes if n.type=='OUTPUT_MATERIAL')
    original_socket=original_output.inputs['Surface'].links[0].from_socket
    images={}
    for n in nodes:
        if n.type=='TEX_IMAGE' and n.image:
            name=n.image.name.lower()
            role='Normal' if 'normal' in name else ('BaseColor' if 'base' in name else 'ORM')
            images[role]=n
    emission=nodes.new('ShaderNodeEmission')
    scene=bpy.context.scene;scene.render.engine='CYCLES';scene.cycles.samples=8
    scene.render.bake.use_selected_to_active=True
    scene.render.bake.cage_extrusion=h*.028
    scene.render.bake.max_ray_distance=h*.07
    scene.render.bake.margin=8
    baked={}
    for role in ['BaseColor','ORM','Normal']:
        image=bpy.data.images.new(asset+'_Baked'+role,width=1024,height=1024,alpha=False)
        if role!='BaseColor':image.colorspace_settings.name='Non-Color'
        tex=material.node_tree.nodes.new('ShaderNodeTexImage');tex.image=image
        for n in material.node_tree.nodes:n.select=False
        tex.select=True;material.node_tree.nodes.active=tex
        if role!='Normal':
            original.node_tree.links.new(images[role].outputs['Color'],emission.inputs['Color'])
            original.node_tree.links.new(emission.outputs[0],original_output.inputs['Surface'])
        else:original.node_tree.links.new(original_socket,original_output.inputs['Surface'])
        select(low);source.select_set(True);bpy.context.view_layer.objects.active=low
        print('BAKE',asset,role,flush=True)
        bpy.ops.object.bake(type='NORMAL' if role=='Normal' else 'EMIT')
        image.filepath_raw=str(target/(asset+'_'+role+'.png'));image.file_format='PNG';image.save()
        baked[role]=tex
    material.node_tree.links.new(baked['BaseColor'].outputs['Color'],bsdf.inputs['Base Color'])
    normal=material.node_tree.nodes.new('ShaderNodeNormalMap')
    material.node_tree.links.new(baked['Normal'].outputs['Color'],normal.inputs['Color'])
    material.node_tree.links.new(normal.outputs['Normal'],bsdf.inputs['Normal'])
    split=material.node_tree.nodes.new('ShaderNodeSeparateColor')
    material.node_tree.links.new(baked['ORM'].outputs['Color'],split.inputs[0])
    material.node_tree.links.new(split.outputs['Green'],bsdf.inputs['Roughness'])
    material.node_tree.links.new(split.outputs['Blue'],bsdf.inputs['Metallic'])
    pixels=np.empty(1024*1024*4,dtype=np.float32);baked['ORM'].image.pixels.foreach_get(pixels)
    pixels=pixels.reshape((-1,4));packed=np.ones_like(pixels)
    packed[:,0]=pixels[:,2];packed[:,1]=pixels[:,0];packed[:,2]=0;packed[:,3]=1-pixels[:,1]
    if asset=='the_phantom_phase':
        packed[:,0]=0;packed[:,3]=np.minimum(packed[:,3],.3)
        # Folded blueprint paper should read as matte paper.
        for link in list(bsdf.inputs['Metallic'].links):material.node_tree.links.remove(link)
        bsdf.inputs['Metallic'].default_value=0
    mask=bpy.data.images.new(asset+'_Mask',width=1024,height=1024,alpha=True)
    mask.colorspace_settings.name='Non-Color';mask.pixels.foreach_set(packed.ravel())
    mask.filepath_raw=str(target/(asset+'_Mask.png'));mask.file_format='PNG';mask.save()
    bpy.data.objects.remove(source,do_unlink=True)
    # Remove unused source images so editable files contain only the mobile textures.
    bpy.ops.outliner.orphans_purge(do_recursive=True)
    lods=[low]
    for level,budget in [(1,1600),(2,1000)]:
        lod=low.copy();lod.data=low.data.copy();bpy.context.collection.objects.link(lod)
        lod.name=asset+'_LOD'+str(level);lod.data.name=lod.name
        decimate(lod,budget);lod.hide_render=True;lod.hide_set(True);lods.append(lod)
    select(low)
    bpy.ops.wm.save_as_mainfile(filepath=str(root/info['cache']))
    info['lod_triangles']=[triangles(o) for o in lods]
    info['method']='Voxel surface reconstruction, UV unwrap, selected-to-active color/normal/ORM bake, decimation'
    info['rebake_seconds']=round(time.time()-start,1)
    info_path.write_text(json.dumps(info,indent=2))
    print('REBAKE_COMPLETE',asset,info['lod_triangles'],flush=True)
