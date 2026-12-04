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
    public sealed class AtlantisMassingTests
    {
        [Test]
        public void NativeCityKeepsOverallBoundsPaletteAndMetricScale()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AtlantisMassingBuilder.PrefabPath);
            var mesh = prefab.GetComponentInChildren<MeshFilter>().sharedMesh;
            var previous = AssetDatabase.LoadAssetAtPath<GameObject>(AtlantisCityBuilder.PrefabPath).GetComponentInChildren<MeshFilter>().sharedMesh;
            Assert.That(prefab.transform.localScale, Is.EqualTo(Vector3.one));
            Assert.That(Vector3.Distance(mesh.bounds.min, previous.bounds.min), Is.LessThan(.02f));
            Assert.That(Vector3.Distance(mesh.bounds.max, previous.bounds.max), Is.LessThan(.02f));
            Assert.That(mesh.triangles.Length / 3, Is.EqualTo(AtlantisMassingBuilder.Read().triangles));
            Assert.That(mesh.uv.Length, Is.EqualTo(mesh.vertexCount)); Assert.That(mesh.normals.All(n => n.sqrMagnitude > .8f), Is.True);
            var material = prefab.GetComponentInChildren<MeshRenderer>().sharedMaterial;
            Assert.That(material.shader.name, Is.EqualTo("DIVINIUM/Atlantis City")); Assert.That(material.renderQueue, Is.LessThan(2501));
            Assert.That(material.GetTexture("_BaseMap"), Is.Not.Null);
            Assert.That(File.ReadAllBytes(AtlantisMassingBuilder.Art + "/Textures/AtlantisMassingPalette.png"),
                Is.EqualTo(File.ReadAllBytes(AtlantisSpireKitBuilder.Art + "/Textures/AtlantisSpirePalette.png")));
            Assert.That(((TextureImporter)AssetImporter.GetAtPath(AtlantisMassingBuilder.Art + "/Textures/AtlantisMassingPalette.png")).mipmapEnabled, Is.False);
        }

        [Test]
        public void ThickRimsHaveRealTopSurfacesAndAnInclinedInnerSide()
        {
            var root = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(AtlantisMassingBuilder.PrefabPath));
            try
            {
                var filter = root.GetComponentInChildren<MeshFilter>(); var collider = filter.gameObject.AddComponent<MeshCollider>();
                collider.sharedMesh = filter.sharedMesh; Physics.SyncTransforms(); var rings = AtlantisMassingBuilder.Read().rings;
                float Top(float radius)
                {
                    float a = 7.5f * Mathf.Deg2Rad;
                    Assert.That(collider.Raycast(new Ray(new Vector3(Mathf.Cos(a) * radius, 4000, Mathf.Sin(a) * radius), Vector3.down), out var hit, 5000), Is.True);
                    return hit.point.y;
                }
                Assert.That(Top(rings.outer.outerBase - 70), Is.EqualTo(141).Within(.1f));
                Assert.That(Top(rings.outer.outerBase - 155), Is.EqualTo(24).Within(.1f));
                Assert.That(Top(rings.inner.outerBase - 102), Is.EqualTo(234).Within(.1f));
                Assert.That(Top(rings.inner.outerBase - 237), Is.EqualTo(126).Within(.1f));
                Assert.That(Top(rings.inner.outerBase - 22), Is.EqualTo(126 + 22f / 60 * 100).Within(.3f));
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void TenLowerTowersAreSolidAndStandInTheOuterAnnulus()
        {
            var data = AtlantisMassingBuilder.Read(); Assert.That(data.lowTowers.Length, Is.EqualTo(10));
            var root = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(AtlantisMassingBuilder.PrefabPath));
            try
            {
                var filter = root.GetComponentInChildren<MeshFilter>(); var collider = filter.gameObject.AddComponent<MeshCollider>();
                collider.sharedMesh = filter.sharedMesh; Physics.SyncTransforms();
                foreach (var t in data.lowTowers)
                {
                    float radius = new Vector2(t.x, t.z).magnitude;
                    Assert.That(radius - t.footprintRadius, Is.GreaterThan(data.rings.inner.outerBase));
                    Assert.That(radius + t.footprintRadius, Is.LessThan(data.rings.outer.innerBase));
                    Assert.That(t.height, Is.LessThan(600));
                    Assert.That(collider.Raycast(new Ray(new Vector3(t.x, 4000, t.z), Vector3.down), out var hit, 5000), Is.True);
                    Assert.That(hit.point.y, Is.GreaterThan(24 + t.height * .8f));
                }
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void ReviewDefaultsToOneCandidateAndKeepsReferenceInactiveWithoutCampaignServices()
        {
            var scene = EditorSceneManager.OpenPreviewScene(AtlantisMassingBuilder.ScenePath);
            try
            {
                var roots = scene.GetRootGameObjects();
                Assert.That(roots.Single(r => r.name == "R26 candidate").activeSelf, Is.True);
                Assert.That(roots.Single(r => r.name == "R25 reference").activeSelf, Is.False);
                Assert.That(roots.SelectMany(r => r.GetComponentsInChildren<GameSaveSession>(true)), Is.Empty);
                Assert.That(roots.SelectMany(r => r.GetComponentsInChildren<MeshFilter>()).Count(f => f.sharedMesh?.name == "AtlantisMassingStudy"), Is.EqualTo(1));
                Assert.That(EditorBuildSettings.scenes.Any(s => s.path == AtlantisMassingBuilder.ScenePath), Is.False);
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }
    }
}
