using System;
using System.Linq;
using System.IO;
using System.Security.Cryptography;
using DiviniumShardana.Gameplay;
using DiviniumShardana.World;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class TerritoryDressingTests
    {
        [Test]
        public void DressingIsSeparateFromTheFrozenGeographicBase()
        {
            var d = TerritoryScaleStudyBuilder.ReadDressing();
            Assert.That(d.schema, Is.EqualTo("sinis-territory-dressing-r11")); Assert.That(d.studyOnly, Is.True);
            using var sha = SHA256.Create();
            Assert.That(BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(TerritoryScaleStudyBuilder.DataPath))).Replace("-", "").ToLowerInvariant(), Is.EqualTo(d.sourceScaleSha256));
            Assert.That(d.patches.Length, Is.EqualTo(4)); Assert.That(d.grass.Length, Is.GreaterThan(1000));
            Assert.That(d.rocks.Length, Is.GreaterThan(80)); Assert.That(d.camps.Length, Is.EqualTo(2));
            Assert.That(d.pathSegments.Length, Is.GreaterThan(100)); Assert.That(d.boundary.Length, Is.GreaterThan(20));
            var material = AssetDatabase.LoadAssetAtPath<Material>(TerritoryScaleStudyBuilder.Art + "/Unity/DressedGround.mat");
            Assert.That(material.GetTexture("_PathMask"), Is.Not.Null, "Curved village streets must not be truncated to the old 32-segment limit.");
            Assert.That(material.GetVector("_DetailBounds"), Is.EqualTo(new Vector4(-256, -384, 896, 384)), "Path coordinates must survive scene reload.");
        }

        [Test]
        public void LocalTerrainReplacesRatherThanOverlaysTheOriginalSurface()
        {
            var scene = EditorSceneManager.OpenPreviewScene(TerritoryScaleStudyBuilder.ScenePath);
            try
            {
                var d = TerritoryScaleStudyBuilder.ReadDressing();
                var all = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).ToArray();
                foreach (var patch in d.patches)
                {
                    var actual = all.Single(t => t.name.StartsWith(patch.id + " -", StringComparison.Ordinal));
                    var mesh = actual.GetComponent<MeshFilter>().sharedMesh;
                    Assert.That(mesh.vertexCount, Is.EqualTo(patch.width * patch.rows)); Assert.That(actual.GetComponent<MeshCollider>().sharedMesh, Is.SameAs(mesh));
                    Assert.That(mesh.colors.Length, Is.EqualTo(mesh.vertexCount));
                    var vertices = mesh.vertices; var indices = mesh.triangles;
                    for (int i = 0; i < indices.Length; i += 3)
                    {
                        var centre = actual.TransformPoint((vertices[indices[i]] + vertices[indices[i + 1]] + vertices[indices[i + 2]]) / 3);
                        Assert.That(d.patches.Any(p => p.step < patch.step && centre.x > p.x && centre.x < p.x + (p.width - 1) * p.step && centre.z > p.z && centre.z < p.z + (p.rows - 1) * p.step), Is.False, "Overlapping local terrain faces.");
                    }
                }
                foreach (var tile in all.Where(t => t.name.StartsWith("T_", StringComparison.Ordinal) && t.GetComponent<MeshFilter>() != null))
                {
                    var mesh = tile.GetComponent<MeshFilter>().sharedMesh; var v = mesh.vertices; var indices = mesh.triangles;
                    for (int i = 0; i < indices.Length; i += 3)
                    {
                        var centre = tile.TransformPoint((v[indices[i]] + v[indices[i + 1]] + v[indices[i + 2]]) / 3);
                        Assert.That(d.patches.Any(p => centre.x > p.x && centre.x < p.x + (p.width - 1) * p.step && centre.z > p.z && centre.z < p.z + (p.rows - 1) * p.step), Is.False, "Overlapping terrain faces.");
                    }
                }
                Assert.That(all.Any(t => t.name.StartsWith("Path", StringComparison.Ordinal) && t.GetComponent<MeshFilter>() != null), Is.False, "Obsolete floating path surface.");
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        [Test]
        public void DecorationsAreGroundedNonInteractiveAndGrassUsesSharedMeshes()
        {
            var scene = EditorSceneManager.OpenPreviewScene(TerritoryScaleStudyBuilder.ScenePath);
            try
            {
                var data = TerritoryScaleStudyBuilder.Read(); var d = TerritoryScaleStudyBuilder.ReadDressing();
                var all = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).ToArray();
                var root = all.Single(t => t.name == "Allestimento C1 - erbe, pietre e tracce di abbandono");
                Assert.That(root.GetComponentsInChildren<MonoBehaviour>(true).OfType<IInteractable>(), Is.Empty);
                Assert.That(root.GetComponentsInChildren<Collider>(true), Is.Empty);
                Assert.That(root.GetComponentsInChildren<AudioSource>(true), Is.Empty);
                var batches = root.GetComponentsInChildren<TerritoryGrassRenderer>(true);
                Assert.That(batches.Sum(b => b.Count), Is.EqualTo(d.grass.Length)); Assert.That(batches.All(b => b.Count <= 1023), Is.True);
                foreach (var camp in all.Where(t => t.name.StartsWith("Focolare spento -", StringComparison.Ordinal)))
                    Assert.That(camp.position.y, Is.EqualTo(TerritoryScaleStudyBuilder.GroundHeight(data, d, camp.position.x, camp.position.z) + .015f).Within(.025f));
                foreach (var rock in all.Where(t => t.name == "Pietra calcarea non interattiva"))
                {
                    var renderers = rock.GetComponentsInChildren<Renderer>(); var bounds = renderers[0].bounds;
                    foreach (var r in renderers) bounds.Encapsulate(r.bounds);
                    Assert.That(bounds.min.y, Is.EqualTo(TerritoryScaleStudyBuilder.GroundHeight(data, d, rock.position.x, rock.position.z) - .035f).Within(.05f));
                }
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        [Test]
        public void BoundaryAndTreesHaveCollisionsButTheCameraVolumesAreTriggers()
        {
            var scene = EditorSceneManager.OpenPreviewScene(TerritoryScaleStudyBuilder.ScenePath);
            try
            {
                var d = TerritoryScaleStudyBuilder.ReadDressing(); var all = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).ToArray();
                var edges = all.Where(t => t.name.StartsWith("Confine nascosto ", StringComparison.Ordinal)).ToArray();
                Assert.That(edges.Length, Is.EqualTo(d.boundary.Length));
                Assert.That(edges.All(t => t.gameObject.layer == 2 && !t.GetComponent<BoxCollider>().isTrigger && t.GetComponent<Renderer>() == null), Is.True);
                Assert.That(all.Count(t => t.name == "Tronco - collisione e ingombro camera"), Is.GreaterThan(500));
                foreach (var crown in all.Where(t => t.GetComponent<CameraOcclusionVolume>() != null)) Assert.That(crown.GetComponent<BoxCollider>().isTrigger, Is.True);
                Assert.That(all.Count(t => t.name.StartsWith("Chiusura C1 ", StringComparison.Ordinal)), Is.EqualTo(2));
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }
    }
}
