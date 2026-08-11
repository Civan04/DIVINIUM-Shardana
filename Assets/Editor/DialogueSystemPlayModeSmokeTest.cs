using System;
using System.IO;
using DiviniumShardana.Dialogue;
using DiviniumShardana.Gameplay;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Settings;
using DiviniumShardana.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;

namespace DiviniumShardana.Editor
{
    [InitializeOnLoad]
    public static class DialogueSystemPlayModeSmokeTest
    {
        private const string RunningKey = "divinium.dialogue_smoke.running";
        private const string ErrorKey = "divinium.dialogue_smoke.error";
        private const string CheatRoomScenePath = "Assets/Scenes/CheatRoom.unity";
        private const string AutoAdvanceKey =
            GameSettingsKeys.AutoAdvanceDialogues;
        private const string FastForwardModeKey =
            GameSettingsKeys.FastForwardMode;

        private static DialogueController controller;
        private static DialogueSaveComponent saveState;
        private static DialogueAsset standardDialogue;
        private static DialogueAsset visualNovelDialogue;
        private static PauseMenuController pauseMenu;
        private static Locale originalLocale;
        private static bool hadAutoAdvancePreference;
        private static int originalAutoAdvancePreference;
        private static bool hadFastForwardModePreference;
        private static int originalFastForwardModePreference;
        private static int onceEventCount;
        private static int frame;
        private static double phaseDeadline;
        private static TestPhase phase;

        static DialogueSystemPlayModeSmokeTest()
        {
            EditorApplication.playModeStateChanged -= HandlePlayModeStateChanged;
            EditorApplication.playModeStateChanged += HandlePlayModeStateChanged;
            EditorApplication.update -= Tick;
        }

        [MenuItem("DIVINIUM/Dialogue/Run Dialogue Play Mode Smoke Test")]
        public static void Run()
        {
            SessionState.SetBool(RunningKey, true);
            SessionState.EraseString(ErrorKey);
            EditorSceneManager.OpenScene(CheatRoomScenePath);
            EditorApplication.EnterPlaymode();
        }

        private static void HandlePlayModeStateChanged(PlayModeStateChange state)
        {
            if (!SessionState.GetBool(RunningKey, false))
            {
                return;
            }
            if (state == PlayModeStateChange.EnteredPlayMode)
            {
                BeginTest();
                return;
            }
            if (state == PlayModeStateChange.EnteredEditMode)
            {
                string error = SessionState.GetString(ErrorKey, string.Empty);
                Finish(string.IsNullOrEmpty(error) ? 0 : 1, string.IsNullOrEmpty(error)
                    ? "Dialogue Play Mode smoke test passed."
                    : "Dialogue Play Mode smoke test failed: " + error);
            }
        }

