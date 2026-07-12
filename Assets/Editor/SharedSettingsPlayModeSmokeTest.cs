using System;
using DiviniumShardana.Audio;
using DiviniumShardana.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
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
            MainMenuView menu = UnityEngine.Object.FindFirstObjectByType<MainMenuView>(FindObjectsInactive.Include);
            Require(menu != null && menu.sharedSettingsView != null, "MainMenu shared settings view is missing.");
            RequireUiAudioService();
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
            SerializedProperty references = new SerializedObject(settingsView).FindProperty("references");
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

            string originalLanguage = SessionState.GetString(LanguageKey, "en");
            Button english = GetObject<Button>(references, "englishButton");
            Button italian = GetObject<Button>(references, "italianButton");
            (originalLanguage == "it" ? english : italian).onClick.Invoke();
            (originalLanguage == "it" ? italian : english).onClick.Invoke();

            GetObject<Button>(references, "hubBackButton").onClick.Invoke();
            Require(!root.gameObject.activeSelf, "Settings root did not close.");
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
