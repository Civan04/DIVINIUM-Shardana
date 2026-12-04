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
    public sealed class AtlantisUrbanTests
    {
        [TestCase("AtlantisTerracedPalazzo")] [TestCase("AtlantisCurvedHabitat")] [TestCase("AtlantisCourtyardPavilion")]
        public void NativePrototypeHasMetricBoundsCompleteUvsAndOpaqueSharedMaterial(string name)
        {
            var data = AtlantisUrbanBuilder.Read().prototypes.Single(m => m.name == name);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AtlantisUrbanBuilder.Prefabs + name + ".prefab");
            var mesh = prefab.GetComponentInChildren<MeshFilter>().sharedMesh;
            Assert.That(prefab.transform.localScale, Is.EqualTo(Vector3.one));
            Assert.That(mesh.bounds.min.y, Is.EqualTo(0).Within(.01f)); Assert.That(mesh.bounds.max.y, Is.EqualTo(data.bounds.max[1]).Within(.01f));
            Assert.That(mesh.triangles.Length / 3, Is.EqualTo(data.triangles));
            Assert.That(mesh.uv.Length, Is.EqualTo(mesh.vertexCount)); Assert.That(mesh.normals.All(n => n.sqrMagnitude > .8f), Is.True);
            var material = prefab.GetComponentInChildren<MeshRenderer>().sharedMaterial;
            Assert.That(material, Is.SameAs(AssetDatabase.LoadAssetAtPath<Material>(AtlantisUrbanBuilder.Art + "/Unity/AtlantisUrbanStudy.mat")));
            Assert.That(material.shader.name, Is.EqualTo("DIVINIUM/Atlantis City")); Assert.That(material.renderQueue, Is.LessThan(2501));
            Assert.That(File.Exists(AtlantisUrbanBuilder.Art + "/Sources/" + name + ".bbmodel"), Is.True);
        }

        [Test]
        public void NewCityKeepsMassingBoundsAndTheApprovedPalette()
        {
            var data = AtlantisUrbanBuilder.Read();
            var mesh = AssetDatabase.LoadAssetAtPath<GameObject>(AtlantisUrbanBuilder.Prefabs + data.city.name + ".prefab").GetComponentInChildren<MeshFilter>().sharedMesh;
            var old = AssetDatabase.LoadAssetAtPath<GameObject>(AtlantisMassingBuilder.PrefabPath).GetComponentInChildren<MeshFilter>().sharedMesh;
            Assert.That(Vector3.Distance(mesh.bounds.min, old.bounds.min), Is.LessThan(.02f));
            Assert.That(Vector3.Distance(mesh.bounds.max, old.bounds.max), Is.LessThan(.02f)); Assert.That(mesh.triangles.Length / 3, Is.EqualTo(data.city.triangles));
            Assert.That(File.ReadAllBytes(AtlantisUrbanBuilder.Art + "/Textures/AtlantisUrbanPalette.png"),
                Is.EqualTo(File.ReadAllBytes(AtlantisMassingBuilder.Art + "/Textures/AtlantisMassingPalette.png")));
            Assert.That(((TextureImporter)AssetImporter.GetAtPath(AtlantisUrbanBuilder.Art + "/Textures/AtlantisUrbanPalette.png")).mipmapEnabled, Is.False);
        }

        [Test]
        public void CourtyardEntranceHasAnActualOpeningAndSolidPiers()
        {
            var root = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(AtlantisUrbanBuilder.Prefabs + "AtlantisCourtyardPavilion.prefab"));
            try
            {
                var filter = root.GetComponentInChildren<MeshFilter>(); var collider = filter.gameObject.AddComponent<MeshCollider>();
                collider.sharedMesh = filter.sharedMesh; Physics.SyncTransforms();
                Assert.That(collider.Raycast(new Ray(new Vector3(0, 20, -130), Vector3.forward), out _, 70), Is.False);
                Assert.That(collider.Raycast(new Ray(new Vector3(29, 20, -130), Vector3.forward), out _, 70), Is.True);
                Assert.That(collider.Raycast(new Ray(new Vector3(0, 200, -15), Vector3.down), out var floor, 250), Is.True);
                Assert.That(floor.point.y, Is.EqualTo(5.4f).Within(.05f));
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void AllOldHousingLotsBelongToExactlyOneNewBlockAndFiveInnerPavilionsUseCourtLevel()
        {
            var data = AtlantisUrbanBuilder.Read(); var lots = data.outer.SelectMany(p => p.sourceHomes).ToArray();
            Assert.That(data.originalHousingLots, Is.EqualTo(113)); Assert.That(data.outer.Length, Is.EqualTo(69));
            Assert.That(lots.Length, Is.EqualTo(113)); Assert.That(lots.Distinct().Count(), Is.EqualTo(113));
            Assert.That(data.outer.All(p => p.y == 24), Is.True); Assert.That(data.inner.Length, Is.EqualTo(5));
            Assert.That(data.inner.All(p => p.y == 126 && p.height <= 135), Is.True);
        }

        [Test]
        public void ReviewDefaultsToOneCandidateWithoutCampaignServicesOrBuildEntry()
        {
            var scene = EditorSceneManager.OpenPreviewScene(AtlantisUrbanBuilder.ScenePath);
            try
            {
                var roots = scene.GetRootGameObjects();
                Assert.That(roots.Single(r => r.name == "R27 candidate").activeSelf, Is.True);
                Assert.That(roots.Single(r => r.name == "R26 reference").activeSelf, Is.False);
                Assert.That(roots.Single(r => r.name == "Prototype stage").activeSelf, Is.False);
                Assert.That(roots.SelectMany(r => r.GetComponentsInChildren<GameSaveSession>(true)), Is.Empty);
                Assert.That(roots.SelectMany(r => r.GetComponentsInChildren<MeshFilter>()).Count(f => f.sharedMesh?.name == "AtlantisUrbanStudy"), Is.EqualTo(1));
                Assert.That(EditorBuildSettings.scenes.Any(s => s.path == AtlantisUrbanBuilder.ScenePath), Is.False);
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }
    }
}
