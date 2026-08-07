using System;
using System.IO;
using System.Reflection;
using DiviniumShardana.Audio;
using DiviniumShardana.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace DiviniumShardana.Editor
{
    [InitializeOnLoad]
    public static class SharedSettingsPlayModeSmokeTest
    {
        private const string StageKey = "divinium.shared_settings_smoke.stage";
        private const string ErrorKey = "divinium.shared_settings_smoke.error";
        private const string LanguageKey = "divinium.shared_settings_smoke.language";
        private const string MainMenuScenePath = "Assets/Scenes/MainMenu.unity";
        private const string GameplayScenePath = "Assets/Scenes/Gameplay.unity";
        private const string AudioMixerPath = "Assets/Audio/MainAudioMixer.mixer";

        static SharedSettingsPlayModeSmokeTest()
        {
            EditorApplication.playModeStateChanged -= HandlePlayModeStateChanged;
            EditorApplication.playModeStateChanged += HandlePlayModeStateChanged;
        }

        [MenuItem("DIVINIUM/Settings/Run Shared Settings Play Mode Smoke Test")]
        public static void Run()
        {
            SessionState.SetInt(StageKey, 1);
            SessionState.EraseString(ErrorKey);
            SessionState.SetString(LanguageKey, PlayerPrefs.GetString("divinium.language", "en"));
            EditorSceneManager.OpenScene(MainMenuScenePath);
            EditorApplication.EnterPlaymode();
        }

        private static void HandlePlayModeStateChanged(PlayModeStateChange state)
        {
            int stage = SessionState.GetInt(StageKey, 0);
            if (stage == 0)
            {
                return;
            }

            if (state == PlayModeStateChange.EnteredPlayMode)
            {
                try
                {
                    if (stage == 1)
                    {
                        TestMainMenu();
                    }
                    else
                    {
                        TestPauseMenu();
                    }
                }
                catch (Exception exception)
                {
                    SessionState.SetString(ErrorKey, exception.ToString());
                }
                EditorApplication.ExitPlaymode();
                return;
            }

            if (state != PlayModeStateChange.EnteredEditMode)
            {
                return;
            }

            string error = SessionState.GetString(ErrorKey, string.Empty);
            if (!string.IsNullOrEmpty(error))
            {
                Finish(1, "Shared settings Play Mode smoke test failed: " + error);
                return;
            }

            if (stage == 1)
            {
                SessionState.SetInt(StageKey, 2);
                EditorSceneManager.OpenScene(GameplayScenePath);
                EditorApplication.delayCall += EditorApplication.EnterPlaymode;
                return;
            }

            Finish(0, "Shared settings Play Mode smoke test passed in MainMenu and Gameplay.");
        }

        private static void TestMainMenu()
        {
            MainMenuController controller = UnityEngine.Object
                .FindFirstObjectByType<MainMenuController>(
                    FindObjectsInactive.Include);
            MainMenuView menu = UnityEngine.Object.FindFirstObjectByType<MainMenuView>(FindObjectsInactive.Include);
            Require(controller != null && menu != null &&
                menu.sharedSettingsView != null,
                "MainMenu shared settings view is missing.");
            RequireUiAudioService();
            MethodInfo showMainMenu = typeof(MainMenuController).GetMethod(
                "ShowMainMenu",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Require(showMainMenu != null,
                "MainMenuController no longer exposes its splash transition.");
            showMainMenu.Invoke(controller, null);
            menu.settingsButton.onClick.Invoke();
            TestSettingsFlow(menu.sharedSettingsView);
        }

        private static void TestPauseMenu()
        {
            PauseMenuController controller = UnityEngine.Object.FindFirstObjectByType<PauseMenuController>(FindObjectsInactive.Include);
            PauseMenuView menu = UnityEngine.Object.FindFirstObjectByType<PauseMenuView>(FindObjectsInactive.Include);
            Require(controller != null && menu != null && menu.sharedSettingsView != null, "Gameplay pause settings view is missing.");
            RequireUiAudioService();
            controller.OpenPauseMenu();
            controller.ShowSettingsMenu();
            TestSettingsFlow(menu.sharedSettingsView);
            controller.ResumeGame();
        }

        private static void TestSettingsFlow(SettingsMenuView settingsView)
        {
            RequireNoLegacyUiVolumeRows(settingsView);
            RequireScrollableLayout(settingsView);
            SerializedProperty references = new SerializedObject(settingsView).FindProperty("references");
            RequireFirstSettingsFocus(references);
            CanvasGroup root = GetObject<CanvasGroup>(references, "root");
            CanvasGroup hub = GetObject<CanvasGroup>(references, "hub");
            Require(IsVisible(root) && IsVisible(hub), "Settings hub did not open.");

            GetObject<Button>(references, "audioCategoryButton").onClick.Invoke();
            Slider master = GetObject<Slider>(references, "masterVolumeSlider");
            Slider uiVolume = GetObject<Slider>(references, "uiVolumeSlider");
            SerializedProperty audioPage = references.FindPropertyRelative("audioPage");
            Button audioApply = GetObject<Button>(audioPage, "applyButton");
            VerifyUiMixerVolume(uiVolume, audioApply);

            master.value = master.value > 0.5f ? 0.35f : 0.8f;
            uiVolume.value = uiVolume.value > 0.5f ? 0.4f : 0.85f;
            GetObject<Button>(audioPage, "backButton").onClick.Invoke();
            Require(IsVisible(GetObject<CanvasGroup>(references, "unsavedDialog")), "Unsaved changes dialog did not open.");
            GetObject<Button>(references, "unsavedDiscardButton").onClick.Invoke();
            Require(IsVisible(hub), "Settings hub was not restored after discard.");

            VerifyKeyboardScrolling(settingsView, references);

            string originalLanguage = SessionState.GetString(LanguageKey, "en");
            Button english = GetObject<Button>(references, "englishButton");
            Button italian = GetObject<Button>(references, "italianButton");
            (originalLanguage == "it" ? english : italian).onClick.Invoke();
            (originalLanguage == "it" ? italian : english).onClick.Invoke();

            GetObject<Button>(references, "hubBackButton").onClick.Invoke();
            Require(!root.gameObject.activeSelf, "Settings root did not close.");
        }

        private static void RequireScrollableLayout(SettingsMenuView settingsView)
        {
            SettingsScrollView[] scrollViews =
                settingsView.GetComponentsInChildren<SettingsScrollView>(true);
            Require(scrollViews.Length == 7,
                "Expected one shared scroll view for every settings page.");

            int rowCount = 0;
            for (int i = 0; i < scrollViews.Length; i++)
            {
                SettingsScrollView scrollView = scrollViews[i];
                ScrollRect scrollRect = scrollView.ScrollRect;
                Require(scrollRect != null && scrollView.Viewport != null &&
                    scrollView.Content != null,
                    "A settings scroll view is missing core references.");
                Require(!scrollRect.horizontal && scrollRect.vertical,
                    "Settings pages must scroll vertically only.");
                Require(scrollRect.verticalScrollbar != null &&
                    scrollRect.verticalScrollbarVisibility ==
                    ScrollRect.ScrollbarVisibility.AutoHide,
                    "Settings scrollbar must appear only when content overflows.");
                Require(scrollRect.content == scrollView.Content &&
                    scrollRect.viewport == scrollView.Viewport,
                    "Settings ScrollRect references do not match its view.");

                SettingsRowLayout[] rows = scrollView.Content
                    .GetComponentsInChildren<SettingsRowLayout>(true);
                rowCount += rows.Length;
                for (int j = 0; j < rows.Length; j++)
                {
                    Require(Mathf.Approximately(
                            rows[j].RowHeight,
                            SettingsRowLayout.DefaultHeight) &&
                        Mathf.Approximately(
                            rows[j].LayoutElement.preferredHeight,
                            SettingsRowLayout.DefaultHeight) &&
                        Mathf.Approximately(
                            rows[j].LayoutElement.minHeight,
                            SettingsRowLayout.DefaultHeight),
                        "Settings row has an inconsistent height: " +
                        rows[j].name);
                }
            }

            Require(rowCount == 42,
                "Expected 42 normalized settings rows, found " + rowCount + ".");
        }

        private static void RequireFirstSettingsFocus(
            SerializedProperty references)
        {
            string[] pageNames =
            {
                "audioPage",
                "gameplayPage",
                "graphicsPage",
                "displayPage",
                "keyboardPage",
                "controllerPage",
                "accessibilityPage"
            };
            for (int i = 0; i < pageNames.Length; i++)
            {
                SerializedProperty page =
                    references.FindPropertyRelative(pageNames[i]);
                CanvasGroup group = GetObject<CanvasGroup>(page, "group");
                Selectable first = GetObject<Selectable>(
                    page,
                    "firstSelectable");
                SettingsScrollView scrollView = group
                    .GetComponentInChildren<SettingsScrollView>(true);
                Require(scrollView != null &&
                    first.transform.IsChildOf(scrollView.Content),
                    pageNames[i] +
                    " does not focus its first setting when opened.");
            }
        }

        private static void VerifyKeyboardScrolling(
            SettingsMenuView settingsView,
            SerializedProperty references)
        {
            GetObject<Button>(references, "keyboardCategoryButton")
                .onClick.Invoke();
            SerializedProperty keyboardPage =
                references.FindPropertyRelative("keyboardPage");
            CanvasGroup keyboardGroup =
                GetObject<CanvasGroup>(keyboardPage, "group");
            SettingsScrollView scrollView = keyboardGroup
                .GetComponentInChildren<SettingsScrollView>(true);
            Require(scrollView != null,
                "Keyboard settings page has no scroll view.");

            LayoutRebuilder.ForceRebuildLayoutImmediate(scrollView.Content);
            Canvas.ForceUpdateCanvases();
            Require(scrollView.Content.rect.height >
                scrollView.Viewport.rect.height,
                "Keyboard settings content does not overflow its viewport.");

            SettingsRowLayout[] rows = scrollView.Content
                .GetComponentsInChildren<SettingsRowLayout>(true);
            Selectable lastSelectable = rows[rows.Length - 1]
                .GetComponentInChildren<Selectable>(true);
            Require(lastSelectable != null,
                "Last keyboard settings row has no selectable control.");
            scrollView.ScrollRect.verticalNormalizedPosition = 1f;
            scrollView.EnsureVisible(lastSelectable);
            Require(scrollView.Content.anchoredPosition.y > 0.1f,
                "Controller focus did not scroll the last keyboard row into view.");

            if (SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null)
            {
                CaptureSettingsLayout(settingsView, 1280, 720);
                CaptureSettingsLayout(settingsView, 1720, 720);
                CaptureSettingsLayout(settingsView, 800, 600);
            }

            GetObject<Button>(keyboardPage, "backButton").onClick.Invoke();
        }

        private static void CaptureSettingsLayout(
            SettingsMenuView settingsView,
            int width,
            int height)
        {
            Camera camera = Camera.main != null
                ? Camera.main
                : UnityEngine.Object.FindFirstObjectByType<Camera>();
            Canvas canvas = settingsView.GetComponentInParent<Canvas>();
            Require(camera != null && canvas != null,
                "Settings layout screenshot has no camera or canvas.");

            string context = settingsView
                .GetComponentInParent<PauseMenuView>(true) != null
                ? "Pause"
                : "Main";
            string path = Path.Combine(
                Path.GetTempPath(),
                "DiviniumSettings_" + context + "_" + width + "x" +
                height + ".png");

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
                Require(ContainsSettingsPalette(texture),
                    "Settings UI was blank or visually incomplete at " +
                    width + "x" + height + ".");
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

        private static bool ContainsSettingsPalette(Texture2D texture)
        {
            int darkSamples = 0;
            int lightSamples = 0;
            int bronzeSamples = 0;
            for (int y = 0; y < texture.height; y += 6)
            {
                for (int x = 0; x < texture.width; x += 6)
                {
                    Color pixel = texture.GetPixel(x, y);
                    float luminance = pixel.r * 0.2126f +
                        pixel.g * 0.7152f + pixel.b * 0.0722f;
                    if (luminance < 0.12f)
                    {
                        darkSamples++;
                    }
                    if (luminance > 0.5f)
                    {
                        lightSamples++;
                    }
                    if (pixel.r > 0.3f && pixel.r > pixel.g * 1.15f &&
                        pixel.g > pixel.b * 1.15f)
                    {
                        bronzeSamples++;
                    }
                }
            }
            return darkSamples > 100 && lightSamples > 20 &&
                bronzeSamples > 10;
        }

        private static void RequireNoLegacyUiVolumeRows(SettingsMenuView settingsView)
        {
            string[] legacyNames =
            {
                "Submit UI Volume Row",
                "Back UI Volume Row",
                "Hover UI Volume Row",
                "Error UI Volume Row"
            };
            Transform[] transforms = settingsView.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < transforms.Length; i++)
            {
                for (int j = 0; j < legacyNames.Length; j++)
                {
                    Require(transforms[i].name != legacyNames[j], "Legacy UI volume row is still present: " + legacyNames[j]);
                }
            }
        }

        private static void RequireUiAudioService()
        {
            Require(UIAudioService.IsConfigured, "UI audio service is not routed to an AudioMixer group.");
            Require(UIAudioService.OutputGroupName == "UI", "UI audio service is not routed to the UI mixer group.");
            UIAudioService[] services = UnityEngine.Object.FindObjectsByType<UIAudioService>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            Require(services.Length == 1, "Expected exactly one persistent UI audio service.");
            Require(services[0].GetComponents<AudioSource>().Length == 1, "UI audio service must own exactly one AudioSource.");
        }

        private static void VerifyUiMixerVolume(Slider slider, Button applyButton)
        {
            AudioMixer mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(AudioMixerPath);
            Require(mixer != null, "MainAudioMixer asset is missing.");
            float original = slider.value;
            float testValue = original > 0.5f ? 0.4f : 0.85f;
            try
            {
                slider.value = testValue;
                applyButton.onClick.Invoke();
                Require(mixer.GetFloat("UIVolume", out float decibels), "UIVolume is not exposed on MainAudioMixer.");
                float expected = Mathf.Log10(testValue) * 20f;
                Require(Mathf.Abs(decibels - expected) < 0.05f, "UI Volume was not applied to MainAudioMixer.");
            }
            finally
            {
                slider.value = original;
                applyButton.onClick.Invoke();
            }
        }

        private static T GetObject<T>(SerializedProperty parent, string name) where T : UnityEngine.Object
        {
            T value = parent.FindPropertyRelative(name)?.objectReferenceValue as T;
            Require(value != null, "Missing settings reference: " + name);
            return value;
        }

        private static bool IsVisible(CanvasGroup group)
        {
            return group != null && group.gameObject.activeInHierarchy && group.blocksRaycasts && group.alpha > 0.5f;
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
            string originalLanguage = SessionState.GetString(LanguageKey, "en");
            PlayerPrefs.SetString("divinium.language", originalLanguage);
            PlayerPrefs.Save();
            SessionState.EraseInt(StageKey);
            SessionState.EraseString(ErrorKey);
            SessionState.EraseString(LanguageKey);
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
