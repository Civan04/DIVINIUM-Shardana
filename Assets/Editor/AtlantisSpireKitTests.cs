using System.IO;
using System.Linq;
using DiviniumShardana.SaveSystem;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class AtlantisSpireKitTests
    {
        [TestCase("T1")] [TestCase("T2")] [TestCase("T3")] [TestCase("T4")] [TestCase("T5")]
        [TestCase("T6")] [TestCase("T7")] [TestCase("T8")] [TestCase("T9")]
        public void NativeVariantHasMetricBoundsAssignedPaletteAndCompleteNormals(string id)
        {
            var data = AtlantisSpireKitBuilder.Read().models.Single(m => m.id == id);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AtlantisSpireKitBuilder.Prefabs + data.name + ".prefab");
            Assert.That(prefab, Is.Not.Null); Assert.That(prefab.transform.localScale, Is.EqualTo(Vector3.one));
            var mesh = prefab.GetComponentInChildren<MeshFilter>().sharedMesh;
            Assert.That(mesh.bounds.min.y, Is.EqualTo(0).Within(.02f));
            Assert.That(mesh.bounds.max.y, Is.EqualTo(data.height).Within(.02f));
            Assert.That(mesh.triangles.Length / 3, Is.EqualTo(data.triangles));
            Assert.That(mesh.bounds.size.z, Is.GreaterThan(80), "Native model must have real depth.");
            Assert.That(mesh.uv.Length, Is.EqualTo(mesh.vertexCount)); Assert.That(mesh.normals.All(n => n.sqrMagnitude > .8f), Is.True);
            var material = prefab.GetComponentInChildren<MeshRenderer>().sharedMaterial;
            Assert.That(material, Is.SameAs(AssetDatabase.LoadAssetAtPath<Material>(AtlantisSpireKitBuilder.Art + "/Unity/AtlantisSpireKit.mat")));
            Assert.That(material.shader.name, Is.EqualTo("DIVINIUM/Atlantis City")); Assert.That(material.renderQueue, Is.LessThan(2501));
            Assert.That(material.GetTexture("_BaseMap"), Is.Not.Null);
            Assert.That(File.Exists(AtlantisSpireKitBuilder.Art + "/Sources/" + data.name + ".bbmodel"), Is.True);
        }

        [Test]
        public void CourtKeepsAllNineApprovedAnchorsWithoutRescaling()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AtlantisSpireKitBuilder.CourtPath);
            var layout = TerritoryScaleStudyBuilder.Read();
            Assert.That(prefab.transform.childCount, Is.EqualTo(9));
            foreach (var s in layout.spires)
            {
                var child = prefab.transform.Cast<Transform>().Single(t => t.name.StartsWith(s.id + " - "));
                Assert.That(child.localPosition, Is.EqualTo(s.position - layout.cityCentre));
                Assert.That(child.localScale, Is.EqualTo(Vector3.one)); Assert.That(child.localRotation, Is.EqualTo(Quaternion.identity));
            }
        }

        [Test]
        public void PaletteExactlyMatchesPreviousAtlasWithoutMips()
        {
            Assert.That(File.ReadAllBytes(AtlantisSpireKitBuilder.Art + "/Textures/AtlantisSpirePalette.png"),
                Is.EqualTo(File.ReadAllBytes(AtlantisCityBuilder.Art + "/Textures/AtlantisCityPalette.png")));
            Assert.That(((TextureImporter)AssetImporter.GetAtPath(AtlantisSpireKitBuilder.Art + "/Textures/AtlantisSpirePalette.png")).mipmapEnabled, Is.False);
        }

        [TestCase("T2", 25, -60, 120)] [TestCase("T8", -25, 60, -120)]
        public void StructuralArchHasAnActualOpeningAndSolidSupports(string id, float openingX, float shaftX, float footX)
        {
            var data = AtlantisSpireKitBuilder.Read().models.Single(m => m.id == id);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(AtlantisSpireKitBuilder.Prefabs + data.name + ".prefab"));
            try
            {
                var filter = instance.GetComponentInChildren<MeshFilter>();
                var collider = filter.gameObject.AddComponent<MeshCollider>(); collider.sharedMesh = filter.sharedMesh; Physics.SyncTransforms();
                bool Hit(float x, float y) => collider.Raycast(new Ray(new Vector3(x, y, -1000), Vector3.forward), out _, 2000);
                Assert.That(Hit(openingX, data.height * .32f), Is.False, "Arch aperture is filled.");
                Assert.That(Hit(shaftX, data.height * .7f), Is.True, "Primary shaft missing.");
                Assert.That(Hit(footX, data.height * .2f), Is.True, "Descending structural support missing.");
            }
            finally { Object.DestroyImmediate(instance); }
        }

        [Test]
        public void ReviewReplacesAllOldTowerPartsWithoutCampaignServicesOrBuildEntry()
        {
            var scene = EditorSceneManager.OpenPreviewScene(AtlantisSpireKitBuilder.ScenePath);
            try
            {
                var all = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Component>(true)).ToArray();
                Assert.That(all.OfType<GameSaveSession>(), Is.Empty);
                Assert.That(all.OfType<MeshFilter>().Count(f => f.sharedMesh?.name.StartsWith("AtlantisSpireT") == true), Is.EqualTo(9));
                var shell = all.OfType<MeshFilter>().Single(f => f.sharedMesh?.name == "AtlantisStudyShellWithoutOldTowers").sharedMesh;
                var old = AssetDatabase.LoadAssetAtPath<GameObject>(AtlantisCityBuilder.PrefabPath).GetComponentInChildren<MeshFilter>().sharedMesh;
                Assert.That(shell.triangles.Length / 3, Is.EqualTo(old.triangles.Length / 3 - 9 * 330));
                Assert.That(all.OfType<MeshFilter>().Any(f => f.sharedMesh?.name == "AtlantisCity"), Is.False);
                Assert.That(EditorBuildSettings.scenes.Any(s => s.path == AtlantisSpireKitBuilder.ScenePath), Is.False);
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }
    }
}
