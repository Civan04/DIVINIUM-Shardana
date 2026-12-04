using System;
using System.Collections;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    public static class AtlantisMassingReviewChecks
    {
        public static void Run()
        {
            try
            {
                VeinsRefinementBuilder.Guard(); EditorSceneManager.OpenScene(AtlantisMassingBuilder.ScenePath);
                TerritoryScaleStudyChecks.RunMassingReview();
            }
            catch (Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
        }
    }

    public static partial class TerritoryScaleStudyChecks
    {
        public static void RunMassingReview()
        {
            SessionState.SetBool(Key + "massing", true); SessionState.SetBool(Key, true); SessionState.EraseString(Key + "error");
            ShaderUtil.allowAsyncCompilation = false; EditorApplication.EnterPlaymode();
        }
        private static IEnumerator ReviewMassing()
        {
            try
            {
                yield return Frames(20); var camera = Camera.main;
                var roots = UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects();
                var reference = roots.Single(r => r.name == "R25 reference"); var candidate = roots.Single(r => r.name == "R26 candidate");
                foreach (string view in new[] { "Corte", "Insieme", "Bordi" })
                {
                    if (view == "Corte") AtlantisSpireKitBuilder.SetCityView(camera, new Vector3(0, 1650, -4400), new Vector3(0, 1150, -500), 55);
                    else if (view == "Insieme") AtlantisSpireKitBuilder.SetCityView(camera, new Vector3(-6700, 5800, -7400), new Vector3(0, 600, 0), 52);
                    else AtlantisSpireKitBuilder.SetCityView(camera, new Vector3(0, 1000, -3400), new Vector3(0, 180, -1750), 58);
                    candidate.SetActive(false); reference.SetActive(true); yield return Shot(view + "_R25", 1920, 1080);
                    reference.SetActive(false); candidate.SetActive(true); yield return Shot(view + "_R26", 1920, 1080);
                }
                AtlantisSpireKitBuilder.SetCityView(camera, new Vector3(0, 8500, 0), new Vector3(0, 0, 0), 58);
                yield return Shot("Pianta_Due_Anelli_R26", 1920, 1080);
                var r = AtlantisMassingBuilder.Read().rings;
                AtlantisSpireKitBuilder.SetCityView(camera, new Vector3(r.inner.outerBase + 450, 470, -300), new Vector3(r.inner.outerBase - 100, 175, 0), 48);
                yield return Shot("Sezione_Visibile_Bordo_Inclinato", 1600, 1000);
                var low = AtlantisMassingBuilder.Read().lowTowers[0];
                AtlantisSpireKitBuilder.SetCityView(camera, new Vector3(low.x + 450, 420, low.z - 600), new Vector3(low.x, 170, low.z), 50);
                yield return Shot("Torre_Bassa_Anello_Esterno", 1600, 1000);
                var layout = TerritoryScaleStudyBuilder.Read();
                foreach (var size in new[] { new Vector2Int(1920, 1080), new Vector2Int(3440, 1440), new Vector2Int(640, 360) })
                {
                    camera.transform.SetPositionAndRotation(layout.shore.camera - layout.cityCentre, Quaternion.Euler(-12, layout.shore.cameraYaw, 0));
                    camera.fieldOfView = Camera.HorizontalToVerticalFieldOfView(layout.shore.horizontalFov, (float)size.x / size.y);
                    yield return Shot("Riva_Masse_R26_" + size.x, size.x, size.y);
                }
                Object.FindFirstObjectByType<Light>().transform.rotation = Quaternion.Euler(35, 315, 0);
                AtlantisSpireKitBuilder.SetCityView(camera, new Vector3(6200, 5500, 6500), new Vector3(0, 700, 0), 55);
                yield return Shot("Retro_Masse_Luce_Opposta", 1920, 1080);
                Debug.Log("ATLANTIS MASSING VISUAL CHECKS PASSED: thirteen actual views, three matched before/after pairs, ring profile, outer tower, top, opposite light and three shore resolutions.");
            }
            finally { SessionState.EraseBool(Key + "massing"); }
        }
    }
}
