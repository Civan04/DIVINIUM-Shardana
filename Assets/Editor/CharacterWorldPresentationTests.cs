using System.Linq;
using System.Reflection;
using DiviniumShardana.Dialogue;
using DiviniumShardana.Gameplay;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class CharacterWorldPresentationTests
    {
        [TestCase(1, 0, PlayerSpriteDirection.Right)]
        [TestCase(-1, 0, PlayerSpriteDirection.Left)]
        [TestCase(0, 1, PlayerSpriteDirection.Back)]
        [TestCase(0, -1, PlayerSpriteDirection.Front)]
        [TestCase(1, .8f, PlayerSpriteDirection.Right)]
        public void ConversationFacingUsesFourViewsRelativeToCamera(float x, float z, PlayerSpriteDirection expected)
        {
            foreach (float angle in new[] { 0f, 90f, 180f, 270f })
            {
                var camera = Quaternion.Euler(35, angle, 0);
                var offset = Quaternion.Euler(0, angle, 0) * new Vector3(x, 0, z);
                Assert.That(PlayerSpritePresenter.ResolveCardinalDirection(offset, camera), Is.EqualTo(expected));
            }
        }

        [Test]
        public void BodiesAreSeparateFromArtAndInteractionTriggersAndAreNotDuplicated()
        {
            var root = new GameObject("NPC");
            root.transform.position = new Vector3(1100, 0, 1000);
            var probe = new GameObject("Player collision probe");
            try
            {
                root.AddComponent<NpcDialogueInteractable>();
                var trigger = root.AddComponent<SphereCollider>(); trigger.isTrigger = true;
                var p = CreateVisual(root.transform);
                Physics.SyncTransforms();
                Assert.That(CharacterWorldPresentationBuilder.EnsureBody(p), Is.True);
                Assert.That(CharacterWorldPresentationBuilder.EnsureBody(p), Is.False);
                Assert.That(trigger.isTrigger, Is.True);
                Assert.That(p.GetComponentsInChildren<Collider>(), Is.Empty);
                var body = root.GetComponentsInChildren<CapsuleCollider>().Single();
                Assert.That(body.isTrigger, Is.False);
                Quaternion before = body.transform.rotation;
                p.FaceTowards(root.transform.position + Vector3.right);
                Assert.That(body.transform.rotation, Is.EqualTo(before));
                var controller = probe.AddComponent<CharacterController>();
                controller.height = 1.5f; controller.center = Vector3.up * .75f;
                controller.radius = .3f; controller.skinWidth = .03f;
                foreach (var side in new[] { Vector3.left, Vector3.right, Vector3.forward, Vector3.back })
                {
                    controller.enabled = false; probe.transform.position = root.transform.position + side * 1.8f;
                    controller.enabled = true; Physics.SyncTransforms();
                    for (int i = 0; i < 36; i++) controller.Move(-side * .1f);
                    Assert.That(Vector3.Dot(probe.transform.position - root.transform.position, side), Is.GreaterThan(.5f),
                        "Native CharacterController crossed the newly added body.");
                }
            }
            finally { Object.DestroyImmediate(probe); Object.DestroyImmediate(root); }
        }

        [Test]
        public void StandaloneNpcPrefabGetsBodyBesideBillboardNotInsideIt()
        {
            var actor = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(JonahSpriteBuilder.PrefabPath));
            try
            {
                actor.transform.position = new Vector3(1100, 0, 1000);
                actor.AddComponent<NpcDialogueInteractable>();
                var p = actor.GetComponent<PlayerSpritePresenter>();
                Assert.That(CharacterWorldPresentationBuilder.EnsureBody(p), Is.True);
                Assert.That(CharacterWorldPresentationBuilder.EnsureBody(p), Is.False);
                Assert.That(actor.GetComponentInChildren<CapsuleCollider>().transform.parent, Is.SameAs(actor.transform));
                Assert.That(p.Renderer.GetComponentsInChildren<Collider>(), Is.Empty);
            }
            finally { Object.DestroyImmediate(actor); }
        }

        [Test]
        public void ExistingBodiesAndNarrativeDoublesAreNotGivenExtraCollision()
        {
            var root = new GameObject("NPC");
            try
            {
                var p = CreateVisual(root.transform);
                Assert.That(CharacterWorldPresentationBuilder.EnsureBody(p), Is.False);
                root.AddComponent<NpcDialogueInteractable>();
                var body = root.AddComponent<CapsuleCollider>(); body.center = Vector3.up * .75f; body.height = 1.5f;
                Physics.SyncTransforms();
                Assert.That(CharacterWorldPresentationBuilder.EnsureBody(p), Is.False);
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void GroundShadowProjectsOntoFloorNotTriggerOrBodyAndHidesOverVoid()
        {
            var root = new GameObject("Actor"); root.transform.position = new Vector3(1000, 0, 1000);
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            var previousShadows = QualitySettings.shadows;
            QualitySettings.shadows = UnityEngine.ShadowQuality.All;
            floor.transform.position = root.transform.position - Vector3.up * .25f; floor.transform.localScale = new Vector3(8, .5f, 8);
            try
            {
                var p = CreateVisual(root.transform);
                var trigger = root.AddComponent<BoxCollider>(); trigger.isTrigger = true; trigger.size = Vector3.one * 3;
                var body = root.AddComponent<CapsuleCollider>(); body.center = Vector3.up * .75f; body.height = 1.5f;
                CharacterWorldPresentationBuilder.ConfigureVisual(p,
                    AssetDatabase.LoadAssetAtPath<Material>(CharacterWorldPresentationBuilder.MaterialPath),
                    AssetDatabase.LoadAssetAtPath<Material>(CharacterWorldPresentationBuilder.ShadowMaterialPath));
                var shadow = p.GetComponentInChildren<CharacterGroundShadow>();
                var tick = typeof(CharacterGroundShadow).GetMethod("LateUpdate", BindingFlags.Instance | BindingFlags.NonPublic);
                Physics.SyncTransforms(); tick.Invoke(shadow, null);
                Assert.That(shadow.ShadowRenderer.enabled, Is.True);
                Assert.That(shadow.transform.position.y, Is.EqualTo(.015f).Within(.002f));
                Assert.That(Vector3.Dot(shadow.transform.forward, Vector3.up), Is.GreaterThan(.99f));
                p.Renderer.transform.rotation = Quaternion.Euler(45, 80, 0); tick.Invoke(shadow, null);
                Assert.That(Vector3.Dot(shadow.transform.forward, Vector3.up), Is.GreaterThan(.99f));
                QualitySettings.shadows = UnityEngine.ShadowQuality.Disable; tick.Invoke(shadow, null);
                Assert.That(shadow.ShadowRenderer.enabled, Is.False);
                QualitySettings.shadows = UnityEngine.ShadowQuality.All; tick.Invoke(shadow, null);
                Assert.That(shadow.ShadowRenderer.enabled, Is.True);
                root.transform.position += Vector3.right * 20; Physics.SyncTransforms(); tick.Invoke(shadow, null);
                Assert.That(shadow.ShadowRenderer.enabled, Is.False);
                Assert.That(p.GetComponentsInChildren<Collider>(), Is.Empty);
            }
            finally { QualitySettings.shadows = previousShadows; Object.DestroyImmediate(root); Object.DestroyImmediate(floor); }
        }

        [Test]
        public void AllCurrentWorldCharactersHaveLightingAndGroundShadows()
        {
            foreach (string path in CharacterPlaceholderBuilder.ScenePaths())
            {
                var scene = EditorSceneManager.OpenPreviewScene(path);
                try
                {
                    foreach (var p in scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<PlayerSpritePresenter>(true)).Where(p => p.AnimationProfile != null))
                    {
                        if (path == ChapterOneAlphaClosureBuilder.House && p.name == "Jonah - presenza di scena provvisoria")
                        {
                            Assert.That(p.gameObject.activeSelf, Is.False, "The superseded unlit actor must never replace the current Jonah presence.");
                            Assert.That(scene.GetRootGameObjects().Any(r => r.GetComponent<DiviniumShardana.Story.ShelterCompanionPresence>() != null), Is.True);
                            continue;
                        }
                        Assert.That(p.Renderer.sharedMaterial.shader.name, Is.EqualTo("Divinium/Characters/World Sprite"), path + "/" + p.name);
                        Assert.That(p.Renderer.receiveShadows, Is.True);
                        Assert.That(p.GetComponentsInChildren<CharacterGroundShadow>(true).Length, Is.EqualTo(1), path + "/" + p.name);
                    }
                }
                finally { EditorSceneManager.ClosePreviewScene(scene); }
            }
        }

        private static PlayerSpritePresenter CreateVisual(Transform parent)
        {
            var profile = AssetDatabase.LoadAssetAtPath<PlayerSpriteAnimationProfile>(JonahSpriteBuilder.ProfilePath);
            var visual = JonahSpriteBuilder.CreateVisual("NPC visual", profile, parent, Vector3.back, false);
            visual.transform.SetParent(parent, false);
            return visual.GetComponent<PlayerSpritePresenter>();
        }
    }
}
