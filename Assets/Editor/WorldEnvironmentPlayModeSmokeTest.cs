using System;
using System.IO;
using DiviniumShardana.Gameplay;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

namespace DiviniumShardana.Editor
{
    [InitializeOnLoad]
    public static class WorldEnvironmentPlayModeSmokeTest
    {
        private const string RunningKey = "divinium.world_environment_smoke.running";
        private const string ErrorKey = "divinium.world_environment_smoke.error";
        private const string OriginalActiveSlotKey =
            "divinium.world_environment_smoke.original_active_slot";
        private const string CheatRoomScenePath = "Assets/Scenes/CheatRoom.unity";
        private const string DayScreenshotPath = "/tmp/WorldEnvironment_AfternoonClear.png";
        private const string StormScreenshotPath = "/tmp/WorldEnvironment_NightStorm.png";

        private static WorldEnvironmentController controller;
        private static WorldEnvironmentSaveComponent saveComponent;
        private static WeatherEffectsController effects;
        private static WorldEnvironmentDebugView debugView;
        private static WorldEnvironmentTerminal terminal;
        private static Light sun;
        private static Locale originalLocale;
        private static GameObject pauseOwner;
        private static TimeOfDayPhase observedPhase;
        private static string observedWeatherId;
        private static float observedSolarTime;
        private static Quaternion pausedSunRotation;
        private static ImageStats dayImageStats;
        private static int frame;
        private static double phaseDeadline;
        private static TestPhase phase;

        static WorldEnvironmentPlayModeSmokeTest()
        {
            EditorApplication.playModeStateChanged -= HandlePlayModeStateChanged;
            EditorApplication.playModeStateChanged += HandlePlayModeStateChanged;
            EditorApplication.update -= Tick;
        }

        [MenuItem("DIVINIUM/World/Run Environment Play Mode Smoke Test")]
        public static void Run()
        {
            SessionState.SetBool(RunningKey, true);
            SessionState.EraseString(ErrorKey);
            SessionState.SetInt(
                OriginalActiveSlotKey,
                GameSaveManager.ActiveSlotIndex);
            GameSaveManager.ActiveSlotIndex = -1;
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
                    ? "World environment Play Mode smoke test passed."
                    : "World environment Play Mode smoke test failed: " + error);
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

                controller = UnityEngine.Object.FindFirstObjectByType<WorldEnvironmentController>(FindObjectsInactive.Include);
                saveComponent = UnityEngine.Object.FindFirstObjectByType<WorldEnvironmentSaveComponent>(FindObjectsInactive.Include);
                effects = UnityEngine.Object.FindFirstObjectByType<WeatherEffectsController>(FindObjectsInactive.Include);
                debugView = UnityEngine.Object.FindFirstObjectByType<WorldEnvironmentDebugView>(FindObjectsInactive.Include);
                terminal = GameObject.Find("Weather Terminal")?.GetComponent<WorldEnvironmentTerminal>();
                sun = RenderSettings.sun;

                Require(controller != null, "WorldEnvironmentController is missing from Gameplay.");
                Require(UnityEngine.Object.FindObjectsByType<WorldEnvironmentController>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length == 1,
                    "Gameplay must contain exactly one WorldEnvironmentController.");
                Require(saveComponent != null, "WorldEnvironmentSaveComponent is missing from Gameplay.");
                Require(effects != null && effects.Precipitation != null, "Weather effects or precipitation are missing from Gameplay.");
                Require(debugView != null && debugView.StatusText != null, "World environment debug HUD is incomplete.");
                Require(terminal != null, "Weather Terminal is not connected to WorldEnvironmentTerminal.");
                Require(GameObject.Find("Weather Terminal")?.GetComponent<PrototypeInteractable>() == null,
                    "Weather Terminal still has the old PrototypeInteractable component.");
                Require(sun != null && sun.type == LightType.Directional, "Gameplay has no environment directional light.");
                Require(controller.StoryDays.Count >= 3, "Expected the three prototype story days.");

                LocalizationSettings.InitializationOperation.WaitForCompletion();
                originalLocale = LocalizationSettings.SelectedLocale;
                SetLocale("en");
                pauseOwner = new GameObject("World Environment Smoke Pause Owner");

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
                        if (++frame >= 10)
                        {
                            TestInitialState();
                            observedPhase = controller.CurrentPhase;
                            observedWeatherId = controller.PrincipalWeather.WeatherId;
                            observedSolarTime = controller.CurrentSolarTime01;
                            phaseDeadline = EditorApplication.timeSinceStartup + 0.45d;
                            phase = TestPhase.VerifyNoAutomaticTime;
                        }
                        break;

