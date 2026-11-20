using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DiviniumShardana.Audio;
using DiviniumShardana.Combat;
using DiviniumShardana.Gameplay;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Story;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    // Observes the real New Game runner; never supplies progress, outcomes or movement.
    [InitializeOnLoad]
    public static class ChapterOneWorldAudioPlayModeChecks
    {
        private const string Key = "divinium.world_audio.route";
        [Serializable] private sealed class Entry { public string scene, actor; public int steps; }
        [Serializable] private sealed class Report
        {
            public string status;
            public bool cellsWater, arenaCrowd, veinsWater, genericBattleEffects, chamberShadowBudget;
            public int transitionCues, stoneCues;
            public List<Entry> walkers = new List<Entry>();
            public string scope = "Native continuous New Game runner, virtual input; no physical controller/speaker audition.";
        }
        private static Report report = new Report();
        private static double nextWrite;
        static ChapterOneWorldAudioPlayModeChecks()
        { EditorApplication.update += Observe; Application.logMessageReceived += Log; }
        public static void RunFromCommandLine()
        {
            SessionState.SetBool(Key, true);
            SessionState.SetString(Key + ".report", "{}");
            NewGameSavePlayModeSmokeTest.RunIntegralChapterOneFromCommandLine();
        }
        private static void Observe()
        {
            if (!SessionState.GetBool(Key, false) || !EditorApplication.isPlaying || !GameSaveSession.IsGameplayReady) return;
            string scene = SceneManager.GetActiveScene().name;
            foreach (var actor in Object.FindObjectsByType<WorldFootstepAudio>(FindObjectsSortMode.None))
            {
                var entry = report.walkers.SingleOrDefault(e => e.scene == scene && e.actor == actor.name);
                if (entry == null) { entry = new Entry { scene = scene, actor = actor.name }; report.walkers.Add(entry); }
                entry.steps = Math.Max(entry.steps, actor.StepsPlayed);
            }
            foreach (var ambience in Object.FindObjectsByType<WorldAmbienceAudio>(FindObjectsSortMode.None))
                if (ambience.TargetVolume > 0 && ambience.Source.isPlaying)
                {
                    report.cellsWater |= scene == "Chapter01_Cells";
                    report.arenaCrowd |= scene == "Chapter01_Arena";
                    report.veinsWater |= scene == "Chapter01_Veins";
                }
            var loader = Object.FindFirstObjectByType<CinematicTransitionAudio>();
            if (loader != null) report.transitionCues = Math.Max(report.transitionCues, loader.CuesPlayed);
            var arena = Object.FindFirstObjectByType<ArenaSceneAudio>();
            if (arena != null) report.stoneCues = Math.Max(report.stoneCues, arena.BreachesPlayed);
            report.chamberShadowBudget |= scene == "Chapter01_Veins" && Object.FindObjectsByType<Light>(FindObjectsSortMode.None)
                .Any(l => l.type == LightType.Point && l.shadows != LightShadows.None && (int)l.shadowResolution == 128);
            var combat = Object.FindFirstObjectByType<CombatController>();
            if (CombatController.IsCombatActive && combat != null)
            {
                var presenter = combat.View.presentationPlayer;
                var data = new SerializedObject(presenter);
                report.genericBattleEffects |= presenter.PresentedCueCount > 0 && ((AudioSource)data.FindProperty("audioSource").objectReferenceValue).outputAudioMixerGroup.name == "SFX";
            }
            SessionState.SetString(Key + ".report", JsonUtility.ToJson(report));
            if (EditorApplication.timeSinceStartup > nextWrite)
            { nextWrite = EditorApplication.timeSinceStartup + 1; File.WriteAllText("WorldAudioRouteProgress.json", JsonUtility.ToJson(report, true)); }
        }
        private static void Log(string message, string trace, LogType type)
        {
            if (!SessionState.GetBool(Key, false) || !message.StartsWith("New-game/save Play Mode smoke test ", StringComparison.Ordinal)) return;
            Complete(message.EndsWith("passed.") ? null : message);
        }
        public static string Complete(string coreError)
        {
            if (!SessionState.GetBool(Key, false)) return coreError;
            report = JsonUtility.FromJson<Report>(SessionState.GetString(Key + ".report", "{}"));
            bool walkers = new[] { "Chapter01_Cells", "Chapter01_Veins" }.All(s => report.walkers.Count(e => e.scene == s && e.steps > 0) == 2) &&
                report.walkers.Any(e => e.scene == "Chapter01_Arena" && e.actor == "Ordeal Warrior" && e.steps > 0) &&
                report.walkers.Any(e => e.scene == "Chapter01_Arena" && e.actor == "Player" && e.steps == 0);
            report.status = string.IsNullOrEmpty(coreError) && walkers && report.cellsWater && report.arenaCrowd && report.veinsWater &&
                report.transitionCues >= 2 && report.stoneCues > 0 && report.genericBattleEffects && report.chamberShadowBudget ? "passed" : "failed";
            File.WriteAllText("WorldAudioRoute.json", JsonUtility.ToJson(report, true)); SessionState.SetBool(Key, false);
            Debug.Log("C1 WORLD AUDIO OBSERVER: " + report.status + "; exact route report in WorldAudioRoute.json.");
            return !string.IsNullOrEmpty(coreError) ? coreError : report.status == "passed" ? null : "C1 world audio observations incomplete; inspect WorldAudioRoute.json.";
        }
    }
}
