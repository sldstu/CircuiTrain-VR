"""Create editable body rigs, skin weights, and basic in-place animation clips."""
import argparse, bpy, json, math, sys
from pathlib import Path
from mathutils import Vector
from mathutils.kdtree import KDTree

parser=argparse.ArgumentParser()
parser.add_argument('--project',required=True)
parser.add_argument('--only',default='')
cfg=parser.parse_args(sys.argv[sys.argv.index('--')+1:])
root=Path(cfg.project)
reports=root/'Docs/AssetReports'

# Joint locations are expressed as fractions of height and follow the supplied silhouettes.
# x positive = the character's left, -Y = forward, +Z = up in Blender.
profiles={
 'aling_kuryenta':dict(hips=.42,chest=.65,neck=.76,head=.80,shoulder=.14,elbow=(.185,.59),wrist=(.205,.42),hand=(.205,.35),knee=.20,leg=.085),
 'engr_volt':dict(hips=.49,chest=.68,neck=.79,head=.83,shoulder=.105,elbow=(.20,.60),wrist=(.275,.46),hand=(.285,.40),knee=.27,leg=.065),
 'kuya_jouel':dict(hips=.45,chest=.65,neck=.77,head=.82,shoulder=.155,elbow=(.215,.58),wrist=(.225,.42),hand=(.225,.36),knee=.24,leg=.09),
 'maam_amparo':dict(hips=.47,chest=.65,neck=.76,head=.81,shoulder=.12,elbow=(.175,.58),wrist=(.21,.44),hand=(.21,.37),knee=.25,leg=.07),
 'manong_ohmar':dict(hips=.44,chest=.63,neck=.75,head=.80,shoulder=.15,elbow=(.195,.56),wrist=(.225,.42),hand=(.225,.35),knee=.23,leg=.09),
 'main_character':dict(hips=.49,chest=.68,neck=.80,head=.84,shoulder=.105,elbow=(.135,.59),wrist=(.15,.45),hand=(.15,.38),knee=.26,leg=.065),
 'lord_overload':dict(hips=.24,chest=.57,neck=.73,head=.78,shoulder=.28,elbow=(.38,.43),wrist=(.415,.32),hand=(.415,.23),knee=.13,leg=.17),
 'archibald_the_arc':dict(hips=.49,chest=.72,neck=.82,head=.88,shoulder=.08,elbow=(.14,.58),wrist=(.19,.46),hand=(.20,.40),knee=.25,leg=.05),
 'madame_short':dict(hips=.25,chest=.41,neck=.48,head=.52,shoulder=.125,elbow=(.23,.46),wrist=(.26,.59),hand=(.27,.64),knee=.13,leg=.075),
 'revvy':dict(hips=.30,chest=.46,neck=.57,head=.63,shoulder=.15,elbow=(.28,.40),wrist=(.35,.49),hand=(.39,.55),knee=.17,leg=.115),
 'the_floater':dict(hips=.28,chest=.52,neck=.63,head=.68,shoulder=.12,elbow=(.14,.45),wrist=(.08,.63),hand=(.075,.69),floating=True),
 'the_phantom_phase':dict(hips=.28,chest=.50,neck=.64,head=.69,shoulder=.14,elbow=(.25,.43),wrist=(.29,.48),hand=(.32,.48),floating=True),
}

def select(obj):
    bpy.ops.object.select_all(action='DESELECT')
    obj.select_set(True)
    bpy.context.view_layer.objects.active=obj

def segment_distance(p,a,b):
    ab=b-a
    t=max(0,min(1,(p-a).dot(ab)/max(ab.length_squared,1e-12)))
    return (p-a-ab*t).length

