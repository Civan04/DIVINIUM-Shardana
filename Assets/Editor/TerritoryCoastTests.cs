using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using DiviniumShardana.World;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class TerritoryCoastTests
    {
        [Serializable] private sealed class Source { public string path, sha256; }
        [Serializable] private sealed class Inputs { public Source[] sources; }
        [Test]
        public void CoastKeepsAllFiveApprovedInputsUnchanged()
        {
            var coast = TerritoryScaleStudyBuilder.ReadCoast();
            Assert.That(coast.studyOnly && !coast.swimmingEnabled, Is.True);
            Assert.That(coast.patch.step, Is.EqualTo(2));
            using var sha = SHA256.Create();
            foreach (var source in JsonUtility.FromJson<Inputs>(File.ReadAllText(TerritoryScaleStudyBuilder.CoastPath)).sources)
                Assert.That(BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(source.path))).Replace("-", "").ToLowerInvariant(), Is.EqualTo(source.sha256));
        }
        [Test]
        public void TheOffshoreSpurIsSubmergedAndShortBoundarySegmentsFollowTerrain()
        {
            var coast = TerritoryScaleStudyBuilder.ReadCoast(); var d = TerritoryScaleStudyBuilder.ReadDressing(); var terrain = TerritoryScaleStudyBuilder.Read();
            foreach (var point in new[] { new Vector2(-347, -.5f), new Vector2(-326, -1.15f), new Vector2(-305, -2.31f) })
                Assert.That(TerritoryScaleStudyBuilder.GroundHeight(terrain, d, point.x, point.y), Is.LessThan(-.2f));
            for (int i = 0; i < coast.boundary.Length; i++)
                Assert.That(Vector3.Distance(coast.boundary[i].Position, coast.boundary[(i + 1) % coast.boundary.Length].Position), Is.LessThan(3.01f));
        }
        [Test]
        public void CoastalForestAndGrassUseExistingSharedAssets()
        {
            var scene = EditorSceneManager.OpenPreviewScene(TerritoryScaleStudyBuilder.ScenePath);
            try
            {
                var all = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).ToArray();
                var forest = all.Single(t => t.name == TerritoryScaleStudyBuilder.CoastForestName);
                Assert.That(forest.GetComponentsInChildren<TerritoryForestRenderer>().Sum(f => f.TreeCount), Is.EqualTo(TerritoryScaleStudyBuilder.ReadCoast().woods.Sum(w => w.trees.Length)));
                var grass = all.Single(t => t.name == TerritoryScaleStudyBuilder.CoastGrassName);
                Assert.That(grass.GetComponentsInChildren<TerritoryGrassRenderer>().Sum(g => g.Count), Is.EqualTo(TerritoryScaleStudyBuilder.ReadCoast().grass.Length));
                Assert.That(forest.GetComponentsInChildren<Light>(true), Is.Empty);
                Assert.That(grass.GetComponentsInChildren<Collider>(true), Is.Empty);
                Assert.That(all.Count(t => t.name == TerritoryScaleStudyBuilder.FurnishingName), Is.EqualTo(1));
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }
    }
}
