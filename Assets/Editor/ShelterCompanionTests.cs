using System.Linq;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Party;
using DiviniumShardana.Story;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class ShelterCompanionTests
    {
        [Test] public void HouseHasOneStationaryJonahWithExistingIdleAndNoFollower()
        {
            var scene = EditorSceneManager.OpenPreviewScene(ChapterOneAlphaClosureBuilder.House);
            try
            {
                var all = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).ToArray();
                var presence = all.Select(t => t.GetComponent<ShelterCompanionPresence>()).Single(p => p != null);
                var data = new SerializedObject(presence);
                Assert.That(data.FindProperty("party").objectReferenceValue, Is.Not.Null);
                Assert.That(data.FindProperty("preparation").objectReferenceValue, Is.Not.Null);
                var staged = data.FindProperty("stagedVisuals"); Assert.That(staged.arraySize, Is.EqualTo(4));
                for (int i = 0; i < staged.arraySize; i++) Assert.That(staged.GetArrayElementAtIndex(i).objectReferenceValue, Is.Not.Null);
                Assert.That(presence.transform.position, Is.EqualTo(new Vector3(4.95f, .015f, 1.25f)));
                Assert.That(presence.Visual.GetComponent<PlayerSpritePresenter>().AnimationProfile, Is.Not.Null);
                Assert.That(presence.Visual.GetComponent<CapsuleCollider>().radius, Is.EqualTo(.22f));
                Assert.That(all.Any(t => t.GetComponent<CompanionFollower>() != null), Is.False);
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }
    }
}
