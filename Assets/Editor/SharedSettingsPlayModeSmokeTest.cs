using System;
using DiviniumShardana.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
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
            menu.settingsButton.onClick.Invoke();
            TestSettingsFlow(menu.sharedSettingsView);
        }

        private static void TestPauseMenu()
        {
            PauseMenuController controller = UnityEngine.Object.FindFirstObjectByType<PauseMenuController>(FindObjectsInactive.Include);
            PauseMenuView menu = UnityEngine.Object.FindFirstObjectByType<PauseMenuView>(FindObjectsInactive.Include);
            Require(controller != null && menu != null && menu.sharedSettingsView != null, "Gameplay pause settings view is missing.");
            controller.OpenPauseMenu();
            controller.ShowSettingsMenu();
            TestSettingsFlow(menu.sharedSettingsView);
            controller.ResumeGame();
        }

        private static void TestSettingsFlow(SettingsMenuView settingsView)
        {
            SerializedProperty references = new SerializedObject(settingsView).FindProperty("references");
            CanvasGroup root = GetObject<CanvasGroup>(references, "root");
            CanvasGroup hub = GetObject<CanvasGroup>(references, "hub");
            Require(IsVisible(root) && IsVisible(hub), "Settings hub did not open.");

            GetObject<Button>(references, "audioCategoryButton").onClick.Invoke();
            Slider master = GetObject<Slider>(references, "masterVolumeSlider");
            master.value = master.value > 0.5f ? 0.35f : 0.8f;
            SerializedProperty audioPage = references.FindPropertyRelative("audioPage");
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
