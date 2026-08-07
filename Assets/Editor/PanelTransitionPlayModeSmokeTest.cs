using System;
using System.Collections;
using System.Reflection;
using DiviniumShardana.Settings;
using DiviniumShardana.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace DiviniumShardana.Editor
{
    [InitializeOnLoad]
    public static class PanelTransitionPlayModeSmokeTest
    {
        private const string RunningKey =
            "divinium.panel_transition_smoke.running";
        private const string StageKey =
            "divinium.panel_transition_smoke.stage";
        private const string ErrorKey =
            "divinium.panel_transition_smoke.error";
        private const string HadReduceMotionKey =
            "divinium.panel_transition_smoke.had_reduce_motion";
        private const string ReduceMotionValueKey =
            "divinium.panel_transition_smoke.reduce_motion_value";
        private const string MainMenuScenePath =
            "Assets/Scenes/MainMenu.unity";
        private const string GameplayScenePath =
            "Assets/Scenes/Gameplay.unity";
        private const float TestDuration = 0.08f;

        static PanelTransitionPlayModeSmokeTest()
        {
            EditorApplication.playModeStateChanged -=
                HandlePlayModeStateChanged;
            EditorApplication.playModeStateChanged +=
                HandlePlayModeStateChanged;
        }

        [MenuItem("DIVINIUM/UI/Run Panel Transition Play Mode Smoke Test")]
        public static void Run()
        {
            SessionState.SetBool(RunningKey, true);
            SessionState.SetInt(StageKey, 1);
            SessionState.EraseString(ErrorKey);
            SessionState.SetBool(
                HadReduceMotionKey,
                PlayerPrefs.HasKey(GameSettingsKeys.ReduceMotion));
            SessionState.SetInt(
                ReduceMotionValueKey,
                PlayerPrefs.GetInt(GameSettingsKeys.ReduceMotion, 0));
            PlayerPrefs.SetInt(GameSettingsKeys.ReduceMotion, 0);
            PlayerPrefs.Save();
            EditorSceneManager.OpenScene(MainMenuScenePath);
            EditorApplication.EnterPlaymode();
        }

        public static void RunFromCommandLine()
        {
            Run();
        }

        private static void HandlePlayModeStateChanged(
            PlayModeStateChange state)
        {
            if (!SessionState.GetBool(RunningKey, false))
            {
                return;
            }

            if (state == PlayModeStateChange.EnteredPlayMode)
            {
                BeginRuntimeTest(SessionState.GetInt(StageKey, 1));
                return;
            }

            if (state != PlayModeStateChange.EnteredEditMode)
            {
                return;
            }

            string error = SessionState.GetString(ErrorKey, string.Empty);
            int stage = SessionState.GetInt(StageKey, 1);
            if (string.IsNullOrEmpty(error) && stage == 1)
            {
                SessionState.SetInt(StageKey, 2);
                PlayerPrefs.SetInt(GameSettingsKeys.ReduceMotion, 0);
                PlayerPrefs.Save();
                EditorSceneManager.OpenScene(GameplayScenePath);
                EditorApplication.delayCall +=
                    EditorApplication.EnterPlaymode;
                return;
            }

            RestoreReduceMotionPreference();
            Finish(
                string.IsNullOrEmpty(error) ? 0 : 1,
                string.IsNullOrEmpty(error)
                    ? "Panel transition Play Mode smoke test passed."
                    : "Panel transition Play Mode smoke test failed: " +
                        error);
        }

        private static void BeginRuntimeTest(int stage)
        {
            try
            {
                if (stage == 2)
                {
                    BeginPauseMenuTest();
                    return;
                }

                MainMenuController controller = UnityEngine.Object
                    .FindFirstObjectByType<MainMenuController>(
                        FindObjectsInactive.Include);
                MainMenuView view = UnityEngine.Object
                    .FindFirstObjectByType<MainMenuView>(
                        FindObjectsInactive.Include);
                Require(controller != null && view != null,
                    "MainMenu transition test could not find its controller " +
                    "or view.");

                SetTransitionField(controller, "usePanelTransitions", true);
                SetTransitionField(
                    controller,
                    "panelTransitionDuration",
                    TestDuration);
                controller.StartCoroutine(RunRuntimeTest(controller, view));
            }
            catch (Exception exception)
            {
                Fail(exception);
            }
        }

        private static void BeginPauseMenuTest()
        {
            PauseMenuController controller = UnityEngine.Object
                .FindFirstObjectByType<PauseMenuController>(
                    FindObjectsInactive.Include);
            PauseMenuView view = UnityEngine.Object
                .FindFirstObjectByType<PauseMenuView>(
                    FindObjectsInactive.Include);
            Require(controller != null && view != null,
                "PauseMenu transition test could not find its controller " +
                "or view.");
            CanvasGroup settingsRoot = GetSettingsGroup(
                view.sharedSettingsView,
                "root");
            Require(settingsRoot != null,
                "PauseMenu shared Settings root is missing.");

            SetTransitionField(
                controller,
                "usePanelTransitions",
                true);
            SetTransitionField(
                controller,
                "panelTransitionDuration",
                TestDuration);
            controller.StartCoroutine(
                RunPauseMenuTest(controller, view, settingsRoot));
        }

        private static IEnumerator RunRuntimeTest(
            MainMenuController controller,
            MainMenuView view)
        {
            MethodInfo showMainMenu = typeof(MainMenuController).GetMethod(
                "ShowMainMenu",
                BindingFlags.Instance | BindingFlags.NonPublic);

            try
            {
                Require(showMainMenu != null,
                    "MainMenu splash transition entry point is missing.");
                showMainMenu.Invoke(controller, null);
                RequireTransitionStarted(
                    view.mainMenuGroup,
                    "Main menu fade-in");
                Require(
                    view.splashGroup.gameObject.activeSelf &&
                    !view.splashGroup.blocksRaycasts,
                    "Splash did not begin a non-interactive fade-out.");
            }
            catch (Exception exception)
            {
                Fail(exception);
                yield break;
            }

            yield return WaitForSettled(
                view.mainMenuGroup,
                true,
                view.splashGroup,
                false);

            try
            {
                RequireVisible(view.mainMenuGroup, "Main menu");
                RequireInactiveAndNormalized(view.splashGroup, "Splash");

                view.creditsButton.onClick.Invoke();
                Require(
                    view.mainMenuGroup.gameObject.activeSelf &&
                    !view.mainMenuGroup.blocksRaycasts,
                    "Outgoing main menu stopped fading before completion.");
                RequireTransitionStarted(
                    view.creditsGroup,
                    "Credits fade-in");
            }
            catch (Exception exception)
            {
                Fail(exception);
                yield break;
            }

            yield return WaitForSettled(
                view.creditsGroup,
                true,
                view.mainMenuGroup,
                false);

            try
            {
                RequireInactiveAndNormalized(
                    view.mainMenuGroup,
                    "Main menu");
                RequireVisible(view.creditsGroup, "Credits");

                PlayerPrefs.SetInt(GameSettingsKeys.ReduceMotion, 1);
                showMainMenu.Invoke(controller, null);
                RequireVisible(
                    view.mainMenuGroup,
                    "Main menu with Reduce Motion");
                RequireInactiveAndNormalized(
                    view.creditsGroup,
                    "Credits with Reduce Motion");
                PlayerPrefs.SetInt(GameSettingsKeys.ReduceMotion, 0);
            }
            catch (Exception exception)
            {
                Fail(exception);
                yield break;
            }

            EditorApplication.ExitPlaymode();
        }

        private static IEnumerator RunPauseMenuTest(
            PauseMenuController controller,
            PauseMenuView view,
            CanvasGroup settingsRoot)
        {
            MethodInfo handleEscape = typeof(PauseMenuController).GetMethod(
                "HandleEscapePressed",
                BindingFlags.Instance | BindingFlags.NonPublic);

            try
            {
                Require(handleEscape != null,
                    "PauseMenu escape handler is missing.");
                controller.OpenPauseMenu();
                RequireTransitionStarted(
                    view.rootGroup,
                    "Pause root fade-in");
                RequireTransitionStarted(
                    view.mainGroup,
                    "Pause main panel fade-in");
            }
            catch (Exception exception)
            {
                Fail(exception);
                yield break;
            }

            yield return WaitForSettled(
                view.rootGroup,
                true,
                view.mainGroup,
                true);

            try
            {
                RequireVisible(view.rootGroup, "Pause root");
                RequireVisible(view.mainGroup, "Pause main panel");

                controller.ShowSettingsMenu();
                RequireTransitionStarted(
                    settingsRoot,
                    "Pause settings fade-in");
                handleEscape.Invoke(controller, null);
                Require(controller.IsPaused,
                    "Esc during Settings fade resumed gameplay.");
            }
            catch (Exception exception)
            {
                Fail(exception);
                yield break;
            }

            yield return WaitForSettled(
                view.mainGroup,
                true,
                settingsRoot,
                false);

            try
            {
                RequireVisible(
                    view.mainGroup,
                    "Pause main panel after closing Settings");
                RequireInactiveAndNormalized(
                    settingsRoot,
                    "Pause Settings");

                controller.RequestExitGame();
                RequireTransitionStarted(
                    view.confirmationGroup,
                    "Pause confirmation fade-in");
                handleEscape.Invoke(controller, null);
                Require(controller.IsPaused,
                    "Esc during confirmation fade resumed gameplay.");
            }
            catch (Exception exception)
            {
                Fail(exception);
                yield break;
            }

            yield return WaitForSettled(
                view.mainGroup,
                true,
                view.confirmationGroup,
                false);

            try
            {
                RequireVisible(
                    view.mainGroup,
                    "Pause main panel after cancelling confirmation");
                RequireInactiveAndNormalized(
                    view.confirmationGroup,
                    "Pause confirmation");
                controller.ResumeGame();
                Require(!controller.IsPaused,
                    "Resume did not release the paused state.");
            }
            catch (Exception exception)
            {
                Fail(exception);
                yield break;
            }

            yield return WaitForSettled(
                view.rootGroup,
                false,
                view.mainGroup,
                false);

            try
            {
                RequireInactiveAndNormalized(view.rootGroup, "Pause root");
                RequireInactiveAndNormalized(
                    view.mainGroup,
                    "Pause main panel");
            }
            catch (Exception exception)
            {
                Fail(exception);
                yield break;
            }

            EditorApplication.ExitPlaymode();
        }

        private static void RequireTransitionStarted(
            CanvasGroup group,
            string label)
        {
            Require(group != null && group.gameObject.activeSelf,
                label + " did not activate its target panel.");
            Require(!group.interactable && !group.blocksRaycasts,
                label + " accepted input before completing.");
            Require(group.alpha < 1f,
                label + " completed without a visible transition.");
        }

        private static IEnumerator WaitForSettled(
            CanvasGroup visibleGroup,
            bool visibleTarget,
            CanvasGroup hiddenGroup,
            bool hiddenTarget)
        {
            float deadline = Time.realtimeSinceStartup + 1f;
            while (Time.realtimeSinceStartup < deadline &&
                (!HasSettled(visibleGroup, visibleTarget) ||
                !HasSettled(hiddenGroup, hiddenTarget)))
            {
                yield return null;
            }
        }

        private static bool HasSettled(
            CanvasGroup group,
            bool visible)
        {
            if (group == null)
            {
                return false;
            }

            return visible
                ? group.gameObject.activeSelf && group.alpha > 0.999f &&
                    group.interactable && group.blocksRaycasts
                : !group.gameObject.activeSelf && group.alpha > 0.999f &&
                    !group.interactable && !group.blocksRaycasts;
        }

        private static void RequireVisible(CanvasGroup group, string label)
        {
            Require(group != null && group.gameObject.activeSelf &&
                group.alpha > 0.999f && group.interactable &&
                group.blocksRaycasts,
                label + " did not finish in a visible, interactive state.");
        }

        private static void RequireInactiveAndNormalized(
            CanvasGroup group,
            string label)
        {
            Require(group != null && !group.gameObject.activeSelf,
                label + " remained active after its fade-out.");
            Require(group.alpha > 0.999f && !group.interactable &&
                !group.blocksRaycasts,
                label + " retained a hidden alpha/interactivity state.");
        }

        private static void SetTransitionField<T>(
            MonoBehaviour controller,
            string fieldName,
            T value)
        {
            FieldInfo field = controller.GetType().GetField(
                fieldName,
                BindingFlags.Instance | BindingFlags.NonPublic);
            Require(field != null,
                "Missing menu transition field: " + fieldName);
            field.SetValue(controller, value);
        }

        private static CanvasGroup GetSettingsGroup(
            SettingsMenuView settingsView,
            string fieldName)
        {
            if (settingsView == null)
            {
                return null;
            }

            SerializedProperty references = new SerializedObject(settingsView)
                .FindProperty("references");
            return references?.FindPropertyRelative(fieldName)
                ?.objectReferenceValue as CanvasGroup;
        }

        private static void RestoreReduceMotionPreference()
        {
            if (SessionState.GetBool(HadReduceMotionKey, false))
            {
                PlayerPrefs.SetInt(
                    GameSettingsKeys.ReduceMotion,
                    SessionState.GetInt(ReduceMotionValueKey, 0));
            }
            else
            {
                PlayerPrefs.DeleteKey(GameSettingsKeys.ReduceMotion);
            }
            PlayerPrefs.Save();
        }

        private static void Fail(Exception exception)
        {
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

        private static void Finish(int exitCode, string message)
        {
            SessionState.EraseBool(RunningKey);
            SessionState.EraseInt(StageKey);
            SessionState.EraseString(ErrorKey);
            SessionState.EraseBool(HadReduceMotionKey);
            SessionState.EraseInt(ReduceMotionValueKey);
            if (exitCode == 0)
            {
                Debug.Log(message);
            }
            else
            {
                Debug.LogError(message);
            }

            if (Application.isBatchMode)
            {
                EditorApplication.Exit(exitCode);
            }
        }
    }
}
