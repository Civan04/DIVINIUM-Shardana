using System;
using System.Collections;
using System.Reflection;
using DiviniumShardana.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;

namespace DiviniumShardana.Editor
{
    [InitializeOnLoad]
    public static class MenuInputPlayModeSmokeTest
    {
        private const string RunningKey =
            "divinium.menu_input_smoke.running";
        private const string StageKey =
            "divinium.menu_input_smoke.stage";
        private const string ErrorKey =
            "divinium.menu_input_smoke.error";
        private const string MainMenuScenePath =
            "Assets/Scenes/MainMenu.unity";
        private const string CheatRoomScenePath =
            "Assets/Scenes/CheatRoom.unity";
        private static Gamepad testGamepad;

        static MenuInputPlayModeSmokeTest()
        {
            EditorApplication.playModeStateChanged -=
                HandlePlayModeStateChanged;
            EditorApplication.playModeStateChanged +=
                HandlePlayModeStateChanged;
        }

        [MenuItem("DIVINIUM/UI/Run Menu Input Play Mode Smoke Test")]
        public static void Run()
        {
            SessionState.SetBool(RunningKey, true);
            SessionState.SetInt(StageKey, 1);
            SessionState.EraseString(ErrorKey);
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
                EditorSceneManager.OpenScene(CheatRoomScenePath);
                var session = UnityEngine.Object.FindFirstObjectByType<DiviniumShardana.SaveSystem.GameSaveSession>();
                var settings = new SerializedObject(session);
                foreach (string field in new[] { "loadActiveSlotOnStart", "autoSaveOnQuit", "autoSaveOnPause" })
                    settings.FindProperty(field).boolValue = false;
                settings.ApplyModifiedPropertiesWithoutUndo();
                EditorApplication.delayCall +=
                    EditorApplication.EnterPlaymode;
                return;
            }

            Finish(
                string.IsNullOrEmpty(error) ? 0 : 1,
                string.IsNullOrEmpty(error)
                    ? "Menu input Play Mode smoke test passed."
                    : "Menu input Play Mode smoke test failed: " + error);
        }

        private static void BeginRuntimeTest(int stage)
        {
            try
            {
                if (stage == 1)
                {
                    MainMenuController controller = UnityEngine.Object
                        .FindFirstObjectByType<MainMenuController>(
                            FindObjectsInactive.Include);
                    MainMenuView view = UnityEngine.Object
                        .FindFirstObjectByType<MainMenuView>(
                            FindObjectsInactive.Include);
                    Require(controller != null && view != null,
                        "Main Menu input test could not find its controller " +
                        "or view.");
                    DisablePanelTransitions(controller);
                    controller.StartCoroutine(
                        RunMainMenuTest(controller, view));
                    return;
                }

                PauseMenuController pauseController = UnityEngine.Object
                    .FindFirstObjectByType<PauseMenuController>(
                        FindObjectsInactive.Include);
                PauseMenuView pauseView = UnityEngine.Object
                    .FindFirstObjectByType<PauseMenuView>(
                        FindObjectsInactive.Include);
                Require(pauseController != null && pauseView != null,
                    "Pause Menu input test could not find its controller " +
                    "or view.");
                GameMenuController gameMenuController = UnityEngine.Object
                    .FindFirstObjectByType<GameMenuController>(
                        FindObjectsInactive.Include);
                Require(gameMenuController != null,
                    "Game Menu input test could not find its controller.");
                DisablePanelTransitions(pauseController);
                DisablePanelTransitions(gameMenuController);
                pauseController.StartCoroutine(
                    RunPauseMenuTest(
                        pauseController,
                        pauseView,
                        gameMenuController));
            }
            catch (Exception exception)
            {
                Fail(exception);
            }
        }

