using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CircuiTrain.Training;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace CircuiTrain.EditorTools
{
    /// <summary>Explicitly authors new clips for the existing Generic body rig. Does not modify the source prefab.</summary>
    public static class MadameShortAnimationBuilder
    {
        public const string Folder="Assets/_CircuiTrain/Resources/Characters/MadameShort";
        public const string ControllerPath=Folder+"/MadameShortPerformance.controller";
        const string PrefabPath="Assets/_CircuiTrain/Prefabs/Bosses/madame_short.prefab";
        [Serializable] sealed class ClipCheck { public string reaction; public float seconds,maximumMeshDisplacement; public int jointBindings; }
        [Serializable] sealed class Report {
            public string source=PrefabPath,controller=ControllerPath,rig="Generic body rig; no facial, jaw or finger controls";
            public int boundJoints;
            public bool distinctSkeletalPerformances;
            public float minimumPairwiseMeshDifference;
            public List<ClipCheck> clips=new List<ClipCheck>();
        }

        [MenuItem("CircuiTrain/Characters/Build Madame Short performance")]
        public static void Build()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play Mode before authoring boss clips.");
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if(prefab==null) throw new InvalidOperationException("The reviewed Madame Short prefab is missing.");
            EnsureFolder(Folder);
            var model=UnityEngine.Object.Instantiate(prefab);
            model.hideFlags=HideFlags.HideAndDontSave;
            try {
                foreach(var animator in model.GetComponentsInChildren<Animator>(true)) animator.enabled=false;
                var bones=model.GetComponentsInChildren<Transform>(true);
                var relevant=bones.Where(b=>MadameShortMotion.JointNames.Contains(b.name)).ToArray();
                if(relevant.Length<8 || !relevant.Any(b=>b.name=="Chest") || !relevant.Any(b=>b.name=="Head"))
                    throw new InvalidOperationException("The supplied body rig is missing the joints needed for distinct reactions.");
                var skin=model.GetComponentsInChildren<SkinnedMeshRenderer>(true).FirstOrDefault();
                if(skin==null) throw new InvalidOperationException("The supplied Madame Short model has no skinned geometry.");
                var bounds=skin.bounds;
                foreach(var renderer in model.GetComponentsInChildren<Renderer>(true)) bounds.Encapsulate(renderer.bounds);
                float height=Mathf.Max(.1f,bounds.size.y/Mathf.Max(.0001f,Mathf.Abs(model.transform.lossyScale.y)));
                var clips=new Dictionary<BossReaction,AnimationClip>();
                foreach(BossReaction reaction in Enum.GetValues(typeof(BossReaction))) {
                    var path=Folder+"/"+reaction+".anim";
                    var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
                    if(clip==null) { clip=new AnimationClip(); AssetDatabase.CreateAsset(clip,path); }
                    clip.ClearCurves(); clip.name=reaction.ToString(); clip.frameRate=30; clip.legacy=false;
                    clip.wrapMode=MadameShortMotion.Loops(reaction) ? WrapMode.Loop:WrapMode.ClampForever;
                    foreach(var bone in relevant) AuthorJoint(clip,model.transform,bone,reaction,height);
                    clip.EnsureQuaternionContinuity();
                    var settings=AnimationUtility.GetAnimationClipSettings(clip);
                    settings.loopTime=MadameShortMotion.Loops(reaction);
                    settings.loopBlend=settings.loopTime;
                    AnimationUtility.SetAnimationClipSettings(clip,settings);
                    EditorUtility.SetDirty(clip); clips.Add(reaction,clip);
                }
                var controller=AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
                if(controller==null) controller=AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
                var machine=controller.layers[0].stateMachine;
                foreach(var state in machine.states) machine.RemoveState(state.state);
                foreach(var transition in machine.anyStateTransitions) machine.RemoveAnyStateTransition(transition);
                controller.parameters=new[] { new AnimatorControllerParameter { name="Reaction",type=AnimatorControllerParameterType.Int,defaultInt=0 } };
                foreach(var pair in clips) {
                    var state=machine.AddState(pair.Key.ToString()); state.motion=pair.Value; state.writeDefaultValues=false;
                    if(pair.Key==BossReaction.Idle) machine.defaultState=state;
                    var transition=machine.AddAnyStateTransition(state);
                    transition.hasExitTime=false; transition.hasFixedDuration=true; transition.duration=.12f;
                    transition.canTransitionToSelf=false;
                    transition.AddCondition(AnimatorConditionMode.Equals,(int)pair.Key,"Reaction");
                }
                var report=Validate(model,relevant,skin,clips,height);
                Directory.CreateDirectory("Docs/Validation");
                File.WriteAllText("Docs/Validation/MadameShortAnimation.json",JsonUtility.ToJson(report,true));
                EditorUtility.SetDirty(controller); AssetDatabase.SaveAssets();
                Debug.Log("Madame Short: six authored skeletal performances, "+relevant.Length+" bound joints, original prefab preserved.");
            }
            finally { UnityEngine.Object.DestroyImmediate(model); }
        }

        static void AuthorJoint(AnimationClip clip,Transform model,Transform bone,BossReaction reaction,float height)
        {
            string path=AnimationUtility.CalculateTransformPath(bone,model);
            float duration=MadameShortMotion.Duration(reaction);
            int count=Mathf.CeilToInt(duration*30)+1;
            var curves=Enumerable.Range(0,7).Select(_=>new AnimationCurve()).ToArray();
            Quaternion previous=bone.localRotation;
            for(int frame=0;frame<count;frame++) {
                float time=Mathf.Min(frame/30f,duration);
                Quaternion rotation=bone.localRotation*Quaternion.Euler(MadameShortMotion.Rotation(bone.name,reaction,time));
                if(Quaternion.Dot(previous,rotation)<0) rotation=new Quaternion(-rotation.x,-rotation.y,-rotation.z,-rotation.w);
                previous=rotation;
                var space=bone.parent==null ? model.localToWorldMatrix:bone.parent.worldToLocalMatrix*model.localToWorldMatrix;
                Vector3 position=bone.localPosition+space.MultiplyVector(MadameShortMotion.Position(bone.name,reaction,time,height));
                float[] values={rotation.x,rotation.y,rotation.z,rotation.w,position.x,position.y,position.z};
                for(int axis=0;axis<values.Length;axis++) curves[axis].AddKey(time,values[axis]);
            }
            string[] properties={"m_LocalRotation.x","m_LocalRotation.y","m_LocalRotation.z","m_LocalRotation.w","m_LocalPosition.x","m_LocalPosition.y","m_LocalPosition.z"};
            for(int axis=0;axis<properties.Length;axis++) {
                for(int key=0;key<curves[axis].length;key++) {
                    AnimationUtility.SetKeyLeftTangentMode(curves[axis],key,AnimationUtility.TangentMode.Linear);
                    AnimationUtility.SetKeyRightTangentMode(curves[axis],key,AnimationUtility.TangentMode.Linear);
                }
                AnimationUtility.SetEditorCurve(clip,EditorCurveBinding.FloatCurve(path,typeof(Transform),properties[axis]),curves[axis]);
            }
        }
        static Report Validate(GameObject model,Transform[] bones,SkinnedMeshRenderer skin,Dictionary<BossReaction,AnimationClip> clips,float height)
        {
            var report=new Report { boundJoints=bones.Length,minimumPairwiseMeshDifference=float.MaxValue };
            var rotations=bones.Select(b=>b.localRotation).ToArray();
            var positions=bones.Select(b=>b.localPosition).ToArray();
            var mesh=new Mesh();
            var samples=new List<Vector3[]>();
            try {
                skin.BakeMesh(mesh); var rest=mesh.vertices;
                foreach(var pair in clips) {
                    for(int i=0;i<bones.Length;i++) { bones[i].localRotation=rotations[i]; bones[i].localPosition=positions[i]; }
                    float sample=pair.Key==BossReaction.Idle ? .25f:pair.Key==BossReaction.Hurt ? .18f:
                        pair.Key==BossReaction.Defeat ? .86f:.48f;
                    pair.Value.SampleAnimation(model,pair.Value.length*sample);
                    skin.BakeMesh(mesh); var pose=mesh.vertices;
                    float distance=0;
                    for(int i=0;i<rest.Length;i++) distance=Mathf.Max(distance,Vector3.Distance(rest[i],pose[i]));
                    if(distance<.0001f*height || distance>.75f*height)
                        throw new InvalidOperationException(pair.Key+" skeletal mesh displacement is implausible: "+distance);
                    report.clips.Add(new ClipCheck { reaction=pair.Key.ToString(),seconds=pair.Value.length,maximumMeshDisplacement=distance,jointBindings=bones.Length });
                    samples.Add(pose);
                }
                for(int a=0;a<samples.Count;a++) for(int b=a+1;b<samples.Count;b++) {
                    float maximum=0;
                    for(int vertex=0;vertex<samples[a].Length;vertex++) maximum=Mathf.Max(maximum,Vector3.Distance(samples[a][vertex],samples[b][vertex]));
                    report.minimumPairwiseMeshDifference=Mathf.Min(report.minimumPairwiseMeshDifference,maximum);
                }
                report.distinctSkeletalPerformances=report.minimumPairwiseMeshDifference>.001f*height;
                if(!report.distinctSkeletalPerformances) throw new InvalidOperationException("Two boss reactions produce indistinguishable mesh poses.");
                return report;
            }
            finally {
                UnityEngine.Object.DestroyImmediate(mesh);
                for(int i=0;i<bones.Length;i++) { bones[i].localRotation=rotations[i]; bones[i].localPosition=positions[i]; }
            }
        }
        static void EnsureFolder(string path)
        {
            if(AssetDatabase.IsValidFolder(path)) return;
            int slash=path.LastIndexOf('/');
            EnsureFolder(path.Substring(0,slash)); AssetDatabase.CreateFolder(path.Substring(0,slash),path.Substring(slash+1));
        }
    }
}
