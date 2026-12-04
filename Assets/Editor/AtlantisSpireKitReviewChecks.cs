using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    public static class AtlantisSpireKitReviewChecks
    {
        public static void Run()
        {
            try
            {
                VeinsRefinementBuilder.Guard(); EditorSceneManager.OpenScene(AtlantisSpireKitBuilder.ScenePath);
                TerritoryScaleStudyChecks.RunSpireKitReview();
            }
            catch (Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
        }
    }

    public static partial class TerritoryScaleStudyChecks
    {
        public static void RunSpireKitReview()
        {
            SessionState.SetBool(Key + "spirekit", true); SessionState.SetBool(Key, true); SessionState.EraseString(Key + "error");
            ShaderUtil.allowAsyncCompilation = false; EditorApplication.EnterPlaymode();
        }

        private static IEnumerator ReviewSpireKit()
        {
            try
            {
                yield return Frames(20); var camera = Camera.main;
                var roots = UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects();
                var sceneGeometry = roots.Where(r => r.name == "Candidate court" || r.name == "Existing city without old towers" || r.name == "Review water").ToArray();
                foreach (var go in sceneGeometry) go.SetActive(false);
                var main = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(AtlantisSpireKitBuilder.Prefabs + "AtlantisSpireT1.prefab"));
                var previous = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(AtlantisSpireStudyBuilder.Prefabs + "AtlantisMainSpire.prefab"));
                main.transform.position = previous.transform.position = Vector3.zero; main.SetActive(false);
                AtlantisSpireKitBuilder.SetModuleView(camera, 2400);
                yield return Shot("Palette_R24_Avorio", 1000, 1500, true); CheckKitFrame("Palette_R24_Avorio");
                previous.SetActive(false); main.SetActive(true);
                yield return Shot("Palette_R25_Acquamarina", 1000, 1500, true); CheckKitFrame("Palette_R25_Acquamarina");
                CheckKitBounds(camera, main);
                Object.Destroy(main); Object.Destroy(previous); yield return Frames(2);
                var models = AtlantisSpireKitBuilder.Read().models;
                var lineup = new GameObject("Temporary metric lineup");
                for (int i = 0; i < models.Length; i++)
                {
                    var go = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(AtlantisSpireKitBuilder.Prefabs + models[i].name + ".prefab"));
                    go.transform.SetParent(lineup.transform, false); go.transform.localPosition = new Vector3((i - 4) * 670, 0, 0);
                }
                AtlantisSpireKitBuilder.SetModuleView(camera, 2520, 0, 5);
                yield return Shot("Guglie_T1_T9_Scala_Reale", 3440, 1440, true); CheckKitFrame("Guglie_T1_T9_Scala_Reale"); CheckKitBounds(camera, lineup);
                Object.Destroy(lineup); yield return Frames(2);
                foreach (var model in models)
                {
                    var go = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(AtlantisSpireKitBuilder.Prefabs + model.name + ".prefab"));
                    go.transform.position = Vector3.zero;
                    foreach (float yaw in new[] { 0f, 180f })
                    {
                        AtlantisSpireKitBuilder.SetModuleView(camera, model.height, yaw);
                        string name = model.id + (yaw == 0 ? "_Fronte" : "_Retro");
                        yield return Shot(name, 768, 1152, true); CheckKitFrame(name); CheckKitBounds(camera, go);
                    }
                    if (model.id == "T2" || model.id == "T7" || model.id == "T8")
                    {
                        AtlantisSpireKitBuilder.SetModuleView(camera, model.height, 38, 12);
                        string name = model.id + "_TreQuarti";
                        yield return Shot(name, 1000, 1500, true); CheckKitFrame(name); CheckKitBounds(camera, go);
                    }
                    Object.Destroy(go); yield return Frames(2);
                }
                foreach (var go in sceneGeometry) go.SetActive(true);
                camera.nearClipPlane = 4; camera.farClipPlane = 150000;
                AtlantisSpireKitBuilder.SetCityView(camera, new Vector3(-6700, 5800, -7400), new Vector3(0, 600, 0), 52);
                yield return Shot("Atlantide_Kit_Montato", 1920, 1080);
                AtlantisSpireKitBuilder.SetCityView(camera, new Vector3(0, 1650, -4400), new Vector3(0, 1150, -500), 55);
                yield return Shot("Atlantide_Corte_Nuove_Guglie", 1920, 1080);
                var layout = TerritoryScaleStudyBuilder.Read();
                foreach (var size in new[] { new Vector2Int(1920, 1080), new Vector2Int(3440, 1440), new Vector2Int(640, 360) })
                {
                    camera.orthographic = false; camera.clearFlags = CameraClearFlags.Skybox;
                    camera.transform.SetPositionAndRotation(layout.shore.camera - layout.cityCentre, Quaternion.Euler(-12, layout.shore.cameraYaw, 0));
                    camera.fieldOfView = Camera.HorizontalToVerticalFieldOfView(layout.shore.horizontalFov, (float)size.x / size.y);
                    yield return Shot("Atlantide_Riva_Kit_" + size.x, size.x, size.y);
                }
                Debug.Log("ATLANTIS SPIRE KIT VISUAL CHECKS PASSED: 29 actual frames, palette comparison, nine front/back pairs, three quarter views, metric lineup and city at three shore resolutions.");
            }
            finally { SessionState.EraseBool(Key + "spirekit"); }
        }

        private static void CheckKitFrame(string name)
        {
            var image = new Texture2D(2, 2);
            try
            {
                image.LoadImage(File.ReadAllBytes(Path.Combine(Evidence, "Images", name + ".png")));
                var pixels = image.GetPixels32(); var bg = pixels[0];
                int count = pixels.Count(p => Math.Abs(p.r - bg.r) + Math.Abs(p.g - bg.g) + Math.Abs(p.b - bg.b) > 24);
                Require(count > pixels.Length * .005f && count < pixels.Length * .65f, "Empty or badly framed kit view: " + name);
            }
            finally { Object.Destroy(image); }
        }

        private static void CheckKitBounds(Camera camera, GameObject go)
        {
            foreach (var filter in go.GetComponentsInChildren<MeshFilter>())
            {
                var bounds = filter.sharedMesh.bounds;
                foreach (int x in new[] { -1, 1 }) foreach (int y in new[] { -1, 1 }) foreach (int z in new[] { -1, 1 })
                {
                    var p = camera.WorldToViewportPoint(filter.transform.TransformPoint(bounds.center + Vector3.Scale(bounds.extents, new Vector3(x, y, z))));
                    Require(p.z > camera.nearClipPlane && p.z < camera.farClipPlane && p.x > .01f && p.x < .99f && p.y > .01f && p.y < .99f, "Module cropped: " + go.name + " " + p);
                }
            }
        }
    }
}