        private static IEnumerator RunMainMenuTest(
            MainMenuController controller,
            MainMenuView view)
        {
            yield return null;

            try
            {
                Require(IsVisible(view.splashGroup),
                    "Main Menu splash did not start visible.");
                Require(!IsVisible(view.mainMenuGroup),
                    "Main Menu commands were visible before splash input.");
            }
            catch (Exception exception)
            {
                Fail(exception);
                yield break;
            }

            InvokePrivate(controller, "ShowMainMenu");
            yield return null;

            try
            {
                Require(IsVisible(view.mainMenuGroup) &&
                    !IsVisible(view.splashGroup),
                    "The splash transition did not reveal Main Menu commands.");
                RequireSelected(view.newGameButton,
                    "Main Menu did not focus New Game after the splash.");

                Selectable expectedDown =
                    view.newGameButton.FindSelectableOnDown();
                Require(expectedDown != null,
                    "New Game has no downward navigation target.");
            }
            catch (Exception exception)
            {
                Fail(exception);
                yield break;
            }

            Selectable keyboardTarget =
                view.newGameButton.FindSelectableOnDown();
            yield return Move(MoveDirection.Down);

            try
            {
                RequireSelected(keyboardTarget,
                    "Navigation Down did not move Main Menu focus.");
                Select(view.creditsButton);
            }
            catch (Exception exception)
            {
                Fail(exception);
                yield break;
            }

            yield return Submit();

            try
            {
                Require(IsVisible(view.creditsGroup),
                    "Submit did not open Credits.");
                Require(view.creditsBodyText.text.Contains("OpenStreetMap contributors") &&
                    view.creditsBodyText.text.Contains("openstreetmap.org/copyright") &&
                    view.creditsBodyText.text.Contains("Natural Earth"), "Existing Credits are missing geographic attribution.");
                RequireSelected(view.creditsBackButton,
                    "Credits did not focus their Back command.");
            }
            catch (Exception exception)
            {
                Fail(exception);
                yield break;
            }

            InvokePrivate(controller, "HandleBackPressed");
            yield return null;

            try
            {
                Require(IsVisible(view.mainMenuGroup),
                    "Back did not return from Credits.");
                RequireSelected(view.creditsButton,
                    "Returning from Credits lost the previous focus.");
            }
            catch (Exception exception)
            {
                Fail(exception);
                yield break;
            }

            yield return Click(view.settingsButton);

            Button mainInitialCategory = GetSettingsReference<Button>(
                view.sharedSettingsView,
                "gameplayCategoryButton");
            CanvasGroup mainSettingsRoot =
                GetSettingsReference<CanvasGroup>(
                    view.sharedSettingsView,
                    "root");
            try
            {
                Require(IsVisible(mainSettingsRoot),
                    "Mouse click did not open Main Menu Settings.");
                RequireSelected(mainInitialCategory,
                    "Main Menu Settings did not receive initial focus.");
            }
            catch (Exception exception)
            {
                Fail(exception);
                yield break;
            }

            InvokePrivate(controller, "HandleBackPressed");
            yield return null;

            try
            {
                Require(IsVisible(view.mainMenuGroup),
                    "Cancel did not close Main Menu Settings.");
                RequireSelected(view.settingsButton,
                    "Closing Settings did not restore its command focus.");
                Select(view.creditsButton);
            }
            catch (Exception exception)
            {
                Fail(exception);
                yield break;
            }

            yield return Submit();

            try
            {
                Require(IsVisible(view.creditsGroup),
                    "Submit did not open Credits through UI navigation.");
                RequireSelected(view.creditsBackButton,
                    "Credits opened through UI navigation have no usable focus.");
            }
            catch (Exception exception)
            {
                Fail(exception);
                yield break;
            }

            InvokePrivate(controller, "HandleBackPressed");
            yield return null;
            InvokePrivate(controller, "HandleBackPressed");
            yield return null;

            try
            {
                Require(IsVisible(view.confirmationDialogGroup),
                    "Cancel at the Main Menu root did not open " +
                    "the exit confirmation.");
                RequireSelected(view.confirmationCancelButton,
                    "Exit confirmation did not focus Cancel.");
            }
            catch (Exception exception)
            {
                Fail(exception);
                yield break;
            }

            InvokePrivate(controller, "HandleBackPressed");
            yield return null;

            try
            {
                Require(IsVisible(view.mainMenuGroup) &&
                    !IsVisible(view.confirmationDialogGroup),
                    "Cancel did not dismiss exit confirmation.");
                RequireSelected(view.exitGameButton,
                    "Dismissing exit confirmation lost Main Menu focus.");
            }
            catch (Exception exception)
            {
                Fail(exception);
                yield break;
            }

            CompleteStage();
        }

