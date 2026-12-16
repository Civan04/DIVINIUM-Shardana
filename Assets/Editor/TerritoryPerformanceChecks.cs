using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using DiviniumShardana.Dialogue;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Mapping;
using DiviniumShardana.Party;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Story;
using DiviniumShardana.World;
using Unity.Profiling;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    [InitializeOnLoad]
    public static class TerritoryPerformanceChecks
    {
        private const string Key = "divinium.territory.performance.";
        private static readonly FieldInfo Storage = typeof(GameSaveManager).GetField("storageOverride", BindingFlags.NonPublic | BindingFlags.Static);
        private static readonly Stack<IEnumerator> Stack = new Stack<IEnumerator>();
        private static double deadline;
        private static bool started;
        private static Report report;
        [Serializable] public sealed class Sample
        {
            public string view, variant;
            public double frameMedianMs, frameP95Ms, mainThreadMs, renderThreadMs;
            public int batches, triangles, vertices;
        }
        [Serializable] public sealed class MeshCost { public string asset; public long triangles; public int instances; }
        [Serializable] public sealed class Report
        {
            public string scope = "In-place Editor Play Mode, fixed camera views, uncapped, private save fixture; not standalone player FPS.";
            public string gpu, api;
            public int renderers, colliders, forests, trees, grassChunks, grassInstances;
            public long allocatedMemory;
            public List<MeshCost> meshes = new List<MeshCost>();
            public List<Sample> samples = new List<Sample>();
        }
        static TerritoryPerformanceChecks() { EditorApplication.playModeStateChanged += Changed; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void RestoreStorage()
        {
            if (!SessionState.GetBool(Key + "running", false)) return;
            Storage.SetValue(null, new GameSaveStorage(SessionState.GetString(Key + "directory", "")));
            GameSaveManager.ActiveSlotIndex = 0;
        }
        public static void Run()
        {
            if (!Application.isBatchMode) throw new InvalidOperationException("Batch mode required.");
            SessionState.SetBool(Key + "running", true); SessionState.EraseString(Key + "error");
            SessionState.SetInt(Key + "slot", GameSaveManager.ActiveSlotIndex);
            SessionState.SetInt(Key + "vsync", QualitySettings.vSyncCount);
            SessionState.SetInt(Key + "shadows", (int)QualitySettings.shadows);
            var directory = Path.Combine(Path.GetTempPath(), "divinium-territory-performance-" + Guid.NewGuid().ToString("N"));
            SessionState.SetString(Key + "directory", directory); Storage.SetValue(null, new GameSaveStorage(directory));
            var data = GameSaveManager.CreateNewGame(0, ChapterOneTerritoryBuilder.SceneName, "Mari Ermi", ChapterOneTerritoryBuilder.VillageArrival);
            data.unlockedFlags.AddRange(new[] { GameProgressFlags.VeinsCleared.ToLowerInvariant(), GameProgressFlags.LogoShown.ToLowerInvariant(), GameProgressFlags.JonahJoined.ToLowerInvariant() });
            foreach (var id in new[] { "gf01_house_sighted", "gf01_territory_village_arrival" })
                data.customData.Add(new SaveKeyValue { key = "dialogue.completed." + id, value = "1" });
            data.party.members.AddRange(new[] { "kaelo", "jonah" }.Select(id => new PartyMemberSaveData { characterId = id, level = 4, currentHealth = 50, isAvailable = true }));
            data.party.activeCharacterIds.AddRange(new[] { "kaelo", "jonah" });
            if (!GameSaveManager.Save(data)) throw new InvalidOperationException("Private performance fixture failed.");
            EditorSceneManager.OpenScene(ChapterOneTerritoryBuilder.ScenePath);
            EditorApplication.EnterPlaymode();
        }
        private static void Changed(PlayModeStateChange state)
        {
            if (!SessionState.GetBool(Key + "running", false)) return;
            if (state == PlayModeStateChange.EnteredPlayMode)
            {
                started = false; deadline = EditorApplication.timeSinceStartup + 300;
                Stack.Clear(); EditorApplication.update += Tick;
            }
            if (state != PlayModeStateChange.EnteredEditMode) return;
            EditorApplication.update -= Tick;
            QualitySettings.vSyncCount = SessionState.GetInt(Key + "vsync", 0);
            QualitySettings.shadows = (ShadowQuality)SessionState.GetInt(Key + "shadows", (int)ShadowQuality.All);
            Storage.SetValue(null, null); GameSaveManager.ActiveSlotIndex = SessionState.GetInt(Key + "slot", -1);
            var directory = SessionState.GetString(Key + "directory", "");
            if (directory.Contains("divinium-territory-performance-") && Directory.Exists(directory)) Directory.Delete(directory, true);
            SessionState.SetBool(Key + "running", false);
            string error = SessionState.GetString(Key + "error", "");
            Debug.Log(error.Length == 0 ? "TERRITORY PERFORMANCE CHECK PASSED" : "TERRITORY PERFORMANCE CHECK FAILED: " + error);
            EditorApplication.Exit(error.Length == 0 ? 0 : 1);
        }
        private static void Tick()
        {
            try
            {
                if (EditorApplication.timeSinceStartup > deadline) throw new TimeoutException("Performance capture timed out.");
                if (!started)
                {
                    if (!GameSaveSession.IsGameplayReady) return;
                    started = true; Stack.Push(Review());
                }
                if (Stack.Count > 0)
                {
                    var current = Stack.Peek();
                    if (!current.MoveNext()) (Stack.Pop() as IDisposable)?.Dispose();
                    else if (current.Current is IEnumerator nested) Stack.Push(nested);
                    return;
                }
            }
            catch (Exception error) { SessionState.SetString(Key + "error", error.ToString()); while (Stack.Count > 0) (Stack.Pop() as IDisposable)?.Dispose(); }
            EditorApplication.update -= Tick; EditorApplication.ExitPlaymode();
        }
        private static IEnumerator Review()
        {
            QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1;
            var gameViewType = typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView");
            var window = EditorWindow.GetWindow(gameViewType);
            gameViewType.GetMethod("SetCustomResolution", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                .Invoke(window, new object[] { new Vector2(1280,720), "Performance 1280x720" });
            window.Focus(); window.Repaint();
            while(Screen.width!=1280||Screen.height!=720)yield return null;
            foreach (var trigger in Object.FindObjectsByType<WorldDialogueTrigger>(FindObjectsSortMode.None)) trigger.enabled = false;
            DialogueController.Instance?.AbortDialogue();
            var stage = Object.FindFirstObjectByType<ChapterOneTerritoryStage>();
            stage.enabled = false;
            var camera = Camera.main;
            if (Environment.GetCommandLineArgs().Contains("--after-optimization"))
                stage.DistantCamera.nearClipPlane = Mathf.Max(camera.nearClipPlane, camera.farClipPlane - 2);
            foreach (var behaviour in camera.GetComponents<MonoBehaviour>()) behaviour.enabled = false;
            var player = Object.FindFirstObjectByType<PlayerMotor>(); player.enabled = false;
            var follower = Object.FindFirstObjectByType<CompanionFollower>(); follower.enabled = false;
            report = new Report { gpu = SystemInfo.graphicsDeviceName, api = SystemInfo.graphicsDeviceType.ToString() };
            var renderers = Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None);
            report.renderers = renderers.Length; report.colliders = Object.FindObjectsByType<Collider>(FindObjectsSortMode.None).Length;
            var forests = Object.FindObjectsByType<TerritoryForestRenderer>(FindObjectsSortMode.None);
            var grass = Object.FindObjectsByType<TerritoryGrassRenderer>(FindObjectsSortMode.None);
            report.forests = forests.Length; report.trees = forests.Sum(f => f.TreeCount); report.grassChunks = grass.Length; report.grassInstances = grass.Sum(g => g.Count);
            report.allocatedMemory = Profiler.GetTotalAllocatedMemoryLong();
            foreach (var group in renderers.Select(r => r.GetComponent<MeshFilter>()).Where(f => f != null && f.sharedMesh != null).GroupBy(f => f.sharedMesh))
                report.meshes.Add(new MeshCost { asset = AssetDatabase.GetAssetPath(group.Key), instances = group.Count(), triangles = Enumerable.Range(0,group.Key.subMeshCount).Sum(s => (long)group.Key.GetIndexCount(s)) / 3 * group.Count() });
            report.meshes = report.meshes.OrderByDescending(m => m.triangles).Take(20).ToList();
            camera.transform.SetPositionAndRotation(new Vector3(15, 17, -8), Quaternion.LookRotation(new Vector3(-15, -5, 65)));
            camera.fieldOfView = 60;
            stage.DistantCamera.transform.SetPositionAndRotation(camera.transform.position, camera.transform.rotation);
            stage.DistantCamera.fieldOfView = camera.fieldOfView;
            yield return Frames(40);
            Debug.Log("LANDSCAPE CAMERAS " + string.Join("; ", Enumerable.Range(0, TerritoryRenderViews.Count).Select(i => {
                var c = TerritoryRenderViews.Get(i).camera;
                return c.name + " type=" + c.cameraType + " mask=" + c.cullingMask + " near=" + c.nearClipPlane + " far=" + c.farClipPlane;
            })) + " forest=" + forests.Sum(f => f.SubmittedCount) + " grass=" + grass.Sum(g => g.SubmittedCount));
            yield return Measure("village", "full");
            foreach (var f in forests) f.enabled = false;
            yield return Measure("village", "without-instanced-forest");
            foreach (var f in forests) f.enabled = true;
            foreach (var g in grass) g.enabled = false;
            yield return Measure("village", "without-instanced-grass");
            foreach (var g in grass) g.enabled = true;
            var water = renderers.Where(r => r.sharedMaterials.Any(m => m != null && m.shader.name.IndexOf("water", StringComparison.OrdinalIgnoreCase) >= 0)).ToArray();
            foreach (var r in water) r.enabled = false;
            yield return Measure("village", "without-water");
            foreach (var r in water) r.enabled = true;
            var shadows = QualitySettings.shadows; QualitySettings.shadows = ShadowQuality.Disable;
            yield return Measure("village", "without-shadows");
            QualitySettings.shadows = shadows;
            var distantMask = stage.DistantCamera.cullingMask; stage.DistantCamera.cullingMask = 0;
            yield return Measure("village", "without-distant-camera");
            stage.DistantCamera.cullingMask = distantMask;
            var map = Object.FindFirstObjectByType<MapSystemController>();
            var mapCamera = (Camera)typeof(MapSystemController).GetField("mapCamera", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(map);
            mapCamera.enabled = false;
            yield return Measure("village", "without-map-camera");
            mapCamera.enabled = true;
            yield return Capture("Village");
            var point = TerritoryScaleStudyBuilder.Read().shore.origin;
            camera.transform.position = point + new Vector3(-20, 14, -25); camera.transform.LookAt(TerritoryScaleStudyBuilder.Read().cityCentre + Vector3.up * 900);
            camera.fieldOfView = 55;
            stage.DistantCamera.transform.SetPositionAndRotation(camera.transform.position, camera.transform.rotation); stage.DistantCamera.fieldOfView = camera.fieldOfView;
            Object.FindFirstObjectByType<TerritoryLandscapeAtmosphere>().ApplyView(1);
            yield return Measure("shore", "full");
            yield return Capture("Shore");
            if (Environment.GetCommandLineArgs().Contains("--after-optimization"))
            {
                camera.transform.position = new Vector3(15, 17, -8);
                Object.FindFirstObjectByType<TerritoryLandscapeAtmosphere>().ApplyView(2);
                foreach (float yaw in new[] { 90f, 180f, 270f, 0f })
                {
                    camera.transform.rotation = Quaternion.Euler(12, yaw, 0);
                    stage.DistantCamera.transform.SetPositionAndRotation(camera.transform.position, camera.transform.rotation);
                    yield return Frames(8);
                    if (forests.Sum(f => f.SubmittedCount) == 0) throw new InvalidOperationException("No forest submitted after camera turn " + yaw);
                    if (yaw == 180) yield return Capture("Turn");
                }
                foreach (var size in new[] { new Vector2(640, 360), new Vector2(3440, 1440) })
                {
                    gameViewType.GetMethod("SetCustomResolution", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                        .Invoke(window, new object[] { size, "Landscape review" });
                    window.Repaint();
                    while (Screen.width != size.x || Screen.height != size.y) yield return null;
                    stage.DistantCamera.aspect = camera.aspect;
                    yield return Frames(12);
                    yield return Capture(size.x == 640 ? "Small" : "Wide");
                }
                gameViewType.GetMethod("SetCustomResolution", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                    .Invoke(window, new object[] { new Vector2(1280,720), "Performance 1280x720" });
                window.Repaint();
                while (Screen.width != 1280 || Screen.height != 720) yield return null;
                stage.enabled = true;
                camera.GetComponent<ZoneCameraController>().enabled = true;
                camera.GetComponent<OpenZoneCameraOrbit>().enabled = true;
                follower.enabled = true;
                var body = player.GetComponent<CharacterController>();
                for (int step = 0; step < 90; step++)
                {
                    body.Move(Vector3.forward * .03f);
                    yield return Frames(1);
                }
                float ground = TerritoryScaleStudyBuilder.GroundHeight(TerritoryScaleStudyBuilder.Read(),
                    TerritoryScaleStudyBuilder.ReadDressing(), player.transform.position.x, player.transform.position.z);
                if (player.transform.position.y < ground - .25f)
                    throw new InvalidOperationException("Review fixture is below the playable terrain.");
                if (Mathf.Abs(stage.DistantCamera.nearClipPlane - (camera.farClipPlane - 2)) > .01f)
                    throw new InvalidOperationException("Live camera stack did not maintain the depth split.");
                if (Vector3.Distance(stage.DistantCamera.transform.position, camera.transform.position) > .001f ||
                    Quaternion.Angle(stage.DistantCamera.transform.rotation, camera.transform.rotation) > .1f)
                    throw new InvalidOperationException("Live near/far cameras are out of sync.");
                yield return Capture("Gameplay");
                Debug.Log("TERRITORY VIEWS PASSED: camera turns, 640x360 and 3440x1440; private fixture only.");
            }
            WriteReport();
        }
        private static IEnumerator Measure(string view, string variant)
        {
            yield return Frames(12);
            using var main = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "Main Thread", 1);
            using var render = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "Render Thread", 1);
            var frames = new List<double>(); double previous = Time.realtimeSinceStartupAsDouble, cpu = 0, gpuSubmission = 0; int previousFrame = Time.frameCount;
            while (frames.Count < 60)
            {
                yield return null;
                if (Time.frameCount == previousFrame) continue;
                double now = Time.realtimeSinceStartupAsDouble; frames.Add((now - previous) * 1000 / (Time.frameCount - previousFrame)); previous = now; previousFrame = Time.frameCount;
                cpu += main.Valid ? main.LastValue * 1e-6 : 0; gpuSubmission += render.Valid ? render.LastValue * 1e-6 : 0;
            }
            frames.Sort(); report.samples.Add(new Sample { view = view, variant = variant, frameMedianMs = frames[frames.Count / 2], frameP95Ms = frames[(int)(frames.Count * .95)], mainThreadMs = cpu / frames.Count, renderThreadMs = gpuSubmission / frames.Count, batches = UnityStats.batches, triangles = UnityStats.triangles, vertices = UnityStats.vertices });
            Debug.Log("PERF " + view + "/" + variant + " " + frames[frames.Count / 2].ToString("F2") + "ms; triangles=" + UnityStats.triangles + "; batches=" + UnityStats.batches);
            WriteReport();
        }
        private static void WriteReport() => File.WriteAllText("Logs/TerritoryPerformance" + (Environment.GetCommandLineArgs().Contains("--after-optimization") ? "After" : "Before") + ".json", JsonUtility.ToJson(report,true));
        private static IEnumerator Capture(string view)
        {
            string path=Path.GetFullPath("Logs/TerritoryPerformance"+(Environment.GetCommandLineArgs().Contains("--after-optimization")?"After":"Before")+view+".png");
            if(File.Exists(path))File.Delete(path);
            yield return Frames(8);ScreenCapture.CaptureScreenshot(path);
            double until=EditorApplication.timeSinceStartup+20;
            while(!File.Exists(path)){if(EditorApplication.timeSinceStartup>until)throw new TimeoutException("Screenshot was not written.");yield return null;}
        }
        private static IEnumerator Frames(int count)
        {
            int previous = Time.frameCount;
            while (count > 0) { yield return null; if (Time.frameCount != previous) { count--; previous = Time.frameCount; } }
        }
    }
}
