using System;
using System.Collections;
using System.IO;
using DiviniumShardana.Gameplay;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Settings;
using DiviniumShardana.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    [InitializeOnLoad]
    public static class LoadingRecoveryPlayModeChecks
    {
        private const string Key = "divinium.loading_recovery.";
        private static IEnumerator checks;
        private static double deadline;
        private static string lastState;
        private static bool expectingFailure;
        private static int expectedErrors;
        static LoadingRecoveryPlayModeChecks() => EditorApplication.playModeStateChanged += OnState;

        public static void RunFromCommandLine()
        {
            if (!Application.isBatchMode || Application.companyName != "Divinium Save Verification")
                throw new InvalidOperationException("Use the isolated verification project.");
            SessionState.SetInt(Key + "slot", GameSaveManager.ActiveSlotIndex);
            SessionState.SetString(Key + "settings", JsonUtility.ToJson(GameSettingsStore.Load()));
            SessionState.SetBool(Key + "running", true); SessionState.EraseString(Key + "error");
            GameSaveManager.ActiveSlotIndex = -1;
            EditorSceneManager.OpenScene("Assets/Scenes/CheatRoom.unity");
            EditorApplication.EnterPlaymode();
        }

        private static void OnState(PlayModeStateChange state)
        {
            if (!SessionState.GetBool(Key + "running", false)) return;
            if (state == PlayModeStateChange.EnteredPlayMode)
            {
                checks = Verify(); deadline = EditorApplication.timeSinceStartup + 90; lastState = null;
                expectingFailure = false; expectedErrors = 0;
                Application.logMessageReceived += OnLog;
                EditorApplication.update += Tick;
            }
            if (state == PlayModeStateChange.EnteredEditMode)
            {
                SessionState.SetBool(Key + "running", false);
                Application.logMessageReceived -= OnLog;
                GameSaveManager.ActiveSlotIndex = SessionState.GetInt(Key + "slot", -1);
                GameSettingsStore.Save(JsonUtility.FromJson<GameSettingsData>(SessionState.GetString(Key + "settings", "")));
                string error = SessionState.GetString(Key + "error", "");
                Debug.Log(string.IsNullOrEmpty(error)
                    ? "LOADING RECOVERY PASSED: invalid scene rejected unchanged, gameplay/menu roundtrip, reduced motion, failed restore returned safely to Main Menu without writing a save."
                    : "LOADING RECOVERY FAILED: " + error);
                EditorApplication.Exit(string.IsNullOrEmpty(error) ? 0 : 1);
            }
        }

        private static void Tick()
        {
            try
            {
                Require(string.IsNullOrEmpty(SessionState.GetString(Key + "error", "")), SessionState.GetString(Key + "error", ""));
                if (expectingFailure && expectedErrors > 0 && EditorApplication.isPaused)
                    EditorApplication.isPaused = false;
                string state = SceneManager.GetActiveScene().name + "/" + LoadingScreen.Instance?.Phase + "/" + GameSaveSession.IsGameplayReady;
                if (state != lastState) { lastState = state; Debug.Log("Loading recovery state: " + state); }
                Require(EditorApplication.timeSinceStartup < deadline, "Loading recovery test timed out: " + state);
                if (checks.MoveNext()) return;
            }
            catch (Exception error) { SessionState.SetString(Key + "error", error.ToString()); Debug.LogException(error); }
            (checks as IDisposable)?.Dispose(); EditorApplication.update -= Tick; EditorApplication.ExitPlaymode();
        }

        private static void OnLog(string message, string trace, LogType type)
        {
            if (type != LogType.Error && type != LogType.Exception && type != LogType.Assert) return;
            if (expectingFailure && type == LogType.Error &&
                (message == "Game save initialization failed: The save belongs to a different scene: Chapter01_Arena" ||
                 message == "The loaded world could not be restored: CheatRoom"))
            { expectedErrors++; return; }
            SessionState.SetString(Key + "error", message + "\n" + trace);
        }

        private static IEnumerator Verify()
        {
            while (!GameSaveSession.IsGameplayReady) yield return null;
            yield return null;
            var settings = GameSettingsStore.Load(); settings.reduceMotion = false; GameSettingsStore.Save(settings);
            string before = SceneManager.GetActiveScene().name;
            float timeScale = Time.timeScale;
            LoadingScreen.LoadScene("MissingDiagnosticScene");
            Require(!LoadingScreen.IsLoading && SceneManager.GetActiveScene().name == before && Time.timeScale == timeScale &&
                PlayerInputReader.CanReadGameplayInput && LoadingScreen.LastLoadError != null, "Invalid scene changed the source state.");
            LoadingScreen.LoadScene("MainMenu");
            while (LoadingScreen.IsLoading) yield return null;
            Require(SceneManager.GetActiveScene().name == "MainMenu" && Time.timeScale == 0f,
                "Returning to Main Menu unpaused it.");
            settings.reduceMotion = true; GameSettingsStore.Save(settings);
            LoadingScreen.LoadScene("CheatRoom");
            bool partial = false;
            while (LoadingScreen.IsLoading)
            {
                var loading = LoadingScreen.Instance;
                var view = loading.GetComponentInChildren<LoadingScreenView>(true);
                if ((loading.Phase == LoadingScreenPhase.FadingOut || loading.Phase == LoadingScreenPhase.FadingIn) &&
                    view.CanvasGroup.alpha > 0f && view.CanvasGroup.alpha < 1f) partial = true;
                yield return null;
            }
            Require(!partial && GameSaveSession.IsGameplayReady && PlayerInputReader.CanReadGameplayInput,
                "Reduced motion still animated the fade or lost gameplay control.");
            // Deliberately wrong-scene snapshot: fail before restoring any participant or writing to disk.
            string path = GameSaveManager.GetSaveSlotPath(0);
            string original = File.Exists(path) ? File.ReadAllText(path) : null;
            expectingFailure = true;
            Require(GameSaveSession.QueueRestoreForNextScene(new GameSaveData { sceneName = "Chapter01_Arena", slotIndex = 0 }),
                "Could not queue the diagnostic invalid restore.");
            LoadingScreen.LoadScene("CheatRoom");
            while (LoadingScreen.IsLoading) yield return null;
            Require(SceneManager.GetActiveScene().name == "MainMenu" && LoadingScreen.LastLoadError != null &&
                GameSaveSession.IsGameplayReady && Time.timeScale == 0f, "Failed restore left a black screen or exposed the invalid world.");
            Require(expectedErrors == 2 && original == (File.Exists(path) ? File.ReadAllText(path) : null),
                "Recovery skipped its error or changed the existing save.");
        }

        private static void Require(bool condition, string message)
        { if (!condition) throw new InvalidOperationException(message); }
    }
}