                    case TestPhase.VerifyNoAutomaticTime:
                        if (EditorApplication.timeSinceStartup >= phaseDeadline)
                        {
                            Require(controller.CurrentPhase == observedPhase, "The story-driven phase advanced automatically.");
                            Require(controller.PrincipalWeather.WeatherId == observedWeatherId, "Principal daily weather changed automatically.");
                            Require(Mathf.Abs(controller.CurrentSolarTime01 - observedSolarTime) < 0.0001f,
                                "Solar time advanced even though no story command was issued.");
                            BeginPausedTransitionTest();
                            phase = TestPhase.VerifyPausedTransition;
                            phaseDeadline = EditorApplication.timeSinceStartup + 0.5d;
                        }
                        break;

                    case TestPhase.VerifyPausedTransition:
                        if (EditorApplication.timeSinceStartup >= phaseDeadline)
                        {
                            Require(GameplayTimeCoordinator.IsPaused && Mathf.Approximately(Time.timeScale, 0f),
                                "GameplayTimeCoordinator did not pause the environment test.");
                            Require(controller.IsTransitioning, "Environment transition completed while gameplay was paused.");
                            Require(Mathf.Abs(controller.CurrentSolarTime01 - observedSolarTime) < 0.0001f,
                                "Environment transition progressed while gameplay was paused.");
                            Require(Quaternion.Angle(sun.transform.rotation, pausedSunRotation) < 0.01f,
                                "Sun rotation progressed while gameplay was paused.");
                            GameplayTimeCoordinator.Resume(pauseOwner);
                            phase = TestPhase.WaitForTransitionResume;
                            phaseDeadline = EditorApplication.timeSinceStartup + 5d;
                        }
                        break;

                    case TestPhase.WaitForTransitionResume:
                        if (!controller.IsTransitioning)
                        {
                            TimeOfDayProfile night = controller.FindTimeProfile(TimeOfDayPhase.Night);
                            Require(night != null && Mathf.Abs(controller.CurrentSolarTime01 - night.SolarTime01) < 0.0001f,
                                "Environment transition did not reach the night profile after resuming gameplay.");
                            TestDefinitionsLocalizationAndTerminal();
                            TestSaveRoundTrip();
                            PrepareDayScreenshot();
                            frame = 0;
                            phase = TestPhase.DayVisualSettle;
                        }
                        else if (EditorApplication.timeSinceStartup >= phaseDeadline)
                        {
                            throw new TimeoutException("Environment transition did not finish after gameplay resumed.");
                        }
                        break;

                    case TestPhase.DayVisualSettle:
                        if (++frame >= 8)
                        {
                            dayImageStats = CaptureEnvironment(DayScreenshotPath, 1280, 720);
                            Require(dayImageStats.range > 0.08f, "Day environment screenshot is blank or visually flat.");
                            PrepareStormScreenshot();
                            frame = 0;
                            phaseDeadline = EditorApplication.timeSinceStartup + 0.75d;
                            phase = TestPhase.StormVisualSettle;
                        }
                        break;

