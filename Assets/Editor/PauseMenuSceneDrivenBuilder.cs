using DiviniumShardana.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;

namespace DiviniumShardana.Editor
{
    public static class PauseMenuSceneDrivenBuilder
    {
        private const string CheatRoomScenePath = "Assets/Scenes/CheatRoom.unity";

        [MenuItem("DIVINIUM/Pause Menu/Validate Gameplay Pause Menu")]
        public static void RebuildCurrentScenePauseMenu()
        {
            PauseMenuController controller = Object.FindFirstObjectByType<PauseMenuController>();
            if (controller == null)
            {
                Debug.LogError("No PauseMenuController found in the active scene.");
                return;
            }

            PauseMenuView view = controller.GetComponentInChildren<PauseMenuView>(true);
            if (view == null || !view.HasCoreReferences())
            {
                Debug.LogError("The gameplay scene does not contain a fully configured PauseMenuView.");
                return;
            }

            AssignDefaultAssets(controller);
            SerializedObject serializedController = new SerializedObject(controller);
            serializedController.FindProperty("sceneView").objectReferenceValue = view;
            serializedController.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(controller.gameObject.scene);
            Debug.Log("Pause menu scene-driven view is configured correctly.");
        }

        public static void RebuildGameplayPauseMenu()
        {
            EditorSceneManager.OpenScene(CheatRoomScenePath, OpenSceneMode.Single);
            RebuildCurrentScenePauseMenu();
            EditorSceneManager.SaveOpenScenes();
        }

        private static void AssignDefaultAssets(PauseMenuController controller)
        {
            SerializedObject serializedObject = new SerializedObject(controller);
            serializedObject.FindProperty("mainMenuSceneName").stringValue = "MainMenu";
            serializedObject.FindProperty("audioMixer").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioMixer>("Assets/Audio/MainAudioMixer.mixer");
            serializedObject.FindProperty("uiSubmitClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/UI/click_001.ogg");
            serializedObject.FindProperty("uiBackClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/UI/back_001.ogg");
            serializedObject.FindProperty("uiHoverClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/UI/select_001.ogg");
            serializedObject.FindProperty("uiErrorClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/UI/error_001.wav");
            serializedObject.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