        private static void BeginTest()
        {
            try
            {
                GameSaveSession session = UnityEngine.Object.FindFirstObjectByType<GameSaveSession>(FindObjectsInactive.Include);
                if (session != null)
                {
                    session.enabled = false;
                }
                controller = UnityEngine.Object.FindFirstObjectByType<DialogueController>(FindObjectsInactive.Include);
                saveState = UnityEngine.Object.FindFirstObjectByType<DialogueSaveComponent>(FindObjectsInactive.Include);
                pauseMenu = UnityEngine.Object.FindFirstObjectByType<PauseMenuController>(FindObjectsInactive.Include);
                standardDialogue = AssetDatabase.LoadAssetAtPath<DialogueAsset>("Assets/Dialogue/Prototype/Data/GuideBeaconDialogue.asset");
                visualNovelDialogue = AssetDatabase.LoadAssetAtPath<DialogueAsset>("Assets/Dialogue/Prototype/Data/ShardConsoleDialogue.asset");

                Require(controller != null && controller.View != null && controller.View.HasCoreReferences, "Dialogue prefab is missing or incomplete in Gameplay.");
                Require(UnityEngine.Object.FindObjectsByType<DialogueController>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length == 1,
                    "Gameplay must contain exactly one DialogueController.");
                Require(saveState != null, "DialogueSaveComponent is missing from Gameplay.");
                saveState.RestoreSave(new GameSaveData());
                Require(pauseMenu != null, "PauseMenuController is missing from Gameplay.");
                Require(standardDialogue != null && standardDialogue.IsValid(out _), "Standard sample dialogue is missing or invalid.");
                Require(visualNovelDialogue != null && visualNovelDialogue.IsValid(out _), "Visual novel sample dialogue is missing or invalid.");
                Require(GameObject.Find("Guide Beacon")?.GetComponent<NpcDialogueInteractable>()?.Dialogue == standardDialogue,
                    "Guide Beacon is not connected to the standard dialogue.");
                Require(GameObject.Find("Shard Console")?.GetComponent<NpcDialogueInteractable>()?.Dialogue == visualNovelDialogue,
                    "Shard Console is not connected to the visual novel dialogue.");
                RequireCursorState(false, "Gameplay should start with a hidden cursor before dialogue.");

                hadAutoAdvancePreference = PlayerPrefs.HasKey(AutoAdvanceKey);
                originalAutoAdvancePreference = PlayerPrefs.GetInt(AutoAdvanceKey, 0);
                PlayerPrefs.SetInt(AutoAdvanceKey, 0);
                hadFastForwardModePreference = PlayerPrefs.HasKey(
                    FastForwardModeKey);
                originalFastForwardModePreference = PlayerPrefs.GetInt(
                    FastForwardModeKey,
                    0);
                PlayerPrefs.SetInt(FastForwardModeKey, 0);
                originalLocale = LocalizationSettings.SelectedLocale;
                LocalizationSettings.InitializationOperation.WaitForCompletion();
                Locale english = LocalizationSettings.AvailableLocales.GetLocale("en");
                if (english != null)
                {
                    LocalizationSettings.SelectedLocale = english;
                }

                onceEventCount = 0;
                DialogueEventBus.EventRaised += HandleDialogueEvent;
                phase = TestPhase.InitialSettle;
                frame = 0;
                EditorApplication.update -= Tick;
                EditorApplication.update += Tick;
            }
            catch (Exception exception)
            {
                Fail(exception);
            }
        }

