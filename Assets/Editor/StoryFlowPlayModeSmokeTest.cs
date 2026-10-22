using System;
using System.IO;
using System.Reflection;
using DiviniumShardana.Dialogue;
using DiviniumShardana.GameData;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Mapping;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Settings;
using DiviniumShardana.Story;
using DiviniumShardana.UI;
using DiviniumShardana.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

namespace DiviniumShardana.Editor
{
    [InitializeOnLoad]
    public static class StoryFlowPlayModeSmokeTest
    {
        private const string RunningKey =
            "divinium.story_flow_smoke.running";
        private const string ErrorKey =
            "divinium.story_flow_smoke.error";
        private const string ExitWhenFinishedKey =
            "divinium.story_flow_smoke.exit";
        private const string CheatRoomScenePath =
            "Assets/Scenes/CheatRoom.unity";
        private const string ScreenshotPath =
            "/tmp/divinium_story_slideshow.png";

        private static GameSaveSession saveSession;
        private static GameObject saveGuard;
        private static StoryFlowStateSaveComponent state;
        private static StoryFlowController storyFlow;
        private static GameProgressSaveComponent progress;
        private static WorldEnvironmentController environment;
        private static MapSystemController mapSystem;
        private static SceneArrivalCoordinator arrivalCoordinator;
        private static SceneArrivalPoint arrivalPoint;
        private static StorySequenceInteractable sequenceInteractable;
        private static StoryRouteGateInteractable gate;
        private static StorySceneExitInteractable sceneExit;
        private static DialogueController dialogue;
        private static NarrativeSlideshowController slideshow;
        private static NarrativeSlideshowDefinition automaticSlideshow;
        private static Locale originalLocale;
        private static int phase;
        private static int frame;
        private static float phaseStartedAt;
        private static bool screenshotRequested;
        private static bool automaticSlideshowCompleted;
        private static bool automaticSecondSlideSeen;
        private static bool hadNarrativeAutoAdvancePreference;
        private static bool hadAutoAdvanceDelayPreference;
        private static int originalNarrativeAutoAdvancePreference;
        private static int originalAutoAdvanceDelayPreference;

        static StoryFlowPlayModeSmokeTest()
        {
            EditorApplication.playModeStateChanged -=
                HandlePlayModeStateChanged;
            EditorApplication.playModeStateChanged +=
                HandlePlayModeStateChanged;
            EditorApplication.update -= Tick;
        }

        [MenuItem("DIVINIUM/Gameplay/Run Story Flow Smoke Test")]
        public static void Run()
        {
            SessionState.SetBool(RunningKey, true);
            SessionState.EraseString(ErrorKey);
            EditorSceneManager.OpenScene(CheatRoomScenePath);
            EditorApplication.EnterPlaymode();
        }

        public static void RunFromCommandLine()
        {
            SessionState.SetBool(ExitWhenFinishedKey, true);
            Run();
        }

        private static void HandlePlayModeStateChanged(
            PlayModeStateChange playModeState)
        {
            if (!SessionState.GetBool(RunningKey, false))
            {
                return;
            }
            if (playModeState == PlayModeStateChange.EnteredPlayMode)
            {
                BeginTest();
                return;
            }
            if (playModeState == PlayModeStateChange.EnteredEditMode)
            {
                string error = SessionState.GetString(
                    ErrorKey,
                    string.Empty);
                Finish(
                    string.IsNullOrEmpty(error) ? 0 : 1,
                    string.IsNullOrEmpty(error)
                        ? "Story flow smoke test passed."
                        : "Story flow smoke test failed: " + error);
            }
        }

