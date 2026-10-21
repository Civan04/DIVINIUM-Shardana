using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using DiviniumShardana.Settings;
using DiviniumShardana.Story;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    [InitializeOnLoad]
    public static class PrologueMusicPlayModeSmokeTest
    {
        private const string Key = "divinium.prologue_music_smoke.";
        private static Stack<IEnumerator> checks;
        private static double deadline;
        private static float oldVolume;
        private static bool oldPause;
        private static GameSettingsData oldSettings;
        private static readonly PropertyInfo EditorMute = typeof(EditorUtility)
            .GetProperty("audioMasterMute", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
            ?? typeof(UnityEditorInternal.InternalEditorUtility)
                .GetProperty("audioMasterMute", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
        private static bool oldEditorMute;

        static PrologueMusicPlayModeSmokeTest() => EditorApplication.playModeStateChanged += OnState;

        public static void RunFromCommandLine()
        {
            if (Application.companyName != "Divinium Save Verification")
                throw new InvalidOperationException("Run only in the isolated verification project.");
            SessionState.SetBool(Key + "running", true);
            SessionState.EraseString(Key + "error");
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
            EditorApplication.EnterPlaymode();
        }

        private static void OnState(PlayModeStateChange state)
        {
            if (!SessionState.GetBool(Key + "running", false)) return;
            if (state == PlayModeStateChange.EnteredPlayMode)
            {
                oldVolume = AudioListener.volume; oldPause = AudioListener.pause;
                SessionState.SetBool(Key + "signalVerified", false);
                if (EditorMute != null)
                {
                    oldEditorMute = (bool)EditorMute.GetValue(null);
                    EditorMute.SetValue(null, false);
                    Debug.Log("UNITY EDITOR MUTE BEFORE TEST: " + oldEditorMute);
                }
                oldSettings = GameSettingsStore.Load();
                var testSettings = GameSettingsStore.Load();
                testSettings.muteAudioWhenUnfocused = false;
                testSettings.autoAdvanceNarrativeSequences = false;
                GameSettingsStore.Save(testSettings);
                AccessibilityRuntimeController.Apply(testSettings);
                AudioListener.volume = 1; AudioListener.pause = false;
                deadline = EditorApplication.timeSinceStartup + 180;
                checks = new Stack<IEnumerator>(); checks.Push(Check()); EditorApplication.update += Tick;
            }
            if (state == PlayModeStateChange.EnteredEditMode)
            {
                SessionState.SetBool(Key + "running", false);
                string error = SessionState.GetString(Key + "error", "");
                Debug.Log(string.IsNullOrEmpty(error) ? "PROLOGUE MUSIC PLAY MODE PASSED: actual intro/loop DSP progression, all 12 slides without restart, wrap, mixer parameters, completion, Skip, cancel, disable, silent replay. Output mute signal verified=" + SessionState.GetBool(Key + "signalVerified", false) : "PROLOGUE MUSIC FAILED: " + error);
                EditorApplication.Exit(string.IsNullOrEmpty(error) ? 0 : 1);
            }
        }

        private static void Tick()
        {
            try
            {
                Require(EditorApplication.timeSinceStartup < deadline, "Music smoke timed out.");
                if (checks.Count > 0)
                {
                    var current = checks.Peek();
                    if (current.MoveNext())
                    {
                        if (current.Current is IEnumerator child) checks.Push(child);
                        return;
                    }
                    (checks.Pop() as IDisposable)?.Dispose();
                    if (checks.Count > 0) return;
                }
                Finish();
            }
            catch (Exception exception)
            {
                SessionState.SetString(Key + "error", exception.ToString()); Debug.LogException(exception); Finish();
            }
        }

        private static void Finish()
        {
            while (checks != null && checks.Count > 0) (checks.Pop() as IDisposable)?.Dispose();
            checks = null;
            if (oldSettings != null)
            {
                GameSettingsStore.Save(oldSettings); AccessibilityRuntimeController.Apply(oldSettings);
                oldSettings = null;
            }
            AudioListener.volume = oldVolume; AudioListener.pause = oldPause;
            if (EditorMute != null) EditorMute.SetValue(null, oldEditorMute);
            EditorApplication.update -= Tick; EditorApplication.ExitPlaymode();
        }

        private static IEnumerator Check()
        {
            new GameObject("Music test listener", typeof(Camera), typeof(AudioListener));
            var definition = AssetDatabase.LoadAssetAtPath<NarrativeSlideshowDefinition>(PrologueMusicBuilder.SlideshowPath);
            int completed = 0;
            Require(NarrativeSlideshowController.Play(definition, "Prologo", () => completed++), "Cannot start prologue.");
            var controller = Object.FindFirstObjectByType<NarrativeSlideshowController>();
            var player = controller.MusicPlayer;
            double loopAt = player.LoopStartsAt;
            yield return Wait(.8f);
            Require(Time.timeScale == 0 && player.IntroSource.timeSamples > 0, "Intro stalled with paused world.");
            Require(!player.IntroSource.ignoreListenerPause && !player.LoopSource.ignoreListenerPause, "Music focus pause policy lost.");
            float oldMaster = 0, oldMusic = 0;
            var mixer = player.MusicMixerGroup.audioMixer;
            mixer.GetFloat("MasterVolume", out oldMaster); mixer.GetFloat("MusicVolume", out oldMusic);
            try
            {
                mixer.SetFloat("MasterVolume", 0); mixer.SetFloat("MusicVolume", 0);
                yield return Wait(.3f);
                bool observable = OutputLevel() > .00001f;
                mixer.SetFloat("MusicVolume", -80);
                yield return Wait(.3f);
                Require(mixer.GetFloat("MusicVolume", out var musicMute) && musicMute == -80, "Music mixer parameter was not applied.");
                if (observable) Require(OutputLevel() < .00001f, "Music mixer mute does not reach the output.");
                mixer.SetFloat("MusicVolume", 0); mixer.SetFloat("MasterVolume", -80);
                yield return Wait(.3f);
                Require(mixer.GetFloat("MasterVolume", out var masterMute) && masterMute == -80, "Master mixer parameter was not applied.");
                if (observable) Require(OutputLevel() < .00001f, "Master mixer mute does not reach the output.");
                mixer.SetFloat("MasterVolume", 0);
                yield return Wait(.3f);
                if (observable)
                {
                    Require(OutputLevel() > .00001f, "Music did not return after mute.");
                    SessionState.SetBool(Key + "signalVerified", true);
                }
                else Debug.LogWarning("AUDIO OUTPUT LIMIT: this editor exposes no listener PCM. Mixer routing/parameters tested, audible mute NOT verified.");
            }
            finally { mixer.SetFloat("MasterVolume", oldMaster); mixer.SetFloat("MusicVolume", oldMusic); }
            AudioListener.pause = true;
            int pausedSample = player.IntroSource.timeSamples;
            yield return Wait(.4f);
            Require(Mathf.Abs(player.IntroSource.timeSamples - pausedSample) < 4096, "Listener pause did not freeze the intro.");
            AudioListener.pause = false;
            while (AudioSettings.dspTime < loopAt + .4) yield return null;
            Require(!player.IntroSource.isPlaying && player.LoopSource.isPlaying && player.LoopSource.timeSamples > 0,
                "Scheduled intro-to-loop handoff failed.");
            for (int i = 0; i < 12; i++)
            {
                while (controller.IsTransitioning) yield return null;
                yield return Wait(.2f);
                Require(controller.SlideIndex == i && player.LoopStartsAt == loopAt, "Slide change restarted music.");
                if (i == 11) break;
                controller.Advance();
            }
            player.LoopSource.timeSamples = definition.MusicLoop.samples - 8820;
            yield return Wait(.7f);
            Require(player.LoopSource.isPlaying && player.LoopSource.timeSamples < 44100, "Loop did not wrap.");
            controller.Advance();
            while (NarrativeSlideshowController.IsPlaying) yield return null;
            Require(completed == 1, "Completion callback incorrect.");
            RequireStopped(player);
            Require(NarrativeSlideshowController.Play(definition, "Prologo", () => completed++), "Cannot replay for Skip.");
            while (controller.IsTransitioning) yield return null;
            controller.Skip();
            while (NarrativeSlideshowController.IsPlaying) yield return null;
            Require(completed == 2, "Skip did not finish exactly once."); RequireStopped(player);
            NarrativeSlideshowController.Play(definition, "Prologo", () => completed++);
            NarrativeSlideshowController.CancelForSceneLoad();
            Require(completed == 2, "Cancel invoked completion."); RequireStopped(player);
            yield return Wait(.3f); RequireStopped(player);
            NarrativeSlideshowController.Play(definition, "Prologo", () => completed++);
            controller.enabled = false;
            Require(!NarrativeSlideshowController.IsPlaying && completed == 2, "Disable leaked narrative."); RequireStopped(player);
            controller.enabled = true;
            var silent = ScriptableObject.CreateInstance<NarrativeSlideshowDefinition>();
            silent.Configure("silent_test", true, new[] { new NarrativeSlide() });
            Require(NarrativeSlideshowController.Play(silent, "", null), "Silent slideshow broken."); RequireStopped(player);
            NarrativeSlideshowController.CancelForSceneLoad(); Object.Destroy(silent);
        }

        private static float OutputLevel()
        {
            var data = new float[1024]; AudioListener.GetOutputData(data, 0);
            float sum = 0; foreach (float sample in data) sum += sample * sample;
            float rms = Mathf.Sqrt(sum / data.Length);
            Debug.Log("UNITY MUSIC OUTPUT RMS: " + rms);
            return rms;
        }

        private static IEnumerator Wait(float seconds)
        {
            float until = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < until) yield return null;
        }

        private static void RequireStopped(NarrativeMusicPlayer player) => Require(
            !player.IntroSource.isPlaying && !player.LoopSource.isPlaying &&
            player.IntroSource.clip == null && player.LoopSource.clip == null, "Music leaked after closing.");
        private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    }
}
