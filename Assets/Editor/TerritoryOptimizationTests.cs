using System.Linq;
using System.Reflection;
using DiviniumShardana.Story;
using DiviniumShardana.World;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class TerritoryOptimizationTests
    {
        [Test]
        public void TransformedBoundsContainEveryRotatedAndScaledCorner()
        {
            var source = new Bounds(new Vector3(1, 2, -3), new Vector3(4, 7, 2));
            var matrix = Matrix4x4.TRS(new Vector3(16, 5, 23), Quaternion.Euler(12, 73, 9), new Vector3(2, .7f, -3));
            var actual = TerritoryRenderViews.TransformBounds(source, matrix);
            actual.Expand(.001f);
            for (int x = -1; x <= 1; x += 2)
                for (int y = -1; y <= 1; y += 2)
                    for (int z = -1; z <= 1; z += 2)
                        Assert.That(actual.Contains(matrix.MultiplyPoint3x4(source.center + Vector3.Scale(source.extents, new Vector3(x, y, z)))), Is.True);
        }

        [Test]
        public void VisibilityHonoursCameraMaskFrustumAndShadowMargin()
        {
            var holder = new GameObject("Visibility fixture");
            try
            {
                var camera = holder.AddComponent<Camera>();
                camera.nearClipPlane = .1f; camera.farClipPlane = 100; camera.fieldOfView = 60; camera.aspect = 1;
                var view = new TerritoryRenderViews.View { camera = camera };
                GeometryUtility.CalculateFrustumPlanes(camera, view.planes);
                Assert.That(TerritoryRenderViews.Visible(view, new Bounds(Vector3.forward * 10, Vector3.one), 0), Is.True);
                Assert.That(TerritoryRenderViews.Visible(view, new Bounds(Vector3.back * 10, Vector3.one), 0), Is.False);
                var shadow = new Bounds(new Vector3(9, 0, 10), Vector3.one);
                Assert.That(TerritoryRenderViews.Visible(view, shadow, 0), Is.False);
                Assert.That(TerritoryRenderViews.Visible(view, shadow, 0, 5), Is.True);
                camera.cullingMask = 0;
                Assert.That(TerritoryRenderViews.Visible(view, shadow, 0, 50), Is.False);
            }
            finally { Object.DestroyImmediate(holder); }
        }

        [Test]
        public void MapAndWorldDetailsUseDisjointLayersWithoutEnablingDisabledCameras()
        {
            int world = TerritoryRenderViews.DetailMask(~0, false);
            int map = TerritoryRenderViews.DetailMask(~0, true);
            int worldBit = 1 << TerritoryRenderViews.WorldDetailLayer, mapBit = 1 << TerritoryRenderViews.MapDetailLayer;
            Assert.That(world & worldBit, Is.Not.Zero); Assert.That(world & mapBit, Is.Zero);
            Assert.That(map & worldBit, Is.Zero); Assert.That(map & mapBit, Is.Not.Zero);
            Assert.That(TerritoryRenderViews.DetailMask(0, false), Is.Zero);
            Assert.That(TerritoryRenderViews.DetailMask(0, true), Is.Zero);
            Assert.That(LayerMask.NameToLayer("TerritoryDetail"), Is.EqualTo(TerritoryRenderViews.WorldDetailLayer));
            Assert.That(LayerMask.NameToLayer("TerritoryMapDetail"), Is.EqualTo(TerritoryRenderViews.MapDetailLayer));
        }

        [Test]
        public void CampaignPreservesTreesCollisionAndDistantCityWithoutIndividualTreeRenderers()
        {
            var scene = EditorSceneManager.OpenPreviewScene(ChapterOneTerritoryBuilder.ScenePath);
            try
            {
                var roots = scene.GetRootGameObjects();
                var forests = roots.SelectMany(r => r.GetComponentsInChildren<TerritoryForestRenderer>(true)).ToArray();
                Assert.That(forests.Sum(f => f.TreeCount), Is.EqualTo(16713));
                Assert.That(forests.All(f => f.PartCount >= 1 && f.PartCount <= 2 && f.TreeCount <= 1023), Is.True,
                    string.Join("; ", forests.Where(f => f.PartCount < 1 || f.PartCount > 2 || f.TreeCount > 1023)
                        .Select(f => f.name + " parts=" + f.PartCount + " trees=" + f.TreeCount)));
                Assert.That(roots.SelectMany(r => r.GetComponentsInChildren<Collider>(true)).Count(), Is.EqualTo(9446));
                Assert.That(roots.SelectMany(r => r.GetComponentsInChildren<MeshFilter>(true))
                    .Any(f => AssetDatabase.GetAssetPath(f.sharedMesh).Contains("StylizedTrees/Models/Tree_01_LOD2")), Is.False);
                var stage = roots.SelectMany(r => r.GetComponentsInChildren<ChapterOneTerritoryStage>(true)).Single();
                var near = (Camera)typeof(ChapterOneTerritoryStage).GetField("nearCamera", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(stage);
                typeof(ChapterOneTerritoryStage).GetMethod("SyncCamera", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(stage, null);
                Assert.That(stage.DistantCamera.nearClipPlane, Is.EqualTo(near.farClipPlane - 2).Within(.01f));
                Assert.That(stage.DistantCamera.farClipPlane, Is.EqualTo(150000));
                Assert.That(stage.DistantCamera.transform.position, Is.EqualTo(near.transform.position));
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        [Test]
        public void SharedVegetationAndGroundHaveCheaperNativeLodsNotReplacementBoxes()
        {
            foreach (string path in new[] {
                TerritoryOptimizationBuilder.Data + "/OriginalForest_0.asset",
                TerritoryOptimizationBuilder.Data + "/OriginalForest_1.asset",
                TerritoryScaleStudyBuilder.Art + "/Unity/DressingGrassShared.asset",
                TerritoryScaleStudyBuilder.Art + "/Unity/VillageGround.asset" })
            {
                var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                Assert.That(mesh, Is.Not.Null, path);
                Assert.That(mesh.lodCount, Is.GreaterThan(1), path);
                Assert.That(mesh.GetIndexCount(0, mesh.lodCount - 1), Is.LessThan(mesh.GetIndexCount(0, 0)), path);
                Assert.That(mesh.GetIndexCount(0, 0), Is.GreaterThan(192), path);
                Assert.That(mesh.normals.Length, Is.EqualTo(mesh.vertexCount), path);
                Assert.That(mesh.bounds.size.sqrMagnitude, Is.GreaterThan(0), path);
            }
        }

        [Test]
        public void SharedGroupsKeepOriginalModelsMaterialsAndInstanceMatrices()
        {
            var source = EditorSceneManager.OpenPreviewScene(TerritoryScaleStudyBuilder.ScenePath);
            var campaign = EditorSceneManager.OpenPreviewScene(ChapterOneTerritoryBuilder.ScenePath);
            try
            {
                string Key(TerritoryForestRenderer group) => group.name + "|" + group.TreeCount + "|" + JsonUtility.ToJson(Field<Vector3>(group,"centre"));
                var actual = campaign.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<TerritoryForestRenderer>(true)).ToDictionary(Key);
                foreach (var original in source.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<TerritoryForestRenderer>(true)))
                {
                    Assert.That(actual.TryGetValue(Key(original), out var group), Is.True, original.name);
                    Assert.That(Field<Matrix4x4[]>(group,"trees"), Is.EqualTo(Field<Matrix4x4[]>(original,"trees")), original.name);
                    var parts = Field<TerritoryForestRenderer.Part[]>(original,"parts");
                    var merged = Field<TerritoryForestRenderer.Part[]>(group,"parts");
                    Assert.That(merged.Length, Is.EqualTo(parts.Select(p => p.material).Distinct().Count()), original.name);
                    if (parts.Length == 1)
                    {
                        Assert.That(merged[0].mesh, Is.SameAs(parts[0].mesh), original.name);
                        Assert.That(merged[0].local, Is.EqualTo(parts[0].local), original.name);
                    }
                    foreach (var part in merged)
                    {
                        var inputs = parts.Where(p => p.material == part.material).ToArray();
                        Assert.That(inputs.Length, Is.GreaterThan(0), original.name);
                        Assert.That(part.mesh.vertexCount, Is.EqualTo(inputs.Sum(p => p.mesh.vertexCount)), original.name);
                        Assert.That(Enumerable.Range(0,part.mesh.subMeshCount).Sum(s => (long)part.mesh.GetIndexCount(s)),
                            Is.EqualTo(inputs.Sum(p => Enumerable.Range(0,p.mesh.subMeshCount).Sum(s => (long)p.mesh.GetIndexCount(s)))), original.name);
                    }
                }
            }
            finally { EditorSceneManager.ClosePreviewScene(campaign); EditorSceneManager.ClosePreviewScene(source); }
        }

        private static T Field<T>(TerritoryForestRenderer group, string field) =>
            (T)typeof(TerritoryForestRenderer).GetField(field, BindingFlags.NonPublic | BindingFlags.Instance).GetValue(group);

        [TestCase("Cespugli approvati", MariErmiFoliageShrubStudy.PrefabPath, false)]
        [TestCase("Rocce calcaree", "Assets/Prefabs/Environment/Chapter01/RubbleRock.prefab", false)]
        [TestCase("Alberi di radura", "Assets/ThirdParty/StylizedTrees/Models/Tree_01_LOD2.fbx", true)]
        public void ClearingDetailsKeepTheirOwnApprovedGeometry(string prefix, string prefabPath, bool tree)
        {
            var scene = EditorSceneManager.OpenPreviewScene(ChapterOneTerritoryBuilder.ScenePath);
            try
            {
                var prototype = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
                var inputs = prototype.GetComponentsInChildren<MeshFilter>().Select(f => {
                    var material = f.GetComponent<MeshRenderer>().sharedMaterial;
                    if (tree) material = AssetDatabase.LoadAssetAtPath<Material>(TerritoryScaleStudyBuilder.Art + "/Unity/" +
                        (f.sharedMesh.name.ToLowerInvariant().Contains("trunk") ? "DressingTrunk.mat" : "DressingLeaves.mat"));
                    return new TerritoryForestRenderer.Part { mesh = f.sharedMesh,
                        material = AssetDatabase.LoadAssetAtPath<Material>(ChapterOneAlphaClosureBuilder.Data + "/Radure_" + material.name + ".mat"),
                        local = prototype.transform.worldToLocalMatrix * f.transform.localToWorldMatrix };
                }).ToArray();
                var groups = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<TerritoryForestRenderer>(true))
                    .Where(f => f.name.StartsWith(prefix, System.StringComparison.Ordinal)).ToArray();
                Assert.That(groups.Length, Is.GreaterThan(0));
                foreach (var group in groups)
                {
                    var actual = Field<TerritoryForestRenderer.Part[]>(group,"parts");
                    Assert.That(actual.Length, Is.EqualTo(inputs.Select(p => p.material).Distinct().Count()), group.name);
                    foreach (var part in actual)
                    {
                        var sources = inputs.Where(p => p.material == part.material).ToArray();
                        Assert.That(sources.Length, Is.GreaterThan(0), group.name);
                        Assert.That(part.mesh.vertexCount, Is.EqualTo(sources.Sum(p => p.mesh.vertexCount)), group.name);
                        Assert.That(Enumerable.Range(0,part.mesh.subMeshCount).Sum(s => (long)part.mesh.GetIndexCount(s)),
                            Is.EqualTo(sources.Sum(p => Enumerable.Range(0,p.mesh.subMeshCount).Sum(s => (long)p.mesh.GetIndexCount(s)))), group.name);
                        if (inputs.Length == 1) Assert.That(part.mesh, Is.SameAs(inputs[0].mesh), group.name);
                    }
                }
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        [Test]
        public void InstancedLodCopiesKeepOriginalAttributesAndOnlyTheSelectedIndexRange()
        {
            var source = AssetDatabase.LoadAssetAtPath<Mesh>(TerritoryScaleStudyBuilder.Art + "/Unity/DressingGrassShared.asset");
            var copies = new Mesh[source.lodCount];
            var vertices = source.vertices; var normals = source.normals; var colours = source.colors;
            try
            {
                for (int level = 0; level < copies.Length; level++)
                {
                    var actual = copies[level] = TerritoryMeshLods.Get(source, level);
                    Assert.That(actual, Is.Not.SameAs(source));
                    Assert.That(TerritoryMeshLods.Get(source, level), Is.SameAs(actual));
                    Assert.That(actual.lodCount, Is.EqualTo(1));
                    Assert.That(actual.GetIndexCount(0), Is.EqualTo(source.GetIndexCount(0, level)));
                    Assert.That(actual.vertices, Is.EqualTo(vertices));
                    Assert.That(actual.normals, Is.EqualTo(normals));
                    Assert.That(actual.colors, Is.EqualTo(colours));
                }
                Assert.That(source.lodCount, Is.EqualTo(copies.Length), "Source mesh must not be changed by runtime LOD selection.");
            }
            finally { foreach (var mesh in copies) if (mesh != null) Object.DestroyImmediate(mesh); }
        }
    }
}
