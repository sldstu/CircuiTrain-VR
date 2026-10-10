using System;
using System.IO;
using System.Linq;
using System.Reflection;
using CircuiTrain.Training;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;

namespace CircuiTrain.Editor
{
    /// <summary>Builds the permanent sound bank without rebuilding or altering Main.</summary>
    [InitializeOnLoad]
    public static class MainMissionAudioSetup
    {
        const string Request="Temp/circuitrain-mission-audio.request";
        const string Report="Temp/circuitrain-mission-audio.txt";
        const string Folder="Assets/_CircuiTrain/Resources/WorkshopAudio/";
        static MainMissionAudioSetup() { EditorApplication.update+=Poll; }
        static void Poll()
        {
            if(!File.Exists(Request) || EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
            File.Delete(Request);
            try { Setup(); } catch(Exception ex) { File.WriteAllText(Report,ex.ToString()); Debug.LogException(ex); }
        }
        [MenuItem("CircuiTrain/Main/Set up mission sounds")]
        public static void Setup()
        {
            var clips=Enum.GetNames(typeof(WorkshopCue)).Select(name=> {
                string path=Folder+name+".wav";
                AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
                var importer=AssetImporter.GetAtPath(path) as AudioImporter;
                if(importer==null) throw new InvalidOperationException("Missing original cue: "+path);
                importer.forceToMono=true;
                var settings=importer.defaultSampleSettings;
                settings.loadType=AudioClipLoadType.DecompressOnLoad;
                settings.preloadAudioData=true;
                settings.compressionFormat=AudioCompressionFormat.PCM;
                importer.defaultSampleSettings=settings; importer.SaveAndReimport();
                return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            }).ToArray();
            var mixer=AssetDatabase.LoadAssetAtPath<AudioMixer>("Assets/_CircuiTrain/Audio/CircuiTrainMixer.mixer");
            var bus=mixer?.FindMatchingGroups("SFX").FirstOrDefault();
            if(bus==null || clips.Any(c=>c==null)) throw new InvalidOperationException("Missing workshop clips or SFX mixer group.");
            string bankPath=Folder+"WorkshopSoundBank.asset";
            var bank=AssetDatabase.LoadAssetAtPath<WorkshopSoundBank>(bankPath);
            if(bank==null) { bank=ScriptableObject.CreateInstance<WorkshopSoundBank>(); AssetDatabase.CreateAsset(bank,bankPath); }
            bank.clips=clips; bank.effectsBus=bus; bank.volume=.8f;
            EditorUtility.SetDirty(bank); AssetDatabase.SaveAssets();
            // Restore audible Game preview when the Editor's preview mute caused the reported silence.
            var mute=typeof(EditorUtility).GetProperty("audioMasterMute",BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static);
            string preview="preview mute API unavailable";
            if(mute?.PropertyType==typeof(bool) && mute.CanRead && mute.CanWrite) {
                bool wasMuted=(bool)mute.GetValue(null); mute.SetValue(null,false);
                preview="Editor preview mute was "+wasMuted+"; now false";
            }
            File.WriteAllText(Report,DateTime.UtcNow.ToString("O")+"\n14 original clips, permanent Resources bank, SFX bus. "+preview+"\n");
        }
    }
}