        private static void Tick()
        {
            if (!EditorApplication.isPlaying)
            {
                EditorApplication.update -= Tick;
                return;
            }

            try
            {
                switch (phase)
                {
                    case TestPhase.InitialSettle:
                        if (++frame >= 8)
                        {
                            TestInitialSettingsAndStartStandard();
                            phase = TestPhase.StandardDialogue;
                            frame = 0;
                        }
                        break;

                    case TestPhase.StandardDialogue:
                        if (++frame >= 2)
                        {
                            ReachChoice(controller, 3);
                            Require(controller.IsWaitingForChoice && controller.VisibleChoiceCount == 3,
                                "Standard dialogue did not expose exactly three choices.");
                            controller.OpenLog();
                            Require(controller.IsLogOpen && controller.View.LogContent.Contains("training chamber", StringComparison.OrdinalIgnoreCase),
                                "Current-conversation log does not contain the spoken standard lines.");
                            controller.CloseLog();
                            controller.ToggleFastForward();
                            Require(controller.IsFastForwardEnabled && controller.IsWaitingForChoice,
                                "Fast-forward should stay enabled but wait at a choice.");
                            controller.SelectChoice(0);
                            Require(controller.IsFastForwardEnabled && !controller.IsWaitingForChoice,
                                "Fast-forward did not resume after selecting a choice.");
                            phase = TestPhase.WaitForFastForwardCompletion;
                            phaseDeadline = Time.unscaledTime + 5d;
                            frame = 0;
                        }
                        break;

                    case TestPhase.WaitForFastForwardCompletion:
                        if (!DialogueController.IsDialogueActive)
                        {
                            Require(saveState.HasCompleted(standardDialogue.ConversationId), "Completed conversation was not recorded in save state.");
                            Require(onceEventCount == 1, "Once-per-save dialogue event did not run exactly once.");
                            Require(!DialogueController.CanStartFromInteraction,
                                "World interaction was not suppressed immediately after dialogue completion.");
                            Require(!DialogueController.TryStartDialogue(standardDialogue),
                                "The final advance input immediately reopened the completed dialogue.");
                            phase = TestPhase.InteractionCooldown;
                            phaseDeadline = Time.unscaledTime + 2d;
                            frame = 0;
                        }
                        else if (Time.unscaledTime >= phaseDeadline)
                        {
                            throw new TimeoutException(
                                "Fast-forward did not finish the selected dialogue branch. Node=" + (controller.CurrentNode?.nodeId ?? "<none>") +
                                ", lineComplete=" + controller.IsCurrentLineComplete +
                                ", fast=" + controller.IsFastForwardEnabled +
                                ", pause=" + pauseMenu.IsPaused +
                                ", cheat=" + CheatConsole.IsOpen +
                                ", loading=" + LoadingScreen.IsLoading + ".");
                        }
                        break;

                    case TestPhase.InteractionCooldown:
                        if (DialogueController.CanStartFromInteraction)
                        {
                            Require(DialogueController.TryStartDialogue(standardDialogue),
                                "NPC dialogue did not become available after releasing the interaction cooldown.");
                            controller.AbortDialogue();
                            TestRepeatAndOnceEvent();
                            TestStackedPause();
                            StartVisualNovel();
                            phase = TestPhase.VisualNovelDialogue;
                            frame = 0;
                        }
                        else if (Time.unscaledTime >= phaseDeadline)
                        {
                            throw new TimeoutException("NPC interaction remained blocked after the restart safety delay.");
                        }
                        break;

                    case TestPhase.VisualNovelDialogue:
                        if (++frame >= 2)
                        {
                            AdvanceCompletedLine(controller);
                            Require(!controller.View.LeftPortrait.gameObject.activeSelf,
                                "A speaker with no portraits should leave the visual-novel left slot empty.");
                            AdvanceCompletedLine(controller);
                            AdvanceCompletedLine(controller);
                            Require(controller.IsWaitingForChoice && controller.VisibleChoiceCount == 2,
                                "Visual-novel dialogue did not expose exactly two choices.");
                            Require(controller.View.LeftPortrait.gameObject.activeSelf && controller.View.RightPortrait.gameObject.activeSelf,
                                "Visual-novel portraits are not visible at the choice.");
                            Require(controller.View.RightPortrait.color.r > controller.View.LeftPortrait.color.r,
                                "The protagonist should be lit while the interlocutor is shaded at a choice.");
                            controller.OpenLog();
                            Require(!controller.View.LogContent.Contains("training chamber", StringComparison.OrdinalIgnoreCase),
                                "The visual-novel log retained lines from the previous conversation.");
                            controller.CloseLog();
                            TestLocaleRefresh();
                            controller.PreviewChoice(1);
                            CaptureDialogue("DialogueVisualNovel_16x9.png", 1280, 720);
                            CaptureDialogue("DialogueVisualNovel_Ultrawide.png", 1720, 720);
                            CaptureDialogue("DialogueVisualNovel_LowResolution.png", 800, 600);
                            controller.SelectChoice(1);
                            controller.AdvanceDialogue();
                            controller.AdvanceDialogue();
                            Require(!DialogueController.IsDialogueActive, "Visual-novel dialogue did not reach its end node.");
                            TestSaveRoundTrip();
                            Complete();
                        }
                        break;
                }
            }
            catch (Exception exception)
            {
                Fail(exception);
            }
        }

        private static void TestInitialSettingsAndStartStandard()
        {
            Require(controller.StartDialogue(standardDialogue), "Could not start the standard sample dialogue.");
            Require(DialogueController.IsDialogueActive && Mathf.Approximately(Time.timeScale, 0f),
                "Starting a dialogue did not pause the world.");
            RequireCursorState(true, "Starting a dialogue did not release the cursor.");
            Require(!controller.IsAutoPlayEnabled, "Conversation autoplay did not inherit the saved disabled setting.");
            Require(!controller.View.VisualNovelRoot.activeSelf, "Standard dialogue incorrectly enabled visual-novel presentation.");
            Require(!controller.IsCurrentLineComplete, "Typewriter line should begin progressively.");
            controller.ToggleAutoPlay();
            Require(controller.IsAutoPlayEnabled, "Local autoplay toggle did not enable.");
            controller.AbortDialogue();
            Require(!DialogueController.IsDialogueActive && Time.timeScale > 0f, "Aborting a dialogue did not resume gameplay.");
            RequireCursorState(false, "Closing a dialogue did not restore the Gameplay cursor state.");
            Require(controller.StartDialogue(standardDialogue), "Could not repeat the standard sample dialogue.");
            Require(!controller.IsAutoPlayEnabled, "Per-conversation autoplay leaked into the next conversation.");
        }