                    case TestPhase.StormVisualSettle:
                        frame++;
                        if (frame >= 12 && EditorApplication.timeSinceStartup >= phaseDeadline)
                        {
                            Require(effects.Precipitation.isPlaying && effects.Precipitation.particleCount > 0,
                                "Storm precipitation is not running in the cheat room.");
                            ImageStats stormStats = CaptureEnvironment(StormScreenshotPath, 1280, 720);
                            Require(stormStats.range > 0.06f, "Night storm screenshot is blank or visually flat.");
                            Require(Mathf.Abs(dayImageStats.averageLuminance - stormStats.averageLuminance) > 0.015f,
                                "Day and night weather profiles do not produce a meaningful visual difference.");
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

        private static void TestInitialState()
        {
            Require(controller.CurrentDay != null && controller.CurrentDay.DayId == "prologue_day_01",
                "Gameplay did not start from the configured prologue day.");
            Require(controller.CurrentDayNumber == 1 && controller.CurrentPhase == TimeOfDayPhase.Afternoon,
                "The prologue day did not start in the configured phase.");
            Require(controller.PrincipalWeather != null && controller.PrincipalWeather.WeatherId == "overcast",
                "The prologue day did not use its fixed principal weather.");
            Require(!controller.HasWeatherOverride, "Gameplay started with an unexpected weather override.");
            Require(debugView.StatusText.text.Contains(DiviniumShardana.Mapping.MapSystemController.Instance.AreaDefinition.DisplayName.Resolve(), StringComparison.OrdinalIgnoreCase) &&
                !debugView.StatusText.text.Contains("%"), "Environment HUD did not show the location without weather intensity.");
        }

        private static void BeginPausedTransitionTest()
        {
            Require(controller.SetPhase(TimeOfDayPhase.Afternoon, 0f), "Could not reset the phase before transition test.");
            observedSolarTime = controller.CurrentSolarTime01;
            Require(controller.SetPhase(TimeOfDayPhase.Night, 0.4f), "Could not begin the night transition.");
            Require(controller.IsTransitioning, "Timed phase change did not start a transition.");
            GameplayTimeCoordinator.Pause(pauseOwner);
            pausedSunRotation = sun.transform.rotation;
        }

        private static void TestDefinitionsLocalizationAndTerminal()
        {
            Require(controller.BeginDay("prototype_day_02", 0f), "Could not begin the weighted prototype day.");
            string deterministicWeather = controller.PrincipalWeather?.WeatherId;
            Require(!string.IsNullOrEmpty(deterministicWeather), "Weighted day selected no principal weather.");
            Require(controller.BeginDay("storm_test_day", 0f), "Could not begin the fixed storm day.");
            Require(controller.PrincipalWeather?.WeatherId == "storm", "Fixed storm day selected the wrong weather.");
            Require(controller.BeginDay("prototype_day_02", 0f), "Could not repeat the weighted prototype day.");
            Require(controller.PrincipalWeather?.WeatherId == deterministicWeather,
                "The same story day did not select deterministic weather.");

            Require(controller.SetWeatherOverride("rain", 0f), "Could not activate a rain weather override.");
            controller.SetWeatherIntensity(0.65f, 0f);
            WeatherProfile rain = controller.FindWeatherProfile("rain");
            Require(controller.HasWeatherOverride && controller.ActiveWeather == rain, "Rain override was not retained.");
            Require(Mathf.Abs(effects.CurrentPrecipitationRate - rain.PrecipitationRate * 0.65f) < 0.01f,
                "Weather intensity did not scale precipitation.");
            controller.ClearWeatherOverride(0f);
            Require(!controller.HasWeatherOverride && controller.ActiveWeather == controller.PrincipalWeather,
                "Clearing an override did not restore principal daily weather.");

            SetLocale("en");
            Require(controller.FindWeatherProfile("overcast").DisplayName == "Overcast",
                "English UI_World weather localization is missing.");
            Require(terminal.GetPrompt() == "Test world phase", "English terminal prompt localization is missing.");
            SetLocale("it");
            Require(controller.FindWeatherProfile("overcast").DisplayName == "Nuvoloso",
                "Italian UI_World weather localization is missing.");
            Require(terminal.GetPrompt() == "Prova fase del mondo", "Italian terminal prompt localization is missing.");
            Require(debugView.StatusText.text.Contains(DiviniumShardana.Mapping.MapSystemController.Instance.AreaDefinition.DisplayName.Resolve(), StringComparison.OrdinalIgnoreCase),
                "Environment HUD location did not refresh after changing locale.");
            SetLocale("en");

            Require(controller.SetPhase(TimeOfDayPhase.Night, 0f), "Could not set night before terminal test.");
            string terminalResult = terminal.Interact(GameObject.FindGameObjectWithTag("Player"));
            Require(controller.CurrentPhase == TimeOfDayPhase.Dawn && !string.IsNullOrEmpty(terminalResult),
                "Weather Terminal did not cycle from night back to dawn.");
        }

        private static void TestSaveRoundTrip()
        {
            Require(controller.BeginDay("prototype_day_02", 0f), "Could not prepare day for save round trip.");
            Require(controller.SetPhase(TimeOfDayPhase.Sunset, 0f), "Could not prepare phase for save round trip.");
            Require(controller.SetWeatherOverride("fog", 0f), "Could not prepare weather override for save round trip.");
            controller.SetWeatherIntensity(0.65f, 0f);
            string expectedPrincipalWeather = controller.PrincipalWeather.WeatherId;

            var data = new GameSaveData();
            saveComponent.CaptureSave(data);
            Require(CountEnvironmentSaveEntries(data) == 8, "Environment save did not write all expected fields.");

            controller.BeginDay("prologue_day_01", 0f);
            controller.SetPhase(TimeOfDayPhase.Morning, 0f);
            controller.SetWeatherIntensity(1f, 0f);
            saveComponent.RestoreSave(data);

            Require(controller.CurrentDay?.DayId == "prototype_day_02" && controller.CurrentDayNumber == 2,
                "Story day did not survive save round trip.");
            Require(controller.CurrentPhase == TimeOfDayPhase.Sunset, "Time-of-day phase did not survive save round trip.");
            Require(controller.PrincipalWeather?.WeatherId == expectedPrincipalWeather,
                "Principal daily weather did not survive save round trip.");
            Require(controller.HasWeatherOverride && controller.ActiveWeather?.WeatherId == "fog",
                "Weather override did not survive save round trip.");
            Require(Mathf.Abs(controller.WeatherIntensity - 0.65f) < 0.001f,
                "Weather intensity did not survive save round trip.");
        }

        private static int CountEnvironmentSaveEntries(GameSaveData data)
        {
            int count = 0;
            if (data?.customData == null)
            {
                return count;
            }
            for (int i = 0; i < data.customData.Count; i++)
            {
                SaveKeyValue entry = data.customData[i];
                if (entry != null && entry.key != null && entry.key.StartsWith("world.environment.", StringComparison.Ordinal))
                {
                    count++;
                }
            }
            return count;
        }

        private static void PrepareDayScreenshot()
        {
            Require(controller.BeginDay("prologue_day_01", 0f), "Could not prepare daylight screenshot.");
            Require(controller.SetPhase(TimeOfDayPhase.Afternoon, 0f), "Could not prepare afternoon screenshot.");
            Require(controller.SetWeatherOverride("clear", 0f), "Could not prepare clear weather screenshot.");
            controller.SetWeatherIntensity(1f, 0f);
        }

        private static void PrepareStormScreenshot()
        {
            Require(controller.BeginDay("storm_test_day", 0f), "Could not prepare storm screenshot.");
            Require(controller.SetPhase(TimeOfDayPhase.Night, 0f), "Could not prepare night storm screenshot.");
            controller.SetWeatherIntensity(1f, 0f);
            Require(controller.ActiveWeather?.WeatherId == "storm", "Night screenshot is not using storm weather.");
            Require(effects.CurrentPrecipitationRate > 100f && effects.Precipitation.isPlaying,
                "Storm did not enable precipitation.");
        }

        private static ImageStats CaptureEnvironment(string path, int width, int height)
        {
            Camera camera = Camera.main;
            Canvas canvas = debugView.GetComponent<Canvas>();
            Require(camera != null, "Gameplay has no main camera for environment screenshots.");
            Require(canvas != null, "Environment debug HUD has no Canvas.");

            RenderMode previousMode = canvas.renderMode;
            Camera previousWorldCamera = canvas.worldCamera;
            float previousPlaneDistance = canvas.planeDistance;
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
                camera.Render();
                Canvas.ForceUpdateCanvases();
                camera.Render();
                RenderTexture.active = renderTexture;
                texture.ReadPixels(new Rect(0f, 0f, width, height), 0, 0);
                texture.Apply();
                File.WriteAllBytes(path, texture.EncodeToPNG());
                return Measure(texture);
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

        private static ImageStats Measure(Texture2D texture)
        {
            float total = 0f;
            float minimum = 1f;
            float maximum = 0f;
            int samples = 0;
            for (int y = 0; y < texture.height; y += 5)
            {
                for (int x = 0; x < texture.width; x += 5)
                {
                    Color pixel = texture.GetPixel(x, y);
                    float luminance = pixel.r * 0.2126f + pixel.g * 0.7152f + pixel.b * 0.0722f;
                    total += luminance;
                    minimum = Mathf.Min(minimum, luminance);
                    maximum = Mathf.Max(maximum, luminance);
                    samples++;
                }
            }
            return new ImageStats
            {
                averageLuminance = samples > 0 ? total / samples : 0f,
                range = maximum - minimum
            };
        }

        private static void SetLocale(string code)
        {
            Locale locale = LocalizationSettings.AvailableLocales.GetLocale(code);
            Require(locale != null, "Locale is unavailable: " + code + ".");
            LocalizationSettings.SelectedLocale = locale;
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
            if (pauseOwner != null)
            {
                GameplayTimeCoordinator.Resume(pauseOwner);
                UnityEngine.Object.DestroyImmediate(pauseOwner);
                pauseOwner = null;
            }
            if (originalLocale != null)
            {
                LocalizationSettings.SelectedLocale = originalLocale;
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

        private static void Finish(int exitCode, string message)
        {
            EditorApplication.update -= Tick;
            GameSaveManager.ActiveSlotIndex = SessionState.GetInt(
                OriginalActiveSlotKey,
                -1);
            SessionState.EraseBool(RunningKey);
            SessionState.EraseString(ErrorKey);
            SessionState.EraseInt(OriginalActiveSlotKey);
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

        private struct ImageStats
        {
            public float averageLuminance;
            public float range;
        }

        private enum TestPhase
        {
            InitialSettle,
            VerifyNoAutomaticTime,
            VerifyPausedTransition,
            WaitForTransitionResume,
            DayVisualSettle,
            StormVisualSettle
        }
    }
}
