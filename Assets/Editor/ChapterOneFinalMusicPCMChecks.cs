using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DiviniumShardana.Audio;
using DiviniumShardana.Story;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;
using Phase = DiviniumShardana.Audio.ChapterOneFinalMusic.MusicPhase;

namespace DiviniumShardana.Editor
{
    [InitializeOnLoad]
    public static class ChapterOneFinalMusicPCMChecks
    {
        private const string Key = "divinium.finale.music.pcm";
        [Serializable] private sealed class Sample { public string phase; public float rms, peak; public bool loopWrapped; }
        [Serializable] private sealed class Report { public string status; public bool mixerIsolation; public List<Sample> samples = new List<Sample>(); }
        private static bool Enabled => SessionState.GetBool(Key, false);
        static ChapterOneFinalMusicPCMChecks() { }
        public static void Run()
        {
            if (Application.isBatchMode) throw new InvalidOperationException("Music PCM checks need the real audio backend.");
            SessionState.SetBool(Key, true); SessionState.SetString(Key + "report", JsonUtility.ToJson(new Report()));
            ChapterOneAmbientPCMChecks.Run();
        }
        private static void Require(bool ok, string error) { if (!ok) throw new InvalidOperationException(error); }
        private static float Rms(float[] samples) => Mathf.Sqrt(samples.Sum(v => v * v) / samples.Length);
        private static float ListenerRms()
        { var buffer = new float[2048]; AudioListener.GetOutputData(buffer, 0); return Rms(buffer); }

        internal static IEnumerator Inspect(string name, Phase expected, bool wrap = false)
        {
            if (!Enabled) yield break;
            yield return ChapterOneCrossroadsPlayModeChecks.Delay(1.6f);
            var music = Object.FindFirstObjectByType<ChapterOneFinalMusic>();
            Require(music != null && music.Phase == expected, "Wrong actual music phase: " + name + "/" + music?.Phase);
            var report = JsonUtility.FromJson<Report>(SessionState.GetString(Key + "report", "{}"));
            var result = new Sample { phase = name };
            if (expected != Phase.None)
            {
                if (expected == Phase.ShoreDialogue)
                {
                    // A long reader must hear the real intro handoff and a complete natural loop.
                    yield return ChapterOneCrossroadsPlayModeChecks.Delay(46);
                    Require(AudioSettings.dspTime > music.DialogueLoopStartsAt + 30, "Dialogue did not reach its natural loop wrap.");
                }
                var player = (NarrativeMusicPlayer)new SerializedObject(music).FindProperty("player").objectReferenceValue;
                var source = new[] { player.IntroSource, player.LoopSource }.Single(s => s.clip == music.CurrentCue);
                Require(source.isPlaying && source.outputAudioMixerGroup.name == "Music", "Music is stopped or misrouted: " + name);
                var buffer = new float[2048];
                for (int i = 0; i < 15; i++)
                {
                    source.GetOutputData(buffer, 0); result.rms = Mathf.Max(result.rms, Rms(buffer));
                    result.peak = Mathf.Max(result.peak, buffer.Max(v => Mathf.Abs(v)));
                    yield return ChapterOneCrossroadsPlayModeChecks.Delay(.08f);
                }
                Require(result.rms > .00001f && result.peak < .99f, "Missing or clipped music PCM: " + name);
                if (wrap)
                {
                    Require(source.loop, "Gameplay music must loop: " + name);
                    source.time = source.clip.length - .8f;
                    yield return ChapterOneCrossroadsPlayModeChecks.Delay(1.5f);
                    result.loopWrapped = source.time < 3 && source.isPlaying;
                    Require(result.loopWrapped, "Streaming loop failed: " + name);
                    Require(ListenerRms() > .00001f, "Loop wrap lost the physical output: " + name);
                }
                if (name == "village")
                {
                    var mixer = source.outputAudioMixerGroup.audioMixer;
                    mixer.GetFloat("MusicVolume", out float mv); mixer.GetFloat("SfxVolume", out float sv); mixer.GetFloat("UIVolume", out float uv);
                    try
                    {
                        mixer.SetFloat("SfxVolume", -80); mixer.SetFloat("UIVolume", -80);
                        yield return ChapterOneCrossroadsPlayModeChecks.Delay(.6f);
                        Require(ListenerRms() > .00001f, "Music has no physical output with SFX muted.");
                        mixer.SetFloat("MusicVolume", -80);
                        yield return ChapterOneCrossroadsPlayModeChecks.Delay(.6f);
                        Require(ListenerRms() < .00001f, "Music bypasses its volume control.");
                        mixer.SetFloat("SfxVolume", sv);
                        yield return ChapterOneCrossroadsPlayModeChecks.Delay(.6f);
                        Require(ListenerRms() > .00001f, "Muting music also muted the environment.");
                        report.mixerIsolation = true;
                    }
                    finally { mixer.SetFloat("MusicVolume", mv); mixer.SetFloat("SfxVolume", sv); mixer.SetFloat("UIVolume", uv); }
                }
            }
            else Require(!music.IsPlaying, "Unprepared/completed scene replayed music: " + name);
            report.samples.Add(result); SessionState.SetString(Key + "report", JsonUtility.ToJson(report));
            File.WriteAllText(ChapterOneAlphaClosureBuilder.Evidence + "/FinalMusicProgress.json", JsonUtility.ToJson(report, true));
            Debug.Log("FINAL MUSIC PCM: " + name + " rms=" + result.rms + " wrap=" + result.loopWrapped);
        }

        internal static string Complete(string error)
        {
            if (!Enabled) return error;
            var report = JsonUtility.FromJson<Report>(SessionState.GetString(Key + "report", "{}"));
            bool passed = report.mixerIsolation && new[] { "shore-dialogue", "shore-reveal", "village", "shelter-unprepared", "shelter", "credits", "completed-save" }
                .All(name => report.samples.Any(s => s.phase == name));
            report.status = passed && string.IsNullOrEmpty(error) ? "passed" : "failed";
            File.WriteAllText(ChapterOneAlphaClosureBuilder.Evidence + "/FinalMusicPCM.json", JsonUtility.ToJson(report, true));
            SessionState.SetBool(Key, false);
            return !string.IsNullOrEmpty(error) ? error : passed ? "" : "Incomplete final music PCM verification.";
        }
    }
}
