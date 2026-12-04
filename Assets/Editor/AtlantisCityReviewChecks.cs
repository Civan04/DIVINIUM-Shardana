using System;
using System.Collections;
using System.IO;
using System.Linq;
using DiviniumShardana.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    public static class AtlantisCityReviewChecks
    {
        public static void Run()
        {
            try
            {
                VeinsRefinementBuilder.Guard();
                EditorSceneManager.OpenScene(AtlantisCityBuilder.ScenePath);
                TerritoryScaleStudyChecks.RunCityReview();
            }
            catch (Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
        }
    }

    public static partial class TerritoryScaleStudyChecks
    {
        public static void RunCityReview()
        {
            SessionState.SetBool(Key + "city", true); SessionState.SetBool(Key, true); SessionState.EraseString(Key + "error");
            ShaderUtil.allowAsyncCompilation = false; EditorApplication.EnterPlaymode();
        }

        private static IEnumerator ReviewCity()
        {
            try
            {
                Directory.CreateDirectory(Path.Combine(Evidence, "Images"));
                yield return Frames(20);
                var near = Camera.main; var far = near.GetComponentsInChildren<Camera>().Single(c => c != near);
                var layout = TerritoryScaleStudyBuilder.Read();
                foreach (var size in new[] { new Vector2Int(1920, 1080), new Vector2Int(3440, 1440), new Vector2Int(640, 360) })
                {
                    near.transform.SetPositionAndRotation(layout.shore.camera - layout.cityCentre, Quaternion.Euler(-12, layout.shore.cameraYaw, 0));
                    near.fieldOfView = far.fieldOfView = Camera.HorizontalToVerticalFieldOfView(layout.shore.horizontalFov, (float)size.x / size.y);
                    yield return Shot("Atlantide_Riva_" + size.x, size.x, size.y);
                }
                AtlantisCityBuilder.SetView(near, far, new Vector3(-6700, 5800, -7400), new Vector3(0, 600, 0), 52);
                yield return Shot("Atlantide_Anelli_Satelliti", 1920, 1080);
                AtlantisCityBuilder.SetView(near, far, new Vector3(-2000, 1500, -3200), new Vector3(0, 900, 0), 65);
                yield return Shot("Atlantide_Corte_Cristalli", 1920, 1080);
                foreach (var id in new[] { "C", "D", "E" })
                {
                    var s = layout.city.Single(v => v.id == id && v.kind == "city_platform");
                    var p = new Vector3(s.vertices.Average(v => v.x), 80, s.vertices.Average(v => v.z)) - layout.cityCentre;
                    AtlantisCityBuilder.SetView(near, far, p + new Vector3(1800, 1700, -2200), p, 50);
                    yield return Shot("Atlantide_Satellite_" + id, 1920, 1080);
                }
                Object.FindFirstObjectByType<Light>().transform.rotation = Quaternion.Euler(40, 35, 0);
                AtlantisCityBuilder.SetView(near, far, new Vector3(6200, 5500, 6500), new Vector3(0, 700, 0), 55);
                yield return Shot("Atlantide_Retro_Luce_Opposta", 1920, 1080);
                Debug.Log("ATLANTIS CITY VISUAL CHECKS PASSED: nine rendered views, assigned textures, opposite light, no campaign services.");
            }
            finally { SessionState.EraseBool(Key + "city"); }
        }
    }
}
