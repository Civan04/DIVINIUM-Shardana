using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using DiviniumShardana.Gameplay;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class TerritoryVillageLifeTests
    {
        [Test]
        public void LifeDressingUsesTheFrozenPlanAssemblyAndNativeKit()
        {
            var data = TerritoryScaleStudyBuilder.ReadVillageLife();
            Assert.That(data.schema, Is.EqualTo("mari-ermi-village-life-r16"));
            Assert.That(data.studyOnly && !data.interactive, Is.True);
            using var sha = SHA256.Create();
            foreach (var input in new[] {
                ("Docs/Design/Territorio_1a1/Mari_Ermi_12.json", data.sourcePlanSha256),
                (TerritoryScaleStudyBuilder.AssemblyPath, data.sourceAssemblySha256),
                (TerritoryScaleStudyBuilder.LifeArt + "/VillageLifeKit.json", data.sourceKitSha256) })
                Assert.That(BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(input.Item1))).Replace("-", "").ToLowerInvariant(), Is.EqualTo(input.Item2));
            Assert.That(data.spaces.Length, Is.EqualTo(8));
            Assert.That(data.objects.Select(o => o.id).Distinct().Count(), Is.EqualTo(data.objects.Length));
            Assert.That(data.spaces.All(s => data.objects.Any(o => o.space == s.id)), Is.True);
        }

        [Test]
        public void DetailsUseTheApprovedPaletteAndDoNotIntroduceInteractions()
        {
            var scene = EditorSceneManager.OpenPreviewScene(TerritoryScaleStudyBuilder.ScenePath);
            try
            {
                var group = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>()).Single(t => t.name == TerritoryScaleStudyBuilder.VillageLifeName);
                var data = TerritoryScaleStudyBuilder.ReadVillageLife();
                var material = AssetDatabase.LoadAssetAtPath<Material>(TerritoryScaleStudyBuilder.LifeArt + "/MariErmiAbandoned.mat");
                Assert.That(group.childCount, Is.EqualTo(8));
                Assert.That(group.GetComponentsInChildren<MonoBehaviour>().OfType<IInteractable>(), Is.Empty);
                Assert.That(group.GetComponentsInChildren<AudioSource>(), Is.Empty);
                Assert.That(group.GetComponentsInChildren<Renderer>().All(r => r.sharedMaterials.All(m => m == material)), Is.True);
                var instances = group.Cast<Transform>().SelectMany(t => t.Cast<Transform>()).ToArray();
                Assert.That(instances.Length, Is.EqualTo(data.objects.Length));
                foreach (var item in data.objects)
                {
                    var actual = instances.Single(t => t.name.StartsWith(item.id + " -", StringComparison.Ordinal));
                    Assert.That(Vector3.Distance(actual.position, item.position), Is.LessThan(.0002));
                    Assert.That(actual.localScale, Is.EqualTo(Vector3.one));
                    Assert.That(PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(actual.gameObject), Is.EqualTo(TerritoryScaleStudyBuilder.LifePrefabs + "/" + item.model + ".prefab"));
                    Assert.That(actual.GetComponent<MeshCollider>() != null, Is.EqualTo(item.collision));
                }
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        [Test]
        public void TenReusableModelsHaveClosedTexturedNativeGeometry()
        {
            var kit = TerritoryScaleStudyBuilder.ReadLifeKit();
            Assert.That(kit.models.Length, Is.EqualTo(10));
            foreach (var model in kit.models)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(TerritoryScaleStudyBuilder.LifePrefabs + "/" + model.name + ".prefab");
                Assert.That(prefab, Is.Not.Null, model.name);
                var geometry = MariErmiPublicBuildingsStudy.Audit(prefab, model.name);
                Assert.That(geometry.closed, Is.True);
                Assert.That(geometry.size.x, Is.EqualTo(model.max[0] - model.min[0]).Within(.002));
                Assert.That(geometry.size.y, Is.EqualTo(model.max[1] - model.min[1]).Within(.002));
            }
        }

        [Test]
        public void PhysicalDetailsUsePositiveClosedSharedCollisionMeshes()
        {
            var scene = EditorSceneManager.OpenPreviewScene(TerritoryScaleStudyBuilder.ScenePath);
            try
            {
                var group = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>()).Single(t => t.name == TerritoryScaleStudyBuilder.VillageLifeName);
                var colliders = group.GetComponentsInChildren<MeshCollider>();
                Assert.That(colliders.All(c => !c.convex && !c.isTrigger && Vector3.Distance(c.transform.lossyScale, Vector3.one) < .0001), Is.True);
                Assert.That(colliders.Select(c => c.sharedMesh).Distinct().Count(), Is.EqualTo(9));
                foreach (var mesh in colliders.Select(c => c.sharedMesh).Distinct())
                {
                    var vertices = mesh.vertices; var indices = mesh.triangles; double volume = 0;
                    var edges = new Dictionary<(Vector3, Vector3), int>();
                    for (int i = 0; i < indices.Length; i += 3)
                    {
                        var a = vertices[indices[i]]; var b = vertices[indices[i + 1]]; var c = vertices[indices[i + 2]];
                        volume += Vector3.Dot(a, Vector3.Cross(b, c)) / 6d;
                        foreach (var edge in new[] { (a, b), (b, c), (c, a) }) edges[edge] = edges.TryGetValue(edge, out int count) ? count + 1 : 1;
                    }
                    Assert.That(volume, Is.GreaterThan(0), mesh.name);
                    Assert.That(edges.All(e => edges.TryGetValue((e.Key.Item2, e.Key.Item1), out int count) && count == e.Value), Is.True, mesh.name);
                }
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        [Test]
        public void OldSoilIsPaintedOnTheExistingSurfaceWithPersistentMetricBounds()
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(TerritoryScaleStudyBuilder.Art + "/Unity/DressedGround.mat");
            Assert.That(material.GetVector("_UseBounds"), Is.EqualTo(new Vector4(-80, -68, 80, 68)));
            var texture = material.GetTexture("_UseMask");
            Assert.That(texture.width, Is.EqualTo(640)); Assert.That(texture.height, Is.EqualTo(544));
            var importer = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(texture));
            Assert.That(importer.sRGBTexture, Is.False); Assert.That(importer.npotScale, Is.EqualTo(TextureImporterNPOTScale.None));
        }
    }
}
