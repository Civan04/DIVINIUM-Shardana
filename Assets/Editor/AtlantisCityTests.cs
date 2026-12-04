using System.IO;
using System.Linq;
using DiviniumShardana.SaveSystem;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class AtlantisCityTests
    {
        [Test]
        public void NativeCityIsMetricAndHasAssignedOpaquePalette()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AtlantisCityBuilder.PrefabPath);
            Assert.That(prefab, Is.Not.Null); Assert.That(prefab.transform.localScale, Is.EqualTo(Vector3.one));
            var renderer = prefab.GetComponentInChildren<MeshRenderer>();
            Assert.That(renderer.sharedMaterial.shader.name, Is.EqualTo("DIVINIUM/Atlantis City"));
            Assert.That(renderer.sharedMaterial.GetTexture("_BaseMap"), Is.Not.Null);
            Assert.That(renderer.sharedMaterial.renderQueue, Is.LessThan(2501));
            var mesh = prefab.GetComponentInChildren<MeshFilter>().sharedMesh;
            Assert.That(mesh.vertexCount, Is.GreaterThan(50000));
            Assert.That(mesh.bounds.size.y, Is.EqualTo(2426).Within(1));
            Assert.That(mesh.uv.Length, Is.EqualTo(mesh.vertexCount));
            Assert.That(mesh.normals.All(n => n.sqrMagnitude > .8f), Is.True);
        }

        [Test]
        public void ReviewSceneContainsNoCampaignServicesAndOneCityOnly()
        {
            var scene = EditorSceneManager.OpenPreviewScene(AtlantisCityBuilder.ScenePath);
            try
            {
                var all = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Component>(true)).ToArray();
                Assert.That(all.OfType<GameSaveSession>(), Is.Empty);
                Assert.That(all.OfType<MeshFilter>().Count(f => f.sharedMesh?.name == "AtlantisCity"), Is.EqualTo(1));
                Assert.That(EditorBuildSettings.scenes.Any(s => s.path == AtlantisCityBuilder.ScenePath), Is.False);
                Assert.That(scene.GetRootGameObjects().Count(r => r.name.Contains("shared native model")), Is.EqualTo(1));
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        [Test]
        public void PaletteHasNoMipsThatBlendAllEightColoursAtDistance()
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(AtlantisCityBuilder.Art + "/Textures/AtlantisCityPalette.png");
            Assert.That(importer.mipmapEnabled, Is.False);
            Assert.That(File.Exists(AtlantisCityBuilder.Art + "/Sources/AtlantisCity.bbmodel"), Is.True);
        }

        [Test]
        public void ArenaOpeningReachesStoneFloorWhileOtherSatelliteCentresHitTheirRoofs()
        {
            var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(AtlantisCityBuilder.PrefabPath));
            try
            {
                var filter = model.GetComponentInChildren<MeshFilter>();
                var collider = filter.gameObject.AddComponent<MeshCollider>(); collider.sharedMesh = filter.sharedMesh;
                Physics.SyncTransforms(); var layout = TerritoryScaleStudyBuilder.Read();
                Vector3 Centre(string id)
                {
                    var s = layout.city.Single(v => v.id == id && v.kind == "city_platform");
                    return new Vector3(s.vertices.Average(v => v.x), 0, s.vertices.Average(v => v.z)) - layout.cityCentre;
                }
                float Top(Vector3 at)
                {
                    Assert.That(collider.Raycast(new Ray(at + Vector3.up * 5000, Vector3.down), out var hit, 6000), Is.True);
                    return hit.point.y;
                }
                Assert.That(Top(Centre("D")), Is.EqualTo(26).Within(1));
                float betweenRibs = 7.5f * Mathf.Deg2Rad;
                Assert.That(Top(Centre("D") + new Vector3(Mathf.Cos(betweenRibs), 0, Mathf.Sin(betweenRibs)) * 780), Is.EqualTo(180).Within(1));
                Assert.That(Top(Centre("D") + Vector3.right * 780), Is.EqualTo(184).Within(1));
                Assert.That(Top(Centre("C")), Is.GreaterThanOrEqualTo(84));
                Assert.That(Top(Centre("E")), Is.GreaterThanOrEqualTo(108));
            }
            finally { Object.DestroyImmediate(model); }
        }
    }
}
