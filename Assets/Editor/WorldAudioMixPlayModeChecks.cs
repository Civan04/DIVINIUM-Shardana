using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using DiviniumShardana.Audio;
using DiviniumShardana.Settings;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    [InitializeOnLoad]
    public static class WorldAudioMixPlayModeChecks
    {
        private const string Key = "divinium.world_audio.mix";
        [Serializable] private sealed class Result
        {
            public string status, error;
            public float sfx, sfxMuted, masterMuted, music, ui, unfocused, refocused;
            public bool focusMuted, focusResumed;
            public string diagnostics;
            public string scope = "Native interactive Editor AudioListener PCM through the real mixer; focus callbacks simulated, not physical focus/controller/headphone testing.";
        }
        private static readonly Stack<IEnumerator> stack = new Stack<IEnumerator>();
        private static readonly Dictionary<string, float> values = new Dictionary<string, float>();
        private static readonly PropertyInfo EditorMute = typeof(EditorUtility).GetProperty("audioMasterMute", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
            ?? typeof(UnityEditorInternal.InternalEditorUtility).GetProperty("audioMasterMute", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
        private static AudioMixer mixer;
        private static GameSettingsData settings;
        private static Result result;
        private static bool editorMuted, paused;
        private static float volume;
        static WorldAudioMixPlayModeChecks() { EditorApplication.playModeStateChanged += State; }
        public static void RunFromCommandLine()
        {
            if (Application.companyName != "Divinium Save Verification" || Application.productName != "Isolated C1 Save Tests")
                throw new InvalidOperationException("Use the isolated verification profile.");
            SessionState.SetBool(Key, true);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene); EditorApplication.EnterPlaymode();
        }
        private static void State(PlayModeStateChange state)
        {
            if (!SessionState.GetBool(Key, false)) return;
            if (state == PlayModeStateChange.EnteredPlayMode)
            {
                result = new Result(); values.Clear(); stack.Clear(); stack.Push(Check()); EditorApplication.update += Tick;
            }
            if (state == PlayModeStateChange.EnteredEditMode)
            {
                SessionState.SetBool(Key, false);
                result.status = string.IsNullOrEmpty(result.error) ? "passed" : "failed";
                File.WriteAllText("WorldAudioMix.json", JsonUtility.ToJson(result, true));
                Debug.Log("WORLD AUDIO MIX " + result.status.ToUpperInvariant() + ": native listener PCM and independent Master/Music/SFX/UI routing.");
                EditorApplication.Exit(string.IsNullOrEmpty(result.error) ? 0 : 1);
            }
        }
        private static void Tick()
        {
            try
            {
                if (stack.Count > 0)
                {
                    var top = stack.Peek();
                    if (top.MoveNext()) { if (top.Current is IEnumerator nested) stack.Push(nested); return; }
                    (stack.Pop() as IDisposable)?.Dispose(); if (stack.Count > 0) return;
                }
            }
            catch (Exception e) { result.error = e.ToString(); }
            while (stack.Count > 0) (stack.Pop() as IDisposable)?.Dispose();
            if (mixer != null) foreach (var pair in values) mixer.SetFloat(pair.Key, pair.Value);
            if (settings != null) AccessibilityRuntimeController.Apply(settings);
            AudioListener.volume = volume; AudioListener.pause = paused;
            if (EditorMute != null) EditorMute.SetValue(null, editorMuted);
            EditorApplication.update -= Tick; EditorApplication.ExitPlaymode();
        }
        private static IEnumerator Check()
        {
            settings = GameSettingsStore.Load(); volume = AudioListener.volume; paused = AudioListener.pause;
            var active = settings.Clone(); active.muteAudioWhenUnfocused = false;
            AccessibilityRuntimeController.Apply(active);
            AudioListener.volume = 1; AudioListener.pause = false;
            if (EditorMute != null) { editorMuted = (bool)EditorMute.GetValue(null); EditorMute.SetValue(null, false); }
            mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>("Assets/Audio/MainAudioMixer.mixer");
            foreach (var key in new[] { "MasterVolume", "MusicVolume", "SfxVolume", "UIVolume" })
            { Require(mixer.GetFloat(key, out float value), "Missing mixer parameter " + key); values.Add(key, value); mixer.SetFloat(key, -80); }
            var root = new GameObject("Native audio mix probe"); root.AddComponent<Camera>(); root.AddComponent<AudioListener>();
            AudioSource Source(string group, string clip)
            {
                var source = root.AddComponent<AudioSource>(); source.outputAudioMixerGroup = mixer.FindMatchingGroups(group).Single();
                source.clip = AssetDatabase.LoadAssetAtPath<AudioClip>(clip); source.volume = .25f; source.loop = true; source.playOnAwake = false; source.Play(); return source;
            }
            var sfxSource = Source("SFX", ChapterOneWorldAudioBuilder.Common + "/Water_Loop.wav");
            Source("Music", VeinsClosureBuilder.LoopPath); Source("UI", "Assets/Audio/UI/select_001.ogg");
            mixer.SetFloat("MasterVolume", 0); mixer.SetFloat("SfxVolume", 0);
            yield return Measure(v => result.sfx = v);
            mixer.GetFloat("MasterVolume", out float observedMaster); mixer.GetFloat("SfxVolume", out float observedSfx);
            result.diagnostics = "batch=" + Application.isBatchMode + "; playing=" + sfxSource.isPlaying + "; clip=" + sfxSource.clip.loadState + "; listener=" + AudioListener.volume + "/" + AudioListener.pause + "; focusMute=" + AccessibilityRuntimeController.IsAudioMutedForFocus + "; dsp=" + AudioSettings.dspTime + "; master=" + observedMaster + "; sfx=" + observedSfx + "; editorMute=" + EditorMute?.GetValue(null);
            Require(result.sfx > .00001f, "No PCM from approved SFX through the native mixer. " + result.diagnostics);
            mixer.SetFloat("SfxVolume", -80); yield return Measure(v => result.sfxMuted = v);
            Require(result.sfxMuted < result.sfx * .03f, "SFX mute did not reach the listener.");
            mixer.SetFloat("SfxVolume", 0); mixer.SetFloat("MasterVolume", -80); yield return Measure(v => result.masterMuted = v);
            Require(result.masterMuted < result.sfx * .03f, "Master mute did not silence world audio.");
            mixer.SetFloat("MasterVolume", 0); mixer.SetFloat("SfxVolume", -80); mixer.SetFloat("MusicVolume", 0);
            yield return Measure(v => result.music = v); Require(result.music > .00001f, "SFX mute also muted music.");
            mixer.SetFloat("MusicVolume", -80); mixer.SetFloat("UIVolume", 0);
            yield return Measure(v => result.ui = v); Require(result.ui > .00001f, "SFX mute also muted UI.");
            mixer.SetFloat("UIVolume", -80); mixer.SetFloat("SfxVolume", 0);
            var runtime = Object.FindFirstObjectByType<AccessibilityRuntimeController>();
            var focus = typeof(AccessibilityRuntimeController).GetMethod("OnApplicationFocus", BindingFlags.NonPublic | BindingFlags.Instance);
            focus.Invoke(runtime, new object[] { true }); active.muteAudioWhenUnfocused = true;
            AccessibilityRuntimeController.Apply(active); focus.Invoke(runtime, new object[] { false });
            result.focusMuted = AccessibilityRuntimeController.IsAudioMutedForFocus && AudioListener.pause && AudioListener.volume == 0;
            yield return Measure(v => result.unfocused = v);
            Require(result.focusMuted && result.unfocused < result.sfx * .03f, "Focus loss did not silence world audio.");
            focus.Invoke(runtime, new object[] { true });
            result.focusResumed = !AccessibilityRuntimeController.IsAudioMutedForFocus && !AudioListener.pause && AudioListener.volume == 1;
            yield return Measure(v => result.refocused = v);
            Require(result.focusResumed && result.refocused > .00001f, "Focus regain did not restore world audio.");
            focus.Invoke(runtime, new object[] { Application.isFocused });
            Object.Destroy(root);
        }
        private static IEnumerator Measure(Action<float> assign)
        {
            double end = EditorApplication.timeSinceStartup + .6; while (EditorApplication.timeSinceStartup < end) yield return null;
            var buffer = new float[1024]; double square = 0; int samples = 0;
            for (int frame = 0; frame < 12; frame++) { AudioListener.GetOutputData(buffer, 0); foreach (float value in buffer) { square += value * value; samples++; } yield return null; }
            assign((float)Math.Sqrt(square / samples));
        }
        private static void Require(bool value, string message) { if (!value) throw new InvalidOperationException(message); }
    }
}
