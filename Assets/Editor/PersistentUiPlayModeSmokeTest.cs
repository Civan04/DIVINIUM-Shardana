using System;
using System.Collections;
using System.IO;
using DiviniumShardana.Settings;
using DiviniumShardana.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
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
        private static Quaternion initialSpiralRotation;
        private static bool spiralMotionObserved;
        private static bool loadingLayoutCaptured;
        private static bool preludeCaptured;
        private static bool reduceMotion;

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
            spiralMotionObserved = false;
            loadingLayoutCaptured = false;
            preludeCaptured = false;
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
            Require(loadingView.SpiralImage.sprite != null,
                "LoadingScreen spiral sprite is missing.");
            Transform[] loadingTransforms = loadingPrefab
                .GetComponentsInChildren<Transform>(true);
            int spiralCount = 0;
            for (int i = 0; i < loadingTransforms.Length; i++)
            {
                if (loadingTransforms[i].name == "Spiral Indicator")
                {
                    spiralCount++;
                }
            }
            Require(spiralCount == 1,
                "LoadingScreen must contain exactly one spiral indicator.");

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
                AssertReadable(cheatView, "Cheat Console Main Menu");
                RequireCursorState(true, "Opening CheatConsole in MainMenu should keep the cursor available.");
                CheatConsole.ToggleConsole();
                Require(!CheatConsole.IsOpen && !cheatView.gameObject.activeSelf, "CheatConsole did not close completely.");
                RequireCursorState(true, "Closing CheatConsole incorrectly hid the MainMenu cursor.");

                LoadingScreen.LoadScene(
                    "CheatRoom",
                    LoadingTransitionStyle.NewGame);
                LoadingScreen loading = UnityEngine.Object.FindFirstObjectByType<LoadingScreen>(FindObjectsInactive.Include);
                Require(loading != null && LoadingScreen.IsLoading, "LoadingScreen did not start an asynchronous load.");
                LoadingScreenView loadingView = loading.GetComponentInChildren<LoadingScreenView>(true);
                Require(loadingView != null && loadingView.gameObject.activeInHierarchy, "LoadingScreen view did not open.");
                Require(
                    loading.ActiveTransitionStyle ==
                    LoadingTransitionStyle.NewGame,
                    "LoadingScreen did not enter its New Game presentation.");
                Require(loadingView.SpiralImage.sprite != null &&
                    loadingView.SpiralGroup.alpha >= 0f,
                    "LoadingScreen spiral is not configured at runtime.");
                Require(CursorStateCoordinator.IsHiddenForced, "LoadingScreen did not request priority cursor hiding.");
                RequireCursorState(false, "LoadingScreen should hide the cursor even while MainMenu still exists.");

                loadingInstanceId = loading.GetInstanceID();
                initialSpiralRotation =
                    loadingView.SpiralTransform.localRotation;
                reduceMotion = GameSettingsStore.ReduceMotion;
                if (!reduceMotion &&
                    SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null)
                {
                    loading.StartCoroutine(
                        CapturePreludeAfterDelay(loadingView));
                }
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

            if (SceneManager.GetActiveScene().name != "CheatRoom" || LoadingScreen.IsLoading)
            {
                ObserveLoadingPresentation();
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
                Require(reduceMotion || spiralMotionObserved,
                    "Loading spiral did not rotate while motion was enabled.");
                Require(
                    SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null ||
                    loadingLayoutCaptured,
                    "Loading layout screenshot was not captured.");
                Require(
                    reduceMotion ||
                    SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null ||
                    preludeCaptured,
                    "New Game prelude screenshot was not captured.");

                CheatConsole.ToggleConsole();
                Require(CheatConsole.IsOpen && cheatView.gameObject.activeInHierarchy,
                    "CheatConsole did not open after the scene change.");
                AssertReadable(cheatView, "Cheat Console Gameplay");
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

        private static void ObserveLoadingPresentation()
        {
            LoadingScreen loading = UnityEngine.Object
                .FindFirstObjectByType<LoadingScreen>(
                    FindObjectsInactive.Include);
            if (loading == null)
            {
                return;
            }

            LoadingScreenView view = loading.GetComponentInChildren<
                LoadingScreenView>(true);
            if (view == null || !view.gameObject.activeInHierarchy)
            {
                return;
            }

            if (!reduceMotion && Quaternion.Angle(
                    initialSpiralRotation,
                    view.SpiralTransform.localRotation) > 0.5f)
            {
                spiralMotionObserved = true;
            }

            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
            {
                return;
            }

            if (!preludeCaptured && !reduceMotion &&
                view.SpiralGroup.alpha > 0.35f &&
                view.ContentGroup.alpha < 0.15f)
            {
                CaptureLoadingLayout(
                    view,
                    "NewGamePrelude",
                    1280,
                    720);
                preludeCaptured = true;
            }

            if (!loadingLayoutCaptured && view.ContentGroup.alpha > 0.99f &&
                view.ProgressFill.anchorMax.x > 0.25f)
            {
                CaptureLoadingLayout(view, "Loading", 1280, 720);
                CaptureLoadingLayout(view, "Loading", 800, 600);
                loadingLayoutCaptured = true;
            }
        }

        private static IEnumerator CapturePreludeAfterDelay(
            LoadingScreenView view)
        {
            float deadline = Time.realtimeSinceStartup + 0.75f;
            while (view != null && view.gameObject.activeInHierarchy &&
                Time.realtimeSinceStartup < deadline)
            {
                if (view.SpiralGroup.alpha > 0.1f &&
                    view.ContentGroup.alpha < 0.95f)
                {
                    CaptureLoadingLayout(
                        view,
                        "NewGamePrelude",
                        1280,
                        720);
                    preludeCaptured = true;
                    yield break;
                }
                yield return null;
            }
        }

        private static void CaptureLoadingLayout(
            LoadingScreenView view,
            string phase,
            int width,
            int height)
        {
            Camera camera = Camera.main != null
                ? Camera.main
                : UnityEngine.Object.FindFirstObjectByType<Camera>();
            Require(camera != null && view.Canvas != null,
                "Loading screenshot has no camera or canvas.");

            string path = Path.Combine(
                Path.GetTempPath(),
                "DiviniumLoading_" + phase + "_" + width + "x" +
                height + ".png");
            Canvas canvas = view.Canvas;
            RenderMode previousMode = canvas.renderMode;
            Camera previousWorldCamera = canvas.worldCamera;
            float previousPlaneDistance = canvas.planeDistance;
            RenderTexture previousTarget = camera.targetTexture;
            RenderTexture previousActive = RenderTexture.active;
            var renderTexture = new RenderTexture(
                width,
                height,
                24,
                RenderTextureFormat.ARGB32);
            var texture = new Texture2D(
                width,
                height,
                TextureFormat.RGB24,
                false);
            try
            {
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = 1f;
                camera.targetTexture = renderTexture;
                Canvas.ForceUpdateCanvases();
                AssertReadable(
                    view,
                    "Loading " + phase + " " + width + "x" + height);
                camera.Render();
                Canvas.ForceUpdateCanvases();
                camera.Render();
                RenderTexture.active = renderTexture;
                texture.ReadPixels(
                    new Rect(0f, 0f, width, height),
                    0,
                    0);
                texture.Apply();
                File.WriteAllBytes(path, texture.EncodeToPNG());
                Require(ContainsLoadingPalette(texture),
                    "Loading UI was blank at " + width + "x" + height + ".");
            }
            finally
            {
                canvas.renderMode = previousMode;
                canvas.worldCamera = previousWorldCamera;
                canvas.planeDistance = previousPlaneDistance;
                camera.targetTexture = previousTarget;
                RenderTexture.active = previousActive;
                renderTexture.Release();
                UnityEngine.Object.DestroyImmediate(renderTexture);
                UnityEngine.Object.DestroyImmediate(texture);
            }
        }

        private static bool ContainsLoadingPalette(Texture2D texture)
        {
            int blackSamples = 0;
            int goldSamples = 0;
            for (int y = 0; y < texture.height; y += 5)
            {
                for (int x = 0; x < texture.width; x += 5)
                {
                    Color pixel = texture.GetPixel(x, y);
                    float luminance = pixel.r * 0.2126f +
                        pixel.g * 0.7152f + pixel.b * 0.0722f;
                    if (luminance < 0.04f)
                    {
                        blackSamples++;
                    }
                    if (pixel.r > 0.35f && pixel.r > pixel.g * 1.08f &&
                        pixel.g > pixel.b * 1.2f)
                    {
                        goldSamples++;
                    }
                }
            }
            return blackSamples > 500 && goldSamples > 5;
        }

        private static void AssertReadable(
            Component root,
            string context)
        {
            UiTextReadabilityAssertions.AssertVisibleTextFits(root, context);
            UiTextReadabilityAssertions.AssertSiblingTextDoesNotOverlap(
                root,
                context);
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
