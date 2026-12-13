using System;
using System.Linq;
using System.Reflection;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Story;
using DiviniumShardana.World;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class JonahSpriteTests
    {
        [TestCase(PlayerSpriteDirection.Front)] [TestCase(PlayerSpriteDirection.Back)]
        [TestCase(PlayerSpriteDirection.Right)] [TestCase(PlayerSpriteDirection.Left)]
        [TestCase(PlayerSpriteDirection.FrontRight)] [TestCase(PlayerSpriteDirection.FrontLeft)]
        [TestCase(PlayerSpriteDirection.BackRight)] [TestCase(PlayerSpriteDirection.BackLeft)]
        public void EightDirectionsHaveFootAlignedIdleAndSymmetricWalkCycle(PlayerSpriteDirection direction)
        {
            var profile = AssetDatabase.LoadAssetAtPath<PlayerSpriteAnimationProfile>(JonahSpriteBuilder.ProfilePath);
            Assert.That(profile, Is.Not.Null);
            var idle = profile.Sample(direction, false, false, 0);
            Assert.That(idle.rect.size, Is.EqualTo(new Vector2(64, 64)));
            Assert.That(idle.pivot, Is.EqualTo(new Vector2(32, 4)));
            Assert.That(idle.pixelsPerUnit, Is.EqualTo(32));
            string[] frames = { "_1", "_2", "_3", "_2" };
            for (int i = 0; i < 4; i++)
            {
                var frame = profile.Sample(direction, true, false, i * 0.25f);
                Assert.That(frame.name, Does.EndWith(frames[i]));
                Assert.That(profile.Sample(direction, true, true, i * 0.25f), Is.SameAs(frame));
                var importer = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(frame));
                Assert.That(importer.filterMode, Is.EqualTo(FilterMode.Point));
                Assert.That(importer.mipmapEnabled, Is.False);
                Assert.That(importer.textureCompression, Is.EqualTo(TextureImporterCompression.Uncompressed));
            }
            Assert.That(profile.CycleDuration(false), Is.EqualTo(0.64f).Within(0.001f));
        }

        [Test]
        public void ScriptedMovementDoesNotResetCarrierAndReturnsToLastFacingIdle()
        {
            var carrier = new GameObject("Actor carrier");
            var profile = AssetDatabase.LoadAssetAtPath<PlayerSpriteAnimationProfile>(JonahSpriteBuilder.ProfilePath);
            var visual = JonahSpriteBuilder.CreateVisual("Visual", profile, carrier.transform, Vector3.back, true);
            try
            {
                visual.transform.SetParent(carrier.transform, false);
                var presenter = visual.GetComponent<PlayerSpritePresenter>();
                var sprite = visual.GetComponentInChildren<SpriteRenderer>();
                var update = typeof(PlayerSpritePresenter).GetMethod("UpdateDirectionalSprite", BindingFlags.Instance | BindingFlags.NonPublic);
                update.Invoke(presenter, new object[] { null, 0.16f });
                Assert.That(sprite.sprite, Is.SameAs(profile.Sample(PlayerSpriteDirection.Front, false, false, 0)));
                carrier.transform.position = new Vector3(0.15f, 0, -0.15f);
                update.Invoke(presenter, new object[] { null, 0.16f });
                Assert.That(sprite.sprite, Is.SameAs(profile.Sample(PlayerSpriteDirection.FrontRight, true, false, 0.25f)));
                Assert.That(carrier.transform.position, Is.EqualTo(new Vector3(0.15f, 0, -0.15f)));
                Assert.That(sprite.flipX, Is.False);
                update.Invoke(presenter, new object[] { null, 0.16f });
                Assert.That(sprite.sprite, Is.SameAs(profile.Sample(PlayerSpriteDirection.FrontRight, false, false, 0)));
                carrier.transform.position += new Vector3(20, 0, 0);
                update.Invoke(presenter, new object[] { null, 0.16f });
                Assert.That(sprite.sprite, Is.SameAs(profile.Sample(PlayerSpriteDirection.FrontRight, false, false, 0)));
            }
            finally { Object.DestroyImmediate(carrier); }
        }

        [TestCase("Veins", 5)] [TestCase("SaDomu", 5)]
        public void EveryExistingJonahStageUsesNewVisualWithoutReplacingInteractionOrCarrier(string sceneName, int expectedCount)
        {
            var scene = EditorSceneManager.OpenPreviewScene("Assets/Scenes/Story/Chapter01/Chapter01_" + sceneName + ".unity");
            try
            {
                var nodes = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Transform>(true)).ToArray();
                var supportAnchors = nodes.Select(node => node.GetComponent<CompanionSupportInteractable>()).Where(support => support != null)
                    .Select(support => new SerializedObject(support).FindProperty("actorPoint").objectReferenceValue as Transform).ToArray();
                var actors = nodes.Where(node => node.GetComponentInParent<ShelterCompanionPresence>() == null && !supportAnchors.Contains(node) && (node.name == "Jonah" || node.name.StartsWith("Jonah -", StringComparison.Ordinal) || node.name == "Jonah at Sa Domu")).ToArray();
                Assert.That(actors.Length, Is.EqualTo(expectedCount));
                foreach (var actor in actors)
                {
                    var visual = actor.Find(JonahSpriteBuilder.VisualName);
                    Assert.That(visual, Is.Not.Null, actor.name);
                    Assert.That(visual.GetComponent<PlayerSpritePresenter>().AnimationProfile,
                        Is.SameAs(AssetDatabase.LoadAssetAtPath<PlayerSpriteAnimationProfile>(JonahSpriteBuilder.ProfilePath)));
                    Assert.That(visual.GetComponentInChildren<SpriteRenderer>().enabled, Is.True);
                    Assert.That(visual.GetComponentInChildren<SpriteRenderer>().color, Is.EqualTo(Color.white));
                    Assert.That(actor.GetComponentsInChildren<Collider>(true).Any(collider => collider.transform.IsChildOf(visual)), Is.False);
                    Assert.That(actor.GetComponents<Renderer>().All(renderer => !renderer.enabled), Is.True);
                    Assert.That(actor.GetComponents<PlayerSpritePresenter>().All(presenter => !presenter.enabled), Is.True);
                    if (actor.name == "Jonah - allestimento") Assert.That(actor.parent.gameObject.activeSelf, Is.False);
                    else if (actor.name != "Jonah") Assert.That(actor.gameObject.activeSelf, Is.False, actor.name);
                }
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }
    }
}
