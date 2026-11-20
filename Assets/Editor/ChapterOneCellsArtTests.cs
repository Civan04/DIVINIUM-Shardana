using System.Linq;
using DiviniumShardana.Mapping;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class ChapterOneCellsArtTests
    {
        [TestCase("CellsBed")]
        [TestCase("CellsBowl")]
        [TestCase("CellsChains")]
        [TestCase("CellsDeposit")]
        [TestCase("CellsWeight")]
        [TestCase("CellsWallLamp")]
        [TestCase("CellsInscriptions")]
        [TestCase("CellsCorridorDoor")]
        public void FurnishingsHavePointTexturesAndMatchingNativePixelDensity(string name)
        {
            Assert.That(System.IO.File.Exists(ChapterOneCellsArtBuilder.Folder + "/Sources/" + name + ".bbmodel"), Is.True);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ChapterOneCellsArtBuilder.Prefabs + "/" + name + ".prefab");
            Assert.That(prefab, Is.Not.Null);
            foreach (var renderer in prefab.GetComponentsInChildren<MeshRenderer>())
            {
                // The unlit animated flame uses a color lookup, not a surface-density texture.
                if (renderer.GetComponent<DiviniumShardana.World.WorldFlamePresentation>() != null) continue;
                var texture = renderer.sharedMaterial.GetTexture("_BaseMap");
                Assert.That(texture.filterMode, Is.EqualTo(FilterMode.Point));
                Assert.That(texture.width, Is.EqualTo(256));
                var mesh = renderer.GetComponent<MeshFilter>().sharedMesh;
                var vertices = mesh.vertices; var uv = mesh.uv; var triangles = mesh.triangles;
                for (int i = 0; i < triangles.Length; i += 3) for (int edge = 0; edge < 3; edge++)
                {
                    int a = triangles[i + edge], b = triangles[i + (edge + 1) % 3];
                    Assert.That(Vector2.Distance(uv[a], uv[b]) * 256,
                        Is.EqualTo(Vector3.Distance(vertices[a], vertices[b]) * 32).Within(.001f), name);
                }
            }
        }

        [TestCase("CellsWall4", 4, 3.25f, .4f)]
        [TestCase("CellsWall2", 2, 3.25f, .4f)]
        [TestCase("CellsPortal4", 4, 3.25f, .4f)]
        [TestCase("CellsCorner4", 4, 3.25f, 4)]
        [TestCase("CellsFloor4", 4, .25f, 4)]
        [TestCase("CellsFloor4x2", 4, .25f, 2)]
        [TestCase("CellsGate2", 3.2f, 2.7f, .16f)]
        public void ModulesRetainDimensionsAndPixelDensity(string name, float width, float height, float depth)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ChapterOneCellsArtBuilder.Prefabs + "/" + name + ".prefab");
            Assert.That(prefab, Is.Not.Null);
            var instance = Object.Instantiate(prefab);
            try
            {
                var renderers = instance.GetComponentsInChildren<MeshRenderer>();
                Assert.That(renderers, Is.Not.Empty);
                var bounds = renderers[0].bounds;
                foreach (var renderer in renderers)
                {
                    bounds.Encapsulate(renderer.bounds);
                    var texture = renderer.sharedMaterial.GetTexture("_BaseMap");
                    Assert.That(texture.filterMode, Is.EqualTo(FilterMode.Point));
                    Assert.That(texture.width, Is.EqualTo(256));
                    Assert.That(((TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(texture))).mipmapEnabled, Is.False);
                    var mesh = renderer.GetComponent<MeshFilter>().sharedMesh;
                    var vertices = mesh.vertices; var uv = mesh.uv; var triangles = mesh.triangles;
                    for (int i = 0; i < triangles.Length; i += 3) for (int edge = 0; edge < 3; edge++)
                    {
                        int a = triangles[i + edge], b = triangles[i + (edge + 1) % 3];
                        Assert.That(Vector2.Distance(uv[a],uv[b])*256,
                            Is.EqualTo(Vector3.Distance(vertices[a],vertices[b])*32).Within(.001f), name + " UV");
                    }
                }
                Assert.That(bounds.size.x, Is.EqualTo(width).Within(.001f));
                Assert.That(bounds.size.y, Is.EqualTo(height).Within(.001f));
                Assert.That(bounds.size.z, Is.EqualTo(depth).Within(.001f));
                Assert.That(prefab.GetComponentsInChildren<MonoBehaviour>().Where(value => !(value is MapSightSurface)), Is.Empty);
                if (name == "CellsGate2")
                    Assert.That(prefab.GetComponent<MapSightSurface>()?.BlocksSight, Is.False);
            }
            finally { Object.DestroyImmediate(instance); }
        }

        [Test]
        public void ModularCellsOwnCollisionWithoutLegacyInvisibleWalls()
        {
            var scene = EditorSceneManager.OpenPreviewScene(ChapterOneCellsArtBuilder.ScenePath);
            try
            {
                var nodes = scene.GetRootGameObjects().SelectMany(root=>root.GetComponentsInChildren<Transform>(true)).ToArray();
                var world = nodes.Single(node=>node.name == "Cells Greybox");
                var art = world.Find(ChapterOneCellsArtBuilder.DressingName);
                Assert.That(art, Is.Not.Null);
                Assert.That(art.Find(ChapterOneCellsLayoutBuilder.LayoutName), Is.Not.Null);
                Assert.That(art.GetComponentsInChildren<Collider>().All(collider=>collider.enabled), Is.True);
                Assert.That(art.GetComponentsInChildren<Light>().Length, Is.EqualTo(5));
                foreach (string name in new[] { "Floor", "West Wall", "East Wall", "Rear Wall", "Front Wall Left", "Front Wall Right" })
                {
                    Assert.That(world.Find(name), Is.Null, "Old collision owner survived: " + name);
                }
                Assert.That(nodes.Single(node=>node.name == "Confiscated Objects Deposit").gameObject.activeSelf, Is.True);
                Assert.That(nodes.Count(node=>node.name.StartsWith("Corridor Guard ")), Is.EqualTo(3));
                foreach (var guard in nodes.Where(node=>node.name.StartsWith("Corridor Guard ")))
                {
                    Assert.That(guard.GetComponent<CapsuleCollider>().isTrigger, Is.False);
                    Assert.That(guard.GetComponentInChildren<DiviniumShardana.Gameplay.PlayerSpritePresenter>(), Is.Not.Null);
                }
                Assert.That(nodes.Single(node=>node.name == "Neighboring Cell").position.x, Is.EqualTo(1.78f));
                var camera = nodes.Select(node=>node.GetComponent<DiviniumShardana.Gameplay.ZoneCameraController>()).Single(c=>c!=null);
                var framing = camera.Target.GetComponent<DiviniumShardana.Gameplay.CellsCameraFraming>();
                Assert.That(framing, Is.Not.Null);
                Assert.That(framing.Player, Is.Not.Null);
                Assert.That(camera.Target.position, Is.EqualTo(framing.Resolve(framing.Player.position)));
                Assert.That(camera.ActiveProfile.WorldOffset.y, Is.LessThan(3.25f), "The Cells camera must be wall-mounted, not overhead.");
                Assert.That(camera.transform.position, Is.EqualTo(camera.Target.position + camera.ActiveProfile.WorldOffset));
                Assert.That(camera.transform.position.z, Is.InRange(-8.21f, -7.39f));
                Assert.That(camera.GetComponent<Camera>().nearClipPlane, Is.EqualTo(.05f));
                var framingData = new SerializedObject(framing);
                Assert.That(framingData.FindProperty("viewCamera").objectReferenceValue, Is.EqualTo(camera.GetComponent<Camera>()));
                Assert.That(framingData.FindProperty("rearWall").arraySize, Is.GreaterThan(0));
                var corridorDoor = nodes.Single(node=>node.name == "CellsCorridorDoor" && node.GetComponent<BoxCollider>() != null);
                Assert.That(corridorDoor.position, Is.EqualTo(new Vector3(10, 0, 1)));
                Assert.That(corridorDoor.GetComponent<BoxCollider>().isTrigger, Is.False);
                Assert.That(corridorDoor.GetComponentsInChildren<MonoBehaviour>(), Is.Empty, "The scenery door is not a new scene exit.");
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }
    }
}
