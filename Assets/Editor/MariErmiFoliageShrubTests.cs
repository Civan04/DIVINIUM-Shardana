using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using DiviniumShardana.Gameplay;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class MariErmiFoliageShrubTests
    {
        [Serializable] private sealed class Source { public string path,sha256; }
        [Serializable] private sealed class Manifest
        {
            public string schema; public bool approved,placedInVillage,nativeRoundtrip;
            public int leafCards,meshParts,basalBranches; public float[] dimensions; public Source[] sourceInputs;
        }
        [Test]
        public void NativeModelPreservesItsApprovedTreeSources()
        {
            var data = JsonUtility.FromJson<Manifest>(File.ReadAllText(MariErmiFoliageShrubStudy.Art + "/FoliageShrubPrototype.json"));
            Assert.That(data.schema,Is.EqualTo("mari-ermi-foliage-shrub-r1"));
            Assert.That(data.nativeRoundtrip && data.approved,Is.True);
            Assert.That(data.leafCards,Is.EqualTo(280)); Assert.That(data.meshParts,Is.EqualTo(2)); Assert.That(data.basalBranches,Is.EqualTo(7));
            Assert.That(data.dimensions[0],Is.GreaterThan(data.dimensions[1])); Assert.That(data.dimensions[1],Is.InRange(1.1f,1.5f));
            using var sha = SHA256.Create();
            foreach(var source in data.sourceInputs)
                Assert.That(BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(source.path))).Replace("-","").ToLowerInvariant(),Is.EqualTo(source.sha256));
        }
        [Test]
        public void NewAnatomyHasTwoSharedMaterialsAndDeliberatelyCutoutFoliage()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(MariErmiFoliageShrubStudy.PrefabPath);
            var renderers = prefab.GetComponentsInChildren<MeshRenderer>(); Assert.That(renderers.Length,Is.EqualTo(2));
            Assert.That(prefab.transform.localScale,Is.EqualTo(Vector3.one));
            var leaves = renderers.Single(r=>r.sharedMaterial == MariErmiFoliageShrubStudy.Leaves);
            var wood = renderers.Single(r=>r.sharedMaterial == MariErmiFoliageShrubStudy.Bark);
            Assert.That(MariErmiPublicBuildingsStudy.Audit(wood.gameObject,"Basal branches").closed,Is.True);
            var mesh = leaves.GetComponent<MeshFilter>().sharedMesh;
            Assert.That(AssetDatabase.GetAssetPath(mesh),Is.EqualTo(MariErmiFoliageShrubStudy.MeshPath("LeafCanopy")),"Use the new native foliage geometry, not a shrunken tree mesh.");
            Assert.That(mesh.triangles.Length,Is.EqualTo(280*16*3));
            Assert.That(mesh.uv.All(uv=>uv.x>=0 && uv.x<=1 && uv.y>=0 && uv.y<=1),Is.True);
            Assert.That(leaves.sharedMaterial.GetTexture("_Opacity_Mask"),Is.Not.Null);
            Assert.That(leaves.sharedMaterial.shader,Is.SameAs(MariErmiFoliageShrubStudy.Leaves.shader));
        }
        [Test]
        public void StaticComparisonUsesAFullSizeTreeAndTheActualPlayerVisual()
        {
            var scene = EditorSceneManager.OpenPreviewScene(MariErmiFoliageShrubStudy.ScenePath);
            try
            {
                var roots = scene.GetRootGameObjects();
                var tree = roots.Single(g=>g.name.StartsWith("Albero di riferimento",StringComparison.Ordinal));
                Assert.That(MariErmiPublicBuildingsStudy.BoundsOf(tree).size.y,Is.EqualTo(10).Within(.01f));
                var actor = roots.Single(g=>g.name.StartsWith("Kaelo -",StringComparison.Ordinal));
                Assert.That(actor.GetComponentInChildren<PlayerSpritePresenter>().AnimationProfile,Is.Not.Null);
                Assert.That(actor.GetComponent<PlayerMotor>(),Is.Null);
                Assert.That(roots.Count(g=>g.name == MariErmiFoliageShrubStudy.Name),Is.EqualTo(1));
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }
        [Test]
        public void ApprovedShrubIsUsedInTheVillageScene()
        {
            string guid = AssetDatabase.AssetPathToGUID(MariErmiFoliageShrubStudy.PrefabPath);
            Assert.That(guid,Is.Not.Empty);
            string scene = File.ReadAllText(TerritoryScaleStudyBuilder.ScenePath);
            Assert.That(scene.Contains(guid) || scene.Contains(MariErmiFoliageShrubStudy.Name),Is.True);
        }
    }
}
