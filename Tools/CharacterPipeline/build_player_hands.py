"""Extract the first-person forearms from the source before reducing their geometry."""
import bpy, bmesh, sys, json
from pathlib import Path
from mathutils import Vector
root=Path(sys.argv[sys.argv.index('--')+1])
sys.path.insert(0,str(root/'Tools/CharacterPipeline'))
sys.argv=['build_player_hands.py','--','--project',str(root),'--only','__helpers__']
from optimize_models import decimate, triangles, select
from rig_models import create_rig, skin, animate, profiles

info=json.loads((root/'Docs/AssetReports/main_character_optimization.json').read_text())
source=root/info['source']
target=source.parent/'Mobile'
cache=root/'SourceArt/CharactersAndBosses/main_character_hands'
cache.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=str(source))
mesh=next(o for o in bpy.context.scene.objects if o.type=='MESH')
select(mesh)
world=mesh.matrix_world.copy();mesh.parent=None;mesh.matrix_world=world
bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
lo=Vector([min(v.co[k] for v in mesh.data.vertices) for k in range(3)])
hi=Vector([max(v.co[k] for v in mesh.data.vertices) for k in range(3)])
h=1.75
offset=Vector(((lo.x+hi.x)/2,(lo.y+hi.y)/2,lo.z))
scale=h/(hi.z-lo.z)
for v in mesh.data.vertices:v.co=(v.co-offset)*scale
bm=bmesh.new();bm.from_mesh(mesh.data)
remove=[v for v in bm.verts if abs(v.co.x)/h<.108 or v.co.z/h>.60 or v.co.z/h<.35]
bmesh.ops.delete(bm,geom=remove,context='VERTS')
bm.to_mesh(mesh.data);bm.free()
if triangles(mesh)<1000: raise RuntimeError('Forearm selection unexpectedly empty')
decimate(mesh,2800)
mesh.name='main_character_Hands_LOD0';mesh.data.name=mesh.name
# Use the optimized shared textures, not the 4K source copies.
for material in mesh.data.materials:
    for node in material.node_tree.nodes:
        if node.type=='TEX_IMAGE' and node.image:
            name=node.image.name.lower()
            role='Normal' if 'normal' in name else ('BaseColor' if 'base' in name else 'ORM')
            node.image=bpy.data.images.load(str(target/('main_character_'+role+'.png')),check_existing=True)
            if role!='BaseColor':node.image.colorspace_settings.name='Non-Color'
lods=[mesh]
for n,budget in [(1,1600),(2,1000)]:
    lod=mesh.copy();lod.data=mesh.data.copy();bpy.context.collection.objects.link(lod)
    lod.name='main_character_Hands_LOD'+str(n);lod.data.name=lod.name
    decimate(lod,budget);lods.append(lod)
rig=create_rig('main_character',h,profiles['main_character'])
fallbacks=[skin(o,rig,h) for o in lods]
clips=animate(rig,'main_character',profiles['main_character'],h)
select(rig)
for o in lods:o.select_set(True)
bpy.ops.export_scene.fbx(filepath=str(target/'main_character_Hands_Mobile.fbx'),use_selection=True,object_types={'ARMATURE','MESH'},
    add_leaf_bones=False,axis_forward='-Z',axis_up='Y',apply_unit_scale=True,apply_scale_options='FBX_SCALE_UNITS',
    use_armature_deform_only=False,bake_anim=True,bake_anim_use_nla_strips=False,bake_anim_use_all_actions=True,
    bake_anim_simplify_factor=0,path_mode='STRIP',mesh_smooth_type='FACE')
for o in lods[1:]:o.hide_render=True;o.hide_set(True)
bpy.ops.wm.save_as_mainfile(filepath=str(cache/'rigged.blend'))
(root/'Docs/AssetReports/player_hands.json').write_text(json.dumps({'triangles':[triangles(o) for o in lods],'bones':len(rig.data.bones),'fallback_vertices':fallbacks,'selection':'Forearms and hands only; source mesh cropped before reduction'},indent=2))
print('PLAYER_HANDS_COMPLETE',flush=True)
