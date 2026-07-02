using DiviniumShardana.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DiviniumShardana.Editor
{
    public static class MainMenuSceneDrivenBuilder
    {
        private const string MainMenuScenePath = "Assets/Scenes/MainMenu.unity";

        [MenuItem("DIVINIUM/Main Menu/Rebuild Scene-Driven View")]
        public static void RebuildCurrentSceneMainMenu()
        {
            MainMenuController controller = Object.FindFirstObjectByType<MainMenuController>();
            if (controller == null)
            {
                Debug.LogError("No MainMenuController found in the active scene.");
                return;
            }

            controller.RebuildSceneDrivenMenuViewForEditor();
            EditorSceneManager.MarkSceneDirty(controller.gameObject.scene);
        }

        public static void RebuildMainMenuScene()
        {
            EditorSceneManager.OpenScene(MainMenuScenePath, OpenSceneMode.Single);
            RebuildCurrentSceneMainMenu();
            EditorSceneManager.SaveOpenScenes();
        }
    }
}