        private static void BeginTest()
        {
            try
            {
                LocalizationSettings.InitializationOperation
                    .WaitForCompletion();
                originalLocale = LocalizationSettings.SelectedLocale;
                hadNarrativeAutoAdvancePreference = PlayerPrefs.HasKey(
                    GameSettingsKeys.AutoAdvanceNarrativeSequences);
                hadAutoAdvanceDelayPreference = PlayerPrefs.HasKey(
                    GameSettingsKeys.AutoAdvanceDelay);
                originalNarrativeAutoAdvancePreference =
                    PlayerPrefs.GetInt(
                        GameSettingsKeys.AutoAdvanceNarrativeSequences,
                        0);
                originalAutoAdvanceDelayPreference = PlayerPrefs.GetInt(
                    GameSettingsKeys.AutoAdvanceDelay,
                    1);

                saveSession = Find<GameSaveSession>();
                state = Find<StoryFlowStateSaveComponent>();
                storyFlow = Find<StoryFlowController>();
                progress = Find<GameProgressSaveComponent>();
                environment = Find<WorldEnvironmentController>();
                mapSystem = Find<MapSystemController>();
                arrivalCoordinator = Find<SceneArrivalCoordinator>();
                arrivalPoint = Find<SceneArrivalPoint>();
                sequenceInteractable = Find<
                    StorySequenceInteractable>();
                gate = GameObject.Find("Prototype Story Route Gate")
                    ?.GetComponent<StoryRouteGateInteractable>();
                sceneExit = Find<StorySceneExitInteractable>();
                dialogue = Find<DialogueController>();

                Require(saveSession != null,
                    "GameSaveSession is missing.");
                saveGuard = new GameObject(
                    "Story Flow Smoke Save Guard");
                saveSession.SuspendSaving(saveGuard);
                saveSession.enabled = false;
                Require(
                    state != null && storyFlow != null &&
                    progress != null && environment != null &&
                    mapSystem != null &&
                    arrivalCoordinator != null &&
                    arrivalPoint != null &&
                    sequenceInteractable != null && gate != null &&
                    sceneExit != null && dialogue != null,
                    "Gameplay is missing a story flow dependency.");

                Transform player = mapSystem.Player;
                Require(player != null,
                    "The map system has no player reference.");
                arrivalCoordinator.Configure(
                    player,
                    progress,
                    mapSystem,
                    saveSession,
                    false);

                state.RestoreSave(new GameSaveData());
                progress.RestoreSave(new GameSaveData
                {
                    location = "Prologue"
                });
                sequenceInteractable.RefreshState();
                gate.RefreshState(true);
                SetLocale("en");

                phase = 0;
                frame = 0;
                screenshotRequested = false;
                phaseStartedAt = Time.unscaledTime;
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
                if (++frame < 5)
                {
                    return;
                }
                float timeout = phase == 4 ? 15f : 5f;
                if (Time.unscaledTime - phaseStartedAt > timeout)
                {
                    throw new TimeoutException(
                        "Story smoke phase " + phase + " timed out.");
                }

                switch (phase)
                {
                    case 0:
                        ValidateInitialConfiguration();
                        BeginNarrativeThroughDialogueEvent();
                        MoveToPhase(1);
                        break;
                    case 1:
                        ValidateFirstSlide();
                        if (Time.unscaledTime - phaseStartedAt >= 0.4f)
                        {
                            slideshow.Advance();
                            MoveToPhase(2);
                        }
                        break;
                    case 2:
                        if (slideshow.IsTransitioning)
                        {
                            Require(
                                !slideshow.View.continueButton.interactable &&
                                !slideshow.View.skipButton.interactable,
                                "Narrative buttons remained active during " +
                                "the slide transition.");
                        }
                        if (slideshow.SlideIndex == 1 &&
                            Time.unscaledTime - phaseStartedAt >= 0.6f)
                        {
                            ValidateSecondSlideAndLocalization();
                            slideshow.Advance();
                            MoveToPhase(3);
                        }
                        break;
                    case 3:
                        if (!NarrativeSlideshowController.IsPlaying)
                        {
                            ValidateCompletionAndStartTransition();
                            MoveToPhase(4);
                        }
                        break;
                    case 4:
                        if (!LoadingScreen.IsLoading &&
                            Time.unscaledTime - phaseStartedAt >= 1.5f)
                        {
                            ValidateLoadedArrival();
                            BeginAutomaticSlideshowTest();
                            MoveToPhase(5);
                        }
                        break;
                    case 5:
                        if (NarrativeSlideshowController.IsPlaying &&
                            slideshow != null &&
                            slideshow.SlideIndex == 1)
                        {
                            automaticSecondSlideSeen = true;
                        }
                        if (automaticSlideshowCompleted &&
                            !NarrativeSlideshowController.IsPlaying)
                        {
                            Require(automaticSecondSlideSeen,
                                "Automatic narrative advancement skipped the second slide.");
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

        private static void ValidateInitialConfiguration()
        {
            Require(storyFlow.Chapters.Count == 1,
                "The prototype story chapter is not assigned.");
            Require(
                UnityEngine.Object.FindObjectsByType<
                    StoryFlowController>(
                        FindObjectsInactive.Include,
                        FindObjectsSortMode.None).Length == 1 &&
                UnityEngine.Object.FindObjectsByType<
                    StorySequenceInteractable>(
                        FindObjectsInactive.Include,
                        FindObjectsSortMode.None).Length == 1 &&
                UnityEngine.Object.FindObjectsByType<
                    StorySceneExitInteractable>(
                        FindObjectsInactive.Include,
                        FindObjectsSortMode.None).Length == 1 &&
                UnityEngine.Object.FindObjectsByType<
                    SceneArrivalPoint>(
                        FindObjectsInactive.Include,
                        FindObjectsSortMode.None).Length == 1,
                "The story builder created duplicate scene components.");
            StoryChapterDefinition chapter = storyFlow.Chapters[0];
            string validationError = chapter == null
                ? "Chapter is missing."
                : string.Empty;
            Require(
                chapter != null &&
                chapter.ChapterId ==
                    StoryFlowPrototypeBuilder.PrototypeChapterId &&
                chapter.IsValid(out validationError),
                "The story chapter is invalid: " + validationError);
            StorySequenceDefinition sequence = storyFlow.FindSequence(
                StoryFlowPrototypeBuilder.PrototypeSequenceId);
            validationError = sequence == null
                ? "Sequence is missing."
                : string.Empty;
            Require(
                sequence != null &&
                sequence.Slideshow != null &&
                sequence.Slideshow.Slides.Count == 2 &&
                sequence.IsValid(out validationError),
                "The prototype sequence is invalid: " +
                validationError);
            Require(
                arrivalPoint.ArrivalId ==
                    StoryFlowPrototypeBuilder.PrototypeArrivalId &&
                sceneExit.DestinationSceneName == "CheatRoom" &&
                sceneExit.DestinationArrivalId ==
                    StoryFlowPrototypeBuilder.PrototypeArrivalId,
                "The scene exit and arrival are configured incorrectly.");

            ValidateStoryStateRoundTrip();
            gate.RefreshState(true);
            Collider blocker = gate.transform.Find(
                "Locked Gate Visual/Sealed Barrier")
                ?.GetComponent<Collider>();
            Require(
                !gate.IsOpen && blocker != null && blocker.enabled &&
                !sceneExit.IsUnlocked &&
                sequenceInteractable.CanInteract(null),
                "The story route did not begin locked.");
            Require(
                sequenceInteractable.GetPrompt().StartsWith(
                    "Witness",
                    StringComparison.Ordinal),
                "The English story prompt is incorrect.");
            SetLocale("it");
            Require(
                sequenceInteractable.GetPrompt().StartsWith(
                    "Osserva",
                    StringComparison.Ordinal),
                "The Italian story prompt is incorrect.");
            SetLocale("en");

            var routeCondition = new StoryCondition();
            routeCondition.Configure(
                StoryConditionKind.ProgressFlag,
                StoryFlowPrototypeBuilder.PrototypeUnlockFlag);
            Require(
                !StoryConditionEvaluator.Evaluate(
                    routeCondition,
                    StoryConditionContext.ResolveScene()),
                "The route condition passed before its flag was set.");

            GameSaveData transitionSnapshot =
                StorySceneTransitionService
                    .PrepareTransitionSnapshot(
                        "CheatRoom",
                        StoryFlowPrototypeBuilder.PrototypeArrivalId,
                        saveSession);
            Require(
                transitionSnapshot != null &&
                transitionSnapshot.sceneName == "CheatRoom" &&
                HasCustomValue(
                    transitionSnapshot,
                    SceneArrivalCoordinator.PendingArrivalSaveKey,
                    StoryFlowPrototypeBuilder.PrototypeArrivalId),
                "The scene transition snapshot lost its arrival ID.");
        }

        private static void ValidateStoryStateRoundTrip()
        {
            Require(
                state.BeginSequence("test_chapter", "test_sequence") &&
                state.CompleteSequence("test_sequence"),
                "The story state rejected a valid sequence.");
            var captured = new GameSaveData();
            captured.customData.Add(new SaveKeyValue
            {
                key = "test.unrelated",
                value = "kept"
            });
            state.CaptureSave(captured);
            GameSaveData cloned = GameSaveManager.Clone(captured);
            state.RestoreSave(cloned);
            Require(
                state.CurrentChapterId == "test_chapter" &&
                state.IsSequenceCompleted("test_sequence") &&
                HasCustomValue(cloned, "test.unrelated", "kept"),
                "Story progression did not survive save cloning.");
            state.RestoreSave(new GameSaveData());
        }

        private static void BeginNarrativeThroughDialogueEvent()
        {
            saveSession.ResumeSaving(saveGuard);
            UnityEngine.Object.Destroy(saveGuard);
            saveGuard = null;
            Require(!saveSession.IsSavingSuspended,
                "Saving was already suspended before the slideshow.");

            MethodInfo executeEvent = typeof(DialogueController)
                .GetMethod(
                    "ExecuteEvent",
                    BindingFlags.Instance | BindingFlags.NonPublic);
            Require(executeEvent != null,
                "Dialogue event executor could not be found.");
            var dialogueEvent = new DialogueEventData
            {
                type = DialogueEventType.BeginStorySequence,
                key = StoryFlowPrototypeBuilder.PrototypeSequenceId
            };
            bool started = (bool)executeEvent.Invoke(
                dialogue,
                new object[] { dialogueEvent });
            slideshow = Find<NarrativeSlideshowController>();
            Require(
                started &&
                NarrativeSlideshowController.IsPlaying &&
                slideshow != null &&
                state.ActiveSequenceId ==
                    StoryFlowPrototypeBuilder.PrototypeSequenceId &&
                saveSession.IsSavingSuspended &&
                GameplayTimeCoordinator.IsPaused,
                "The dialogue event did not start a paused slideshow.");
        }

        private static void ValidateFirstSlide()
        {
            Require(
                slideshow.SlideIndex == 0 &&
                slideshow.View.root.activeSelf &&
                slideshow.View.bodyText.text == slideshow.ActiveSlideshow.Slides[0].Body.Resolve() &&
                !slideshow.View.speakerNameText.gameObject.activeSelf &&
                slideshow.View.backgroundImage.sprite != null,
                "The first narrative slide is incorrect.");
            if (Time.unscaledTime - phaseStartedAt >= 0.35f)
            {
                Require(
                    slideshow.View.continueButton.interactable &&
                    slideshow.View.skipButton.interactable,
                    "Narrative buttons did not activate after the fade.");
            }
            if (!screenshotRequested &&
                Time.unscaledTime - phaseStartedAt >= 0.3f)
            {
                CaptureSlideshow(ScreenshotPath, 1280, 720);
                CaptureSlideshow(
                    "/tmp/divinium_story_slideshow_ultrawide.png",
                    1720,
                    720);
                CaptureSlideshow(
                    "/tmp/divinium_story_slideshow_low.png",
                    800,
                    600);
                screenshotRequested = true;
            }
        }

        private static void CaptureSlideshow(
            string path,
            int width,
            int height)
        {
            Camera camera = Camera.main;
            Require(camera != null,
                "Gameplay has no main camera for story capture.");
            Canvas canvas = slideshow.View.canvas;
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
                UiTextReadabilityAssertions.AssertVisibleTextFits(
                    slideshow.View,
                    "Narrative slideshow " + width + "x" + height);
                UiTextReadabilityAssertions.AssertSiblingTextDoesNotOverlap(
                    slideshow.View,
                    "Narrative slideshow " + width + "x" + height);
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
                Require(
                    ContainsSlideshowComposition(texture),
                    "The narrative slideshow capture is blank or incomplete: " +
                    path);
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

        private static bool ContainsSlideshowComposition(
            Texture2D texture)
        {
            int darkSamples = 0;
            int lightSamples = 0;
            int warmAccentSamples = 0;
            int coolAccentSamples = 0;
            for (int y = 0; y < texture.height; y += 5)
            {
                for (int x = 0; x < texture.width; x += 5)
                {
                    Color pixel = texture.GetPixel(x, y);
                    float luminance =
                        pixel.r * 0.2126f +
                        pixel.g * 0.7152f +
                        pixel.b * 0.0722f;
                    if (luminance < 0.22f)
                    {
                        darkSamples++;
                    }
                    if (luminance > 0.35f)
                    {
                        lightSamples++;
                    }
                    if (pixel.r > 0.45f &&
                        pixel.r > pixel.b * 1.25f &&
                        pixel.g > 0.22f)
                    {
                        warmAccentSamples++;
                    }
                    if (pixel.g > 0.35f &&
                        pixel.b > 0.32f &&
                        pixel.r < 0.42f &&
                        pixel.g > pixel.r * 1.08f)
                    {
                        coolAccentSamples++;
                    }
                }
            }
            return darkSamples > 300 &&
                lightSamples > 60 &&
                warmAccentSamples > 8 &&
                coolAccentSamples > 8;
        }

        private static void ValidateSecondSlideAndLocalization()
        {
            Require(
                slideshow.View.bodyText.text ==
                    "Metal yields beyond the chamber. A passage opens, and the day settles toward sunset.",
                "The second narrative slide is incorrect.");
            SetLocale("it");
            Require(
                slideshow.View.bodyText.text ==
                    "Il metallo cede oltre la camera. Un passaggio si apre e il giorno volge verso il tramonto." &&
                slideshow.View.continueLabel.text == "Continua",
                "The active slideshow did not switch to Italian.");
            SetLocale("en");
        }

        private static void ValidateCompletionAndStartTransition()
        {
            gate.RefreshState(true);
            sequenceInteractable.RefreshState();
            Collider blocker = gate.transform.Find(
                "Locked Gate Visual/Sealed Barrier")
                ?.GetComponent<Collider>();
            Require(
                state.IsSequenceCompleted(
                    StoryFlowPrototypeBuilder.PrototypeSequenceId) &&
                !state.HasActiveSequence &&
                progress.HasFlag(
                    StoryFlowPrototypeBuilder.PrototypeUnlockFlag) &&
                environment.CurrentDay != null &&
                environment.CurrentDay.DayId == "prototype_day_02" &&
                environment.CurrentPhase == TimeOfDayPhase.Sunset &&
                gate.IsOpen && blocker != null && !blocker.enabled &&
                sceneExit.IsUnlocked &&
                sequenceInteractable.IsConsumed &&
                !sequenceInteractable.CanInteract(null),
                "Completing the sequence did not apply its world effects.");
            Require(
                !saveSession.IsSavingSuspended &&
                !GameplayTimeCoordinator.IsPaused &&
                Mathf.Approximately(Time.timeScale, 1f),
                "The slideshow did not release time or saving.");
            Require(
                !storyFlow.TryBeginSequence(
                    StoryFlowPrototypeBuilder.PrototypeSequenceId),
                "A non-repeatable story sequence started twice.");

            var captured = new GameSaveData();
            state.CaptureSave(captured);
            state.RestoreSave(GameSaveManager.Clone(captured));
            Require(
                state.IsSequenceCompleted(
                    StoryFlowPrototypeBuilder.PrototypeSequenceId),
                "Completed story state did not restore.");

            if (saveSession.CurrentSave != null)
            {
                saveSession.CurrentSave.slotIndex = -1;
            }
            string transitionMessage = sceneExit.Interact(null);
            Require(
                LoadingScreen.IsLoading &&
                transitionMessage.StartsWith(
                    "Travelling",
                    StringComparison.Ordinal),
                "The configured scene exit did not start loading.");
        }

        private static void ValidateLoadedArrival()
        {
            saveSession = Find<GameSaveSession>();
            state = Find<StoryFlowStateSaveComponent>();
            progress = Find<GameProgressSaveComponent>();
            mapSystem = Find<MapSystemController>();
            arrivalPoint = Find<SceneArrivalPoint>();
            Require(
                saveSession != null && state != null &&
                progress != null && mapSystem?.Player != null &&
                arrivalPoint != null,
                "The reloaded scene lost a story arrival dependency.");
            Require(
                state.IsSequenceCompleted(
                    StoryFlowPrototypeBuilder.PrototypeSequenceId) &&
                progress.HasFlag(
                    StoryFlowPrototypeBuilder.PrototypeUnlockFlag) &&
                Vector3.Distance(
                    mapSystem.Player.position,
                    arrivalPoint.ArrivalPosition) < 0.02f &&
                progress.LocationName == "Story Route",
                "The real scene load did not restore the configured arrival.");

            saveGuard = new GameObject(
                "Story Flow Smoke Save Guard");
            saveSession.SuspendSaving(saveGuard);
            saveSession.enabled = false;
        }

        private static void BeginAutomaticSlideshowTest()
        {
            PlayerPrefs.SetInt(
                GameSettingsKeys.AutoAdvanceNarrativeSequences,
                1);
            PlayerPrefs.SetInt(GameSettingsKeys.AutoAdvanceDelay, 0);

            NarrativeSlide first = CreateAutomaticTestSlide(
                "Automatic One");
            NarrativeSlide second = CreateAutomaticTestSlide(
                "Automatic Two");
            automaticSlideshow = ScriptableObject.CreateInstance<
                NarrativeSlideshowDefinition>();
            automaticSlideshow.Configure(
                "settings_auto_advance_smoke",
                true,
                new[] { first, second });
            automaticSlideshowCompleted = false;
            automaticSecondSlideSeen = false;

            Require(
                NarrativeSlideshowController.Play(
                    automaticSlideshow,
                    "Settings Smoke",
                    () => automaticSlideshowCompleted = true),
                "Could not start the automatic narrative settings test.");
            slideshow = Find<NarrativeSlideshowController>();
            Require(slideshow != null && slideshow.IsAutoAdvanceEnabled,
                "Narrative auto advance setting was not applied.");
            slideshow.Configure(slideshow.View, 0f, 0f, 0.12f);
        }

        private static NarrativeSlide CreateAutomaticTestSlide(
            string fallback)
        {
            var title = new LocalizedGameText();
            title.Configure(string.Empty, fallback, fallback, string.Empty);
            var body = new LocalizedGameText();
            body.Configure(
                string.Empty,
                "Automatic narrative settings test.",
                "Test automatico delle impostazioni narrative.",
                string.Empty);
            var slide = new NarrativeSlide();
            slide.Configure(null, title, body, 0.25f, 0f);
            return slide;
        }

        private static bool HasCustomValue(
            GameSaveData data,
            string key,
            string expectedValue)
        {
            if (data?.customData == null)
            {
                return false;
            }
            for (int i = 0; i < data.customData.Count; i++)
            {
                SaveKeyValue entry = data.customData[i];
                if (entry != null && entry.key == key &&
                    entry.value == expectedValue)
                {
                    return true;
                }
            }
            return false;
        }

        private static void SetLocale(string code)
        {
            Locale locale = LocalizationSettings.AvailableLocales
                .GetLocale(code);
            Require(locale != null,
                "Locale '" + code + "' is unavailable.");
            LocalizationSettings.SelectedLocale = locale;
        }

        private static T Find<T>() where T : UnityEngine.Object
        {
            return UnityEngine.Object.FindFirstObjectByType<T>(
                FindObjectsInactive.Include);
        }

        private static void MoveToPhase(int nextPhase)
        {
            phase = nextPhase;
            phaseStartedAt = Time.unscaledTime;
        }

        private static void Require(bool condition, string message)
        {
            if (!condition)
            {
                throw new InvalidOperationException(message);
            }
        }

        private static void Complete()
        {
            Cleanup();
            EditorApplication.update -= Tick;
            EditorApplication.ExitPlaymode();
        }

        private static void Fail(Exception exception)
        {
            string message = exception is TargetInvocationException target &&
                target.InnerException != null
                    ? target.InnerException.ToString()
                    : exception.ToString();
            SessionState.SetString(ErrorKey, message);
            Debug.LogException(exception);
            Cleanup();
            EditorApplication.update -= Tick;
            if (EditorApplication.isPlaying)
            {
                EditorApplication.ExitPlaymode();
            }
            else
            {
                Finish(1, "Story flow smoke test failed: " + message);
            }
        }

        private static void Cleanup()
        {
            RestorePreference(
                GameSettingsKeys.AutoAdvanceNarrativeSequences,
                hadNarrativeAutoAdvancePreference,
                originalNarrativeAutoAdvancePreference);
            RestorePreference(
                GameSettingsKeys.AutoAdvanceDelay,
                hadAutoAdvanceDelayPreference,
                originalAutoAdvanceDelayPreference);
            PlayerPrefs.Save();
            if (automaticSlideshow != null)
            {
                UnityEngine.Object.Destroy(automaticSlideshow);
                automaticSlideshow = null;
            }
            if (originalLocale != null)
            {
                LocalizationSettings.SelectedLocale = originalLocale;
            }
            if (saveSession != null && saveGuard != null)
            {
                saveSession.ResumeSaving(saveGuard);
            }
            if (saveGuard != null)
            {
                UnityEngine.Object.Destroy(saveGuard);
                saveGuard = null;
            }
            GameplayTimeCoordinator.ResetForSceneLoad(1f);
        }

        private static void RestorePreference(
            string key,
            bool existed,
            int value)
        {
            if (existed)
            {
                PlayerPrefs.SetInt(key, value);
            }
            else
            {
                PlayerPrefs.DeleteKey(key);
            }
        }

        private static void Finish(int exitCode, string message)
        {
            bool exit = SessionState.GetBool(
                ExitWhenFinishedKey,
                false);
            SessionState.SetBool(RunningKey, false);
            SessionState.SetBool(ExitWhenFinishedKey, false);
            if (exitCode == 0)
            {
                Debug.Log(message);
            }
            else
            {
                Debug.LogError(message);
            }
            if (exit && Application.isBatchMode)
            {
                EditorApplication.Exit(exitCode);
            }
        }
    }
}
