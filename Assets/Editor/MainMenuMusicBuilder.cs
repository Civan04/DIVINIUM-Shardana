using System;
using DiviniumShardana.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;

namespace DiviniumShardana.Editor
{
    public static class MainMenuMusicBuilder
    {
        public const string ClipPath = "Assets/Audio/Music/MainMenu/MainMenu_Loop.wav";
        public const string ScenePath = "Assets/Scenes/MainMenu.unity";

        [MenuItem("DIVINIUM/UI/Assign Approved Menu Music (preserve layout)")]
        public static void Build()
        {
            AudioClip clip = PrologueMusicBuilder.Import(ClipPath);
            Scene scene = SceneManager.GetSceneByPath(ScenePath);
            bool openedHere = !scene.IsValid() || !scene.isLoaded;
            if (openedHere) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            try
            {
                MainMenuController controller = null;
                foreach (var root in scene.GetRootGameObjects())
                {
                    controller = root.GetComponentInChildren<MainMenuController>(true);
                    if (controller != null) break;
                }
                if (controller == null) throw new InvalidOperationException("Main menu controller is missing.");
                var serialized = new SerializedObject(controller);
                serialized.FindProperty("menuMusicClip").objectReferenceValue = clip;
                var mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>("Assets/Audio/MainAudioMixer.mixer");
                if (mixer == null) throw new InvalidOperationException("Main mixer is missing.");
                var groups = mixer.FindMatchingGroups("Music");
                if (groups.Length == 0) throw new InvalidOperationException("Music group is missing.");
                serialized.FindProperty("menuMusicMixerGroup").objectReferenceValue = groups[0];
                serialized.ApplyModifiedPropertiesWithoutUndo();
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
            finally { if (openedHere) EditorSceneManager.CloseScene(scene, true); }
        }

        public static void RunFromCommandLine()
        {
            try { Build(); EditorApplication.Exit(0); }
            catch (Exception exception) { Debug.LogException(exception); EditorApplication.Exit(1); }
        }
    }
}
