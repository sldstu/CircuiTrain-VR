using System;
using System.IO;
using System.Linq;
using System.Text;
using CircuiTrain.Training;
using CircuiTrain.Tutorial;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace CircuiTrain.EditorTools
{
    /// <summary>
    /// Renders still previews of the Location 1 wiring board and multimeter on Main's real
    /// bench. Nothing is saved: it requires a clean Main and reloads it from disk afterwards.
    /// </summary>
    [InitializeOnLoad]
    public static class LocationOneBoardPreview
    {
        const string Request="Temp/circuitrain-board-preview.request";
        const string Report="Temp/circuitrain-board-preview.txt";
        const string Folder="Docs/Validation/BoardPreview";
        static LocationOneBoardPreview() { EditorApplication.update+=Poll; }

        static void Poll()
        {
            if(!File.Exists(Request) || EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
            File.Delete(Request);
            try { File.WriteAllText(Report,Render()); }
            catch(Exception ex) { File.WriteAllText(Report,"FAILED: "+ex); Debug.LogException(ex); }
        }

        [MenuItem("CircuiTrain/Training/Render Location 1 Board Preview")]
        public static string Render()
        {
            var scene=SceneManager.GetActiveScene();
            if(SceneManager.sceneCount!=1 || scene.path!=TrainingShellMigration.MainPath) throw new InvalidOperationException("Open only Main.");
            if(scene.isDirty) throw new InvalidOperationException("Main has unsaved edits. Nothing was rendered or changed.");
            var log=new StringBuilder();
            GameObject root=null;
            try {
                var room=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<MainWorkshopExperience>(true)).Single();
                var bench=Bounds(room.transform.Find("Repair workbench"));
                var wall=room.transform.Find("Env_Greybox_ToolWorkshop/Wall_Back").GetComponent<Renderer>().bounds;
                var data=new SerializedObject(room);
                var camera=(Camera)data.FindProperty("roomCamera").objectReferenceValue;
                // Park the rest-position tools along the front edge, as board missions do.
                var tools=data.FindProperty("tools");
                for(int i=0;i<tools.arraySize;i++) {
                    var tool=(FocusTarget)tools.GetArrayElementAtIndex(i).objectReferenceValue;
                    var b=Bounds(tool.transform);
                    tool.transform.position+=new Vector3(bench.center.x-.78f+i*.52f,b.center.y,bench.center.z-.43f)-b.center;
                    if(i==1) tool.gameObject.SetActive(false);
                }
                foreach(var name in new[]{"Disconnected practice board","Overhead tool selection and safety target"}) {
                    var legacy=room.transform.Find(name); if(legacy!=null) legacy.gameObject.SetActive(false);
                }
                var destinations=data.FindProperty("destinations");
                for(int i=0;i<destinations.arraySize;i++) { var d=(Transform)destinations.GetArrayElementAtIndex(i).objectReferenceValue; if(d!=null) d.gameObject.SetActive(false); }

                root=new GameObject("Location 1 board preview") { hideFlags=HideFlags.DontSave };
                var boardObject=new GameObject("Wiring board"); boardObject.transform.SetParent(root.transform,false);
                var boardCentre=new Vector3(bench.center.x,bench.max.y+WorkshopWiringBoard.BoardThickness,bench.center.z+.07f);
                boardObject.transform.position=boardCentre;
                var board=boardObject.AddComponent<WorkshopWiringBoard>();
                board.Build(wall.min.z-boardCentre.z);
                var meterObject=new GameObject("Multimeter"); meterObject.transform.SetParent(root.transform,false);
                meterObject.transform.position=new Vector3(bench.center.x-.66f,bench.max.y,bench.center.z+.02f);
                meterObject.transform.rotation=Quaternion.Euler(0,8,0);
                var meter=meterObject.AddComponent<WorkshopMultimeter>(); meter.Build(); meter.Supports.Add(board.PlywoodBounds);
                var sparksObject=new GameObject("Sparks"); sparksObject.transform.SetParent(root.transform,false);
                var sparks=sparksObject.AddComponent<WorkshopSparks>();
                foreach(var t in root.GetComponentsInChildren<Transform>(true)) t.gameObject.hideFlags=HideFlags.DontSave;

                Directory.CreateDirectory(Folder);
                var lookBoard=boardCentre+new Vector3(-.02f,.05f,.04f);
                camera.aspect=16f/9f;

                // 1. Completed, lit board from the gameplay overview.
                var done=WiringBoard.Completed().Power(BreakerState.On,true);
                board.Apply(done); board.SetLamp(done.Analyze().Lit ? 1:0);
                meter.SetMode(MeterMode.Off); meter.RestProbes();
                Shot(camera,lookBoard+new Vector3(0,.95f,-1.02f),lookBoard,44,"01-overview-lit.png",log);

                // 2. Mission start: three ends to prepare, breaker on, lamp off.
                var start=WiringBoard.Completed().Unprepared(BoardPoint.SwIn).Unprepared(BoardPoint.LampL).Unprepared(BoardPoint.LampN).Power(BreakerState.On,false);
                board.Apply(start); board.SetLamp(0);
                Shot(camera,lookBoard+new Vector3(0,.95f,-1.02f),lookBoard,44,"02-overview-unwired.png",log);
                Shot(camera,board.TerminalPosition(BoardPoint.LampL)+new Vector3(.02f,.20f,-.24f),board.TerminalPosition(BoardPoint.LampL)+new Vector3(.02f,.01f,.01f),34,"03-close-unprepared-ends.png",log);

                // 3. Correct terminations up close.
                board.Apply(done); board.SetLamp(1);
                var lamp=(board.TerminalPosition(BoardPoint.LampL)+board.TerminalPosition(BoardPoint.LampN))*.5f;
                Shot(camera,lamp+new Vector3(0,.15f,-.15f),lamp+new Vector3(0,0,.01f),30,"04-close-good-terminations.png",log);

                // 4. Supply panel, breaker and output block.
                var panel=board.SupplyPanel.position;
                Shot(camera,panel+new Vector3(.12f,.12f,-.62f),panel+new Vector3(0,-.07f,-.15f),40,"05-supply-panel.png",log);

                // 5. Over-stripped copper bridging the lamp holder, at the moment of the short.
                var fault=WiringBoard.Completed().Termination(BoardPoint.LampL,StripLength.Long,WireWrap.Clockwise,true,true).Power(BreakerState.On,true);
                var analysis=fault.Analyze();
                log.AppendLine("Fault board: live="+analysis.Live.State+" shortAsWired="+analysis.ShortAsWired+" fault="+analysis.FaultNodeId+" site="+analysis.ShortSite+" exposed="+string.Join(",",analysis.ExposedCopper));
                board.Apply(fault); board.SetLamp(0);
                Shot(camera,lamp+new Vector3(0,.13f,-.14f),lamp+new Vector3(0,0,.01f),30,"06-close-long-strip-bridge.png",log);
                var flash=analysis.ShortSite!=null ? Vector3.Lerp(board.TerminalPosition(analysis.ShortSite.Value),board.TerminalPosition(WiringBoard.Neighbour(analysis.ShortSite.Value)),.5f):lamp;
                sparks.PreviewAt(flash+new Vector3(0,.004f,-.004f),.06f);
                foreach(var system in sparks.GetComponentsInChildren<ParticleSystem>(true)) {
                    var r=system.GetComponent<ParticleSystemRenderer>();
                    log.AppendLine("Particles "+system.name+": "+system.particleCount+" at "+system.transform.position.ToString("F3")+" bounds "+r.bounds.ToString("F3")+" shader "+(r.sharedMaterial!=null && r.sharedMaterial.shader!=null ? r.sharedMaterial.shader.name+" supported="+r.sharedMaterial.shader.isSupported:"none"));
                }
                Shot(camera,lamp+new Vector3(.05f,.12f,-.16f),lamp+new Vector3(0,.01f,.01f),32,"07-short-sparks.png",log);
                sparks.PreviewAt(flash+new Vector3(0,.004f,-.004f),.16f);
                Shot(camera,lamp+new Vector3(-.10f,.16f,-.24f),lamp+new Vector3(0,.02f,.01f),34,"07b-short-sparks-later.png",log);

                // 6. Stray strands and a counter-clockwise hook pushed out from the screw.
                var strands=WiringBoard.Completed().Termination(BoardPoint.LampL,StripLength.Good,WireWrap.Clockwise,true,true,true)
                    .Termination(BoardPoint.OutL,StripLength.Good,WireWrap.CounterClockwise,true,true).Power(BreakerState.Off,true);
                board.Apply(strands); board.SetLamp(0);
                Shot(camera,lamp+new Vector3(0,.13f,-.14f),lamp+new Vector3(0,0,.01f),30,"08-close-stray-strands.png",log);
                var supply=(board.TerminalPosition(BoardPoint.OutL)+board.TerminalPosition(BoardPoint.OutN))*.5f;
                Shot(camera,supply+new Vector3(0,.13f,-.14f),supply+new Vector3(0,0,.01f),30,"09-close-ccw-pushed-out.png",log);

                // 7. Meter checks: proving dead at the supply, then a circuit test through the lamp.
                var dead=WiringBoard.Completed().Power(BreakerState.Off,true);
                board.Apply(dead); board.SetLamp(0);
                var toward=(camera.transform.position-supply).normalized;
                meter.SetMode(MeterMode.AcVolts);
                var reading=dead.Measure(MeterMode.AcVolts,BoardPoint.OutN,BoardPoint.OutL); meter.Show(reading.Display,reading.Beep);
                meter.PlaceProbe(false,board.TerminalPosition(BoardPoint.OutN)+Vector3.up*.002f,new Vector3(-.4f,0,-1));
                meter.PlaceProbe(true,board.TerminalPosition(BoardPoint.OutL)+Vector3.up*.002f,new Vector3(.4f,0,-1));
                log.AppendLine("Dead check reading: "+reading.Display);
                var meterCentre=meter.BodyBounds.center;
                Shot(camera,Vector3.Lerp(meterCentre,supply,.5f)+new Vector3(0,.42f,-.40f),Vector3.Lerp(meterCentre,supply,.5f)+new Vector3(0,0,.02f),40,"10-meter-dead-check.png",log);
                meter.SetMode(MeterMode.Ohms);
                reading=dead.Measure(MeterMode.Ohms,BoardPoint.OutN,BoardPoint.OutL); meter.Show(reading.Display,reading.Beep);
                log.AppendLine("Circuit test reading (switch on, lamp in circuit): "+reading.Display);
                Shot(camera,meterCentre+new Vector3(0,.30f,-.20f),meterCentre+new Vector3(0,0,.01f),34,"11-meter-lamp-ohms.png",log);
                var shorted=dead.Copy().Termination(BoardPoint.LampL,StripLength.Long,WireWrap.Clockwise,true,true);
                reading=shorted.Measure(MeterMode.Ohms,BoardPoint.OutN,BoardPoint.OutL); log.AppendLine("Short test reading: "+reading.Display+" beep="+reading.Beep);
                var loose=dead.Copy().Termination(BoardPoint.OutN,StripLength.Good,WireWrap.CounterClockwise,true,true);
                reading=loose.Measure(MeterMode.Ohms,BoardPoint.OutN,BoardPoint.OutL); log.AppendLine("Open test reading: "+reading.Display);
                log.AppendLine("Rendered "+DateTime.UtcNow.ToString("O"));
                return log.ToString();
            } finally {
                if(root!=null) UnityEngine.Object.DestroyImmediate(root);
                // Temporary preview edits never reach disk: reload the saved scene.
                if(SceneManager.GetActiveScene().isDirty) EditorSceneManager.OpenScene(TrainingShellMigration.MainPath,OpenSceneMode.Single);
            }
        }

        static void Shot(Camera camera,Vector3 position,Vector3 target,float fieldOfView,string file,StringBuilder log)
        {
            camera.transform.SetPositionAndRotation(position,Quaternion.LookRotation(target-position,Vector3.up));
            camera.fieldOfView=fieldOfView;
            var texture=new RenderTexture(1600,900,24,RenderTextureFormat.ARGB32) {antiAliasing=4};
            texture.Create();
            try {
                RenderPipeline.SubmitRenderRequest(camera,new UniversalRenderPipeline.SingleCameraRequest {destination=texture});
                var previous=RenderTexture.active; RenderTexture.active=texture;
                var image=new Texture2D(texture.width,texture.height,TextureFormat.RGB24,false);
                image.ReadPixels(new Rect(0,0,texture.width,texture.height),0,0); image.Apply();
                RenderTexture.active=previous;
                File.WriteAllBytes(Path.Combine(Folder,file),image.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(image);
                log.AppendLine("Wrote "+file);
            } finally { texture.Release(); UnityEngine.Object.DestroyImmediate(texture); }
        }

        static Bounds Bounds(Transform root)
        {
            var renderers=root.GetComponentsInChildren<Renderer>(true); var b=renderers[0].bounds;
            foreach(var renderer in renderers.Skip(1)) b.Encapsulate(renderer.bounds); return b;
        }
    }
}
