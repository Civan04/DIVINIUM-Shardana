using DiviniumShardana.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DiviniumShardana.Editor
{
    public static class PanelTransitionBuilder
    {
        private const float DefaultTransitionDuration = 0.2f;

        [MenuItem("DIVINIUM/UI/Enable Shared Panel Transitions")]
        public static void EnableSharedPanelTransitions()
        {
            if (!Application.isBatchMode &&
                !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            SceneSetup[] originalSetup =
                EditorSceneManager.GetSceneManagerSetup();
            int controllerCount = 0;
            int sceneCount = 0;

            try
            {
                EditorBuildSettingsScene[] buildScenes =
                    EditorBuildSettings.scenes;
                for (int i = 0; i < buildScenes.Length; i++)
                {
                    if (!buildScenes[i].enabled)
                    {
                        continue;
                    }

                    Scene scene = EditorSceneManager.OpenScene(
                        buildScenes[i].path,
                        OpenSceneMode.Single);
                    int changedInScene = ConfigureSceneControllers();
                    if (changedInScene == 0)
                    {
                        continue;
                    }

                    controllerCount += changedInScene;
                    sceneCount++;
                    EditorSceneManager.MarkSceneDirty(scene);
                    EditorSceneManager.SaveScene(scene);
                }
            }
            finally
            {
                if (!Application.isBatchMode && originalSetup.Length > 0)
                {
                    EditorSceneManager.RestoreSceneManagerSetup(
                        originalSetup);
                }
            }

            AssetDatabase.SaveAssets();
            Debug.Log(
                $"Enabled shared panel transitions on {controllerCount} " +
                $"menu controllers across {sceneCount} build scenes.");
        }

        public static void ApplyFromCommandLine()
        {
            EnableSharedPanelTransitions();
        }

        private static int ConfigureSceneControllers()
        {
            int changed = 0;
            MainMenuController[] mainMenus = Object.FindObjectsByType<
                MainMenuController>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None);
            for (int i = 0; i < mainMenus.Length; i++)
            {
                if (ConfigureController(mainMenus[i]))
                {
                    changed++;
                }
            }

            PauseMenuController[] pauseMenus = Object.FindObjectsByType<
                PauseMenuController>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None);
            for (int i = 0; i < pauseMenus.Length; i++)
            {
                if (ConfigureController(pauseMenus[i]))
                {
                    changed++;
                }
            }

            return changed;
        }

        private static bool ConfigureController(Component controller)
        {
            var serializedController = new SerializedObject(controller);
            SerializedProperty enabledProperty = serializedController
                .FindProperty("usePanelTransitions");
            SerializedProperty durationProperty = serializedController
                .FindProperty("panelTransitionDuration");
            if (enabledProperty == null || durationProperty == null)
            {
                return false;
            }

            bool changed = !enabledProperty.boolValue ||
                !Mathf.Approximately(
                    durationProperty.floatValue,
                    DefaultTransitionDuration);
            if (!changed)
            {
                return false;
            }

            enabledProperty.boolValue = true;
            durationProperty.floatValue = DefaultTransitionDuration;
            serializedController.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(controller);
            return true;
        }
    }
}
