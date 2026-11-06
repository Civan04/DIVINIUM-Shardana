using System.Linq;
using DiviniumShardana.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class MainMenuMusicTests
    {
        [Test]
        public void MenuUsesTheApprovedFullLoopAndMusicMixerWithoutReplacingItsView()
        {
            Scene original = SceneManager.GetActiveScene();
            Scene scene = SceneManager.GetSceneByPath(MainMenuMusicBuilder.ScenePath);
            bool openedHere = !scene.IsValid() || !scene.isLoaded;
            if (openedHere) scene = EditorSceneManager.OpenScene(MainMenuMusicBuilder.ScenePath, OpenSceneMode.Additive);
            try
            {
                var controller = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<MainMenuController>(true)).Single();
                var serialized = new SerializedObject(controller);
                var clip = serialized.FindProperty("menuMusicClip").objectReferenceValue as AudioClip;
                Assert.That(AssetDatabase.GetAssetPath(clip), Is.EqualTo(MainMenuMusicBuilder.ClipPath));
                Assert.That(clip.samples, Is.EqualTo(96 * 44100));
                Assert.That(clip.channels, Is.EqualTo(2));
                Assert.That(serialized.FindProperty("menuMusicMixerGroup").objectReferenceValue.name, Is.EqualTo("Music"));
                Assert.That(serialized.FindProperty("playMenuMusicOnAwake").boolValue, Is.True);
                Assert.That(serialized.FindProperty("stopMenuMusicWhenLeavingMenu").boolValue, Is.True);
                Assert.That(serialized.FindProperty("sceneView").objectReferenceValue, Is.Not.Null);
            }
            finally
            {
                if (openedHere) EditorSceneManager.CloseScene(scene, true);
                if (original.IsValid() && original.isLoaded) SceneManager.SetActiveScene(original);
            }
        }
    }
}
