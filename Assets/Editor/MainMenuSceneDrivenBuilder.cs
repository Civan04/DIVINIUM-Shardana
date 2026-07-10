using DiviniumShardana.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DiviniumShardana.Editor
{
    public static class MainMenuSceneDrivenBuilder
    {
        private const string MainMenuScenePath = "Assets/Scenes/MainMenu.unity";

        [MenuItem("DIVINIUM/Main Menu/Validate Scene-Driven View")]
        public static void RebuildCurrentSceneMainMenu()
        {
            MainMenuController controller = Object.FindFirstObjectByType<MainMenuController>();
            if (controller == null)
            {
                Debug.LogError("No MainMenuController found in the active scene.");
                return;
            }

            MainMenuView view = controller.GetComponentInChildren<MainMenuView>(true);
            if (view == null || !view.HasCoreReferences())
            {
                Debug.LogError("The main menu scene does not contain a fully configured MainMenuView.");
                return;
            }

            SerializedObject serializedController = new SerializedObject(controller);
            serializedController.FindProperty("sceneView").objectReferenceValue = view;
            serializedController.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(controller.gameObject.scene);
            Debug.Log("Main menu scene-driven view is configured correctly.");
        }

        public static void RebuildMainMenuScene()
        {
            EditorSceneManager.OpenScene(MainMenuScenePath, OpenSceneMode.Single);
            RebuildCurrentSceneMainMenu();
            EditorSceneManager.SaveOpenScenes();
        }
    }
}