        private static void TestRepeatAndOnceEvent()
        {
            Require(controller.StartDialogue(standardDialogue), "A completed NPC dialogue could not be repeated.");
            ReachChoice(controller, 3);
            controller.SelectChoice(2);
            controller.AdvanceDialogue();
            controller.AdvanceDialogue();
            Require(!DialogueController.IsDialogueActive, "Repeated dialogue did not complete.");
            Require(onceEventCount == 1, "Once-per-save event ran again when the NPC repeated the dialogue.");
        }

        private static void TestStackedPause()
        {
            Require(controller.StartDialogue(standardDialogue), "Could not start dialogue for stacked-pause test.");
            RequireCursorState(true, "Dialogue cursor was unavailable before opening PauseMenu.");
            pauseMenu.OpenPauseMenu();
            Require(pauseMenu.IsPaused && Mathf.Approximately(Time.timeScale, 0f), "Pause menu did not stack over dialogue.");
            RequireCursorState(true, "PauseMenu hid the cursor while stacked over dialogue.");
            pauseMenu.ResumeGame();
            Require(!pauseMenu.IsPaused && DialogueController.IsDialogueActive && Mathf.Approximately(Time.timeScale, 0f),
                "Closing pause menu incorrectly resumed the world behind an active dialogue.");
            RequireCursorState(true, "Closing PauseMenu hid the cursor required by the active dialogue.");
            controller.AbortDialogue();
            Require(Time.timeScale > 0f, "World remained paused after both pause owners closed.");
            RequireCursorState(false, "Cursor remained available after dialogue and PauseMenu both closed.");
        }

        private static void StartVisualNovel()
        {
            Require(controller.StartDialogue(visualNovelDialogue), "Could not start the visual-novel sample dialogue.");
            Require(controller.View.VisualNovelRoot.activeSelf, "Visual-novel presentation root did not open.");
            Require(controller.View.LeftPortrait.gameObject.activeSelf && controller.View.RightPortrait.gameObject.activeSelf,
                "Initial visual-novel portraits are missing.");
        }

        private static void TestLocaleRefresh()
        {
            Locale italian = LocalizationSettings.AvailableLocales.GetLocale("it");
            Locale english = LocalizationSettings.AvailableLocales.GetLocale("en");
            Require(italian != null && english != null, "English or Italian locale is unavailable.");
            LocalizationSettings.SelectedLocale = italian;
            Require(controller.View.SpeakerNameText.text.Contains("Custode", StringComparison.OrdinalIgnoreCase),
                "Active dialogue did not refresh when language changed to Italian.");
            Require(controller.VisibleChoiceCount == 2, "Changing locale duplicated or removed visual-novel choices.");
            LocalizationSettings.SelectedLocale = english;
            Require(controller.View.SpeakerNameText.text.Contains("Warden", StringComparison.OrdinalIgnoreCase),
                "Active dialogue did not refresh when language changed back to English.");
        }

