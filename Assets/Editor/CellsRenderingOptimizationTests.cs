using System.Linq;
using System.Reflection;
using DiviniumShardana.Gameplay;
using DiviniumShardana.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class CellsRenderingOptimizationTests
    {
        [Test]
        public void FixturesKeepPhysicalPointEmissionAndSmallShadowFacesWithoutChangingColorOrIntensity()
        {
            var root = new GameObject("Fixture");
            try
            {
                root.transform.rotation = Quaternion.Euler(0, -90, 0);
                var lamp = new GameObject("Light"); lamp.transform.SetParent(root.transform, false);
                var light = lamp.AddComponent<Light>(); light.type = LightType.Point;
                light.color = Color.yellow; light.intensity = 14; light.shadows = LightShadows.Soft;
                CellsRenderingOptimizer.ConfigureFixture(light);
                Assert.That(light.type, Is.EqualTo(LightType.Point));
                Assert.That(light.color, Is.EqualTo(Color.yellow)); Assert.That(light.intensity, Is.EqualTo(14));
                Assert.That((int)light.shadowResolution, Is.EqualTo(128));
                Assert.That(light.GetUniversalAdditionalLightData().additionalLightsShadowResolutionTier, Is.EqualTo(-1));
                Assert.That(light.GetUniversalAdditionalLightData().softShadowQuality, Is.EqualTo(SoftShadowQuality.Low));
                Assert.That(light.transform.localRotation, Is.EqualTo(Quaternion.identity));
                light.spotAngle = 77; light.intensity = 9;
                string before = EditorJsonUtility.ToJson(light);
                CellsRenderingOptimizer.ConfigureFixture(light);
                Assert.That(EditorJsonUtility.ToJson(light), Is.EqualTo(before), "Reapplying must retain hand-edited spotlight settings.");
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void SceneKeepsOneSmallPointShadowAndCheapSpriteLightingWithoutSunCascades()
        {
            var scene = EditorSceneManager.OpenPreviewScene(ChapterOneCellsArtBuilder.ScenePath);
            try
            {
                var nodes = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).ToArray();
                var fixtures = nodes.Select(t => t.GetComponent<Light>()).Where(l => l != null && l.name == "Fixture Light").ToArray();
                Assert.That(fixtures.Length, Is.EqualTo(4));
                foreach (var light in fixtures)
                {
                    Assert.That(light.type, Is.EqualTo(LightType.Point));
                    Assert.That((int)light.shadowResolution, Is.EqualTo(128));
                    Assert.That(light.GetUniversalAdditionalLightData().additionalLightsShadowResolutionTier, Is.EqualTo(-1));
                }
                Assert.That(fixtures.Count(l => l.shadows != LightShadows.None), Is.EqualTo(1));
                Assert.That(fixtures.All(l => l.color.r > l.color.g && l.color.g > l.color.b), Is.True);
                Assert.That(nodes.Select(t => t.GetComponent<Light>()).Where(l => l != null && l.type == LightType.Directional)
                    .All(l => l.shadows == LightShadows.None), Is.True);
                var fill = nodes.Single(t => t.name == "Cell Indirect Fill").GetComponent<Light>();
                Assert.That(fill.shadows, Is.EqualTo(LightShadows.None));
                var sprites = nodes.Select(t => t.GetComponent<SpriteRenderer>()).Where(r => r != null).ToArray();
                Assert.That(sprites.Length, Is.EqualTo(4));
                foreach (var sprite in sprites)
                {
                    Assert.That(sprite.lightProbeUsage, Is.EqualTo(LightProbeUsage.Off));
                    Assert.That(sprite.reflectionProbeUsage, Is.EqualTo(ReflectionProbeUsage.Off));
                    Assert.That(sprite.shadowCastingMode, Is.EqualTo(ShadowCastingMode.Off));
                    Assert.That(sprite.sharedMaterial.shader.name, Is.EqualTo("Divinium/Characters/World Sprite"));
                }
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        [Test]
        public void LitSpritesRetainTheirProbeSettings()
        {
            var root = new GameObject("Lit sprite");
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            try
            {
                var renderer = root.AddComponent<SpriteRenderer>(); renderer.sharedMaterial = material;
                renderer.lightProbeUsage = LightProbeUsage.BlendProbes;
                renderer.reflectionProbeUsage = ReflectionProbeUsage.Simple;
                CellsRenderingOptimizer.ConfigureUnlitSprite(renderer);
                Assert.That(renderer.lightProbeUsage, Is.EqualTo(LightProbeUsage.BlendProbes));
                Assert.That(renderer.reflectionProbeUsage, Is.EqualTo(ReflectionProbeUsage.Simple));
            }
            finally { Object.DestroyImmediate(root); Object.DestroyImmediate(material); }
        }

        [Test]
        public void ShadowToggleRestoresEachPipelineDistanceEvenAfterRepeatedDisable()
        {
            var template = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/PC_RPAsset.asset");
            var first = Object.Instantiate(template); var second = Object.Instantiate(template);
            float originalDistance = template.shadowDistance;
            try
            {
                var type = typeof(MainMenuController).Assembly.GetType("DiviniumShardana.UI.SettingsMenuController");
                var apply = type.GetMethod("ApplyUrpShadowVisibility", BindingFlags.Static | BindingFlags.NonPublic);
                first.shadowDistance = 35; second.shadowDistance = 18;
                apply.Invoke(null, new object[] { first, false }); apply.Invoke(null, new object[] { first, false });
                Assert.That(first.shadowDistance, Is.Zero);
                apply.Invoke(null, new object[] { second, false });
                apply.Invoke(null, new object[] { first, true });
                Assert.That(first.shadowDistance, Is.EqualTo(35)); Assert.That(second.shadowDistance, Is.Zero);
                apply.Invoke(null, new object[] { second, true });
                Assert.That(second.shadowDistance, Is.EqualTo(18)); Assert.That(template.shadowDistance, Is.EqualTo(originalDistance));
            }
            finally { Object.DestroyImmediate(first); Object.DestroyImmediate(second); }
        }

        [Test]
        public void IdleBillboardDoesNotDirtyTransformButStillTracksCameraAndPoses()
        {
            var root = new GameObject("Idle NPC");
            var cameraObject = new GameObject("Test camera");
            try
            {
                var visual = new GameObject("Visual"); visual.transform.SetParent(root.transform, false);
                var renderer = visual.AddComponent<SpriteRenderer>();
                var presenter = root.AddComponent<PlayerSpritePresenter>();
                var profile = AssetDatabase.LoadAssetAtPath<PlayerSpriteAnimationProfile>(KaeloSpriteBuilder.ProfilePath);
                presenter.ConfigureSceneActor(profile, root.transform, renderer, visual.transform, Vector3.back);
                var data = new SerializedObject(presenter);
                data.FindProperty("targetCamera").objectReferenceValue = cameraObject.transform; data.ApplyModifiedPropertiesWithoutUndo();
                var tick = typeof(PlayerSpritePresenter).GetMethod("LateUpdate", BindingFlags.Instance | BindingFlags.NonPublic);
                tick.Invoke(presenter, null); visual.transform.hasChanged = false;
                for (int i = 0; i < 20; i++) tick.Invoke(presenter, null);
                Assert.That(visual.transform.hasChanged, Is.False, "Idle actors must not rewrite a stationary billboard.");
                Assert.That(renderer.sprite, Is.SameAs(profile.Sample(PlayerSpriteDirection.Front, false, false, 0)));
                cameraObject.transform.rotation = Quaternion.Euler(35, 15, 0); tick.Invoke(presenter, null);
                Assert.That(Quaternion.Angle(visual.transform.rotation, Quaternion.Euler(0, 15, 0)), Is.LessThan(.01f));
                data.Update(); data.FindProperty("alignToCameraPitch").boolValue = true; data.ApplyModifiedPropertiesWithoutUndo();
                tick.Invoke(presenter, null);
                Assert.That(visual.transform.rotation, Is.EqualTo(cameraObject.transform.rotation));
                presenter.PlayPose(PlayerSpritePose.Inspect, 2, Vector3.back); tick.Invoke(presenter, null);
                Assert.That(renderer.sprite, Is.SameAs(profile.SamplePose(PlayerSpriteDirection.Front, PlayerSpritePose.Inspect)));
                visual.transform.localPosition = Vector3.up; renderer.flipX = true; presenter.ClearPose(); tick.Invoke(presenter, null);
                Assert.That(visual.transform.localPosition, Is.EqualTo(Vector3.zero)); Assert.That(renderer.flipX, Is.False);
            }
            finally { Object.DestroyImmediate(root); Object.DestroyImmediate(cameraObject); }
        }
    }
}
