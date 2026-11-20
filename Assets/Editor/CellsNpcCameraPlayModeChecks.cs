using System;
using System.IO;
using System.Linq;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Mapping;
using DiviniumShardana.Party;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Story;
using DiviniumShardana.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    // Observe the native input/save runner without supplying progress or outcomes.
    [InitializeOnLoad]
    public static class CellsNpcCameraPlayModeChecks
    {
        private const string Key = "divinium.cells_npc_camera";
        [Serializable] private sealed class Report
        {
            public string status, error;
            public bool seated, movingCamera, visibleGuard, drawnGuard, hiddenNeighbor, movingGuard, cellsReload, unrecruitedJonah, recruitedJonah;
            public int cellsFrames;
            public float maximumBearingChange;
            public string scope = "Native New Game-to-Sa Domu runner, virtual input; not physical controller testing or artistic approval.";
        }
        private static Report report = new Report();
        private static int cameraId, guardId, firstSession;
        private static Vector3 previousCamera, previousGuard;
        private static Quaternion previousBearing;
        static CellsNpcCameraPlayModeChecks() => EditorApplication.update += Observe;
        public static bool FocusedRequested => SessionState.GetBool(Key, false) && SessionState.GetBool(Key + ".focused", false);
        public static void Run()
        {
            SessionState.SetBool(Key, true); SessionState.SetBool(Key + ".focused", false); SessionState.SetString(Key + ".report", "{}");
            NewGameSavePlayModeSmokeTest.RunIntegralChapterOneFromCommandLine();
        }
        public static void RunFocused()
        {
            SessionState.SetBool(Key, true); SessionState.SetBool(Key + ".focused", true); SessionState.SetString(Key + ".report", "{}");
            NewGameSavePlayModeSmokeTest.RunIntegralChapterOneFromCommandLine();
        }
        private static void Observe()
        {
            if (!SessionState.GetBool(Key, false) || !EditorApplication.isPlaying || !GameSaveSession.IsGameplayReady || LoadingScreen.IsLoading) return;
            try
            {
                var scene = SceneManager.GetActiveScene();
                if (scene.name == "Chapter01_Cells" && !NarrativeSlideshowController.IsPlaying)
                {
                    report.cellsFrames++;
                    var camera = Camera.main; var controller = camera.GetComponent<ZoneCameraController>();
                    var session = Object.FindFirstObjectByType<GameSaveSession>();
                    if (firstSession == 0) firstSession = session.GetInstanceID();
                    else report.cellsReload |= firstSession != session.GetInstanceID();
                    if (cameraId == camera.GetInstanceID())
                    {
                        report.movingCamera |= Vector3.Distance(previousCamera, camera.transform.position) > .001f;
                        report.maximumBearingChange = Mathf.Max(report.maximumBearingChange, Quaternion.Angle(previousBearing, camera.transform.rotation));
                    }
                    cameraId = camera.GetInstanceID(); previousCamera = camera.transform.position; previousBearing = camera.transform.rotation;
                    if (controller.Target.GetComponent<CellsCameraFraming>() == null) throw new InvalidOperationException("Cells camera lost the bounded follow target.");
                    var opening = Object.FindFirstObjectByType<CellsOpeningDirector>();
                    if (!report.seated && opening != null && opening.IsSeated)
                    {
                        report.seated = true;
                        foreach (var size in new[] { new Vector2Int(1920,1080), new Vector2Int(640,480), new Vector2Int(2560,1080) })
                            Capture("CellsSeated" + size.x, size.x, size.y);
                    }
                    var map = MapSystemController.Instance;
                    var guards = NpcMapMarker.Active.Where(m => m.gameObject.scene == scene).ToArray();
                    var guard = guards.Single(m => m.name == "Corridor Guard 1");
                    if (guardId == guard.GetInstanceID()) report.movingGuard |= Vector3.Distance(previousGuard, guard.Definition.WorldPosition) > .01f;
                    guardId = guard.GetInstanceID(); previousGuard = guard.Definition.WorldPosition;
                    bool visible = guard.IsAvailable && map.IsMarkerVisible(guard.Definition, MapPresentationMode.Minimap);
                    report.visibleGuard |= visible;
                    if (visible && !report.drawnGuard && Object.FindObjectsByType<MapMarkerVisual>(FindObjectsSortMode.None)
                        .Any(v => v.Definition?.MarkerId == guard.Definition.MarkerId && v.isActiveAndEnabled && v.IconImage.sprite == guard.Definition.Icon && !v.Button.enabled))
                    { report.drawnGuard = true; Capture("CellsGuardMinimap", 1920, 1080); }
                    report.hiddenNeighbor |= guards.Any(m => m != guard && !map.IsMarkerVisible(m.Definition, MapPresentationMode.Minimap));
                }
                if (scene.name == "Chapter01_Veins")
                {
                    foreach (var follower in Object.FindObjectsByType<CompanionFollower>(FindObjectsSortMode.None))
                    {
                        var marker = follower.GetComponent<NpcMapMarker>();
                        if (marker == null) throw new InvalidOperationException("Jonah has no NPC marker.");
                        if (follower.IsAvailable) report.recruitedJonah |= !marker.IsAvailable;
                        else report.unrecruitedJonah |= marker.IsAvailable;
                        if (follower.IsFollowing && marker.IsAvailable) throw new InvalidOperationException("Following companion still has an NPC icon.");
                    }
                }
            }
            catch (Exception e) { report.error = e.ToString(); }
            SessionState.SetString(Key + ".report", JsonUtility.ToJson(report));
        }
        private static void Capture(string name, int width, int height)
        {
            var camera = Camera.main;
            float previousAspect = camera.aspect; var previousTarget = camera.targetTexture;
            var canvases = Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).Where(c => c.renderMode == RenderMode.ScreenSpaceOverlay).ToArray();
            var oldCameras = canvases.Select(c => c.worldCamera).ToArray(); var distances = canvases.Select(c => c.planeDistance).ToArray();
            try
            {
                foreach (var canvas in canvases)
                { canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = camera; canvas.planeDistance = camera.nearClipPlane + .1f; }
                Canvas.ForceUpdateCanvases();
                FirePaletteVisualChecks.Capture(camera, name, width, height);
            }
            finally
            {
                camera.aspect = previousAspect; camera.targetTexture = previousTarget;
                for (int i = 0; i < canvases.Length; i++)
                { canvases[i].renderMode = RenderMode.ScreenSpaceOverlay; canvases[i].worldCamera = oldCameras[i]; canvases[i].planeDistance = distances[i]; }
                Canvas.ForceUpdateCanvases();
            }
        }
        public static string Complete(string coreError)
        {
            if (!SessionState.GetBool(Key, false)) return coreError;
            report = JsonUtility.FromJson<Report>(SessionState.GetString(Key + ".report", "{}"));
            if (SessionState.GetBool(Key + ".focused", false)) report.scope = "Native focused New Game/Cells/Ordeal/Jonah runner, virtual input; not a new full C1 traversal.";
            bool passed = string.IsNullOrEmpty(coreError) && string.IsNullOrEmpty(report.error) && report.seated && report.movingCamera &&
                report.visibleGuard && report.drawnGuard && report.hiddenNeighbor && report.movingGuard && report.cellsReload &&
                report.unrecruitedJonah && report.recruitedJonah && report.maximumBearingChange < .1f;
            report.status = passed ? "passed" : "failed";
            File.WriteAllText("CellsNpcCameraRoute.json", JsonUtility.ToJson(report, true)); SessionState.SetBool(Key, false);
            Debug.Log("CELLS NPC/CAMERA ROUTE: " + report.status);
            return !string.IsNullOrEmpty(coreError) ? coreError : passed ? null : "Cells NPC/camera checks failed; inspect CellsNpcCameraRoute.json.";
        }
    }
}
