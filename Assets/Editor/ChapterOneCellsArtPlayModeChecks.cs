using System;
using System.IO;
using System.Linq;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Audio;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Story;
using DiviniumShardana.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DiviniumShardana.Editor
{
    // Observe the existing real New Game/save/load runner; do not inject progression.
    [InitializeOnLoad]
    public static class ChapterOneCellsArtPlayModeChecks
    {
        private const string Key = "divinium.cells_art_capture";
        static ChapterOneCellsArtPlayModeChecks() => EditorApplication.update += Observe;

        public static void RunFromCommandLine()
        {
            SessionState.SetBool(Key, true);
            SessionState.SetBool(Key + ".route", true);
            NewGameSavePlayModeSmokeTest.RunCellsOpeningFromCommandLine();
        }

        public static void CaptureInspection(string id)
        {
            if (SessionState.GetBool(Key + ".route", false)) Capture("CellsInspection_" + id + ".png", 1920, 1080);
        }

        public static void FinishRouteCapture() => SessionState.SetBool(Key + ".route", false);

        private static void Observe()
        {
            if (!SessionState.GetBool(Key, false) || !EditorApplication.isPlaying ||
                SceneManager.GetActiveScene().name != "Chapter01_Cells" || !GameSaveSession.IsGameplayReady) return;
            if (NarrativeSlideshowController.IsPlaying)
            {
                var music = UnityEngine.Object.FindFirstObjectByType<SceneMusicController>();
                if (music != null && music.Player.LoopSource.clip != null)
                {
                    Debug.LogError("Cells music overlapped the prologue.");
                    EditorApplication.Exit(1);
                }
                return;
            }
            if (LoadingScreen.IsLoading) return;
            var flow = UnityEngine.Object.FindFirstObjectByType<StoryFlowStateSaveComponent>();
            if (flow == null || !flow.IsSequenceCompleted(ChapterOneContentBuilder.PrologueSequenceId)) return;
            SessionState.SetBool(Key, false);
            try
            {
                var art = GameObject.Find(ChapterOneCellsArtBuilder.DressingName);
                if (art == null || art.transform.Find(ChapterOneCellsLayoutBuilder.LayoutName) == null ||
                    !art.GetComponentsInChildren<Collider>().Any(c=>c.enabled)) throw new InvalidOperationException("Modular layout/collision missing.");
                var camera = Camera.main; var oldPosition = camera.transform.position; var oldRotation = camera.transform.rotation;
                bool oldOrthographic = camera.orthographic; float oldSize = camera.orthographicSize;
                try
                {
                    Capture("CellsDarkGameplay1080.png", 1920, 1080);
                    CellsRenderingReport.Capture();
                    CellsRenderingReport.VerifyOptimizedGraphics(Capture);
                    Capture("CellsDarkGameplayLow.png", 640, 480);
                    Capture("CellsDarkGameplayWide.png", 1720, 720);
                    camera.orthographic = true; camera.orthographicSize = 7;
                    camera.transform.position = new Vector3(4, 17, -5); camera.transform.LookAt(new Vector3(4, 0, -2));
                    Capture("CellsDarkOverview.png", 1920, 1080);
                }
                finally
                {
                    camera.transform.SetPositionAndRotation(oldPosition, oldRotation);
                    camera.orthographic = oldOrthographic; camera.orthographicSize = oldSize;
                }
                Debug.Log("CELLS ART CAPTURE PASSED: three actual gameplay-camera viewports and overview during real New Game/save/load checks.");
            }
            catch (Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
        }

        private static void Capture(string filename, int width, int height)
        {
            var camera = Camera.main; var target = RenderTexture.GetTemporary(width,height,24);
            var texture = new Texture2D(width,height,TextureFormat.RGB24,false);
            var oldTarget = camera.targetTexture; var oldActive = RenderTexture.active; float oldAspect = camera.aspect;
            try
            {
                camera.targetTexture = target; camera.aspect = (float)width/height; camera.Render(); RenderTexture.active = target;
                texture.ReadPixels(new Rect(0,0,width,height),0,0); texture.Apply();
                if (texture.GetPixels32().Where((p,i)=>i%127==0).Select(p=>p.r+","+p.g+","+p.b).Distinct().Count()<30)
                    throw new InvalidOperationException("Blank/dark capture: "+filename);
                File.WriteAllBytes(Path.GetFullPath(Path.Combine(Application.dataPath,"..",filename)),texture.EncodeToPNG());
            }
            finally
            {
                camera.targetTexture=oldTarget; camera.aspect=oldAspect; RenderTexture.active=oldActive;
                UnityEngine.Object.DestroyImmediate(texture); RenderTexture.ReleaseTemporary(target);
            }
        }
    }
}
