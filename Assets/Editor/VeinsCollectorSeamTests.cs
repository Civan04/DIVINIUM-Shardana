using System;
using System.IO;
using System.Linq;
using DiviniumShardana.Gameplay;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor.Tests
{
    public sealed class VeinsCollectorSeamTests
    {
        private static readonly Vector3 Offset = new Vector3(1100, 0, 1100);

        [TestCase(-1f)] [TestCase(0f)] [TestCase(1.5f)] [TestCase(2.5f)]
        public void RetiredEastShortcutIsSolidInsteadOfAnOpeningIntoTheVoid(float height)
        {
            var root = Instantiate("VeinsCollectorShell", new Vector3(-6, -1.5f, -10));
            try
            {
                foreach (float z in new[]{12.25f, 13f, 13.75f})
                    Assert.That(Hit(root, new Vector3(20.5f, height, z), Vector3.right, 3), Is.True,
                        "Unsealed former shortcut at height " + height + ", z " + z);
            }
            finally { Object.DestroyImmediate(root); }
        }

        [TestCase("VeinsPatrolConnector", -18, -1.5f, -23, -6.605f, -5.25f)]
        [TestCase("VeinsColonyWestRamp", -31, -3, 1, -6.605f, 4)]
        [TestCase("VeinsColonyReturn", -31, -3, 1, 0, 14.605f)]
        [TestCase("VeinsReserveRamp", 2, -3, -31, 8, -10.605f)]
        [TestCase("VeinsDryStoreHall", 2, -3, -31, 22.605f, -6)]
        [TestCase("VeinsPressureEntry", 22, -1.5f, 2, 22.605f, 8)]
        [TestCase("VeinsObservation", 2, -3, -31, 16, 14.605f)]
        public void CorridorRoofReachesTheCollectorWallWithoutAnAirSlit(string model, float x, float y, float z, float sampleX, float sampleZ)
        {
            var root = Instantiate(model, new Vector3(x, y, z));
            try
            {
                Assert.That(Hit(root, new Vector3(sampleX, 10, sampleZ), Vector3.down, 8.5f), Is.True,
                    model + " roof stops short of its Collector joint.");
            }
            finally { Object.DestroyImmediate(root); }
        }

        [TestCase(14.8f, -1f, 14.6f)] [TestCase(-10.8f, 1f, -10.6f)]
        public void UpperCollectorEndWallSpansTheSameThicknessAsThePortalFrame(float start, float direction, float expected)
        {
            var root = Instantiate("VeinsCollectorShell", new Vector3(-6, -1.5f, -10));
            try
            {
                var ray = new Ray(Offset + new Vector3(8, 4, start), Vector3.forward * direction);
                var hits = root.GetComponentsInChildren<MeshCollider>().Select(c => c.Raycast(ray, out var hit, 1) ? hit : default)
                    .Where(h => h.collider != null).OrderBy(h => h.distance).ToArray();
                Assert.That(hits, Is.Not.Empty);
                Assert.That(hits[0].point.z - Offset.z, Is.EqualTo(expected).Within(.001f));
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static GameObject Instantiate(string name, Vector3 position)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(VeinsDungeonBuilder.Prefabs + "/" + name + ".prefab");
            Assert.That(prefab, Is.Not.Null);
            var root = Object.Instantiate(prefab); root.transform.position = Offset + position;
            Physics.SyncTransforms(); return root;
        }
        private static bool Hit(GameObject root, Vector3 position, Vector3 direction, float distance) =>
            root.GetComponentsInChildren<MeshCollider>().Any(c => c.Raycast(new Ray(Offset + position, direction), out _, distance));

        public static void CaptureInIsolatedProject() => Capture(false);
        public static void PrepareInIsolatedProject() => Capture(true);
        private static void Capture(bool refreshCollision)
        {
            try
            {
                VeinsRefinementBuilder.Guard();
                var scene=EditorSceneManager.OpenScene(VeinsDungeonBuilder.ScenePath);
                if(refreshCollision)
                {
                    var branches=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).Single(t=>t.name==VeinsBranchesBuilder.RootName);
                    VeinsBranchesBuilder.RefreshObservationCollision(branches);AssetDatabase.SaveAssets();
                }
                var root = new GameObject("Collector seam inspection camera");
                var camera = root.AddComponent<Camera>(); camera.fieldOfView = 62;
                camera.nearClipPlane = .05f; camera.farClipPlane = 150;
                var target = new RenderTexture(1280, 720, 24); camera.targetTexture = target;
                Directory.CreateDirectory("Library/CollectorSeams");
                var points = new[]{
                    ("RetiredEast", new Vector3(18,1,9), new Vector3(22.3f,.4f,13)),
                    ("WestColony", new Vector3(-2,1.1f,1), new Vector3(-6.6f,1.6f,4)),
                    ("NorthReturn", new Vector3(4,1.2f,10), new Vector3(0,2.1f,14.6f)),
                    ("SouthReserve", new Vector3(12,1.2f,-6), new Vector3(8,1.8f,-10.6f)),
                    ("EastStore", new Vector3(18,1.2f,-2), new Vector3(22.6f,1.8f,-6)),
                    ("EastGallery", new Vector3(18,1.2f,4), new Vector3(22.6f,1.8f,8)),
                    ("Observation", new Vector3(15,1.5f,11), new Vector3(16,3.2f,14.6f))};
                foreach(var p in points)
                {
                    camera.transform.position=p.Item2; camera.transform.LookAt(p.Item3);
                    camera.Render(); var previous=RenderTexture.active; RenderTexture.active=target;
                    var image=new Texture2D(1280,720,TextureFormat.RGB24,false);
                    image.ReadPixels(new Rect(0,0,1280,720),0,0);image.Apply();RenderTexture.active=previous;
                    File.WriteAllBytes("Library/CollectorSeams/"+p.Item1+".png",image.EncodeToPNG());Object.DestroyImmediate(image);
                }
                camera.targetTexture=null;target.Release();Object.DestroyImmediate(target);Object.DestroyImmediate(root);
                Debug.Log("COLLECTOR SEAM DIAGNOSTICS CAPTURED: seven exterior joint views; not a gameplay test.");
                EditorApplication.Exit(0);
            }
            catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
        }
    }
}
