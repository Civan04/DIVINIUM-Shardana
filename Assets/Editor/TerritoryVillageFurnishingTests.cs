using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class TerritoryVillageFurnishingTests
    {
        [Test]
        public void ApprovedLayoutHasEveryNonMissingSlotAndNoDuplicateIds()
        {
            var data = TerritoryScaleStudyBuilder.ReadFurnishing();
            Assert.That(data.approved && data.studyOnly, Is.True);
            Assert.That(data.objects.Length, Is.EqualTo(188));
            Assert.That(data.objects.Select(o => o.id).Distinct().Count(), Is.EqualTo(188));
            foreach (var count in new[] { ("P0", 61), ("P1", 33), ("P2", 20), ("L0", 6), ("L1", 2), ("L2", 2), ("shrub", 64) })
                Assert.That(data.objects.Count(o => o.variant == count.Item1), Is.EqualTo(count.Item2), count.Item1);
            Assert.That(data.objects.All(o => o.collision == (o.variant != "shrub")), Is.True);
        }

        [Test]
        public void AllDamageMeshesAreClosedAndUseApprovedMaterials()
        {
            foreach (string model in TerritoryScaleStudyBuilder.DamageNames)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(TerritoryScaleStudyBuilder.FurnishingPrefabs + "/" + model + ".prefab");
                Assert.That(prefab, Is.Not.Null, model);
                Assert.That(prefab.transform.localScale, Is.EqualTo(Vector3.one));
                Assert.That(MariErmiPublicBuildingsStudy.Audit(prefab, model).closed, Is.True);
                Assert.That(prefab.GetComponentsInChildren<Light>(true), Is.Empty);
                var materials = prefab.GetComponentsInChildren<Renderer>().SelectMany(r => r.sharedMaterials).ToArray();
                Assert.That(materials.All(m => m == MariErmiVillagePropsStudy.Structure || m == MariErmiVillagePropsStudy.Glass), Is.True);
                Assert.That(materials.All(m => !m.IsKeywordEnabled("_EMISSION")), Is.True);
                Assert.That(materials.Contains(MariErmiVillagePropsStudy.Glass), Is.EqualTo(model.EndsWith("PostFallen", StringComparison.Ordinal)));
            }
        }

        [Test]
        public void DamagePiecesHaveLowRemnantsAndRestNearGround()
        {
            foreach (string model in new[] { "MariErmiPalisadeFallen", "MariErmiOilLanternPostFallen" })
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(TerritoryScaleStudyBuilder.FurnishingPrefabs + "/" + model + ".prefab");
                var bounds = MariErmiPublicBuildingsStudy.BoundsOf(prefab);
                Assert.That(bounds.max.y, Is.LessThan(.65f));
                Assert.That(bounds.min.y, Is.InRange(-.13f, .03f));
            }
        }

        [Test]
        public void SceneUsesExactApprovedCoordinatesAndPositiveStaticCollisions()
        {
            var scene = EditorSceneManager.OpenPreviewScene(TerritoryScaleStudyBuilder.ScenePath);
            try
            {
                var root = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true))
                    .Single(t => t.name == TerritoryScaleStudyBuilder.FurnishingName);
                var children = root.Cast<Transform>().SelectMany(g => g.Cast<Transform>()).ToArray();
                Assert.That(children.Length, Is.EqualTo(188));
                var terrain = TerritoryScaleStudyBuilder.Read(); var dressing = TerritoryScaleStudyBuilder.ReadDressing();
                foreach (var item in TerritoryScaleStudyBuilder.ReadFurnishing().objects)
                {
                    var instance = children.Single(t => t.name.StartsWith(item.id + " -", StringComparison.Ordinal));
                    var expected = new Vector3(item.x, TerritoryScaleStudyBuilder.GroundHeight(terrain, dressing, item.x, item.z), item.z);
                    Assert.That(Vector3.Distance(instance.position, expected), Is.LessThan(.001f), item.id);
                    Assert.That(Quaternion.Angle(instance.rotation, Quaternion.Euler(0, item.yaw, 0)), Is.LessThan(.01f), item.id);
                    Assert.That(instance.localScale, Is.EqualTo(Vector3.one));
                    var collision = instance.GetComponent<MeshCollider>();
                    Assert.That(collision != null, Is.EqualTo(item.collision));
                    if (collision != null) Assert.That(collision.sharedMesh, Is.Not.Null);
                }
                Assert.That(root.GetComponentsInChildren<Light>(true), Is.Empty);
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }
    }
}
