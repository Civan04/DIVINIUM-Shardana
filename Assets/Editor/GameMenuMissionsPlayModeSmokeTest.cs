using System;
using System.IO;
using System.Reflection;
using DiviniumShardana.Quests;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;

namespace DiviniumShardana.Editor
{
    [InitializeOnLoad]
    public static class GameMenuMissionsPlayModeSmokeTest
    {
        private const string RunningKey = "divinium.game_menu_missions_smoke.running";
        private const string ErrorKey = "divinium.game_menu_missions_smoke.error";
        private const string ExitWhenFinishedKey =
            "divinium.game_menu_missions_smoke.exit_when_finished";
        private const string CheatRoomScenePath = "Assets/Scenes/CheatRoom.unity";
        private const string OrientationQuestId = "prototype_orientation";
        private const string WeatherQuestId = "prototype_weather_trials";
        private const string CombatQuestId = "prototype_combat_trials";

        private static GameMenuController controller;
        private static GameMenuView view;
        private static QuestLogSaveComponent questLog;
        private static QuestObjectiveProgressOnInteraction shardProgress;
        private static QuestObjectiveProgressOnInteraction weatherProgress;
        private static Camera mainCamera;
        private static Locale previousLocale;
        private static int previousScreenWidth;
        private static int previousScreenHeight;
        private static EditorWindow gameViewWindow;
        private static int previousGameViewSizeIndex = -1;
        private static int frame;
        private static TestPhase phase;

        static GameMenuMissionsPlayModeSmokeTest()
        {
            EditorApplication.playModeStateChanged -= HandlePlayModeStateChanged;
            EditorApplication.playModeStateChanged += HandlePlayModeStateChanged;
            EditorApplication.update -= Tick;
        }

