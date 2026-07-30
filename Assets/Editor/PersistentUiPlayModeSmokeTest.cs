using System;
using DiviniumShardana.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DiviniumShardana.Editor
{
    [InitializeOnLoad]
    public static class PersistentUiPlayModeSmokeTest
    {
        private const string RunningKey = "divinium.persistent_ui_smoke.running";
        private const string ErrorKey = "divinium.persistent_ui_smoke.error";
        private const string ExitWhenFinishedKey =
            "divinium.persistent_ui_smoke.exit";
        private const string MainMenuScenePath = "Assets/Scenes/MainMenu.unity";
        private const string LoadingResourcePath = "UI/LoadingScreen";
        private const string CheatResourcePath = "UI/CheatConsole";

        private static double deadline;
        private static int loadingInstanceId;
        private static int cheatInstanceId;

        static PersistentUiPlayModeSmokeTest()
        {
            EditorApplication.playModeStateChanged -= HandlePlayModeStateChanged;
            EditorApplication.playModeStateChanged += HandlePlayModeStateChanged;
            EditorApplication.update -= WaitForSceneLoad;
        }

        [MenuItem("DIVINIUM/UI/Run Persistent UI Play Mode Smoke Test")]
        public static void Run()
        {
            ValidatePrefabs();
            SessionState.SetBool(RunningKey, true);
            SessionState.EraseString(ErrorKey);
            EditorSceneManager.OpenScene(MainMenuScenePath);
            EditorApplication.EnterPlaymode();
        }

        public static void RunFromCommandLine()
        {
            SessionState.SetBool(ExitWhenFinishedKey, true);
            Run();
        }

        private static void ValidatePrefabs()
        {
            GameObject loadingPrefab = Resources.Load<GameObject>(LoadingResourcePath);
            LoadingScreen loadingController = loadingPrefab != null ? loadingPrefab.GetComponent<LoadingScreen>() : null;
            LoadingScreenView loadingView = loadingPrefab != null ? loadingPrefab.GetComponentInChildren<LoadingScreenView>(true) : null;
            Require(loadingController != null && loadingView != null && loadingView.HasCoreReferences,
                "LoadingScreen prefab is missing or incomplete.");

            GameObject cheatPrefab = Resources.Load<GameObject>(CheatResourcePath);
            CheatConsole cheatController = cheatPrefab != null ? cheatPrefab.GetComponent<CheatConsole>() : null;
            CheatConsoleView cheatView = cheatPrefab != null ? cheatPrefab.GetComponentInChildren<CheatConsoleView>(true) : null;
            Require(cheatController != null && cheatView != null && cheatView.HasCoreReferences,
                "CheatConsole prefab is missing or incomplete.");
        }

        private static void HandlePlayModeStateChanged(PlayModeStateChange state)
        {
            if (!SessionState.GetBool(RunningKey, false))
            {
                return;
            }

            if (state == PlayModeStateChange.EnteredPlayMode)
            {
                BeginPlayModeTest();
                return;
            }

            if (state == PlayModeStateChange.EnteredEditMode)
            {
                string error = SessionState.GetString(ErrorKey, string.Empty);
                Finish(string.IsNullOrEmpty(error) ? 0 : 1, string.IsNullOrEmpty(error)
                    ? "Persistent UI Play Mode smoke test passed."
                    : "Persistent UI Play Mode smoke test failed: " + error);
            }
        }

        private static void BeginPlayModeTest()
        {
            try
            {
                CheatConsole cheat = UnityEngine.Object.FindFirstObjectByType<CheatConsole>(FindObjectsInactive.Include);
                Require(cheat != null, "CheatConsole was not instantiated in MainMenu.");
                CheatConsoleView cheatView = cheat.GetComponentInChildren<CheatConsoleView>(true);
                Require(cheatView != null && !cheatView.gameObject.activeSelf, "CheatConsole view should start disabled.");
                RequireCursorState(true, "MainMenu should start with an available cursor.");

                cheatInstanceId = cheat.GetInstanceID();
                CheatConsole.ToggleConsole();
                Require(CheatConsole.IsOpen && cheatView.gameObject.activeInHierarchy, "CheatConsole did not open.");
                RequireCursorState(true, "Opening CheatConsole in MainMenu should keep the cursor available.");
                CheatConsole.ToggleConsole();
                Require(!CheatConsole.IsOpen && !cheatView.gameObject.activeSelf, "CheatConsole did not close completely.");
                RequireCursorState(true, "Closing CheatConsole incorrectly hid the MainMenu cursor.");

                LoadingScreen.LoadScene("Gameplay");
                LoadingScreen loading = UnityEngine.Object.FindFirstObjectByType<LoadingScreen>(FindObjectsInactive.Include);
                Require(loading != null && LoadingScreen.IsLoading, "LoadingScreen did not start an asynchronous load.");
                LoadingScreenView loadingView = loading.GetComponentInChildren<LoadingScreenView>(true);
                Require(loadingView != null && loadingView.gameObject.activeInHierarchy, "LoadingScreen view did not open.");
                Require(CursorStateCoordinator.IsHiddenForced, "LoadingScreen did not request priority cursor hiding.");
                RequireCursorState(false, "LoadingScreen should hide the cursor even while MainMenu still exists.");

                loadingInstanceId = loading.GetInstanceID();
                deadline = EditorApplication.timeSinceStartup + 30d;
                EditorApplication.update -= WaitForSceneLoad;
                EditorApplication.update += WaitForSceneLoad;
            }
            catch (Exception exception)
            {
                Fail(exception);
            }
        }

        private static void WaitForSceneLoad()
        {
            if (!EditorApplication.isPlaying)
            {
                EditorApplication.update -= WaitForSceneLoad;
                return;
            }

            if (EditorApplication.timeSinceStartup >= deadline)
            {
                Fail(new TimeoutException("Gameplay did not finish loading within 30 seconds."));
                return;
            }

            if (SceneManager.GetActiveScene().name != "Gameplay" || LoadingScreen.IsLoading)
            {
                return;
            }

            EditorApplication.update -= WaitForSceneLoad;
            try
            {
                LoadingScreen loading = UnityEngine.Object.FindFirstObjectByType<LoadingScreen>(FindObjectsInactive.Include);
                CheatConsole cheat = UnityEngine.Object.FindFirstObjectByType<CheatConsole>(FindObjectsInactive.Include);
                Require(loading != null && loading.GetInstanceID() == loadingInstanceId,
                    "LoadingScreen did not persist across the scene change.");
                Require(cheat != null && cheat.GetInstanceID() == cheatInstanceId,
                    "CheatConsole did not persist across the scene change.");

                LoadingScreenView loadingView = loading.GetComponentInChildren<LoadingScreenView>(true);
                CheatConsoleView cheatView = cheat.GetComponentInChildren<CheatConsoleView>(true);
                Require(loadingView != null && !loadingView.gameObject.activeSelf,
                    "LoadingScreen view was not disabled after loading.");
                Require(cheatView != null && !cheatView.gameObject.activeSelf,
                    "CheatConsole view should remain disabled after loading.");
                Require(UnityEngine.Object.FindObjectsByType<LoadingScreen>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length == 1,
                    "More than one LoadingScreen controller exists.");
                Require(UnityEngine.Object.FindObjectsByType<CheatConsole>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length == 1,
                    "More than one CheatConsole controller exists.");
                Require(!CursorStateCoordinator.IsHiddenForced, "LoadingScreen retained its hidden-cursor request after loading.");
                RequireCursorState(false, "Gameplay should start with a hidden and locked cursor.");

                CheatConsole.ToggleConsole();
                Require(CheatConsole.IsOpen && cheatView.gameObject.activeInHierarchy,
                    "CheatConsole did not open after the scene change.");
                RequireCursorState(true, "CheatConsole did not release the cursor in Gameplay.");
                CheatConsole.ToggleConsole();
                Require(!CheatConsole.IsOpen && !cheatView.gameObject.activeSelf,
                    "CheatConsole did not close after the scene change.");
                RequireCursorState(false, "Closing CheatConsole did not restore the Gameplay cursor state.");
            }
            catch (Exception exception)
            {
                Fail(exception);
                return;
            }

            EditorApplication.ExitPlaymode();
        }

        private static void Fail(Exception exception)
        {
            EditorApplication.update -= WaitForSceneLoad;
            SessionState.SetString(ErrorKey, exception.ToString());
            if (EditorApplication.isPlaying)
            {
                EditorApplication.ExitPlaymode();
            }
        }

        private static void Require(bool condition, string message)
        {
            if (!condition)
            {
                throw new InvalidOperationException(message);
            }
        }

        private static void RequireCursorState(bool visible, string message)
        {
            Require(CursorStateCoordinator.ShouldShowCursor == visible, message + " Coordinator state is incorrect.");
            Require(Cursor.visible == visible, message + " Cursor visibility is incorrect.");
            if (!Application.isBatchMode)
            {
                CursorLockMode expectedLockMode = visible ? CursorLockMode.None : CursorLockMode.Locked;
                Require(Cursor.lockState == expectedLockMode, message + " Cursor lock mode is incorrect.");
            }
        }

        private static void Finish(int exitCode, string message)
        {
            EditorApplication.update -= WaitForSceneLoad;
            SessionState.EraseBool(RunningKey);
            SessionState.EraseString(ErrorKey);
            bool exitWhenFinished =
                SessionState.GetBool(
                    ExitWhenFinishedKey,
                    false);
            SessionState.EraseBool(ExitWhenFinishedKey);
            if (exitCode == 0)
            {
                Debug.Log(message);
            }
            else
            {
                Debug.LogError(message);
            }

            if (Application.isBatchMode || exitWhenFinished)
            {
                EditorApplication.Exit(exitCode);
            }
        }
    }
}