        private static void TestSaveRoundTrip()
        {
            var data = new GameSaveData();
            saveState.CaptureSave(data);
            GameObject temporary = new GameObject("Dialogue Save Round Trip");
            try
            {
                DialogueSaveComponent restored = temporary.AddComponent<DialogueSaveComponent>();
                restored.RestoreSave(data);
                Require(restored.HasCompleted(standardDialogue.ConversationId), "Completed dialogue did not survive save round trip.");
                Require(
                    restored.HasReadLine(
                        standardDialogue.ConversationId,
                        standardDialogue.StartNodeId),
                    "Read dialogue lines did not survive save round trip.");
                Require(restored.HasExecutedEvent("prototype.guide_met"), "Once-per-save event did not survive save round trip.");
                Require(restored.GetVariable("prototype.shard_answer") == "shape", "Dialogue variable did not survive save round trip.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(temporary);
            }
        }

        private static void ReachChoice(DialogueController target, int expectedCount)
        {
            for (int i = 0; i < 12 && !target.IsWaitingForChoice; i++)
            {
                target.AdvanceDialogue();
            }
            Require(target.IsWaitingForChoice && target.VisibleChoiceCount == expectedCount,
                "Dialogue did not reach the expected choice node.");
        }

        private static void AdvanceCompletedLine(DialogueController target)
        {
            target.AdvanceDialogue();
            target.AdvanceDialogue();
        }

        private static void HandleDialogueEvent(DialogueEventData dialogueEvent)
        {
            if (dialogueEvent != null && dialogueEvent.eventId == "prototype.guide_met")
            {
                onceEventCount++;
            }
        }

        private static void CaptureDialogue(string fileName, int width, int height)
        {
            Camera camera = Camera.main;
            Require(camera != null, "Gameplay has no main camera for dialogue screenshot.");
            Canvas canvas = controller.View.Canvas;
            RenderMode previousMode = canvas.renderMode;
            Camera previousWorldCamera = canvas.worldCamera;
            RenderTexture previousTarget = camera.targetTexture;
            RenderTexture previousActive = RenderTexture.active;
            var renderTexture = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            var texture = new Texture2D(width, height, TextureFormat.RGB24, false);
            try
            {
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = 1f;
                camera.targetTexture = renderTexture;
                Canvas.ForceUpdateCanvases();
                UiTextReadabilityAssertions.AssertVisibleTextFits(
                    controller.View,
                    "Dialogue " + width + "x" + height);
                UiTextReadabilityAssertions.AssertSiblingTextDoesNotOverlap(
                    controller.View,
                    "Dialogue " + width + "x" + height);
                camera.Render();
                Canvas.ForceUpdateCanvases();
                camera.Render();
                RenderTexture.active = renderTexture;
                texture.ReadPixels(new Rect(0f, 0f, width, height), 0, 0);
                texture.Apply();
                File.WriteAllBytes(Path.Combine(Path.GetTempPath(), fileName), texture.EncodeToPNG());
                Require(ContainsDialoguePalette(texture), "Dialogue UI was blank or missing its visual style at " + width + "x" + height + ".");
            }
            finally
            {
                canvas.renderMode = previousMode;
                canvas.worldCamera = previousWorldCamera;
                camera.targetTexture = previousTarget;
                RenderTexture.active = previousActive;
                renderTexture.Release();
                UnityEngine.Object.DestroyImmediate(renderTexture);
                UnityEngine.Object.DestroyImmediate(texture);
            }
        }

        private static bool ContainsDialoguePalette(Texture2D texture)
        {
            int lightSamples = 0;
            int darkSamples = 0;
            for (int y = 0; y < texture.height; y += 5)
            {
                for (int x = 0; x < texture.width; x += 5)
                {
                    Color pixel = texture.GetPixel(x, y);
                    float luminance = pixel.r * 0.2126f + pixel.g * 0.7152f + pixel.b * 0.0722f;
                    if (luminance > 0.28f)
                    {
                        lightSamples++;
                    }
                    else if (luminance < 0.06f)
                    {
                        darkSamples++;
                    }
                }
            }
            return lightSamples > 25 && darkSamples > 100;
        }

        private static void Complete()
        {
            CleanupRuntimeState();
            EditorApplication.update -= Tick;
            EditorApplication.ExitPlaymode();
        }

        private static void Fail(Exception exception)
        {
            CleanupRuntimeState();
            EditorApplication.update -= Tick;
            SessionState.SetString(ErrorKey, exception.ToString());
            if (EditorApplication.isPlaying)
            {
                EditorApplication.ExitPlaymode();
            }
        }

        private static void CleanupRuntimeState()
        {
            DialogueEventBus.EventRaised -= HandleDialogueEvent;
            if (controller != null && DialogueController.IsDialogueActive)
            {
                controller.AbortDialogue();
            }
            if (pauseMenu != null && pauseMenu.IsPaused)
            {
                pauseMenu.ResumeGame();
            }
            if (originalLocale != null)
            {
                LocalizationSettings.SelectedLocale = originalLocale;
            }
            if (hadAutoAdvancePreference)
            {
                PlayerPrefs.SetInt(AutoAdvanceKey, originalAutoAdvancePreference);
            }
            else
            {
                PlayerPrefs.DeleteKey(AutoAdvanceKey);
            }
            if (hadFastForwardModePreference)
            {
                PlayerPrefs.SetInt(
                    FastForwardModeKey,
                    originalFastForwardModePreference);
            }
            else
            {
                PlayerPrefs.DeleteKey(FastForwardModeKey);
            }
            GameplayTimeCoordinator.ResetForSceneLoad(1f);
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
            EditorApplication.update -= Tick;
            SessionState.EraseBool(RunningKey);
            SessionState.EraseString(ErrorKey);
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

        private enum TestPhase
        {
            InitialSettle,
            StandardDialogue,
            WaitForFastForwardCompletion,
            InteractionCooldown,
            VisualNovelDialogue
        }
    }
}