        [MenuItem("DIVINIUM/Game Menu/Run Missions Play Mode Smoke Test")]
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
                Finish(
                    string.IsNullOrEmpty(error) ? 0 : 1,
                    string.IsNullOrEmpty(error)
                        ? "Game menu Missions Play Mode smoke test passed."
                        : "Game menu Missions Play Mode smoke test failed: " + error);
            }
        }

        private static void BeginTest()
        {
            try
            {
                GameSaveSession session =
                    UnityEngine.Object.FindFirstObjectByType<GameSaveSession>(
                        FindObjectsInactive.Include);
                if (session != null)
                {
                    session.gameObject.SetActive(false);
                }

                controller =
                    UnityEngine.Object.FindFirstObjectByType<GameMenuController>(
                        FindObjectsInactive.Include);
                questLog =
                    UnityEngine.Object.FindFirstObjectByType<QuestLogSaveComponent>(
                        FindObjectsInactive.Include);
                view = controller != null ? controller.View : null;
                mainCamera = Camera.main;
                shardProgress = GameObject.Find("Shard Console")
                    ?.GetComponent<QuestObjectiveProgressOnInteraction>();
                weatherProgress = GameObject.Find("Weather Terminal")
                    ?.GetComponent<QuestObjectiveProgressOnInteraction>();
                previousLocale = LocalizationSettings.SelectedLocale;
                previousScreenWidth = Screen.width;
                previousScreenHeight = Screen.height;
                CaptureGameViewSettings();
                SetLocale("en");

                Require(controller != null, "GameMenuController is missing.");
                Require(view != null && view.HasMissionReferences(),
                    "Mission view references are incomplete.");
                Require(questLog != null && questLog.Catalog != null,
                    "Quest log or catalog is missing.");
                Require(shardProgress != null && weatherProgress != null,
                    "Cheat-room interaction progress components are missing.");
                Require(mainCamera != null, "Gameplay has no main camera.");
                questLog.ConfigureStartingQuests(
                    new[]
                    {
                        OrientationQuestId,
                        WeatherQuestId,
                        CombatQuestId
                    },
                    OrientationQuestId);
                questLog.RestoreSave(new GameSaveData());
                Require(questLog.FindQuest(OrientationQuestId) != null,
                    "Prototype orientation mission was not initialized.");
                Require(questLog.FindQuest(WeatherQuestId) != null,
                    "Prototype weather mission was not initialized.");
                Require(questLog.FindQuest(CombatQuestId) != null,
                    "Prototype combat mission was not initialized.");
                Require(questLog.TrackedQuestId == OrientationQuestId,
                    "The initial tracked mission is incorrect.");

                controller.OpenGameMenu();
                controller.ShowMissionsPanel();
                frame = 0;
                phase = TestPhase.InitialSettle;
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
                        frame++;
                        if (HasPanelTransitionSettled(
                            view.missionsPanel,
                            view.mapPanel))
                        {
                            TestInitialMissionPanel();
                            SetResolution(1280, 720);
                            frame = 0;
                            phase = TestPhase.Capture16By9;
                        }
                        else if (frame >= 240)
                        {
                            throw new InvalidOperationException(
                                "Missions panel transition did not settle.");
                        }
                        break;

                    case TestPhase.Capture16By9:
                        if (++frame >= 5)
                        {
                            TestResponsiveLayout();
                            RequestScreenshot("GameMenu_Missions_16x9.png");
                            frame = 0;
                            phase = TestPhase.Validate16By9;
                        }
                        break;

                    case TestPhase.Validate16By9:
                        if (++frame >= 3)
                        {
                            ValidateScreenshot("GameMenu_Missions_16x9.png", 1280, 720);
                            SetResolution(1720, 720);
                            frame = 0;
                            phase = TestPhase.CaptureUltrawide;
                        }
                        break;

                    case TestPhase.CaptureUltrawide:
                        if (++frame >= 5)
                        {
                            TestResponsiveLayout();
                            RequestScreenshot("GameMenu_Missions_Ultrawide.png");
                            frame = 0;
                            phase = TestPhase.ValidateUltrawide;
                        }
                        break;

                    case TestPhase.ValidateUltrawide:
                        if (++frame >= 3)
                        {
                            ValidateScreenshot(
                                "GameMenu_Missions_Ultrawide.png",
                                1720,
                                720);
                            SetResolution(800, 600);
                            frame = 0;
                            phase = TestPhase.CaptureLowResolution;
                        }
                        break;

                    case TestPhase.CaptureLowResolution:
                        if (++frame >= 5)
                        {
                            TestResponsiveLayout();
                            RequestScreenshot("GameMenu_Missions_LowResolution.png");
                            frame = 0;
                            phase = TestPhase.ValidateLowResolution;
                        }
                        break;

                    case TestPhase.ValidateLowResolution:
                        if (++frame >= 3)
                        {
                            ValidateScreenshot(
                                "GameMenu_Missions_LowResolution.png",
                                800,
                                600);
                            SelectAndTrackWeatherMission();
                            frame = 0;
                            phase = TestPhase.TrackSettle;
                        }
                        break;

                    case TestPhase.TrackSettle:
                        if (++frame >= 3)
                        {
                            TestWeatherMissionTracked();
                            shardProgress.OnInteractionCompleted(null);
                            weatherProgress.OnInteractionCompleted(null);
                            weatherProgress.OnInteractionCompleted(null);
                            weatherProgress.OnInteractionCompleted(null);
                            frame = 0;
                            phase = TestPhase.CompletionSettle;
                        }
                        break;

                    case TestPhase.CompletionSettle:
                        if (++frame >= 4)
                        {
                            TestCompletedMissionsAndSaveRoundTrip();
                            SetLocale("it");
                            frame = 0;
                            phase = TestPhase.LocaleSettle;
                        }
                        break;

                    case TestPhase.LocaleSettle:
                        if (++frame >= 5)
                        {
                            TestItalianLocalization();
                            LocalizationSettings.SelectedLocale = previousLocale;
                            RestoreResolution();
                            controller.CloseGameMenu();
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

        private static void TestInitialMissionPanel()
        {
            Require(controller.IsOpen, "Game menu did not remain open.");
            Require(view.missionsPanel.gameObject.activeSelf &&
                    !view.mapPanel.gameObject.activeSelf,
                "Missions panel did not replace the Map panel.");
            Require(view.missionsTabButton.interactable,
                "Missions tab is not available.");
            Require(
                EventSystem.current != null &&
                EventSystem.current.currentSelectedGameObject != null,
                "Missions panel has no keyboard/controller focus.");
            Require(view.trackedQuestSection.countText.text == "1",
                "Tracked section should contain one mission.");
            Require(view.assignedQuestSection.countText.text == "2",
                "Assigned section should contain two missions.");
            Require(view.completedQuestSection.countText.text == "0",
                "Completed section should start empty.");
            Require(CountActiveItems(view.trackedQuestSection) == 1 &&
                    CountActiveItems(view.assignedQuestSection) == 2,
                "Mission list items do not match the quest log.");
            Require(view.questNameText.text == "Prototype Orientation",
                "Tracked mission details were not selected.");
            Require(CountActiveObjectives() == 2,
                "Orientation mission objectives are incomplete.");
            Require(view.questRewardsText.text.Contains("Linen Bandage"),
                "Item reward was not resolved through the item catalog.");
            Require(
                view.missionsPanel.GetComponent<HorizontalLayoutGroup>() != null &&
                view.trackedQuestSection.root.parent.GetComponent<VerticalLayoutGroup>() != null &&
                view.trackedQuestSection.listContent.GetComponent<VerticalLayoutGroup>() != null,
                "Mission panel layout groups are incomplete.");
        }

        private static void TestResponsiveLayout()
        {
            Canvas.ForceUpdateCanvases();
            UiTextReadabilityAssertions.AssertVisibleTextFits(
                view.missionsPanel,
                "Game Menu missions panel");
            UiTextReadabilityAssertions.AssertSiblingTextDoesNotOverlap(
                view.missionsPanel,
                "Game Menu missions panel");
            RectTransform detailsRoot = view.questDetailsRoot.GetComponent<RectTransform>();
            RectTransform detailsPane = detailsRoot.parent as RectTransform;
            Require(
                detailsPane != null &&
                Mathf.Abs(detailsRoot.rect.width - detailsPane.rect.width) < 2f,
                "Mission details do not fill their pane at " +
                Screen.width + "x" + Screen.height + ".");
            Require(IsFullyInside(
                    view.questTrackButton.GetComponent<RectTransform>(),
                    detailsRoot),
                "Track command is outside the mission details at " +
                Screen.width + "x" + Screen.height + ".");
            RectTransform trackButton = view.questTrackButton.GetComponent<RectTransform>();
            Require(trackButton.rect.height <= 54f,
                "Track command footer expanded beyond its stable height at " +
                Screen.width + "x" + Screen.height + ".");
            Require(
                view.trackedQuestSection.root.rect.width >= 390f &&
                detailsPane.rect.width >= 490f,
                "Mission columns became too narrow at " +
                Screen.width + "x" + Screen.height + ".");
        }

        private static void SelectAndTrackWeatherMission()
        {
            GameMenuQuestListItem[] items =
                view.assignedQuestSection.listContent.GetComponentsInChildren<
                    GameMenuQuestListItem>(false);
            GameMenuQuestListItem weatherItem = Array.Find(
                items,
                item => item.gameObject.name.EndsWith(
                    WeatherQuestId,
                    StringComparison.OrdinalIgnoreCase));
            Require(weatherItem != null,
                "Assigned weather mission item is missing.");
            weatherItem.Button.onClick.Invoke();
            Require(view.questNameText.text == "Weather Trials",
                "Selecting the assigned mission did not update details.");
            view.questTrackButton.onClick.Invoke();
        }

        private static void TestWeatherMissionTracked()
        {
            Require(questLog.TrackedQuestId == WeatherQuestId,
                "Track command did not update the quest log.");
            Require(view.trackedQuestSection.countText.text == "1" &&
                    view.assignedQuestSection.countText.text == "2",
                "Tracking did not move missions between sections.");
            Require(view.questNameText.text == "Weather Trials",
                "Selected mission was lost after rebuilding lists.");
        }

        private static void TestCompletedMissionsAndSaveRoundTrip()
        {
            QuestSaveData orientation = questLog.FindQuest(OrientationQuestId);
            QuestSaveData weather = questLog.FindQuest(WeatherQuestId);
            Require(orientation.state == QuestSaveState.Completed &&
                    orientation.progressPercent == 100,
                "Orientation mission did not complete from terminal interactions.");
            Require(weather.state == QuestSaveState.Completed &&
                    weather.progressPercent == 100,
                "Weather mission did not complete after three interactions.");
            Require(string.IsNullOrEmpty(questLog.TrackedQuestId),
                "Completed tracked mission was not cleared.");
            Require(view.trackedQuestSection.countText.text == "0" &&
                    view.assignedQuestSection.countText.text == "1" &&
                    view.completedQuestSection.countText.text == "2",
                "Completed missions were not moved to their history section.");
            Require(
                questLog.FindQuest(CombatQuestId).state ==
                    QuestSaveState.Active,
                "The unplayed combat mission should remain assigned.");
            Require(!view.questTrackButton.gameObject.activeSelf,
                "Completed mission still exposes the Track command.");

            var save = new GameSaveData();
            questLog.CaptureSave(save);
            questLog.SetQuestState(WeatherQuestId, QuestSaveState.Active);
            questLog.TrackQuest(WeatherQuestId);
            questLog.RestoreSave(save);
            Require(
                questLog.FindQuest(WeatherQuestId).state == QuestSaveState.Completed &&
                string.IsNullOrEmpty(questLog.TrackedQuestId),
                "Quest save round trip did not restore completion and tracking.");
        }

        private static void TestItalianLocalization()
        {
            Require(view.trackedQuestSection.titleText.text == "Missione seguita",
                "Tracked section did not localize to Italian.");
            Require(view.completedQuestSection.titleText.text == "Missioni completate",
                "Completed section did not localize to Italian.");
            Require(view.questNameText.text == "Prove meteorologiche",
                "Quest data did not resolve from the Italian GameData table.");
            Require(view.questObjectivesTitleText.text == "Obiettivi",
                "Mission details labels did not localize to Italian.");
        }

        private static int CountActiveItems(GameMenuQuestSectionView section)
        {
            return section.listContent.GetComponentsInChildren<GameMenuQuestListItem>(false).Length;
        }

        private static int CountActiveObjectives()
        {
            return view.questObjectivesContent.GetComponentsInChildren<
                GameMenuQuestObjectiveItem>(false).Length;
        }

        private static void SetLocale(string code)
        {
            for (int i = 0; i < LocalizationSettings.AvailableLocales.Locales.Count; i++)
            {
                Locale locale = LocalizationSettings.AvailableLocales.Locales[i];
                if (locale.Identifier.Code.StartsWith(code, StringComparison.OrdinalIgnoreCase))
                {
                    LocalizationSettings.SelectedLocale = locale;
                    return;
                }
            }
            throw new InvalidOperationException("Missing locale: " + code);
        }

        private static void SetResolution(int width, int height)
        {
            if (!Application.isBatchMode)
            {
                Type gameViewType = typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView");
                gameViewWindow ??= EditorWindow.GetWindow(gameViewType);
                MethodInfo setCustomResolution = gameViewType.GetMethod(
                    "SetCustomResolution",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                Require(setCustomResolution != null,
                    "Unity GameView.SetCustomResolution is unavailable.");
                setCustomResolution.Invoke(
                    gameViewWindow,
                    new object[]
                    {
                        new Vector2(Mathf.Max(640, width), Mathf.Max(480, height)),
                        "DIVINIUM Missions Test"
                    });
                gameViewWindow.Repaint();
                return;
            }

            Screen.SetResolution(
                Mathf.Max(640, width),
                Mathf.Max(480, height),
                FullScreenMode.Windowed);
        }

        private static void CaptureGameViewSettings()
        {
            if (Application.isBatchMode)
            {
                return;
            }
            Type gameViewType = typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView");
            gameViewWindow = EditorWindow.GetWindow(gameViewType);
            PropertyInfo selectedSize = gameViewType.GetProperty(
                "selectedSizeIndex",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (selectedSize != null)
            {
                previousGameViewSizeIndex = (int)selectedSize.GetValue(gameViewWindow);
            }
        }

        private static void RestoreResolution()
        {
            if (!Application.isBatchMode &&
                gameViewWindow != null &&
                previousGameViewSizeIndex >= 0)
            {
                Type gameViewType = typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView");
                PropertyInfo selectedSize = gameViewType.GetProperty(
                    "selectedSizeIndex",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                selectedSize?.SetValue(gameViewWindow, previousGameViewSizeIndex);
                gameViewWindow.Repaint();
                return;
            }
            Screen.SetResolution(
                Mathf.Max(640, previousScreenWidth),
                Mathf.Max(480, previousScreenHeight),
                FullScreenMode.Windowed);
        }

        private static bool IsFullyInside(RectTransform child, RectTransform parent)
        {
            var childCorners = new Vector3[4];
            var parentCorners = new Vector3[4];
            child.GetWorldCorners(childCorners);
            parent.GetWorldCorners(parentCorners);
            const float tolerance = 1f;
            return childCorners[0].x >= parentCorners[0].x - tolerance &&
                childCorners[0].y >= parentCorners[0].y - tolerance &&
                childCorners[2].x <= parentCorners[2].x + tolerance &&
                childCorners[2].y <= parentCorners[2].y + tolerance;
        }

        private static void RequestScreenshot(string fileName)
        {
            if (Application.isBatchMode)
            {
                return;
            }
            string path = Path.Combine(Path.GetTempPath(), fileName);
            if (File.Exists(path))
            {
                File.Delete(path);
            }
            ScreenCapture.CaptureScreenshot(path);
        }

        private static void ValidateScreenshot(
            string fileName,
            int expectedWidth,
            int expectedHeight)
        {
            if (Application.isBatchMode)
            {
                return;
            }
            string path = Path.Combine(Path.GetTempPath(), fileName);
            Require(File.Exists(path), "Screenshot was not created: " + fileName);
            var texture = new Texture2D(2, 2, TextureFormat.RGB24, false);
            try
            {
                Require(texture.LoadImage(File.ReadAllBytes(path)),
                    "Screenshot could not be read: " + fileName);
                Require(
                    texture.width == expectedWidth &&
                    texture.height == expectedHeight,
                    "Screenshot resolution is " + texture.width + "x" + texture.height +
                    " instead of " + expectedWidth + "x" + expectedHeight + ".");
                Require(ContainsMissionComposition(texture),
                    "Mission composition is incomplete at " +
                    expectedWidth + "x" + expectedHeight + ".");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(texture);
            }
        }

        private static bool ContainsMissionComposition(Texture2D texture)
        {
            int darkPixels = 0;
            int goldPixels = 0;
            int tealPixels = 0;
            for (int y = 0; y < texture.height; y += 4)
            {
                for (int x = 0; x < texture.width; x += 4)
                {
                    Color pixel = texture.GetPixel(x, y);
                    float luminance =
                        pixel.r * 0.2126f +
                        pixel.g * 0.7152f +
                        pixel.b * 0.0722f;
                    if (luminance < 0.12f)
                    {
                        darkPixels++;
                    }
                    if (pixel.r > 0.45f && pixel.g > 0.28f &&
                        pixel.r > pixel.b * 1.35f)
                    {
                        goldPixels++;
                    }
                    if (pixel.g > 0.28f && pixel.b > 0.25f &&
                        pixel.g > pixel.r * 1.25f)
                    {
                        tealPixels++;
                    }
                }
            }
            return darkPixels > 1000 && goldPixels > 20 && tealPixels > 10;
        }

        private static void Complete()
        {
            EditorApplication.update -= Tick;
            EditorApplication.ExitPlaymode();
        }

        private static void Fail(Exception exception)
        {
            EditorApplication.update -= Tick;
            SessionState.SetString(ErrorKey, exception.ToString());
            if (EditorApplication.isPlaying)
            {
                EditorApplication.ExitPlaymode();
            }
        }

        private static bool HasPanelTransitionSettled(
            CanvasGroup visible,
            CanvasGroup hidden)
        {
            return visible != null && visible.gameObject.activeSelf &&
                visible.alpha > 0.999f && visible.interactable &&
                visible.blocksRaycasts && hidden != null &&
                !hidden.gameObject.activeSelf;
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
            EditorApplication.update -= Tick;
            SessionState.EraseBool(RunningKey);
            SessionState.EraseString(ErrorKey);
            bool exitWhenFinished = SessionState.GetBool(ExitWhenFinishedKey, false);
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

        private enum TestPhase
        {
            InitialSettle,
            Capture16By9,
            Validate16By9,
            CaptureUltrawide,
            ValidateUltrawide,
            CaptureLowResolution,
            ValidateLowResolution,
            TrackSettle,
            CompletionSettle,
            LocaleSettle
        }
    }
}
