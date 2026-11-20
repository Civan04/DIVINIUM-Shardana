using System.Linq;
using DiviniumShardana.Gameplay;
using DiviniumShardana.World;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class ChapterOneArenaLightingTests
    {
        [Test]
        public void NightHasOneExplicitMoonAndNoUncontrolledDaylight()
        {
            var scene = EditorSceneManager.OpenPreviewScene(ChapterOneArenaArtBuilder.ScenePath);
            try
            {
                var roots = scene.GetRootGameObjects();
                var lights = roots.SelectMany(g => g.GetComponentsInChildren<Light>(true)).ToArray();
                var active = lights.Where(l => l.enabled && l.gameObject.activeInHierarchy && l.type == LightType.Directional).ToArray();
                Assert.That(active.Length, Is.EqualTo(1));
                Assert.That(active[0].name, Is.EqualTo(ChapterOneArenaLightingBuilder.MoonName));
                Assert.That(active[0].shadows, Is.EqualTo(LightShadows.Soft));
                var environment = roots.SelectMany(g => g.GetComponentsInChildren<WorldEnvironmentController>()).Single();
                var data = new SerializedObject(environment);
                Assert.That(data.FindProperty("sunLight").objectReferenceValue, Is.EqualTo(active[0]));
                var profiles = data.FindProperty("timeOfDayProfiles");
                var night = Enumerable.Range(0, profiles.arraySize)
                    .Select(i => profiles.GetArrayElementAtIndex(i).objectReferenceValue as TimeOfDayProfile)
                    .Where(p => p != null && p.Phase == TimeOfDayPhase.Night).ToArray();
                Assert.That(night.Length, Is.EqualTo(1));
                Assert.That(AssetDatabase.GetAssetPath(night[0]), Is.EqualTo(ChapterOneArenaLightingBuilder.ProfilePath));
                Assert.That(night[0].SunColor.b, Is.GreaterThan(night[0].SunColor.r));
                Assert.That(night[0].SunIntensity, Is.InRange(.3f, .5f));
                Assert.That(night[0].AmbientSkyColor.b / night[0].AmbientSkyColor.r, Is.LessThan(1.5f), "Night ambient must not turn every surface blue.");
                Assert.That(Vector3.Dot(-active[0].transform.forward, Vector3.up), Is.GreaterThan(.8f));
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        [Test]
        public void WarmLightsHaveVisibleFixturesAndABoundedShadowBudget()
        {
            var scene = EditorSceneManager.OpenPreviewScene(ChapterOneArenaArtBuilder.ScenePath);
            try
            {
                var group = scene.GetRootGameObjects().Single(g => g.name == ChapterOneArenaArtBuilder.RootName).transform
                    .Find(ChapterOneArenaLightingBuilder.GroupName);
                Assert.That(group.childCount, Is.EqualTo(9));
                var lights = group.GetComponentsInChildren<Light>();
                Assert.That(lights.Count(l => l.type == LightType.Point && l.shadows == LightShadows.None), Is.EqualTo(7));
                Assert.That(lights.Count(l => l.type == LightType.Point && l.shadows == LightShadows.Soft), Is.EqualTo(2));
                Assert.That(lights.Sum(l => l.shadows == LightShadows.None ? 0 : 6), Is.EqualTo(12));
                foreach (Transform fixture in group)
                {
                    Assert.That(AssetDatabase.GetAssetPath(PrefabUtility.GetCorrespondingObjectFromSource(fixture.gameObject)),
                        Is.EqualTo(ChapterOneArenaLightingBuilder.LampPrefab));
                    foreach (var renderer in fixture.GetComponentsInChildren<MeshRenderer>())
                    {
                        if (renderer.GetComponent<WorldFlamePresentation>() != null)
                        {
                            Assert.That(renderer.sharedMaterial.shader.name, Is.EqualTo("DIVINIUM/Low Poly Flame"));
                            Assert.That(renderer.shadowCastingMode, Is.EqualTo(ShadowCastingMode.Off));
                            continue;
                        }
                        Assert.That(AssetDatabase.GetAssetPath(renderer.sharedMaterial), Is.EqualTo(ChapterOneArenaLightingBuilder.InsetMaterialPath));
                        Assert.That(renderer.sharedMaterial.IsKeywordEnabled("_EMISSION"), Is.True);
                        Assert.That(renderer.sharedMaterial.GetTexture("_BaseMap"), Is.Not.Null);
                        var mask = (Texture2D)renderer.sharedMaterial.GetTexture("_EmissionMap");
                        Assert.That(mask.GetPixel(2, 0), Is.EqualTo(Color.white));
                        Assert.That(mask.GetPixels().Count(c => c == Color.white), Is.EqualTo(1), "Only the light inset, not the bronze housing, should emit.");
                    }
                    Assert.That(fixture.GetComponentsInChildren<Collider>().Length, Is.Zero, "Wall fixtures must not add route blockers.");
                    var light = fixture.GetComponentInChildren<Light>();
                    Assert.That(light.transform.localPosition, Is.EqualTo(new Vector3(0, .49f, -.25f)), "Light must originate above the oil cup, beside the visible flame.");
                    Assert.That(Quaternion.Angle(light.transform.localRotation, Quaternion.identity), Is.LessThan(.01f));
                    Assert.That(light.range, Is.LessThanOrEqualTo(11));
                    Assert.That(light.color.r, Is.GreaterThan(light.color.b));
                    Assert.That(light.color.g, Is.LessThan(.75f));
                    if (light.shadows != LightShadows.None)
                        Assert.That(new SerializedObject(light).FindProperty("m_Shadows.m_Resolution").intValue, Is.EqualTo(128));
                }
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        [Test]
        public void CourtBounceIsLocalWarmAndDoesNotAddShadowMaps()
        {
            var scene = EditorSceneManager.OpenPreviewScene(ChapterOneArenaArtBuilder.ScenePath);
            try
            {
                var lights = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Light>()).Where(l => l.isActiveAndEnabled).ToArray();
                var bounce = lights.Single(l => l.name == ChapterOneArenaLightingBuilder.BounceName);
                Assert.That(bounce.type, Is.EqualTo(LightType.Point));
                Assert.That(bounce.shadows, Is.EqualTo(LightShadows.None));
                Assert.That(bounce.range, Is.LessThanOrEqualTo(5));
                Assert.That(bounce.intensity, Is.LessThanOrEqualTo(1.5f));
                Assert.That(bounce.color.r, Is.GreaterThan(bounce.color.b));
                Assert.That(lights.Count(l => l.type == LightType.Point), Is.EqualTo(10));
                Assert.That(lights.Any(l => l.type == LightType.Spot), Is.False);
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        [Test]
        public void ReimportPreservesAuthoredLightingAndDoesNotDuplicateFixtures()
        {
            var scene = EditorSceneManager.OpenPreviewScene(ChapterOneArenaArtBuilder.ScenePath);
            try
            {
                var group = scene.GetRootGameObjects().Single(g => g.name == ChapterOneArenaArtBuilder.RootName).transform
                    .Find(ChapterOneArenaLightingBuilder.GroupName);
                var lamp = group.GetComponentInChildren<Light>();
                lamp.intensity = 12.34f;
                int count = group.GetComponentsInChildren<Transform>().Length;
                Assert.That(ChapterOneArenaLightingBuilder.Install(scene), Is.False);
                Assert.That(lamp.intensity, Is.EqualTo(12.34f));
                Assert.That(group.GetComponentsInChildren<Transform>().Length, Is.EqualTo(count));
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        [Test]
        public void MoonCanReachTheCentralFloorThroughTheOculusButNotThroughTheRoof()
        {
            var scene = EditorSceneManager.OpenPreviewScene(ChapterOneArenaArtBuilder.ScenePath);
            try
            {
                var nodes = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>()).ToArray();
                var moon = nodes.Single(n => n.name == ChapterOneArenaLightingBuilder.MoonName);
                var roofs = nodes.Select(n => n.GetComponent<MeshFilter>()).Where(f => f != null &&
                    (f.sharedMesh.name == "ArenaRoofSector" || f.sharedMesh.name == "ArenaOculusSector" || f.sharedMesh.name == "ArenaRib")).ToArray();
                var colliders = roofs.Select(f => { var c = f.gameObject.AddComponent<MeshCollider>(); c.sharedMesh = f.sharedMesh; return c; }).ToArray();
                Physics.SyncTransforms();
                var centralRay = new Ray(ChapterOneArenaArtBuilder.Center + new Vector3(-3, .1f, 0), -moon.forward);
                var coveredRay = new Ray(ChapterOneArenaArtBuilder.Center + new Vector3(15, .1f, 0), -moon.forward);
                Assert.That(colliders.Any(c => c.Raycast(centralRay, out _, 30)), Is.False, "Moonlight must enter the open oculus.");
                Assert.That(colliders.Any(c => c.Raycast(coveredRay, out _, 30)), Is.True, "Closed roof panels must occlude moonlight.");
                Assert.That(roofs.All(f => f.GetComponent<MeshRenderer>().shadowCastingMode != ShadowCastingMode.Off), Is.True);
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        [Test]
        public void ActorsKeepWorldLitSpritesAndContactShadowsWithoutChangingTheirArt()
        {
            var scene = EditorSceneManager.OpenPreviewScene(ChapterOneArenaArtBuilder.ScenePath);
            try
            {
                foreach (var presenter in scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<PlayerSpritePresenter>()))
                {
                    Assert.That(presenter.Renderer.sharedMaterial.shader.name, Is.EqualTo("Divinium/Characters/World Sprite"), presenter.name);
                    Assert.That(presenter.Renderer.receiveShadows, Is.True, presenter.name);
                    Assert.That(presenter.GetComponentInChildren<CharacterGroundShadow>(), Is.Not.Null, presenter.name);
                }
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }
    }
}
