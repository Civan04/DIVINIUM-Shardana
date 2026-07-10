using System.Collections.Generic;
using DiviniumShardana.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DiviniumShardana.Editor
{
    public static class SharedSettingsMenuBuilder
    {
        private const string MainMenuScenePath = "Assets/Scenes/MainMenu.unity";
        private const string GameplayScenePath = "Assets/Scenes/Gameplay.unity";
        private const string MainMenuPrefabPath = "Assets/Prefabs/UI/MainMenuView.prefab";
        private const string PauseMenuPrefabPath = "Assets/Prefabs/UI/PauseMenuView.prefab";
        private const string SharedSettingsPrefabPath = "Assets/Prefabs/UI/SettingsMenuView.prefab";

        [MenuItem("DIVINIUM/Settings/Rebuild Shared Settings Menu")]
        public static void RebuildSharedSettingsMenu()
        {
            Scene mainMenuScene = EditorSceneManager.OpenScene(MainMenuScenePath, OpenSceneMode.Single);
            MainMenuView mainSceneView = Object.FindFirstObjectByType<MainMenuView>(FindObjectsInactive.Include);
            if (mainSceneView == null || mainSceneView.settingsGroup == null)
            {
                throw new MissingReferenceException("The MainMenu scene does not contain a source settings panel.");
            }

            GameObject sharedPrefab = CreateSharedPrefab(mainSceneView);
            ReplaceMainSettings(mainSceneView, sharedPrefab);
            EditorSceneManager.MarkSceneDirty(mainMenuScene);
            EditorSceneManager.SaveScene(mainMenuScene);

            Scene gameplayScene = EditorSceneManager.OpenScene(GameplayScenePath, OpenSceneMode.Single);
            PauseMenuView pauseSceneView = Object.FindFirstObjectByType<PauseMenuView>(FindObjectsInactive.Include);
            if (pauseSceneView == null || pauseSceneView.settingsGroup == null)
            {
                throw new MissingReferenceException("The Gameplay scene does not contain a source pause settings panel.");
            }

            ReplacePauseSettings(pauseSceneView, sharedPrefab);
            EditorSceneManager.MarkSceneDirty(gameplayScene);
            EditorSceneManager.SaveScene(gameplayScene);

            ReplaceSettingsInMainPrefab(sharedPrefab);
            ReplaceSettingsInPausePrefab(sharedPrefab);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Shared settings menu rebuilt and connected to MainMenu and Gameplay.");
        }

        [MenuItem("DIVINIUM/Settings/Validate Shared Settings Menu")]
        public static void ValidateSharedSettingsMenu()
        {
            EditorSceneManager.OpenScene(MainMenuScenePath, OpenSceneMode.Single);
            ValidateSceneView(Object.FindFirstObjectByType<MainMenuView>(FindObjectsInactive.Include), "MainMenu");

            EditorSceneManager.OpenScene(GameplayScenePath, OpenSceneMode.Single);
            ValidateSceneView(Object.FindFirstObjectByType<PauseMenuView>(FindObjectsInactive.Include), "Gameplay");

            ValidatePrefab<MainMenuView>(MainMenuPrefabPath);
            ValidatePrefab<PauseMenuView>(PauseMenuPrefabPath);
            Debug.Log("Shared settings menu validation passed for both scenes and prefabs.");
        }

        private static void ValidateSceneView(MainMenuView view, string sceneName)
        {
            if (view == null || !view.HasCoreReferences() || view.sharedSettingsView == null || !view.sharedSettingsView.HasCoreReferences)
            {
                throw new MissingReferenceException(sceneName + " has an incomplete shared settings view.");
            }
        }

        private static void ValidateSceneView(PauseMenuView view, string sceneName)
        {
            if (view == null || !view.HasCoreReferences() || view.sharedSettingsView == null || !view.sharedSettingsView.HasCoreReferences)
            {
                throw new MissingReferenceException(sceneName + " has an incomplete shared settings view.");
            }
        }

        private static void ValidatePrefab<T>(string path) where T : Component
        {
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                T view = root.GetComponentInChildren<T>(true);
                SettingsMenuView settings = root.GetComponentInChildren<SettingsMenuView>(true);
                if (view == null || settings == null || !settings.HasCoreReferences)
                {
                    throw new MissingReferenceException(path + " has an incomplete shared settings view.");
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static GameObject CreateSharedPrefab(MainMenuView sourceView)
        {
            CanvasGroup settingsRoot = sourceView.settingsGroup;
            MoveDialogInsideSettings(settingsRoot, sourceView.unsavedDialogGroup);
            MoveDialogInsideSettings(settingsRoot, sourceView.displayConfirmDialogGroup);

            SettingsMenuView settingsView = settingsRoot.GetComponent<SettingsMenuView>();
            if (settingsView == null)
            {
                settingsView = settingsRoot.gameObject.AddComponent<SettingsMenuView>();
            }
            settingsView.Capture(sourceView);

            GameObject clone = Object.Instantiate(settingsRoot.gameObject);
            clone.name = "Settings Menu";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(clone, SharedSettingsPrefabPath);
            Object.DestroyImmediate(clone);
            if (prefab == null || prefab.GetComponent<SettingsMenuView>() == null || !prefab.GetComponent<SettingsMenuView>().HasCoreReferences)
            {
                throw new MissingReferenceException("Could not create a complete shared SettingsMenuView prefab.");
            }
            return prefab;
        }

        private static void MoveDialogInsideSettings(CanvasGroup settingsRoot, CanvasGroup dialog)
        {
            if (dialog != null && !dialog.transform.IsChildOf(settingsRoot.transform))
            {
                dialog.transform.SetParent(settingsRoot.transform, true);
            }
        }

        private static void ReplaceMainSettings(MainMenuView view, GameObject sharedPrefab)
        {
            GameObject instance = ReplaceSettingsRoots(
                view.settingsGroup,
                view.unsavedDialogGroup,
                view.displayConfirmDialogGroup,
                sharedPrefab);
            view.sharedSettingsView = instance.GetComponent<SettingsMenuView>();
            EditorUtility.SetDirty(view);
        }

        private static void ReplacePauseSettings(PauseMenuView view, GameObject sharedPrefab)
        {
            GameObject instance = ReplaceSettingsRoots(
                view.settingsGroup,
                view.unsavedGroup,
                view.displayConfirmGroup,
                sharedPrefab);
            view.sharedSettingsView = instance.GetComponent<SettingsMenuView>();
            EditorUtility.SetDirty(view);
        }

        private static GameObject ReplaceSettingsRoots(CanvasGroup settings, CanvasGroup unsaved, CanvasGroup displayConfirm, GameObject sharedPrefab)
        {
            if (settings == null)
            {
                throw new MissingReferenceException("Cannot replace a missing settings root.");
            }

            Transform parent = settings.transform.parent;
            int siblingIndex = settings.transform.GetSiblingIndex();
            RectState rectState = new RectState(settings.GetComponent<RectTransform>());
            List<GameObject> roots = GetTopLevelRoots(settings, unsaved, displayConfirm);

            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(sharedPrefab, parent);
            instance.name = settings.gameObject.name;
            rectState.Apply(instance.GetComponent<RectTransform>());
            instance.transform.SetSiblingIndex(siblingIndex);

            for (int i = 0; i < roots.Count; i++)
            {
                Object.DestroyImmediate(roots[i]);
            }
            return instance;
        }

        private static List<GameObject> GetTopLevelRoots(params CanvasGroup[] groups)
        {
            var candidates = new List<GameObject>();
            for (int i = 0; i < groups.Length; i++)
            {
                GameObject candidate = groups[i] != null ? groups[i].gameObject : null;
                if (candidate != null && !candidates.Contains(candidate))
                {
                    candidates.Add(candidate);
                }
            }

            var roots = new List<GameObject>();
            for (int i = 0; i < candidates.Count; i++)
            {
                bool nested = false;
                for (int j = 0; j < candidates.Count; j++)
                {
                    if (i != j && candidates[i].transform.IsChildOf(candidates[j].transform))
                    {
                        nested = true;
                        break;
                    }
                }
                if (!nested)
                {
                    roots.Add(candidates[i]);
                }
            }
            return roots;
        }

        private static void ReplaceSettingsInMainPrefab(GameObject sharedPrefab)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(MainMenuPrefabPath);
            try
            {
                MainMenuView view = root.GetComponentInChildren<MainMenuView>(true);
                if (view == null || view.settingsGroup == null)
                {
                    throw new MissingReferenceException("MainMenuView.prefab has no settings source.");
                }
                ReplaceMainSettings(view, sharedPrefab);
                PrefabUtility.SaveAsPrefabAsset(root, MainMenuPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void ReplaceSettingsInPausePrefab(GameObject sharedPrefab)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(PauseMenuPrefabPath);
            try
            {
                PauseMenuView view = root.GetComponentInChildren<PauseMenuView>(true);
                if (view == null || view.settingsGroup == null)
                {
                    throw new MissingReferenceException("PauseMenuView.prefab has no settings source.");
                }
                ReplacePauseSettings(view, sharedPrefab);
                PrefabUtility.SaveAsPrefabAsset(root, PauseMenuPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private readonly struct RectState
        {
            private readonly Vector2 anchorMin;
            private readonly Vector2 anchorMax;
            private readonly Vector2 anchoredPosition;
            private readonly Vector2 sizeDelta;
            private readonly Vector2 pivot;
            private readonly Vector3 localScale;
            private readonly Quaternion localRotation;

            public RectState(RectTransform rect)
            {
                anchorMin = rect.anchorMin;
                anchorMax = rect.anchorMax;
                anchoredPosition = rect.anchoredPosition;
                sizeDelta = rect.sizeDelta;
                pivot = rect.pivot;
                localScale = rect.localScale;
                localRotation = rect.localRotation;
            }

            public void Apply(RectTransform rect)
            {
                rect.anchorMin = anchorMin;
                rect.anchorMax = anchorMax;
                rect.anchoredPosition = anchoredPosition;
                rect.sizeDelta = sizeDelta;
                rect.pivot = pivot;
                rect.localScale = localScale;
                rect.localRotation = localRotation;
            }
        }
    }
}
