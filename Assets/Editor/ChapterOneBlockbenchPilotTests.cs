using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class ChapterOneBlockbenchPilotTests
    {
        [TestCase("CellsWall4", 0.4f, 8, 1)]
        [TestCase("CellsPortal4", 0.5f, 13, 3)]
        public void NativeMeshesKeepMetreScalePixelDensityAndSeparateCollision(string name, float depth, int boxes, int colliders)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ChapterOneBlockbenchPilotBuilder.PrefabFolder + "/" + name + ".prefab");
            Assert.That(prefab, Is.Not.Null);
            var instance = Object.Instantiate(prefab);
            try
            {
                Assert.That(instance.transform.localScale, Is.EqualTo(Vector3.one));
                var renderers = instance.GetComponentsInChildren<MeshRenderer>();
                Assert.That(renderers, Is.Not.Empty);
                Assert.That(renderers.Sum(renderer => renderer.GetComponent<MeshFilter>().sharedMesh.triangles.Length / 3),
                    Is.EqualTo(boxes * 12), "Unity may combine OBJ objects, but must preserve their triangles.");
                var bounds = renderers[0].bounds;
                foreach (var renderer in renderers)
                {
                    bounds.Encapsulate(renderer.bounds);
                    Assert.That(renderer.sharedMaterial.shader.name, Is.EqualTo("Universal Render Pipeline/Lit"));
                    var texture = renderer.sharedMaterial.GetTexture("_BaseMap");
                    Assert.That(texture.width, Is.EqualTo(256)); Assert.That(texture.height, Is.EqualTo(256));
                    Assert.That(texture.filterMode, Is.EqualTo(FilterMode.Point));
                    var importer = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(texture));
                    Assert.That(importer.mipmapEnabled, Is.False);
                    Assert.That(importer.textureCompression, Is.EqualTo(TextureImporterCompression.Uncompressed));
                    var mesh = renderer.GetComponent<MeshFilter>().sharedMesh;
                    var vertices = mesh.vertices; var uv = mesh.uv; var triangles = mesh.triangles;
                    for (int i = 0; i < triangles.Length; i += 3) for (int edge = 0; edge < 3; edge++)
                    {
                        int a = triangles[i + edge], b = triangles[i + (edge + 1) % 3];
                        float metres = Vector3.Distance(renderer.transform.TransformPoint(vertices[a]), renderer.transform.TransformPoint(vertices[b]));
                        Assert.That(Vector2.Distance(uv[a], uv[b]) * 256, Is.EqualTo(metres * 32).Within(0.001f), name + " UV density");
                    }
                }
                Assert.That(bounds.size.x, Is.EqualTo(4).Within(0.001f));
                Assert.That(bounds.size.y, Is.EqualTo(3).Within(0.001f));
                Assert.That(bounds.size.z, Is.EqualTo(depth).Within(0.001f));
                Assert.That(bounds.min.y, Is.EqualTo(0).Within(0.001f));
                Assert.That(instance.GetComponentsInChildren<BoxCollider>().Length, Is.EqualTo(colliders));
                Assert.That(instance.GetComponentsInChildren<MonoBehaviour>(), Is.Empty, "Art must not own gameplay or save state.");
            }
            finally { Object.DestroyImmediate(instance); }
        }

        [Test]
        public void PreviewIsNotAProductionSceneAndHasBothCharacters()
        {
            Assert.That(EditorBuildSettings.scenes.Any(scene => scene.path == ChapterOneBlockbenchPilotBuilder.PreviewPath), Is.False);
            var scene = EditorSceneManager.OpenPreviewScene(ChapterOneBlockbenchPilotBuilder.PreviewPath);
            try
            {
                var characters = scene.GetRootGameObjects().Where(root => root.name.EndsWith("scale reference")).ToArray();
                Assert.That(characters.Length, Is.EqualTo(2));
                foreach (var character in characters)
                {
                    Assert.That(character.transform.position.y, Is.Zero);
                    Assert.That(character.GetComponentInChildren<SpriteRenderer>().sprite.pixelsPerUnit, Is.EqualTo(32));
                }
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }
    }
}
