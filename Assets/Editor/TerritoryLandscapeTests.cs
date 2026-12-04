using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using DiviniumShardana.World;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class TerritoryLandscapeTests
    {
        [Test]
        public void LandscapeKeepsAllFiveApprovedInputsFrozen()
        {
            var data = TerritoryScaleStudyBuilder.ReadLandscape();
            Assert.That(data.schema, Is.EqualTo("mari-ermi-landscape-r17")); Assert.That(data.studyOnly, Is.True);
            using var sha = SHA256.Create();
            foreach (var source in data.sources)
                Assert.That(BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(source.path))).Replace("-", "").ToLowerInvariant(), Is.EqualTo(source.sha256));
            Assert.That(data.grass.Length, Is.EqualTo(32000)); Assert.That(data.woods.Sum(w => w.trees.Length), Is.EqualTo(6400));
            Assert.That(data.woods.SelectMany(w => w.trees).All(t => t.height >= 8.5f && t.height <= 16), Is.True);
        }

        [Test]
        public void AdditionalForestUsesSharedInstancedGeometryAndPhysicalTrunks()
        {
            var scene = EditorSceneManager.OpenPreviewScene(TerritoryScaleStudyBuilder.ScenePath);
            try
            {
                var all = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>()).ToArray();
                var group = all.Single(t => t.name.StartsWith("Boschi infittiti -", StringComparison.Ordinal));
                var forest = group.GetComponentsInChildren<TerritoryForestRenderer>();
                Assert.That(forest.Sum(f => f.TreeCount), Is.EqualTo(6400));
                Assert.That(forest.All(f => f.PartCount >= 2 && f.TreeCount <= 1023), Is.True);
                Assert.That(group.GetComponentsInChildren<MeshRenderer>(), Is.Empty, "Do not duplicate thousands of renderer GameObjects.");
                var boundary = TerritoryScaleStudyBuilder.ReadDressing().boundary;
                int physical = TerritoryScaleStudyBuilder.ReadLandscape().woods.SelectMany(w => w.trees).Count(t => TerritoryScaleStudyBuilder.InsideBoundary(boundary, t.position));
                Assert.That(group.GetComponentsInChildren<CapsuleCollider>().Length, Is.EqualTo(physical));
                foreach (var renderer in forest)
                {
                    var serialized = new SerializedObject(renderer); var parts = serialized.FindProperty("parts");
                    for (int i = 0; i < parts.arraySize; i++)
                    {
                        Assert.That(parts.GetArrayElementAtIndex(i).FindPropertyRelative("mesh").objectReferenceValue, Is.Not.Null);
                        var material = (Material)parts.GetArrayElementAtIndex(i).FindPropertyRelative("material").objectReferenceValue;
                        Assert.That(material != null && material.enableInstancing, Is.True);
                    }
                }
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        [Test]
        public void BeachesChangeVertexColourNotTerrainHeightsOrTopology()
        {
            var data = TerritoryScaleStudyBuilder.ReadDressing(); var landscape = TerritoryScaleStudyBuilder.ReadLandscape();
            var scene = EditorSceneManager.OpenPreviewScene(TerritoryScaleStudyBuilder.ScenePath);
            try
            {
                var all = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>()).ToArray();
                foreach (var patch in data.patches)
                {
                    var actual = all.Single(t => t.name.StartsWith(patch.id + " -", StringComparison.Ordinal));
                    var mesh = actual.GetComponent<MeshFilter>().sharedMesh;
                    Assert.That(mesh.vertices.Select(v => v.y).ToArray(), Is.EqualTo(patch.heights));
                    Assert.That(patch.sand, Is.EqualTo(patch.id == "CoastGround" ? TerritoryScaleStudyBuilder.ReadCoast().patch.sand : landscape.sand.Single(s => s.id == patch.id).values));
                    Assert.That(mesh.colors32.Select(c => c.r).ToArray(), Is.EqualTo(patch.sand.Select(s => (byte)(s * 255)).ToArray()));
                }
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        [Test]
        public void HazeIsViewScopedAndTheCityHasLimitedAttenuation()
        {
            bool fog = RenderSettings.fog; var mode = RenderSettings.fogMode; var color = RenderSettings.fogColor;
            float start = RenderSettings.fogStartDistance, end = RenderSettings.fogEndDistance;
            var holder = new GameObject("Atmosphere test");
            try
            {
                var atmosphere = holder.AddComponent<TerritoryLandscapeAtmosphere>();
                atmosphere.ApplyView(0); Assert.That(RenderSettings.fog, Is.False);
                atmosphere.ApplyView(1); Assert.That(RenderSettings.fogEndDistance, Is.EqualTo(14000));
                atmosphere.ApplyView(2); Assert.That(RenderSettings.fogEndDistance, Is.EqualTo(1200));
                Assert.That(RenderSettings.fog && RenderSettings.fogStartDistance == 180 && RenderSettings.fogMode == FogMode.Linear, Is.True);
                foreach (string name in new[] { "Pietra Atlantide - volume", "Bronzo Atlantide - volume" })
                {
                    var material = AssetDatabase.LoadAssetAtPath<Material>(TerritoryScaleStudyBuilder.Art + "/Unity/" + name + ".mat");
                    Assert.That(material.shader.name, Is.EqualTo("DIVINIUM/Territory Landmark"));
                    Assert.That(material.GetFloat("_FogLimit"), Is.InRange(.1f,.6f));
                    Assert.That(material.FindPass("DepthNormals"), Is.GreaterThanOrEqualTo(0));
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(holder); RenderSettings.fog = fog; RenderSettings.fogMode = mode; RenderSettings.fogColor = color;
                RenderSettings.fogStartDistance = start; RenderSettings.fogEndDistance = end;
            }
        }

        [Test]
        public void ShrubAlternativesRemainInTheirOwnStudyOnly()
        {
            var scene = EditorSceneManager.OpenPreviewScene(TerritoryScaleStudyBuilder.ScenePath);
            try
            {
                var all = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>()).ToArray();
                Assert.That(all.Any(t => TerritoryScaleStudyBuilder.ShrubNames.Contains(t.name)), Is.False);
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
            var proposal = EditorSceneManager.OpenPreviewScene(TerritoryScaleStudyBuilder.ShrubScenePath);
            try
            {
                var roots = proposal.GetRootGameObjects();
                foreach (var name in TerritoryScaleStudyBuilder.ShrubNames)
                {
                    var model = roots.Single(g => g.name == name);
                    Assert.That(MariErmiPublicBuildingsStudy.Audit(model,name).closed, Is.True);
                    Assert.That(model.GetComponentsInChildren<MeshRenderer>().Length, Is.GreaterThan(0));
                }
            }
            finally { EditorSceneManager.ClosePreviewScene(proposal); }
        }
    }
}
