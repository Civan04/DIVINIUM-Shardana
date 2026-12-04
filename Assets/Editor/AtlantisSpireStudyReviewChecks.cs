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
    public static class AtlantisSpireStudyReviewChecks
    {
        public static void Run()
        {
            try
            {
                VeinsRefinementBuilder.Guard(); EditorSceneManager.OpenScene(AtlantisSpireStudyBuilder.ScenePath);
                TerritoryScaleStudyChecks.RunSpireReview();
            }
            catch (Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
        }
    }

    public static partial class TerritoryScaleStudyChecks
    {
        public static void RunSpireReview()
        {
            SessionState.SetBool(Key + "spire", true); SessionState.SetBool(Key, true); SessionState.EraseString(Key + "error");
            ShaderUtil.allowAsyncCompilation = false; EditorApplication.EnterPlaymode();
        }

        private static IEnumerator ReviewSpire()
        {
            try
            {
                yield return Frames(20); var camera = Camera.main;
                var roots = UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects();
                var candidate = roots.Single(r => r.name == "AtlantisMainSpire");
                var previous = roots.Single(r => r.name == "AtlantisPreviousSpire");
                AtlantisSpireStudyBuilder.SetView(camera, 0, 5);
                yield return Shot("Guglia_Nuova_Fronte", 1000, 1500, true); CheckSpireFrame("Guglia_Nuova_Fronte");
                candidate.SetActive(false); previous.SetActive(true);
                yield return Shot("Guglia_Precedente_Fronte", 1000, 1500, true); CheckSpireFrame("Guglia_Precedente_Fronte");
                previous.SetActive(false); candidate.SetActive(true);
                AtlantisSpireStudyBuilder.SetView(camera, 38, 12);
                yield return Shot("Guglia_Nuova_TreQuarti", 1000, 1500, true); CheckSpireFrame("Guglia_Nuova_TreQuarti");
                AtlantisSpireStudyBuilder.SetView(camera, 180, 8);
                yield return Shot("Guglia_Nuova_Retro", 1000, 1500, true); CheckSpireFrame("Guglia_Nuova_Retro");
                AtlantisSpireStudyBuilder.SetView(camera, 90, 8);
                yield return Shot("Guglia_Nuova_Fianco", 1000, 1500, true); CheckSpireFrame("Guglia_Nuova_Fianco");
                AtlantisSpireStudyBuilder.SetView(camera, 28, 16, 400);
                camera.transform.position += new Vector3(0, -900, 0);
                yield return Shot("Guglia_Basamento", 1600, 1000, true); CheckSpireFrame("Guglia_Basamento", true);
                foreach (var size in new[] { new Vector2Int(1920, 1080), new Vector2Int(3440, 1440), new Vector2Int(640, 360) })
                {
                    AtlantisSpireStudyBuilder.SetView(camera, 0, 5);
                    yield return Shot("Guglia_Viewport_" + size.x, size.x, size.y, true); CheckSpireFrame("Guglia_Viewport_" + size.x);
                }
                var renderers = candidate.GetComponentsInChildren<MeshRenderer>();
                var clay = new Material(Shader.Find("Universal Render Pipeline/Lit")); clay.color = new Color(.7f, .7f, .7f);
                foreach (var renderer in renderers) renderer.material = clay;
                AtlantisSpireStudyBuilder.SetView(camera, 38, 12);
                Object.FindFirstObjectByType<Light>().transform.rotation = Quaternion.Euler(35, 315, 0);
                yield return Shot("Guglia_Volumi_Luce_Opposta", 1000, 1500, true); CheckSpireFrame("Guglia_Volumi_Luce_Opposta");
                Object.Destroy(clay);
                Debug.Log("ATLANTIS SPIRE VISUAL CHECKS PASSED: ten actual rendered views, matched before/after, front/side/back, base and opposite light.");
            }
            finally { SessionState.EraseBool(Key + "spire"); }
        }

        private static void CheckSpireFrame(string name, bool detail = false)
        {
            var texture = new Texture2D(2, 2);
            try
            {
                texture.LoadImage(File.ReadAllBytes(Path.Combine(Evidence, "Images", name + ".png")));
                var pixels = texture.GetPixels32(); var background = pixels[0];
                bool Foreground(Color32 c) => Math.Abs(c.r - background.r) + Math.Abs(c.g - background.g) + Math.Abs(c.b - background.b) > 24;
                int count = pixels.Count(Foreground);
                Require(count > pixels.Length * .005f && count < pixels.Length * .6f, "Empty or badly framed spire: " + name);
                if (!detail) Require(!Enumerable.Range(0, texture.width).Any(x => Foreground(pixels[x]) || Foreground(pixels[(texture.height - 1) * texture.width + x])), "Spire vertically cropped: " + name);
            }
            finally { Object.Destroy(texture); }
        }
    }
}