def create_rig(asset,h,p):
    data=bpy.data.armatures.new(asset+'_Skeleton')
    rig=bpy.data.objects.new('Rig',data)
    bpy.context.collection.objects.link(rig)
    select(rig)
    bpy.ops.object.mode_set(mode='EDIT')
    def bone(name,head,tail,parent=None,deform=True):
        b=data.edit_bones.new(name)
        b.head=Vector(head)*h
        b.tail=Vector(tail)*h
        b.use_deform=deform
        if parent: b.parent=data.edit_bones[parent]
        return b
    bone('Root',(0,0,0),(0,0,.08),deform=False)
    mid=(p['hips']+p['chest'])/2
    bone('Hips',(0,0,p['hips']),(0,0,mid),'Root')
    bone('Spine',(0,0,mid),(0,0,p['chest']),'Hips')
    bone('Chest',(0,0,p['chest']),(0,0,p['neck']),'Spine')
    bone('Neck',(0,0,p['neck']),(0,0,p['head']),'Chest')
    bone('Head',(0,0,p['head']),(0,0,.98),'Neck')
    for side,sign in [('Left',1),('Right',-1)]:
        y=-.10 if asset=='the_floater' else 0
        shoulder=(sign*p['shoulder'],0,p['chest']+.035)
        elbow=(sign*p['elbow'][0],y,p['elbow'][1])
        wrist=(sign*p['wrist'][0],y-.015,p['wrist'][1])
        hand=(sign*p['hand'][0],y-.025,p['hand'][1])
        # Archibald's right arm is raised in the supplied pose.
        if asset=='archibald_the_arc' and side=='Right':
            elbow=(-.14,0,.59); wrist=(-.205,0,.70); hand=(-.23,0,.73)
        bone(side+'Shoulder',(0,0,p['chest']+.025),shoulder,'Chest')
        bone(side+'UpperArm',shoulder,elbow,side+'Shoulder')
        bone(side+'LowerArm',elbow,wrist,side+'UpperArm')
        bone(side+'Hand',wrist,hand,side+'LowerArm')
        if not p.get('floating'):
            x=sign*p['leg']
            bone(side+'UpperLeg',(x,0,p['hips']),(x,-.005,p['knee']),'Hips')
            bone(side+'LowerLeg',(x,-.005,p['knee']),(x,0,.05),side+'UpperLeg')
            bone(side+'Foot',(x,0,.05),(x,-.085,.025),side+'LowerLeg')
    if p.get('floating'):
        bone('Tail',(0,0,p['hips']),(0,.03,.06),'Hips')
    bpy.ops.object.mode_set(mode='OBJECT')
    rig.show_in_front=True
    return rig

def skin(lod,rig,h):
    lod.hide_set(False)
    select(lod)
    rig.select_set(True)
    bpy.context.view_layer.objects.active=rig
    try:
        bpy.ops.object.parent_set(type='ARMATURE_AUTO')
    except RuntimeError:
        pass
    lod.parent=rig
    if not any(m.type=='ARMATURE' for m in lod.modifiers):
        mod=lod.modifiers.new('BodySkin','ARMATURE');mod.object=rig
    deform=[b for b in rig.data.bones if b.use_deform]
    groups={b.name:lod.vertex_groups.get(b.name) or lod.vertex_groups.new(name=b.name) for b in deform}
    fallback=0
    for v in lod.data.vertices:
        weights=[(lod.vertex_groups[g.group],g.weight) for g in v.groups if g.weight>1e-6]
        if not weights:
            fallback+=1
            candidates=sorted([(segment_distance(v.co,b.head_local,b.tail_local),b.name) for b in deform])[:4]
            weights=[(groups[name],1/(dist+.015*h)**4) for dist,name in candidates]
        weights=sorted(weights,key=lambda w:w[1],reverse=True)[:4]
        total=sum(w for _,w in weights)
        for group in lod.vertex_groups: group.remove([v.index])
        for group,w in weights: group.add([v.index],w/total,'REPLACE')
    return fallback

