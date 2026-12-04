using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class TerritoryVillageTests
    {
        [Test]
        public void ApprovedInputsRemainSeparateFromGeneratedAssembly()
        {
            var d = TerritoryScaleStudyBuilder.ReadVillage();
            Assert.That(d.schema, Is.EqualTo("mari-ermi-assembly-r15")); Assert.That(d.studyOnly, Is.True);
            using var sha = SHA256.Create();
            foreach (var input in new[] {
                (TerritoryScaleStudyBuilder.DataPath, d.sourceScaleSha256),
                (TerritoryScaleStudyBuilder.DressingPath, d.sourceDressingSha256),
                ("Docs/Design/Territorio_1a1/Mari_Ermi_12.json", d.sourcePlanSha256),
                ("Assets/Art/Environment/Chapter01/MariErmi/AbandonedBuildings.json", d.sourceModelsSha256) })
                Assert.That(BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(input.Item1))).Replace("-", "").ToLowerInvariant(), Is.EqualTo(input.Item2));
            Assert.That(d.buildings.Count(b => b.kind == "house"), Is.EqualTo(12));
            Assert.That(d.buildings.Select(b => b.id).Distinct().Count(), Is.EqualTo(15));
        }

        [Test]
        public void SceneUsesOnlyTheApprovedFifteenBuildingPrefabs()
        {
            var scene = EditorSceneManager.OpenPreviewScene(TerritoryScaleStudyBuilder.ScenePath);
            try
            {
                var all = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).ToArray();
                var group = all.Single(t => t.name == TerritoryScaleStudyBuilder.VillageName);
                Physics.SyncTransforms();
                Assert.That(group.childCount, Is.EqualTo(15));
                Assert.That(all.Any(t => t.name.Contains("cinque abitazioni")), Is.False);
                foreach (var p in TerritoryScaleStudyBuilder.ReadVillage().buildings)
                {
                    var actual = group.Cast<Transform>().Single(t => t.name.StartsWith(p.id + " -", StringComparison.Ordinal));
                    Assert.That(actual.position, Is.EqualTo(p.position)); Assert.That(actual.localScale, Is.EqualTo(Vector3.one));
                    Assert.That(Quaternion.Angle(actual.rotation, Quaternion.Euler(0, p.bearing - 180, 0)), Is.LessThan(.02f));
                    Assert.That(PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(actual.gameObject), Does.EndWith("/Abandoned/" + p.model + ".prefab"));
                    Assert.That(actual.GetComponent<MeshCollider>().sharedMesh, Is.Not.Null);
                    Assert.That(actual.GetComponent<MeshCollider>().convex, Is.False);
                    if (p.kind != "market" && !p.model.EndsWith("Ruin", StringComparison.Ordinal))
                    {
                        var ray = new Ray(actual.TransformPoint(new Vector3(0, 1.1f, -8)), actual.forward);
                        Assert.That(actual.GetComponent<MeshCollider>().Raycast(ray, out _, 10), Is.True, "Closed entrance has no physical surface: " + p.id);
                    }
                    MariErmiPublicBuildingsStudy.Audit(actual.gameObject, p.id);
                }
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        [Test]
        public void EveryFoundationHasLevelContactWithTheSingleGroundSurface()
        {
            var data = TerritoryScaleStudyBuilder.Read(); var d = TerritoryScaleStudyBuilder.ReadDressing();
            foreach (var b in TerritoryScaleStudyBuilder.ReadVillage().buildings)
            {
                var rotation = Quaternion.Euler(0, b.bearing - 180, 0);
                for (int x = -2; x <= 2; x++) for (int z = -2; z <= 2; z++)
                {
                    var p = b.position + rotation * new Vector3(b.width * x / 4, 0, b.depth * z / 4);
                    Assert.That(TerritoryScaleStudyBuilder.GroundHeight(data, d, p.x, p.z), Is.EqualTo(b.position.y).Within(.001), b.id);
                }
            }
        }

        [Test]
        public void NestedGroundPatchMatchesTheCoarsePerimeterExactly()
        {
            var d = TerritoryScaleStudyBuilder.ReadDressing(); var p = d.patches[0];
            var coarse = new TerritoryScaleStudyBuilder.Dressing { patches = d.patches.Skip(1).ToArray() };
            var data = TerritoryScaleStudyBuilder.Read();
            for (int row = 0; row < p.rows; row++) for (int col = 0; col < p.width; col++)
            {
                if (row != 0 && col != 0 && row != p.rows - 1 && col != p.width - 1) continue;
                float x = p.x + col * p.step, z = p.z + row * p.step;
                Assert.That(p.heights[row * p.width + col], Is.EqualTo(TerritoryScaleStudyBuilder.GroundHeight(data, coarse, x, z)).Within(.0002));
            }
        }

        [Test]
        public void CollisionMeshesHavePositiveScaleAndRenderGeometryIsNotRegenerated()
        {
            var scene = EditorSceneManager.OpenPreviewScene(TerritoryScaleStudyBuilder.ScenePath);
            try
            {
                var root = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>()).Single(t => t.name == TerritoryScaleStudyBuilder.VillageName);
                foreach (var body in root.GetComponentsInChildren<MeshCollider>())
                {
                    Assert.That(Vector3.Distance(body.transform.lossyScale, Vector3.one), Is.LessThan(.0001f));
                    Assert.That(body.sharedMesh.triangles.Length, Is.GreaterThan(100));
                    Assert.That(body.sharedMesh.vertices.All(v => float.IsFinite(v.x) && float.IsFinite(v.y) && float.IsFinite(v.z)), Is.True);
                    var vertices = body.sharedMesh.vertices; var indices = body.sharedMesh.triangles; double volume = 0;
                    for (int i = 0; i < indices.Length; i += 3)
                        volume += Vector3.Dot(vertices[indices[i]], Vector3.Cross(vertices[indices[i + 1]], vertices[indices[i + 2]])) / 6d;
                    Assert.That(volume, Is.GreaterThan(0), "Mirrored collision winding: " + body.name);
                }
                var approved = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Environment/Chapter01/MariErmi/MariErmiAbandoned.mat");
                Assert.That(root.GetComponentsInChildren<Renderer>().All(r => r.sharedMaterials.All(m => m == approved)), Is.True);
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }
    }
}
