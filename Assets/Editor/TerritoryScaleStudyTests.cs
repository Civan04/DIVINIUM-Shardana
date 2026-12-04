using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class TerritoryScaleStudyTests
    {
        [Test]
        public void ScaleStudyIsMetricAndPreservesSeparateKindsForBothDRecords()
        {
            var d = TerritoryScaleStudyBuilder.Read();
            Assert.That(d.schema, Is.EqualTo("sinis-unity-scale-study-r10"));
            Assert.That(d.projection, Is.EqualTo("EPSG:32632"));
            Assert.That(d.studyOnly && d.horizontalMetresPerUnit == 1, Is.True);
            Assert.That(d.city.Count(s => s.kind == "city_platform"), Is.EqualTo(4));
            Assert.That(d.city.Count(s => s.kind == "proposed_bridge"), Is.EqualTo(4));
            Assert.That(d.city.Count(s => s.id == "D"), Is.EqualTo(2));
            Assert.That(d.city.Single(s => s.id == "B").kind, Is.EqualTo("internal_zone_boundary"));
            Assert.That(d.houses.Length, Is.EqualTo(5));
            Assert.That(d.woods.Sum(w => w.trees.Length), Is.GreaterThan(500));
            Assert.That(d.woods.SelectMany(w => w.trees).All(t => t.height >= 8 && t.height <= 14), Is.True);
            Assert.That(d.shore.outlets.Length, Is.EqualTo(3));
            Assert.That(d.shore.outletPlacement, Is.EqualTo("atlantis_outer_ring_not_shore"));
            Assert.That(d.shore.outlets.All(o => Vector3.Distance(o.position, d.shore.origin) > 1000), Is.True);
            Assert.That(d.shore.horizontalFov, Is.EqualTo(108));
        }

        [Test]
        public void SceneHasNoCampaignSessionAndAllAssignedMaterialsCompile()
        {
            var scene = EditorSceneManager.OpenPreviewScene(TerritoryScaleStudyBuilder.ScenePath);
            try { TerritoryScaleStudyBuilder.Audit(scene); }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        [Test]
        public void GeneratedSolidCityVolumesHaveNoOpenOrInvertedFaces()
        {
            string folder = TerritoryScaleStudyBuilder.Art + "/Unity";
            var meshes = AssetDatabase.FindAssets("t:Mesh", new[] { folder })
                .Select(g => AssetDatabase.LoadAssetAtPath<Mesh>(AssetDatabase.GUIDToAssetPath(g)))
                .Where(m => new[] { "Platform", "Bridge", "Spire", "Roof", "Recinto", "Cornice", "B -", "Copertura arena" }
                    .Any(prefix => m.name.StartsWith(prefix, StringComparison.Ordinal)));
            int count = 0;
            foreach (var mesh in meshes)
            {
                count++; var vertices = mesh.vertices; var indices = mesh.triangles;
                var edges = new Dictionary<(Vector3, Vector3), int>(); double volume = 0;
                for (int i = 0; i < indices.Length; i += 3)
                {
                    var a = vertices[indices[i]]; var b = vertices[indices[i + 1]]; var c = vertices[indices[i + 2]];
                    Assert.That(Vector3.Cross(b - a, c - a).sqrMagnitude, Is.GreaterThan(1e-10), mesh.name);
                    volume += Vector3.Dot(a, Vector3.Cross(b, c)) / 6d;
                    foreach (var edge in new[] { (a, b), (b, c), (c, a) })
                        edges[edge] = edges.TryGetValue(edge, out int n) ? n + 1 : 1;
                }
                Assert.That(volume, Is.GreaterThan(0), mesh.name + " has reversed winding.");
                foreach (var edge in edges)
                    Assert.That(edges.TryGetValue((edge.Key.Item2, edge.Key.Item1), out int reverse) && reverse == edge.Value,
                        Is.True, mesh.name + " has an open or reversed edge " + edge.Key);
            }
            Assert.That(count, Is.EqualTo(31));
        }
    }
}