def animate(rig,asset,p,h):
    rig.animation_data_create()
    clips=['Idle','Talk','Acknowledge'] if asset in list(profiles)[:6] else ['Idle','React','Resolved']
    for clip in clips:
        action=bpy.data.actions.new(clip)
        rig.animation_data.action=action
        for frame in range(1,62,5):
            t=(frame-1)/60
            wave=math.sin(t*math.tau)
            pulse=math.sin(t*math.pi)**2
            for b in rig.pose.bones:
                b.rotation_mode='XYZ'
                b.rotation_euler=(0,0,0)
                b.location=(0,0,0)
                b.scale=(1,1,1)
            if p.get('floating') or asset=='revvy': rig.pose.bones['Root'].location.z=.018*h*wave
            rig.pose.bones['Chest'].rotation_euler.x=.012*wave
            rig.pose.bones['Head'].rotation_euler.z=.02*wave
            if clip=='Talk':
                rig.pose.bones['LeftLowerArm'].rotation_euler.x=.18*pulse
                rig.pose.bones['LeftUpperArm'].rotation_euler.z=-.08*pulse
                rig.pose.bones['Head'].rotation_euler.x=.04*math.sin(t*math.tau*2)
            if clip=='Acknowledge': rig.pose.bones['Head'].rotation_euler.x=.12*pulse
            if clip=='React':
                rig.pose.bones['Chest'].rotation_euler.x=-.12*pulse
                rig.pose.bones['Head'].rotation_euler.x=.1*pulse
                for side,sgn in [('Left',1),('Right',-1)]: rig.pose.bones[side+'UpperArm'].rotation_euler.z=.10*sgn*pulse
            if clip=='Resolved':
                rig.pose.bones['Head'].rotation_euler.x=.15*pulse
                rig.pose.bones['Chest'].rotation_euler.x=.06*pulse
            for b in rig.pose.bones:
                b.keyframe_insert('rotation_euler',frame=frame,group=b.name)
                b.keyframe_insert('location',frame=frame,group=b.name)
        action.use_fake_user=True
    rig.animation_data.action=bpy.data.actions.get('Idle')
    bpy.context.scene.render.fps=30
    bpy.context.scene.frame_start=1
    bpy.context.scene.frame_end=61
    bpy.context.scene.frame_set(1)
    return clips

for asset,p in profiles.items():
    if cfg.only and asset not in cfg.only.split(','): continue
    cache=root/'SourceArt/CharactersAndBosses'/asset
    report_path=reports/(asset+'_optimization.json')
    if not report_path.exists(): continue
    info=json.loads(report_path.read_text())
    if max(info['lod_triangles'])>3000: raise RuntimeError(f'{asset}: source optimization has not passed')
    bpy.ops.wm.open_mainfile(filepath=str(cache/'optimized.blend'))
    lods=sorted([o for o in bpy.context.scene.objects if o.type=='MESH'],key=lambda o:o.name)
    h=info['height_m']
    rig=create_rig(asset,h,p)
    fallbacks=[skin(o,rig,h) for o in lods]
    clips=animate(rig,asset,p,h)
    for o in lods:
        o.hide_set(False)
        o.hide_render=False
    select(rig)
    for o in lods:o.select_set(True)
    target=root/Path(info['source']).parent/'Mobile'
    bpy.ops.export_scene.fbx(filepath=str(target/(asset+'_Mobile.fbx')),use_selection=True,object_types={'ARMATURE','MESH'},
        add_leaf_bones=False,axis_forward='-Z',axis_up='Y',apply_unit_scale=True,apply_scale_options='FBX_SCALE_UNITS',
        use_armature_deform_only=False,bake_anim=True,bake_anim_use_nla_strips=False,bake_anim_use_all_actions=True,
        bake_anim_simplify_factor=0,path_mode='STRIP',mesh_smooth_type='FACE')
    for o in lods[1:]:o.hide_render=True;o.hide_set(True)
    bpy.ops.wm.save_as_mainfile(filepath=str(cache/'rigged.blend'))
    checks=[]
    for o in lods:
        invalid=0
        for v in o.data.vertices:
            weights=[g.weight for g in v.groups]
            if not weights or len(weights)>4 or abs(sum(weights)-1)>1e-4:invalid+=1
        if invalid:raise RuntimeError(f'{asset}: {invalid} vertices have invalid weights')
        checks.append({'mesh':o.name,'vertices':len(o.data.vertices),'invalid_weights':invalid})
    info.update({'rig':'Generic body rig','bones':len(rig.data.bones),'clips':clips,'weight_fallback_vertices':fallbacks,'weight_checks':checks,
                 'fbx':str((target/(asset+'_Mobile.fbx')).relative_to(root))})
    (reports/(asset+'_rig.json')).write_text(json.dumps(info,indent=2))
    print('RIGGED',asset,info['bones'],fallbacks,flush=True)
