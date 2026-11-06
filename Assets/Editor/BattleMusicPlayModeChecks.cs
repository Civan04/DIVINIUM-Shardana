using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using DiviniumShardana.Combat;
using DiviniumShardana.Audio;
using DiviniumShardana.Story;
using DiviniumShardana.Settings;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    [InitializeOnLoad]
    public static class BattleMusicPlayModeChecks
    {
        private const string Key = "divinium.approved_battle_music.";
        private static Stack<IEnumerator> checks;
        private static double deadline;
        private static GameSettingsData settings;
        private static float listenerVolume;
        private static bool listenerPause;
        private static readonly PropertyInfo EditorMute = typeof(EditorUtility)
            .GetProperty("audioMasterMute", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
            ?? typeof(UnityEditorInternal.InternalEditorUtility)
                .GetProperty("audioMasterMute", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
        private static bool wasEditorMuted;

        static BattleMusicPlayModeChecks() => EditorApplication.playModeStateChanged += OnState;

        public static void RunFromCommandLine()
        {
            if (Application.companyName != "Divinium Save Verification")
                throw new InvalidOperationException("Use the isolated verification project.");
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
                listenerVolume = AudioListener.volume; listenerPause = AudioListener.pause;
                settings = GameSettingsStore.Load();
                var active = GameSettingsStore.Load(); active.muteAudioWhenUnfocused = false;
                AccessibilityRuntimeController.Apply(active);
                AudioListener.volume = 1; AudioListener.pause = false;
                if (EditorMute != null) { wasEditorMuted = (bool)EditorMute.GetValue(null); EditorMute.SetValue(null, false); }
                deadline = EditorApplication.timeSinceStartup + 160;
                checks = new Stack<IEnumerator>(); checks.Push(Check()); EditorApplication.update += Tick;
            }
            if (state == PlayModeStateChange.EnteredEditMode)
            {
                SessionState.SetBool(Key + "running", false);
                string error = SessionState.GetString(Key + "error", "");
                Debug.Log(string.IsNullOrEmpty(error)
                    ? "APPROVED BATTLE MUSIC PLAY MODE PASSED: real common opening/loop handoff, wrap, prelude continuity, Music/Master routing, focus freeze, narrative duck/resume, override, silent fallback, stop/retry and disable."
                    : "APPROVED BATTLE MUSIC FAILED: " + error);
                EditorApplication.Exit(string.IsNullOrEmpty(error) ? 0 : 1);
            }
        }

        private static void Tick()
        {
            try
            {
                Require(EditorApplication.timeSinceStartup < deadline, "Music test timed out.");
                if (checks.Count > 0)
                {
                    var current = checks.Peek();
                    if (current.MoveNext()) { if (current.Current is IEnumerator child) checks.Push(child); return; }
                    (checks.Pop() as IDisposable)?.Dispose(); if (checks.Count > 0) return;
                }
                Finish();
            }
            catch (Exception exception)
            { SessionState.SetString(Key + "error", exception.ToString()); Debug.LogException(exception); Finish(); }
        }

        private static void Finish()
        {
            while (checks.Count > 0) (checks.Pop() as IDisposable)?.Dispose();
            if (settings != null) AccessibilityRuntimeController.Apply(settings);
            AudioListener.volume = listenerVolume; AudioListener.pause = listenerPause;
            if (EditorMute != null) EditorMute.SetValue(null, wasEditorMuted);
            EditorApplication.update -= Tick; EditorApplication.ExitPlaymode();
        }

        private static IEnumerator Check()
        {
            var listener = new GameObject("Music QA listener", typeof(Camera), typeof(AudioListener));
            var root = new GameObject("Music QA sources");
            var generic = ScriptableObject.CreateInstance<EncounterDefinition>();
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/CombatView.prefab").GetComponent<CombatMusicPlayer>();
            var player = root.AddComponent<CombatMusicPlayer>();
            player.Configure(root.AddComponent<AudioSource>(), prefab.GenericBattleClip, prefab.MusicMixerGroup, 1f, .1f, .1f);
            player.ConfigureIntro(root.AddComponent<AudioSource>(), prefab.GenericBattleIntro);
            try
            {
                yield return CheckCancelledApproach(player, generic);
                player.PlayEncounter(generic); double loopAt = player.LoopStartsAt;
                yield return Wait(.6f);
                Require(player.IsPlaying && player.IntroSource.timeSamples > 0, "Approved opening did not progress.");
                Require(Math.Abs(loopAt - AudioSettings.dspTime - prefab.GenericBattleIntro.length) < 1,
                    "Opening duration was not scheduled from the imported PCM.");
                int before = player.IntroSource.timeSamples;
                player.PlayEncounter(generic, true); yield return Wait(.3f);
                Require(player.LoopStartsAt == loopAt && player.IntroSource.timeSamples > before, "Approach-to-combat restarted music.");
                AudioListener.pause = true; before = player.IntroSource.timeSamples;
                yield return Wait(.4f);
                Require(Mathf.Abs(player.IntroSource.timeSamples - before) < 4096, "Focus pause desynchronizes the opening.");
                AudioListener.pause = false;
                player.SetNarrativeMuted(true); yield return Wait(.5f);
                Require(player.IsPlaying && player.IsNarrativeMuted && player.IntroSource.volume == 0 && player.AudioSource.volume == 0,
                    "Background narrative did not silence both sources.");
                player.SetNarrativeMuted(false); yield return Wait(.5f);
                Require(player.IntroSource.volume == 1 && player.LoopStartsAt == loopAt, "Narrative resume restarted or lost music.");
                yield return CheckMixer(player);
                while (AudioSettings.dspTime < loopAt + .2) yield return null;
                Require(!player.IntroSource.isPlaying && player.AudioSource.isPlaying && player.AudioSource.timeSamples > 0,
                    "Actual approved opening-to-loop handoff failed.");
                player.AudioSource.timeSamples = prefab.GenericBattleClip.samples - 8820;
                yield return Wait(.6f);
                Require(player.AudioSource.isPlaying && player.AudioSource.timeSamples < 44100, "Loop did not wrap.");
                player.Stop(); yield return Wait(.3f); RequireStopped(player);
                var ordeal = AssetDatabase.LoadAssetAtPath<EncounterDefinition>("Assets/GameData/Combat/Encounters/gf01_ordeal.asset");
                player.PlayEncounter(ordeal); yield return Wait(.3f);
                Require(player.CurrentClip == ordeal.BattleMusicOverride && player.IntroSource.clip == ordeal.BattleMusicIntroOverride,
                    "Ordalia used the generic cue.");
                player.Stop(); player.PlayEncounter(ordeal); yield return Wait(.3f);
                Require(player.IsPlaying && !player.IsStopping, "Retry lost the restarted cue.");
                generic.ConfigureMusic(EncounterMusicMode.Silent, null, null);
                player.PlayEncounter(generic); yield return Wait(.3f); RequireStopped(player);
                generic.ConfigureMusic(EncounterMusicMode.Override, null, null);
                player.PlayEncounter(generic); yield return Wait(.3f);
                Require(player.CurrentClip == prefab.GenericBattleClip && player.IntroSource.clip == prefab.GenericBattleIntro,
                    "Missing override did not use the generic opening/loop.");
                player.enabled = false; yield return Wait(.3f); RequireStopped(player);
            }
            finally { Object.Destroy(root); Object.Destroy(listener); Object.Destroy(generic); }
        }

        private static IEnumerator CheckCancelledApproach(CombatMusicPlayer combat, EncounterDefinition generic)
        {
            var root = new GameObject("Arena ambience cancellation QA"); root.SetActive(false);
            var player = root.AddComponent<NarrativeMusicPlayer>();
            player.Configure(root.AddComponent<AudioSource>(), root.AddComponent<AudioSource>(), combat.MusicMixerGroup);
            var scene = root.AddComponent<SceneMusicController>();
            scene.Configure(player, AssetDatabase.LoadAssetAtPath<AudioClip>(CombatMusicBuilder.ArenaTrackPath));
            scene.ConfigureIntro(AssetDatabase.LoadAssetAtPath<AudioClip>(CombatMusicBuilder.ArenaIntroPath), true);
            try
            {
                root.SetActive(true); yield return Wait(.5f);
                Require(player.IntroSource.isPlaying, "Arena ambience did not begin.");
                combat.PlayEncounter(generic); yield return Wait(.6f);
                Require(!player.IntroSource.isPlaying && !player.LoopSource.isPlaying,
                    "Arena ambience did not yield to the encounter prelude.");
                combat.StopImmediate(); yield return Wait(.4f);
                Require(player.LoopSource.isPlaying && !player.IntroSource.isPlaying,
                    "Cancelled approach did not restore ambience without replaying the ceremony opening.");
            }
            finally { root.SetActive(false); Object.Destroy(root); }
        }

        private static IEnumerator CheckMixer(CombatMusicPlayer player)
        {
            var mixer = player.MusicMixerGroup.audioMixer;
            mixer.GetFloat("MasterVolume", out float master); mixer.GetFloat("MusicVolume", out float music);
            try
            {
                mixer.SetFloat("MasterVolume", 0); mixer.SetFloat("MusicVolume", 0); yield return Wait(.3f);
                bool observable = OutputLevel() > .00001f;
                mixer.SetFloat("MusicVolume", -80); yield return Wait(.3f);
                Require(mixer.GetFloat("MusicVolume", out float current) && current == -80, "Music mixer did not apply mute.");
                if (observable) Require(OutputLevel() < .00001f, "Music mute did not reach listener output.");
                mixer.SetFloat("MusicVolume", 0); mixer.SetFloat("MasterVolume", -80); yield return Wait(.3f);
                Require(mixer.GetFloat("MasterVolume", out current) && current == -80, "Master mixer did not apply mute.");
                if (observable) Require(OutputLevel() < .00001f, "Master mute did not reach listener output.");
                Debug.Log("BATTLE MUSIC LISTENER PCM OBSERVABLE: " + observable);
            }
            finally { mixer.SetFloat("MasterVolume", master); mixer.SetFloat("MusicVolume", music); }
        }

        private static float OutputLevel()
        { var samples = new float[1024]; AudioListener.GetOutputData(samples, 0); float sum = 0; foreach (float value in samples) sum += value * value; return Mathf.Sqrt(sum / samples.Length); }
        private static IEnumerator Wait(float seconds)
        { double end = Time.realtimeSinceStartupAsDouble + seconds; while (Time.realtimeSinceStartupAsDouble < end) yield return null; }
        private static void RequireStopped(CombatMusicPlayer player) => Require(!player.IsPlaying && player.LoopStartsAt == 0,
            "An intro or loop survived stop/disable.");
        private static void Require(bool value, string message) { if (!value) throw new InvalidOperationException(message); }
    }
}
