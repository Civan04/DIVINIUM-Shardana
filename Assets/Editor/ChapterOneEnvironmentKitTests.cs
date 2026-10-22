using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class ChapterOneEnvironmentKitTests
    {
        [Test]
        public void TwentyModulesHaveMeshesPixelMaterialsAndUsableColliders()
        {
            Assert.That(ChapterOneEnvironmentKitBuilder.ModuleNames.Length, Is.EqualTo(20));
            foreach (string name in ChapterOneEnvironmentKitBuilder.ModuleNames)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ChapterOneEnvironmentKitBuilder.PrefabFolder + "/" + name + ".prefab");
                Assert.That(prefab, Is.Not.Null, name);
                Assert.That(prefab.transform.position, Is.EqualTo(Vector3.zero));
                Assert.That(prefab.transform.localScale, Is.EqualTo(Vector3.one));
                var renderers = prefab.GetComponentsInChildren<MeshRenderer>();
                Assert.That(renderers, Is.Not.Empty, name);
                foreach (var renderer in renderers)
                {
                    Assert.That(renderer.GetComponent<MeshFilter>().sharedMesh, Is.Not.Null);
                    Assert.That(renderer.sharedMaterial.shader.name, Is.EqualTo("Universal Render Pipeline/Lit"));
                    var texture = renderer.sharedMaterial.GetTexture("_BaseMap");
                    Assert.That(texture, Is.Not.Null, name);
                    Assert.That(texture.filterMode, Is.EqualTo(FilterMode.Point));
                    Assert.That(texture.wrapMode, Is.EqualTo(TextureWrapMode.Repeat));
                    Assert.That(((TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(texture))).mipmapEnabled, Is.False);
                }
                Assert.That(prefab.GetComponentsInChildren<Collider>(), Is.Not.Empty, name);
                Assert.That(prefab.GetComponentsInChildren<MonoBehaviour>(), Is.Empty, "Art must not own story/save state: " + name);
            }
        }

        [Test]
        public void PreviewIsSeparateFromProductionAndPreservesMatchingCharacterScale()
        {
            Assert.That(EditorBuildSettings.scenes.Any(scene => scene.path == ChapterOneEnvironmentKitBuilder.PreviewPath), Is.False);
            var scene = EditorSceneManager.OpenPreviewScene(ChapterOneEnvironmentKitBuilder.PreviewPath);
            try
            {
                var nodes = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Transform>(true)).ToArray();
                var characters = nodes.Where(node => node.name.EndsWith("scale reference")).ToArray();
                Assert.That(characters.Length, Is.EqualTo(2));
                foreach (var character in characters)
                {
                    var sprite = character.GetComponentInChildren<SpriteRenderer>();
                    Assert.That(character.position.y, Is.Zero);
                    Assert.That(character.lossyScale, Is.EqualTo(Vector3.one));
                    Assert.That(sprite.sprite.pixelsPerUnit, Is.EqualTo(32));
                    Assert.That(sprite.sprite.pivot, Is.EqualTo(new Vector2(32, 4)));
                }
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        [Test]
        public void FloorUvDensityMatchesTheCharacterThirtyTwoPixelsPerMetre()
        {
            var floor = AssetDatabase.LoadAssetAtPath<GameObject>(ChapterOneEnvironmentKitBuilder.PrefabFolder + "/StoneFloor4.prefab");
            var mesh = floor.GetComponentInChildren<MeshFilter>().sharedMesh;
            var uv = mesh.uv; var normals = mesh.normals;
            var top = uv.Where((value, index) => normals[index].y > 0.5f).ToArray();
            Assert.That(top.Max(value => value.x) - top.Min(value => value.x), Is.EqualTo(4));
            Assert.That(top.Max(value => value.y) - top.Min(value => value.y), Is.EqualTo(4));
        }
    }
}
