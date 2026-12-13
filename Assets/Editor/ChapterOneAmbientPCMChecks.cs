using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using DiviniumShardana.Audio;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Settings;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Dialogue;
using DiviniumShardana.World;
using DiviniumShardana.Story;
using DiviniumShardana.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    [InitializeOnLoad]
    public static class ChapterOneAmbientPCMChecks
    {
        private const string Key="divinium.ambient.pcm";
        [Serializable] private sealed class Sample { public string phase;public int audibleFrames;public float maxRms,maxUnexpectedSilenceSeconds;public double firstUtc,lastUtc; }
        [Serializable] private sealed class Report { public string status,diagnostics;public List<Sample> samples=new List<Sample>(); }
        private static readonly PropertyInfo EditorMute=typeof(EditorUtility).GetProperty("audioMasterMute",BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic)
            ??typeof(UnityEditorInternal.InternalEditorUtility).GetProperty("audioMasterMute",BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic);
        private static Report report=new Report();private static int frame=-1;private static float silent;private static bool previousMute;private static double nextReport;
        static ChapterOneAmbientPCMChecks(){EditorApplication.update+=Observe;EditorApplication.playModeStateChanged+=State;}
        public static void Run()
        {SessionState.SetBool(Key,true);SessionState.SetString(Key+"report","{}");if(Application.isBatchMode)ChapterOneAlphaClosurePlayModeChecks.Run();else ChapterOneAlphaClosurePlayModeChecks.RunWithNativeAudio();}
        public static void RunProbe(){SessionState.SetBool(Key+"probe",true);Run();}
        internal static bool IsProbe=>SessionState.GetBool(Key+"probe",false);
        internal static IEnumerator Probe()
        {
            yield return ChapterOneCrossroadsPlayModeChecks.Wait(()=>GameSaveSession.IsGameplayReady&&DialogueController.IsDialogueActive,"Missing shore.",45);
            yield return Inspect("shore");
            yield return ChapterOneAlphaClosurePlayModeChecks.FinishDialogue(ChapterOnePanoramaContentBuilder.DialogueId);
            yield return ChapterOneCrossroadsPlayModeChecks.Wait(()=>Object.FindFirstObjectByType<ChapterOneTerritoryStage>()?.IsShore==false&&DialogueController.IsDialogueActive,"Missing village.",90);
            yield return Inspect("village");
            yield return ChapterOneAlphaClosurePlayModeChecks.FinishDialogue(ChapterOneCrossroadsContentBuilder.SightId);
            yield return ChapterOneAlphaClosurePlayModeChecks.Walk(new Vector3(23,0,3));
            yield return ChapterOneAlphaClosurePlayModeChecks.Walk(new Vector3(18.52f,0,-14.86f));
            Object.FindFirstObjectByType<StorySceneExitInteractable>().Interact(Object.FindFirstObjectByType<PlayerMotor>().gameObject);
            yield return ChapterOneCrossroadsPlayModeChecks.Wait(()=>SceneManager.GetActiveScene().name=="Chapter01_SaDomu"&&GameSaveSession.IsGameplayReady&&!LoadingScreen.IsLoading,"Missing house.",60);
            yield return Inspect("house");
        }
        private static IEnumerator Inspect(string phase)
        {
            yield return ChapterOneCrossroadsPlayModeChecks.Delay(3);
            var sounds=Object.FindObjectsByType<WorldAmbienceAudio>(FindObjectsSortMode.None);
            foreach(var sound in sounds)
            {
                var s=sound.Source;var samples=new float[1024];s.GetOutputData(samples,0);
                var mixer=s.outputAudioMixerGroup.audioMixer;
                string parameters=string.Join(";",new[]{"MasterVolume","SfxVolume","UIVolume","DynamicRangeThreshold","DynamicRangeMakeupGain"}.Select(k=>{mixer.GetFloat(k,out float value);return k+"="+value;}));
                string info=phase+" "+s.name+" rms="+Mathf.Sqrt(samples.Sum(v=>v*v)/samples.Length)+" loaded="+s.clip?.loadState+" samples="+s.timeSamples+" virtual="+s.isVirtual+" spatial="+s.spatialBlend+" mute="+s.mute+" volume="+s.volume+" "+parameters;
                Debug.Log("AMBIENT PROBE: "+info);
                File.AppendAllText(ChapterOneAlphaClosureBuilder.Evidence+"/Probe.txt",info+"\n");
            }
            File.AppendAllText(ChapterOneAlphaClosureBuilder.Evidence+"/Probe.txt","listeners="+string.Join(";",Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None).Select(l=>l.name+":"+l.enabled))+" editorMute="+EditorMute?.GetValue(null)+"\n");
            yield return ChapterOneCrossroadsPlayModeChecks.Delay(3);
        }
        private static void State(PlayModeStateChange state)
        {
            if(!SessionState.GetBool(Key,false))return;
            if(state==PlayModeStateChange.EnteredPlayMode)
            {report=new Report();silent=0;frame=-1;if(EditorMute!=null){previousMute=(bool)EditorMute.GetValue(null);SessionState.SetBool(Key+"mute",previousMute);EditorMute.SetValue(null,false);}}
        }
        private static void Observe()
        {
            if(!SessionState.GetBool(Key,false)||!EditorApplication.isPlaying||frame==Time.frameCount)return;
            frame=Time.frameCount;
            if(!GameSaveSession.IsGameplayReady||LoadingScreen.IsLoading||ChapterOneEndingDirector.IsOpen){silent=0;return;}
            var sounds=Object.FindObjectsByType<WorldAmbienceAudio>(FindObjectsSortMode.None);
            bool expected=sounds.Any(s=>s.TargetVolume>.002f&&s.Source!=null&&s.Source.volume>.002f&&s.Source.isPlaying);
            if(!expected){silent=0;return;}
            string phase=SceneManager.GetActiveScene().name=="Chapter01_SaDomu"?"house":Object.FindFirstObjectByType<ChapterOneTerritoryStage>()?.IsShore==true?"shore":"village";
            var sample=report.samples.SingleOrDefault(s=>s.phase==phase);if(sample==null){sample=new Sample{phase=phase};report.samples.Add(sample);}
            sample.lastUtc=DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()/1000d;if(sample.firstUtc==0)sample.firstUtc=sample.lastUtc;
            var buffer=new float[1024];AudioListener.GetOutputData(buffer,0);
            float rms=Mathf.Sqrt(buffer.Sum(v=>v*v)/buffer.Length);sample.maxRms=Mathf.Max(sample.maxRms,rms);
            // A sampled zero buffer does not prove silence throughout a preceding scene-load stall.
            if(rms>.00001f){sample.audibleFrames++;silent=0;}else silent+=Mathf.Min(.1f,Time.unscaledDeltaTime);
            sample.maxUnexpectedSilenceSeconds=Mathf.Max(sample.maxUnexpectedSilenceSeconds,silent);
            if(silent>2)report.diagnostics="listener="+AudioListener.volume+"/"+AudioListener.pause+" focusMute="+AccessibilityRuntimeController.IsAudioMutedForFocus+" sources="+string.Join(";",sounds.Select(s=>s.name+":"+s.Source.volume+":"+s.Source.isPlaying));
            SessionState.SetString(Key+"report",JsonUtility.ToJson(report));
            if(EditorApplication.timeSinceStartup>=nextReport){nextReport=EditorApplication.timeSinceStartup+3;File.WriteAllText(ChapterOneAlphaClosureBuilder.Evidence+"/AmbientProgress.json",JsonUtility.ToJson(report,true));}
        }
        public static string Complete(string error)
        {
            if(!SessionState.GetBool(Key,false))return error;
            report=JsonUtility.FromJson<Report>(SessionState.GetString(Key+"report","{}"));
            bool pass=new[]{"shore","village","house"}.All(p=>report.samples.Any(s=>s.phase==p&&s.audibleFrames>5&&s.maxUnexpectedSilenceSeconds<2));
            report.status=pass&&string.IsNullOrEmpty(error)?"passed":"failed";
            File.WriteAllText(ChapterOneAlphaClosureBuilder.Evidence+"/AmbientPCM.json",JsonUtility.ToJson(report,true));
            if(EditorMute!=null)EditorMute.SetValue(null,SessionState.GetBool(Key+"mute",false));SessionState.SetBool(Key,false);SessionState.SetBool(Key+"probe",false);
            return !string.IsNullOrEmpty(error)?error:pass?string.Empty:"Environmental audio has missing PCM: "+report.diagnostics;
        }
    }
}
