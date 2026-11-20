using System.Linq;
using System.Reflection;
using DiviniumShardana.Settings;
using DiviniumShardana.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace DiviniumShardana.Editor
{
    public sealed class FirePaletteTests
    {
        [TestCase(FirePaletteBuilder.CellsLamp)]
        [TestCase(FirePaletteBuilder.VeinsLamp)]
        public void LampsOwnOneEmissiveFlameWithoutNewLightsOrColliders(string path)
        {
            var root = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var flames = root.GetComponentsInChildren<WorldFlamePresentation>(true);
            Assert.That(flames.Length, Is.EqualTo(1));
            var flame = flames.Single(); var renderer = flame.GetComponent<MeshRenderer>();
            Assert.That(renderer.sharedMaterial.shader.name, Is.EqualTo("DIVINIUM/Low Poly Flame"));
            Assert.That(ShaderUtil.ShaderHasError(renderer.sharedMaterial.shader), Is.False);
            Assert.That(renderer.shadowCastingMode, Is.EqualTo(ShadowCastingMode.Off));
            Assert.That(root.GetComponentsInChildren<Light>(), Is.Empty);
            Assert.That(flame.GetComponentsInChildren<Collider>(), Is.Empty);
            var texture = renderer.sharedMaterial.GetTexture("_BaseMap");
            Assert.That(texture.filterMode, Is.EqualTo(FilterMode.Point));
            Assert.That(((TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(texture))).mipmapEnabled, Is.False);
            var mesh = flame.GetComponent<MeshFilter>().sharedMesh;
            Assert.That(mesh.vertexCount, Is.GreaterThan(10));
            var vertices = mesh.vertices; var triangles = mesh.triangles;
            for (int i = 0; i < triangles.Length; i += 3)
                Assert.That(Vector3.Cross(vertices[triangles[i+1]]-vertices[triangles[i]], vertices[triangles[i+2]]-vertices[triangles[i]]).sqrMagnitude, Is.GreaterThan(1e-10f));
        }
        [TestCase("VeinsChestBase")]
        [TestCase("VeinsChestLid")]
        public void ChestsUseSeparateWoodInsteadOfMossStone(string name)
        {
            var root = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Environment/Chapter01/Veins/"+name+".prefab");
            Assert.That(root.GetComponentsInChildren<MeshRenderer>(), Is.Not.Empty);
            Assert.That(root.GetComponentsInChildren<MeshRenderer>().All(r=>AssetDatabase.GetAssetPath(r.sharedMaterial)==FirePaletteBuilder.ChestMaterial), Is.True);
        }
        [Test]
        public void ReduceMotionStopsFlameSwayWithoutHidingItsMesh()
        {
            string key=GameSettingsKeys.ReduceMotion; bool had=PlayerPrefs.HasKey(key); int old=PlayerPrefs.GetInt(key);
            var instance=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(FirePaletteBuilder.FlamePrefab));
            try
            {
                var flame=instance.GetComponentInChildren<WorldFlamePresentation>();
                var tick=typeof(WorldFlamePresentation).GetMethod("LateUpdate",BindingFlags.NonPublic|BindingFlags.Instance);
                var enable=typeof(WorldFlamePresentation).GetMethod("OnEnable",BindingFlags.NonPublic|BindingFlags.Instance);
                enable.Invoke(flame,null);
                PlayerPrefs.SetInt(key,0); tick.Invoke(flame,null); Assert.That(flame.MotionScale, Is.EqualTo(1));
                PlayerPrefs.SetInt(key,1); tick.Invoke(flame,null); Assert.That(flame.MotionScale, Is.Zero);
                Assert.That(flame.GetComponent<MeshRenderer>().enabled,Is.True);
            }
            finally {Object.DestroyImmediate(instance);if(had)PlayerPrefs.SetInt(key,old);else PlayerPrefs.DeleteKey(key);}
        }
    }
}
