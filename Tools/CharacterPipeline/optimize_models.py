"""Non-destructive Blender source-to-mobile conversion; see README.md for invocation."""
import argparse, bpy, bmesh, json, math, sys, time, hashlib
from pathlib import Path
from mathutils import Vector
import numpy as np

args=argparse.ArgumentParser()
args.add_argument('--project',required=True)
args.add_argument('--only',default='')
cfg=args.parse_args(sys.argv[sys.argv.index('--')+1:])
root=Path(cfg.project)
reports=root/'Docs/AssetReports'
reports.mkdir(parents=True,exist_ok=True)
heights={'aling_kuryenta':1.58,'engr_volt':1.78,'kuya_jouel':1.80,'maam_amparo':1.62,'manong_ohmar':1.70,'main_character':1.75,
         'archibald_the_arc':2.30,'lord_overload':1.90,'madame_short':1.35,'revvy':1.15,'the_floater':1.35,'the_phantom_phase':1.55}

def select(obj):
    bpy.ops.object.select_all(action='DESELECT')
    obj.select_set(True)
    bpy.context.view_layer.objects.active=obj

def triangles(obj):
    obj.data.calc_loop_triangles()
    return len(obj.data.loop_triangles)

def decimate(obj,target):
    select(obj)
    # Tripo exports split vertices on UV/normal seams. Weld spatial duplicates;
    # UV coordinates live on face loops and remain intact across these seams.
    bm=bmesh.new()
    bm.from_mesh(obj.data)
    bmesh.ops.remove_doubles(bm,verts=list(bm.verts),dist=0.0001)
    bmesh.ops.dissolve_degenerate(bm,dist=0.000001,edges=list(bm.edges))
    bm.to_mesh(obj.data)
    bm.free()
    count=triangles(obj)
    if count>target:
        mod=obj.modifiers.new('MobileReduction','DECIMATE')
        mod.ratio=(target-8)/count
        mod.use_collapse_triangulate=True
        bpy.ops.object.modifier_apply(modifier=mod.name)
    # Explicit triangulation makes Blender and Unity budgets agree.
    mod=obj.modifiers.new('ExportTriangles','TRIANGULATE')
    bpy.ops.object.modifier_apply(modifier=mod.name)
    for p in obj.data.polygons: p.use_smooth=True
    if triangles(obj)>2800: raise RuntimeError(f'{obj.name}: cannot meet gameplay triangle budget; got {triangles(obj)}')
    if triangles(obj)>target: print('LOD_SILHOUETTE_FLOOR',obj.name,target,triangles(obj),flush=True)

files=sorted((root/'Assets/_CircuiTrain/Art/Characters').rglob('*.glb'))+sorted((root/'Assets/_CircuiTrain/Art/Bosses').rglob('*.glb'))
for source in files:
    asset=source.stem
    if cfg.only and asset not in cfg.only.split(','): continue
    target=source.parent/'Mobile'
    target.mkdir(exist_ok=True)
    cache=root/'SourceArt/CharactersAndBosses'/asset
    cache.mkdir(parents=True,exist_ok=True)
    start=time.time()
    print('START',asset,flush=True)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=str(source))
    meshes=[o for o in bpy.context.scene.objects if o.type=='MESH']
    if len(meshes)!=1: raise RuntimeError(f'{asset}: review required for {len(meshes)} meshes')
    obj=meshes[0]
    select(obj)
    world=obj.matrix_world.copy()
    obj.parent=None
    obj.matrix_world=world
    bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
    points=[Vector(p) for p in obj.bound_box]
    lo=Vector([min(v[k] for v in points) for k in range(3)])
    hi=Vector([max(v[k] for v in points) for k in range(3)])
    scale=heights[asset]/(hi.z-lo.z)
    offset=Vector(((lo.x+hi.x)*.5,(lo.y+hi.y)*.5,lo.z))
    for v in obj.data.vertices: v.co=(v.co-offset)*scale
    source_count=triangles(obj)
    material=obj.data.materials[0]
    textures={}
    for node in material.node_tree.nodes:
        if node.type!='TEX_IMAGE' or not node.image: continue
        im=node.image
        name=im.name.lower()
        role='BaseColor' if ('base' in name or 'color' in name or 'albedo' in name) else ('Normal' if 'normal' in name else 'ORM')
        if role in textures: raise RuntimeError(f'Unrecognized texture mapping {im.name}')
        original=list(im.size)
        factor=min(1.0,1024/max(im.size))
        if factor<1: im.scale(round(im.size[0]*factor),round(im.size[1]*factor))
        im.filepath_raw=str(target/(asset+'_'+role+'.png'))
        im.file_format='PNG'
        im.save()
        textures[role]={'source_size':original,'size':list(im.size),'file':str(Path(im.filepath_raw).relative_to(root))}
        if role=='ORM':
            pixels=np.empty(im.size[0]*im.size[1]*4,dtype=np.float32)
            im.pixels.foreach_get(pixels)
            pixels=pixels.reshape((-1,4))
            packed=np.ones_like(pixels)
            packed[:,0]=pixels[:,2] # glTF metallic B -> Unity metallic R
            packed[:,1]=pixels[:,0] # glTF AO R -> Unity occlusion G
            packed[:,2]=0
            packed[:,3]=1-pixels[:,1] # roughness -> smoothness
            unity=bpy.data.images.new(asset+'_Mask',width=im.size[0],height=im.size[1],alpha=True)
            unity.colorspace_settings.name='Non-Color'
            unity.pixels.foreach_set(packed.ravel())
            unity.filepath_raw=str(target/(asset+'_Mask.png'))
            unity.file_format='PNG'
            unity.save()
            textures['Mask']={'size':list(unity.size),'file':str(Path(unity.filepath_raw).relative_to(root))}
    print('TEXTURES',asset,textures,flush=True)
    decimate(obj,2800)
    obj.name=asset+'_LOD0'
    obj.data.name=obj.name
    lods=[obj]
    for level,budget in [(1,1600),(2,1000)]:
        lod=obj.copy()
        lod.data=obj.data.copy()
        bpy.context.collection.objects.link(lod)
        lod.name=asset+'_LOD'+str(level)
        lod.data.name=lod.name
        decimate(lod,budget)
        lod.hide_render=True
        lod.hide_set(True)
        lods.append(lod)
    select(obj)
    bpy.ops.wm.save_as_mainfile(filepath=str(cache/'optimized.blend'))
    record={'id':asset,'source':str(source.relative_to(root)),'source_sha256':hashlib.sha256(source.read_bytes()).hexdigest(),
            'source_triangles':source_count,'lod_triangles':[triangles(o) for o in lods], 'height_m':heights[asset],
            'textures':textures,'cache':str((cache/'optimized.blend').relative_to(root)),'seconds':round(time.time()-start,1)}
    (reports/(asset+'_optimization.json')).write_text(json.dumps(record,indent=2))
    print('COMPLETE',json.dumps(record),flush=True)
