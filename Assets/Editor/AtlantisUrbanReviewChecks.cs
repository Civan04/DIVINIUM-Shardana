using System;
using System.Collections;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    public static class AtlantisUrbanReviewChecks
    {
        public static void Run()
        {
            try
            {
                VeinsRefinementBuilder.Guard(); EditorSceneManager.OpenScene(AtlantisUrbanBuilder.ScenePath);
                TerritoryScaleStudyChecks.RunUrbanReview();
            }
            catch (Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
        }
    }

    public static partial class TerritoryScaleStudyChecks
    {
        public static void RunUrbanReview()
        {
            SessionState.SetBool(Key + "urban", true); SessionState.SetBool(Key, true); SessionState.EraseString(Key + "error");
            ShaderUtil.allowAsyncCompilation = false; EditorApplication.EnterPlaymode();
        }
        private static IEnumerator ReviewUrban()
        {
            try
            {
                yield return Frames(20); var camera = Camera.main; var data = AtlantisUrbanBuilder.Read();
                var roots = UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects();
                var reference = roots.Single(r => r.name == "R26 reference"); var candidate = roots.Single(r => r.name == "R27 candidate");
                var stage = roots.Single(r => r.name == "Prototype stage"); var water = roots.Single(r => r.name == "Review water");
                candidate.SetActive(false); reference.SetActive(false); water.SetActive(false); stage.SetActive(true);
                camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(.72f, .78f, .8f);
                camera.nearClipPlane = 1; camera.farClipPlane = 5000;
                var models = stage.transform.Cast<Transform>().ToArray();
                for (int i = 0; i < models.Length; i++)
                {
                    foreach (var model in models) model.gameObject.SetActive(false);
                    var go = models[i].gameObject; go.SetActive(true); go.transform.localPosition = Vector3.zero;
                    camera.transform.position = new Vector3(270, 180, -330); camera.transform.LookAt(new Vector3(0, 45, 0)); camera.fieldOfView = 42;
                    yield return Shot("Prototipo_" + (i + 1) + "_Fronte", 1600, 1000, true); CheckKitFrame("Prototipo_" + (i + 1) + "_Fronte"); CheckKitBounds(camera, go);
                    camera.transform.position = new Vector3(-240, 175, 300); camera.transform.LookAt(new Vector3(0, 43, 0));
                    yield return Shot("Prototipo_" + (i + 1) + "_Retro", 1600, 1000, true); CheckKitFrame("Prototipo_" + (i + 1) + "_Retro"); CheckKitBounds(camera, go);
                    if (i == 2)
                    {
                        camera.transform.position = new Vector3(0, 330, -30); camera.transform.LookAt(new Vector3(0, 15, 0)); camera.fieldOfView = 48;
                        yield return Shot("Corte_Aperta_Dall_Alto", 1600, 1000, true); CheckKitFrame("Corte_Aperta_Dall_Alto"); CheckKitBounds(camera, go);
                    }
                    go.transform.localPosition = new Vector3((i - 1) * 340, 0, 0);
                }
                foreach (var model in models) model.gameObject.SetActive(true);
                camera.transform.position = new Vector3(0, 250, -800); camera.transform.LookAt(new Vector3(0, 40, 0)); camera.fieldOfView = 36;
                yield return Shot("Tre_Prototipi_Urbani", 3440, 1440, true); CheckKitFrame("Tre_Prototipi_Urbani"); CheckKitBounds(camera, stage);
                stage.SetActive(false); water.SetActive(true); camera.nearClipPlane = 4; camera.farClipPlane = 150000;
                var q = data.outer[0]; var normal = new Vector3(q.x, 0, q.z).normalized; var tangent = new Vector3(-normal.z, 0, normal.x);
                var p = data.inner.Single(p => p.id == "I5");
                foreach (string view in new[] { "Corte", "Quartiere", "Padiglione" })
                {
                    if (view == "Corte") AtlantisSpireKitBuilder.SetCityView(camera, new Vector3(0, 1650, -4400), new Vector3(0, 1150, -500), 55);
                    else if (view == "Quartiere") AtlantisSpireKitBuilder.SetCityView(camera, new Vector3(q.x, 424, q.z) + normal * 700 + tangent * 350, new Vector3(q.x, 70, q.z), 52);
                    else AtlantisSpireKitBuilder.SetCityView(camera, new Vector3(p.x + 160, 426, p.z - 650), new Vector3(p.x, 180, p.z), 48);
                    candidate.SetActive(false); reference.SetActive(true); yield return Shot(view + "_R26", 1920, 1080);
                    reference.SetActive(false); candidate.SetActive(true); yield return Shot(view + "_R27", 1920, 1080);
                }
                AtlantisSpireKitBuilder.SetCityView(camera, new Vector3(0, 8500, 0), Vector3.zero, 58);
                yield return Shot("Pianta_Urbana_R27", 1920, 1080);
                var layout = TerritoryScaleStudyBuilder.Read();
                foreach (var size in new[] { new Vector2Int(1920, 1080), new Vector2Int(3440, 1440), new Vector2Int(640, 360) })
                {
                    camera.transform.SetPositionAndRotation(layout.shore.camera - layout.cityCentre, Quaternion.Euler(-12, layout.shore.cameraYaw, 0));
                    camera.fieldOfView = Camera.HorizontalToVerticalFieldOfView(layout.shore.horizontalFov, (float)size.x / size.y);
                    yield return Shot("Riva_Urbana_R27_" + size.x, size.x, size.y);
                }
                Object.FindFirstObjectByType<Light>().transform.rotation = Quaternion.Euler(35, 315, 0);
                AtlantisSpireKitBuilder.SetCityView(camera, new Vector3(6200, 5500, 6500), new Vector3(0, 700, 0), 55);
                yield return Shot("Retro_Urbano_Luce_Opposta", 1920, 1080);
                Debug.Log("ATLANTIS URBAN VISUAL CHECKS PASSED: nineteen actual frames, three front/back prototype pairs, courtyard top, shared lineup, three city comparisons, top, opposite light and three shore resolutions.");
            }
            finally { SessionState.EraseBool(Key + "urban"); }
        }
    }
}
