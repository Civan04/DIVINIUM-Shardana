using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using DiviniumShardana.Gameplay;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class MariErmiVillagePropsTests
    {
        [Serializable] private sealed class Model { public string name; public bool nativeRoundtrip; public int materialSlots; public float[] dimensions; }
        [Serializable] private sealed class Manifest { public string schema,paletteSha256; public bool placedInVillage,brokenVariantsCreated; public Model[] models; }
        [Test]
        public void TwoIntactNativeModelsUseTheApprovedHousePalette()
        {
            var data = JsonUtility.FromJson<Manifest>(File.ReadAllText(MariErmiVillagePropsStudy.Art + "/VillageBoundaryProps.json"));
            Assert.That(data.schema,Is.EqualTo("mari-ermi-village-boundary-props-r1"));
            Assert.That(data.models.Select(m=>m.name),Is.EqualTo(MariErmiVillagePropsStudy.Names));
            Assert.That(data.models.All(m=>m.nativeRoundtrip),Is.True);
            Assert.That(data.models[0].dimensions[0],Is.InRange(3f,3.8f)); Assert.That(data.models[0].dimensions[1],Is.InRange(1.8f,2.4f));
            Assert.That(data.models[1].dimensions[1],Is.InRange(2.6f,3.3f));
            using var sha = SHA256.Create();
            Assert.That(BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(MariErmiVillagePropsStudy.Art + "/Textures/MariErmiHousePalette.png"))).Replace("-","").ToLowerInvariant(),Is.EqualTo(data.paletteSha256));
        }
        [Test]
        public void BothPrefabsHaveClosedGeometryAndPositiveCarrierScale()
        {
            foreach(string name in MariErmiVillagePropsStudy.Names)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(MariErmiVillagePropsStudy.Prefabs + "/" + name + ".prefab");
                Assert.That(prefab.transform.localScale,Is.EqualTo(Vector3.one));
                Assert.That(MariErmiPublicBuildingsStudy.Audit(prefab,name).closed,Is.True);
                Assert.That(prefab.GetComponentsInChildren<Light>(true),Is.Empty);
                var renderer = prefab.GetComponentsInChildren<MeshRenderer>().Single();
                Assert.That(renderer.sharedMaterials[0],Is.SameAs(MariErmiVillagePropsStudy.Structure));
            }
        }
        [Test]
        public void LanternGlazingIsDeliberatelyTransparentWithoutEmissionOrLight()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(MariErmiVillagePropsStudy.Prefabs + "/" + MariErmiVillagePropsStudy.Names[1] + ".prefab");
            var materials = prefab.GetComponentsInChildren<MeshRenderer>().Single().sharedMaterials;
            Assert.That(materials.Length,Is.EqualTo(2)); Assert.That(materials[1],Is.SameAs(MariErmiVillagePropsStudy.Glass));
            Assert.That(prefab.GetComponentInChildren<MeshFilter>().sharedMesh.GetIndexCount(1),Is.EqualTo(4*12*3),"Only the four solid-thickness panes may use the transparent material.");
            Assert.That(materials[1].GetFloat("_Surface"),Is.EqualTo(1)); Assert.That(materials[1].GetColor("_BaseColor").a,Is.InRange(.1f,.4f));
            Assert.That(materials[1].renderQueue,Is.EqualTo((int)RenderQueue.Transparent));
            Assert.That(materials.All(m=>!m.IsKeywordEnabled("_EMISSION")),Is.True);
            Assert.That(prefab.GetComponentsInChildren<Transform>().Count(t=>t.name.StartsWith("LightSocket",StringComparison.Ordinal)),Is.EqualTo(1));
        }
        [Test]
        public void StudyIncludesTheApprovedHouseAndAStaticPlayerReferenceOnly()
        {
            var scene = EditorSceneManager.OpenPreviewScene(MariErmiVillagePropsStudy.ScenePath);
            try
            {
                var roots = scene.GetRootGameObjects();
                Assert.That(roots.Count(g=>MariErmiVillagePropsStudy.Names.Contains(g.name)),Is.EqualTo(2));
                Assert.That(roots.Single(g=>g.name.StartsWith("Casa integra",StringComparison.Ordinal)).GetComponentsInChildren<MeshRenderer>().Length,Is.GreaterThan(0));
                var actor = roots.Single(g=>g.name.StartsWith("Kaelo -",StringComparison.Ordinal));
                Assert.That(actor.GetComponent<PlayerMotor>(),Is.Null);
                Assert.That(actor.GetComponentInChildren<PlayerSpritePresenter>().AnimationProfile,Is.Not.Null);
                Assert.That(roots.SelectMany(g=>g.GetComponentsInChildren<Light>(true)).All(l=>l.type==LightType.Directional),Is.True);
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
            string world = File.ReadAllText(TerritoryScaleStudyBuilder.ScenePath);
            foreach(string name in MariErmiVillagePropsStudy.Names)
                Assert.That(world.Contains(name) || world.Contains(AssetDatabase.AssetPathToGUID(MariErmiVillagePropsStudy.Prefabs + "/" + name + ".prefab")),Is.True);
        }
    }
}