        private static IEnumerator RunPauseMenuTest(
            PauseMenuController controller,
            PauseMenuView view,
            GameMenuController gameMenuController)
        {
            yield return null;

            try
            {
                Require(!controller.IsPaused,
                    "Pause Menu began in the paused state.");
            }
            catch (Exception exception)
            {
                Fail(exception);
                yield break;
            }

            testGamepad = InputSystem.AddDevice<Gamepad>();
            yield return Press(GamepadButton.Select);

            try
            {
                Require(gameMenuController.IsOpen && !controller.IsPaused,
                    "Gamepad Select/View did not open the Game Menu.");
            }
            catch (Exception exception)
            {
                Fail(exception);
                yield break;
            }

            yield return Press(GamepadButton.Select);

            try
            {
                Require(!gameMenuController.IsOpen && !controller.IsPaused,
                    "Gamepad Select/View did not close the Game Menu.");
            }
            catch (Exception exception)
            {
                Fail(exception);
                yield break;
            }

            yield return Press(GamepadButton.Start);

            try
            {
                Require(controller.IsPaused && IsVisible(view.mainGroup),
                    "Gamepad Start/Menu did not open the Pause Menu.");
                RequireSelected(view.resumeButton,
                    "Pause Menu did not focus Resume.");
            }
            catch (Exception exception)
            {
                Fail(exception);
                yield break;
            }

            Selectable gamepadTarget =
                view.resumeButton.FindSelectableOnDown();
            yield return Move(MoveDirection.Down);

            try
            {
                Require(gamepadTarget != null,
                    "Resume has no downward gamepad navigation target.");
                RequireSelected(gamepadTarget,
                    "Navigation Down did not move Pause Menu focus.");
            }
            catch (Exception exception)
            {
                Fail(exception);
                yield break;
            }

            yield return Click(view.settingsButton);

            Button pauseInitialCategory = GetSettingsReference<Button>(
                view.sharedSettingsView,
                "gameplayCategoryButton");
            CanvasGroup pauseSettingsRoot =
                GetSettingsReference<CanvasGroup>(
                    view.sharedSettingsView,
                    "root");
            try
            {
                Require(IsVisible(pauseSettingsRoot),
                    "Mouse click did not open Pause Menu Settings.");
                RequireSelected(pauseInitialCategory,
                    "Pause Menu Settings did not receive initial focus.");
            }
            catch (Exception exception)
            {
                Fail(exception);
                yield break;
            }

            InvokePrivate(controller, "HandleEscapePressed");
            yield return null;

            try
            {
                Require(controller.IsPaused && IsVisible(view.mainGroup),
                    "Cancel did not return from Pause Settings.");
                RequireSelected(view.settingsButton,
                    "Returning from Pause Settings lost command focus.");
            }
            catch (Exception exception)
            {
                Fail(exception);
                yield break;
            }

            yield return Click(view.exitGameButton);

            try
            {
                Require(IsVisible(view.confirmationGroup),
                    "Mouse click did not open Pause exit confirmation.");
                RequireSelected(view.confirmationCancelButton,
                    "Pause exit confirmation did not focus Cancel.");
            }
            catch (Exception exception)
            {
                Fail(exception);
                yield break;
            }

            InvokePrivate(controller, "HandleEscapePressed");
            yield return null;

            try
            {
                Require(IsVisible(view.mainGroup) &&
                    !IsVisible(view.confirmationGroup),
                    "Cancel did not dismiss Pause confirmation.");
                RequireSelected(view.exitGameButton,
                    "Dismissing Pause confirmation lost command focus.");
            }
            catch (Exception exception)
            {
                Fail(exception);
                yield break;
            }

            InvokePrivate(controller, "HandleEscapePressed");
            yield return null;

            try
            {
                Require(!controller.IsPaused &&
                    !view.rootGroup.gameObject.activeSelf,
                    "Cancel did not resume gameplay from Pause.");
            }
            catch (Exception exception)
            {
                Fail(exception);
                yield break;
            }

            CleanupTestGamepad();
            CompleteStage();
        }

        private static IEnumerator Press(GamepadButton button)
        {
            Require(testGamepad != null && testGamepad.added,
                "Cannot simulate input without the test gamepad.");
            InputSystem.QueueStateEvent(
                testGamepad,
                new GamepadState().WithButton(button));
            yield return null;
            InputSystem.QueueStateEvent(testGamepad, new GamepadState());
            yield return null;
        }

