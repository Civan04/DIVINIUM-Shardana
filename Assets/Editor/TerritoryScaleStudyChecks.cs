using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using DiviniumShardana.Audio;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Party;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    [InitializeOnLoad]
    public static partial class TerritoryScaleStudyChecks
    {
        private const string Key = "divinium.territory.scale.review";
        private static readonly Stack<IEnumerator> stack = new Stack<IEnumerator>();
        private static double deadline;
        private static bool started;
        private static bool indexPause;
        private static string Evidence => Environment.GetCommandLineArgs().SkipWhile(a => a != "-territory-evidence").Skip(1).First();
        static TerritoryScaleStudyChecks()
        {
            EditorApplication.playModeStateChanged += Changed;
            Application.logMessageReceived += (message, trace, type) =>
            {
                if (!SessionState.GetBool(Key, false) || type != LogType.Exception) return;
                if (trace.Contains("UnityEditor.Search.SearchDatabase")) indexPause = true;
                else SessionState.SetString(Key + "error", message + "\n" + trace);
            };
        }
        public static void Run()
        {
            try
            {
                VeinsRefinementBuilder.Guard();
                ShaderUtil.allowAsyncCompilation = false;
                EditorSceneManager.OpenScene(TerritoryScaleStudyBuilder.ScenePath);
                TerritoryScaleStudyBuilder.Audit(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
                SessionState.SetBool(Key, true); SessionState.EraseString(Key + "error"); EditorApplication.EnterPlaymode();
            }
            catch (Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
        }
        private static void Changed(PlayModeStateChange state)
        {
            if (!SessionState.GetBool(Key, false)) return;
            if (state == PlayModeStateChange.EnteredPlayMode)
            { started = false; deadline = EditorApplication.timeSinceStartup + 700; EditorApplication.update += Tick; }
            if (state != PlayModeStateChange.EnteredEditMode) return;
            SessionState.SetBool(Key, false); string error = SessionState.GetString(Key + "error", "");
            Debug.Log(error.Length == 0 ? "TERRITORY SCALE PLAY MODE PASSED" : "TERRITORY SCALE PLAY MODE FAILED: " + error);
            EditorApplication.Exit(error.Length == 0 ? 0 : 1);
        }
        private static void Tick()
        {
            try
            {
                ShaderUtil.allowAsyncCompilation = false;
                if (indexPause) { indexPause = false; EditorApplication.isPaused = false; }
                Require(EditorApplication.timeSinceStartup < deadline, "Review timed out.");
                Require(SessionState.GetString(Key + "error", "").Length == 0, SessionState.GetString(Key + "error", ""));
                if (!started) { started = true; stack.Clear(); stack.Push(Review()); }
                if (stack.Count > 0)
                {
                    var r = stack.Peek();
                    if (!r.MoveNext()) (stack.Pop() as IDisposable)?.Dispose(); else if (r.Current is IEnumerator child) stack.Push(child);
                    return;
                }
            }
            catch (Exception error) { SessionState.SetString(Key + "error", error.ToString()); while (stack.Count > 0) (stack.Pop() as IDisposable)?.Dispose(); }
            EditorApplication.update -= Tick; EditorApplication.ExitPlaymode();
        }
        private static void Require(bool value, string message) { if (!value) throw new InvalidOperationException(message); }
        private static IEnumerator Frames(int count) { while (count-- > 0) yield return null; }
        private static IEnumerator Review()
        {
            Directory.CreateDirectory(Path.Combine(Evidence, "Images"));
            if (SessionState.GetBool(Key + "urban", false))
            { yield return ReviewUrban(); yield break; }
            if (SessionState.GetBool(Key + "massing", false))
            { yield return ReviewMassing(); yield break; }
            if (SessionState.GetBool(Key + "spirekit", false))
            { yield return ReviewSpireKit(); yield break; }
            if (SessionState.GetBool(Key + "spire", false))
            { yield return ReviewSpire(); yield break; }
            if (SessionState.GetBool(Key + "city", false))
            { yield return ReviewCity(); yield break; }
            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().path == TerritoryScaleStudyBuilder.ShrubScenePath)
            { yield return ReviewShrubProposals(); yield break; }
            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().path == MariErmiFoliageShrubStudy.ScenePath)
            { yield return ReviewFoliageShrub(); yield break; }
            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().path == MariErmiVillagePropsStudy.ScenePath)
            { yield return ReviewVillageProps(); yield break; }
            yield return Frames(20);
            var data = TerritoryScaleStudyBuilder.Read(); var review = Object.FindFirstObjectByType<TerritoryScaleStudy>();
            var camera = review.StudyCamera; var rig = camera.GetComponent<ZoneCameraController>();
            if (Environment.GetCommandLineArgs().Contains("-territory-coast-only"))
            {
                review.ShowVillage(); yield return Frames(25);
                yield return ReviewCoast(review, data, rig); yield break;
            }
            if (Environment.GetCommandLineArgs().Contains("-territory-furnishing-only"))
            {
                review.ShowVillage(); yield return Frames(25);
                yield return ReviewVillageFurnishing(review, data, rig); yield break;
            }
            Require(Object.FindFirstObjectByType<GameSaveSession>() == null, "Study must not create a campaign save session.");
            Require(data.tiles.Length > 100 && data.horizontalMetresPerUnit == 1, "Missing metric regional terrain.");
            Require(Object.FindObjectsByType<CompanionFollower>(FindObjectsSortMode.None).Length == 1, "Duplicate companion.");
            Require(Object.FindObjectsByType<WorldFootstepAudio>(FindObjectsSortMode.None).All(f => f.GetComponentInParent<CompanionFollower>() == null || !f.EmitsFootsteps), "Companion emits footsteps.");
            if (!Environment.GetCommandLineArgs().Contains("-territory-landscape-only"))
            {
                review.ShowShore(); yield return Frames(10);
                foreach (var spire in data.spires)
                    if (Physics.Raycast(camera.transform.position, (spire.position + Vector3.up * spire.height - camera.transform.position).normalized, out var obstruction, 80))
                        Require(!data.shore.outlets.Any(o => obstruction.transform.IsChildOf(GameObject.Find(o.id).transform)), "Outlet obstructs the city panorama.");
                foreach (var viewport in new[] { new Vector2Int(1920, 1080), new Vector2Int(3440, 1440), new Vector2Int(640, 360) })
                {
                    yield return Shot("Riva_Atlantide_2400_" + viewport.x, viewport.x, viewport.y);
                    foreach (var surface in data.city.Where(s => s.kind == "city_platform")) foreach (var p in surface.vertices)
                    {
                        var at = p; at.y = data.platformHeight; var v = camera.WorldToViewportPoint(at);
                        Require(v.z > review.DistantCamera.nearClipPlane && v.z < review.DistantCamera.farClipPlane && v.x > .01f && v.x < .99f,
                            "Platform clipped in shore view: " + surface.id + " " + v);
                    }
                    foreach (var spire in data.spires)
                    {
                        var v = camera.WorldToViewportPoint(spire.position + Vector3.up * spire.height);
                        Require(v.z > 0 && v.x > 0 && v.x < 1 && v.y > 0 && v.y < 1, "Spire peak cropped: " + spire.id + " " + v);
                    }
                }
                review.SetMainSpireHeight(1200); yield return Shot("Riva_Confronto_Guglie_1200", 1920, 1080);
                review.SetMainSpireHeight(2400); review.ShowRegion(); yield return Shot("Territorio_Regionale_1a1", 1920, 1080);
                review.ShowVillage(); yield return Frames(25);
                Require(Vector3.Distance(review.Player.transform.position, data.villageArrival) < .6f, "Player did not arrive outdoors at the village.");
                yield return Shot("Mari_Ermi_Scala_Personaggio", 1920, 1080);
                yield return Shot("Mari_Ermi_Scala_Personaggio_640", 640, 360);
                var motor = review.Player; motor.enabled = false; Vector3 start = motor.transform.position;
                for (int i = 0; i < 100; i++) { motor.SimulateMovement(Vector2.up, false, .02f); yield return null; }
                Require(Vector3.Distance(start, motor.transform.position) > 3, "Player cannot traverse the village arrival.");
                var follower = Object.FindFirstObjectByType<CompanionFollower>();
                Require(follower.IsFollowing && Vector3.Distance(follower.transform.position, motor.transform.position) < 4, "Jonah does not follow.");
                motor.enabled = true; yield return Shot("Mari_Ermi_Cammino", 1920, 1080);
                yield return ReviewDressing(review, data, rig);
                yield return ReviewVillage(review, data, rig);
                yield return ReviewVillageLife(review, data, rig);
            }
            review.ShowVillage(); yield return Frames(25);
            yield return ReviewLandscape(review, rig);
            rig.enabled = false; camera.GetComponent<OpenZoneCameraOrbit>().enabled = false;
            camera.fieldOfView = 55; camera.transform.position = new Vector3(90, 130, -165); camera.transform.LookAt(new Vector3(-3, 9, 0));
            yield return Shot("Mari_Ermi_Pianta_3D", 1920, 1080);
            review.GetComponent<TerritoryLandscapeAtmosphere>().ApplyView(0);
            camera.transform.position = data.cityCentre + new Vector3(3000, 11000, -8500); camera.transform.LookAt(data.cityCentre + Vector3.up * 400);
            yield return Shot("Atlantide_Anelli_Satelliti", 1920, 1080);
            var mouth = data.shore.outlets[1]; var outward = Quaternion.Euler(0, mouth.yaw, 0) * Vector3.forward;
            camera.transform.position = mouth.position + outward * 19 + Vector3.up * 3.5f;
            camera.transform.LookAt(mouth.position + Vector3.up * 1.5f);
            yield return Shot("Atlantide_Scarichi_AnelloEsterno", 1920, 1080);
            Require(data.shore.outlets.All(o => Vector3.Distance(o.position, data.shore.origin) > 1000), "Outlets must not occupy the shore.");
            review.ShowVillage(); yield return Frames(5);
            Debug.Log(Environment.GetCommandLineArgs().Contains("-territory-landscape-only")
                ? "TERRITORY LANDSCAPE/FINAL VIEWS PASSED: instanced forest, gradual haze, visible skyline, three viewport sizes and city/outlet views; no campaign save session."
                : "TERRITORY GEOMETRY/PLAY CHECKS PASSED: r8 platforms in frame, spire peaks not cropped, three sizes, fifteen approved buildings, traversal, one follower without footsteps; no campaign save session.");
        }
        private static IEnumerator Shot(string name, int width, int height, bool allowSimpleControl = false)
        {
            var type = typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView"); var window = EditorWindow.GetWindow(type);
            type.GetMethod("SetCustomResolution", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                .Invoke(window, new object[] { new Vector2(width, height), "Metric study " + width + "x" + height });
            window.Focus(); window.Repaint();
            double until = EditorApplication.timeSinceStartup + 90;
            while (Screen.width != width || Screen.height != height)
            { Require(EditorApplication.timeSinceStartup < until, "Viewport did not settle."); window.Repaint(); yield return null; }
            string path = Path.Combine(Evidence, "Images", name + ".png");
            while (true)
            {
                yield return Frames(12);
                if (File.Exists(path)) File.Delete(path);
                ScreenCapture.CaptureScreenshot(path);
                while (!File.Exists(path)) { Require(EditorApplication.timeSinceStartup < until, "Capture was not written."); yield return null; }
                var image = new Texture2D(2, 2); bool compiling;
                try
                {
                    image.LoadImage(File.ReadAllBytes(path)); var pixels = image.GetPixels32();
                    Require(image.width == width && image.height == height, "Wrong screenshot dimensions.");
                    Require(pixels.Count(p => p.r > 245 && p.b > 245 && p.g < 12) < 30, "Missing shader in screenshot.");
                    compiling = pixels.Count(p => p.r < 8 && p.g > 130 && p.b > 130) >= 30;
                    if (!allowSimpleControl && !compiling)
                        Require(pixels.Select(p => (p.r / 12) * 400 + (p.g / 12) * 20 + p.b / 12).Distinct().Count() > 20, "Blank or nearly blank frame: " + name);
                }
                finally { Object.Destroy(image); }
                if (!compiling) break;
                Require(EditorApplication.timeSinceStartup < until, "Shader compilation placeholder persisted in screenshot: " + name);
            }
        }
    }
}
