using System.IO;
using System.Linq;
using DiviniumShardana.SaveSystem;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class AtlantisSpireStudyTests
    {
        [TestCase("AtlantisMainSpire", 240, 0)]
        [TestCase("AtlantisPreviousSpire", 330, 102)]
        public void NativeModelsHaveMetricHeightCompleteUvsAndOpaquePalette(string name, int triangles, float baseHeight)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AtlantisSpireStudyBuilder.Prefabs + name + ".prefab");
            Assert.That(prefab, Is.Not.Null); Assert.That(prefab.transform.localScale, Is.EqualTo(Vector3.one));
            var mesh = prefab.GetComponentInChildren<MeshFilter>().sharedMesh;
            Assert.That(mesh.bounds.min.y, Is.EqualTo(baseHeight).Within(.02f));
            Assert.That(mesh.bounds.max.y, Is.EqualTo(2400).Within(.02f));
            Assert.That(mesh.triangles.Length / 3, Is.EqualTo(triangles));
            Assert.That(mesh.uv.Length, Is.EqualTo(mesh.vertexCount));
            Assert.That(mesh.normals.All(n => n.sqrMagnitude > .8f), Is.True);
            var material = prefab.GetComponentInChildren<MeshRenderer>().sharedMaterial;
            Assert.That(material.shader.name, Is.EqualTo("DIVINIUM/Atlantis City"));
            Assert.That(material.GetTexture("_BaseMap"), Is.Not.Null);
            Assert.That(material.renderQueue, Is.LessThan(2501));
            Assert.That(File.Exists(AtlantisSpireStudyBuilder.Art + "/Sources/" + name + ".bbmodel"), Is.True);
            var importer = (TextureImporter)AssetImporter.GetAtPath(AtlantisSpireStudyBuilder.Art + "/Textures/" + name + "Palette.png");
            Assert.That(importer.mipmapEnabled, Is.False);
        }

        [Test]
        public void MainBladeHasExpandedShoulderAndSeparateRaisedBranch()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AtlantisSpireStudyBuilder.Prefabs + "AtlantisMainSpire.prefab");
            var geo = prefab.GetComponentInChildren<MeshFilter>();
            var vertices = geo.sharedMesh.vertices.Select(v => Vector3.Scale(v, geo.transform.localScale)).ToArray();
            var shoulder = vertices.Where(v => v.y > 1500 && v.y < 1520).ToArray();
            var waist = vertices.Where(v => v.y > 650 && v.y < 670).ToArray();
            float Width(Vector3[] vs) => vs.Max(v => v.x) - vs.Min(v => v.x);
            Assert.That(Width(shoulder), Is.GreaterThan(Width(waist)));
            Assert.That(vertices.Any(v => v.x > 250 && v.y > 1800 && v.y < 1900), Is.True);
            Assert.That(vertices.Any(v => v.z > 70), Is.True, "Native volume must not be a flat silhouette.");
        }

        [Test]
        public void StudyHasOneActiveCandidateNoCampaignServicesAndNoBuildEntry()
        {
            var scene = EditorSceneManager.OpenPreviewScene(AtlantisSpireStudyBuilder.ScenePath);
            try
            {
                var roots = scene.GetRootGameObjects();
                Assert.That(roots.SelectMany(r => r.GetComponentsInChildren<GameSaveSession>(true)), Is.Empty);
                Assert.That(roots.Single(r => r.name == "AtlantisMainSpire").activeSelf, Is.True);
                Assert.That(roots.Single(r => r.name == "AtlantisPreviousSpire").activeSelf, Is.False);
                Assert.That(roots.SelectMany(r => r.GetComponentsInChildren<MeshFilter>(true)).Count(), Is.EqualTo(2));
                Assert.That(EditorBuildSettings.scenes.Any(s => s.path == AtlantisSpireStudyBuilder.ScenePath), Is.False);
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }
    }
}