        private static IEnumerator Move(MoveDirection direction)
        {
            Require(EventSystem.current != null &&
                EventSystem.current.currentSelectedGameObject != null,
                "Cannot navigate without an active menu selection.");
            Vector2 moveVector = direction switch
            {
                MoveDirection.Up => Vector2.up,
                MoveDirection.Down => Vector2.down,
                MoveDirection.Left => Vector2.left,
                MoveDirection.Right => Vector2.right,
                _ => Vector2.zero
            };
            var eventData = new AxisEventData(EventSystem.current)
            {
                moveDir = direction,
                moveVector = moveVector
            };
            ExecuteEvents.Execute(
                EventSystem.current.currentSelectedGameObject,
                eventData,
                ExecuteEvents.moveHandler);

            yield return null;
        }

        private static IEnumerator Submit()
        {
            Require(EventSystem.current != null &&
                EventSystem.current.currentSelectedGameObject != null,
                "Cannot submit without an active menu selection.");
            ExecuteEvents.Execute(
                EventSystem.current.currentSelectedGameObject,
                new BaseEventData(EventSystem.current),
                ExecuteEvents.submitHandler);
            yield return null;
        }

        private static IEnumerator Click(Button button)
        {
            Require(button != null && EventSystem.current != null,
                "Mouse test target or EventSystem is missing.");
            var eventData = new PointerEventData(EventSystem.current)
            {
                button = PointerEventData.InputButton.Left
            };
            ExecuteEvents.Execute(
                button.gameObject,
                eventData,
                ExecuteEvents.pointerDownHandler);
            ExecuteEvents.Execute(
                button.gameObject,
                eventData,
                ExecuteEvents.pointerUpHandler);
            ExecuteEvents.Execute(
                button.gameObject,
                eventData,
                ExecuteEvents.pointerClickHandler);
            yield return null;
        }

        private static void InvokePrivate(
            MonoBehaviour target,
            string methodName)
        {
            MethodInfo method = target != null
                ? target.GetType().GetMethod(
                    methodName,
                    BindingFlags.Instance | BindingFlags.NonPublic)
                : null;
            Require(method != null,
                (target != null ? target.GetType().Name : "Menu") +
                " is missing " + methodName + ".");
            method.Invoke(target, null);
        }

        private static T GetSettingsReference<T>(
            SettingsMenuView settingsView,
            string fieldName) where T : UnityEngine.Object
        {
            Require(settingsView != null,
                "Shared Settings view is missing.");
            SerializedObject serializedView =
                new SerializedObject(settingsView);
            SerializedProperty references =
                serializedView.FindProperty("references");
            SerializedProperty property = references != null
                ? references.FindPropertyRelative(fieldName)
                : null;
            T value = property != null
                ? property.objectReferenceValue as T
                : null;
            Require(value != null,
                "Shared Settings reference is missing: " + fieldName);
            return value;
        }

        private static void DisablePanelTransitions(MonoBehaviour controller)
        {
            FieldInfo field = controller.GetType().GetField(
                "usePanelTransitions",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Require(field != null,
                controller.GetType().Name +
                " is missing its transition switch.");
            field.SetValue(controller, false);
        }

        private static void Select(Selectable selectable)
        {
            Require(EventSystem.current != null && selectable != null,
                "Cannot set menu focus without an EventSystem or target.");
            EventSystem.current.SetSelectedGameObject(null);
            EventSystem.current.SetSelectedGameObject(
                selectable.gameObject);
        }

        private static void RequireSelected(
            Selectable selectable,
            string message)
        {
            Require(selectable != null && EventSystem.current != null &&
                EventSystem.current.currentSelectedGameObject ==
                selectable.gameObject,
                message);
        }

        private static bool IsVisible(CanvasGroup group)
        {
            return group != null && group.gameObject.activeInHierarchy &&
                group.alpha > 0.99f && group.interactable &&
                group.blocksRaycasts;
        }

        private static void CompleteStage()
        {
            EditorApplication.ExitPlaymode();
        }

        private static void Fail(Exception exception)
        {
            CleanupTestGamepad();
            SessionState.SetString(
                ErrorKey,
                exception.GetBaseException().Message);
            EditorApplication.ExitPlaymode();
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
            CleanupTestGamepad();
            SessionState.SetBool(RunningKey, false);
            SessionState.EraseInt(StageKey);
            SessionState.EraseString(ErrorKey);
            Debug.Log(message);
            if (Application.isBatchMode)
            {
                EditorApplication.Exit(exitCode);
            }
        }

        private static void CleanupTestGamepad()
        {
            if (testGamepad != null && testGamepad.added)
            {
                InputSystem.RemoveDevice(testGamepad);
            }
            testGamepad = null;
        }
    }
}
