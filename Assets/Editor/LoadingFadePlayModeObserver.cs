using System;
using System.IO;
using DiviniumShardana.Gameplay;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Story;
using DiviniumShardana.UI;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    // Observes real New Game/load/travel operations without driving or replacing them.
    public static class LoadingFadePlayModeObserver
    {
        private static int sceneChanges;
        private static int blackRenders;
        private static int partialFrames;
        private static LoadingScreenPhase previous;
        public static void Begin()
        {
            sceneChanges = blackRenders = partialFrames = 0;
            previous = LoadingScreenPhase.Hidden;
            SceneManager.sceneUnloaded += OnUnloaded;
        }

        private static void OnUnloaded(Scene scene)
        {
            var loading = LoadingScreen.Instance;
            Require(loading != null && loading.Phase == LoadingScreenPhase.Loading &&
                loading.GetComponentInChildren<LoadingScreenView>(true).CanvasGroup.alpha == 1f,
                "Source scene unloaded before the black loading layer became opaque: " + scene.name +
                ", loading=" + loading + ", phase=" + loading?.Phase + ", active=" + LoadingScreen.IsLoading +
                ", alpha=" + loading?.GetComponentInChildren<LoadingScreenView>(true)?.CanvasGroup.alpha);
            sceneChanges++;
        }

        public static void CheckFrame()
        {
            var loading = LoadingScreen.Instance;
            if (loading == null || !LoadingScreen.IsLoading) { previous = LoadingScreenPhase.Hidden; return; }
            var view = loading.GetComponentInChildren<LoadingScreenView>(true);
            if (!LoadingScreen.ShowsLoadingContent(loading.ActiveTransitionStyle))
                Require(view.ContentGroup.alpha == 0f && view.SpiralGroup.alpha == 0f,
                    "A cinematic scene transfer exposed loading text, tips, progress or spiral.");
            Require(!PlayerInputReader.CanReadGameplayInput && Time.timeScale == 0f,
                "Gameplay became interactive while a scene transition was still visible.");
            if (loading.Phase == LoadingScreenPhase.FadingOut || loading.Phase == LoadingScreenPhase.FadingIn)
            {
                Require(view.ContentGroup.alpha == 0f && view.SpiralGroup.alpha == 0f,
                    "Loading text or spiral leaked into the world fade.");
                if (view.CanvasGroup.alpha > .001f && view.CanvasGroup.alpha < .999f) partialFrames++;
            }
            if (loading.Phase == LoadingScreenPhase.FadingIn)
            {
                Require(GameSaveSession.IsGameplayReady, "World revealed before restore/arrival completed.");
                if (previous != LoadingScreenPhase.FadingIn)
                {
                    Require(view.CanvasGroup.alpha == 1f, "World reveal did not start from opaque black.");
                    CaptureBlack(view, "TransitionBlack" + sceneChanges + ".png");
                    blackRenders++;
                }
                if (SceneManager.GetActiveScene().name == "Chapter01_Cells" && view.CanvasGroup.alpha < .99f)
                {
                    var story = Object.FindFirstObjectByType<StoryFlowStateSaveComponent>();
                    if (!story.IsSequenceCompleted(ChapterOneContentBuilder.PrologueSequenceId))
                        Require(NarrativeSlideshowController.IsPlaying, "Cells flashed before the New Game prologue.");
                }
            }
            previous = loading.Phase;
        }

        public static void End()
        {
            SceneManager.sceneUnloaded -= OnUnloaded;
            Debug.Log("Scene fade observation: " + sceneChanges + " covered scene unloads, " + blackRenders +
                " fully black rendered frames, " + partialFrames + " gradual fade frames; input/pause/restore ordering checked.");
        }

        private static void CaptureBlack(LoadingScreenView view, string filename)
        {
            var camera = Camera.main;
            Require(camera != null, "No destination camera for black coverage check.");
            var canvas = view.Canvas;
            var mode = canvas.renderMode; var worldCamera = canvas.worldCamera; float distance = canvas.planeDistance;
            var priorTarget = camera.targetTexture; var active = RenderTexture.active;
            float aspect = camera.aspect; var projection = camera.projectionMatrix;
            var target = new RenderTexture(640, 360, 24);
            var texture = new Texture2D(640, 360, TextureFormat.RGB24, false);
            try
            {
                target.Create(); camera.targetTexture = target; camera.aspect = 640f / 360f;
                // Overlay canvases are not subject to the world's authored oblique cutaway plane.
                camera.ResetProjectionMatrix();
                canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = camera;
                // Overlay UI normally ignores world depth. Keep its capture plane just past the near clip,
                // so nearby tunnel walls cannot occlude it merely because the fixture uses Camera mode.
                canvas.planeDistance = camera.nearClipPlane + .001f;
                // Match the existing prologue capture: the first render settles a newly camera-bound canvas.
                Canvas.ForceUpdateCanvases(); camera.Render(); Canvas.ForceUpdateCanvases(); camera.Render();
                RenderTexture.active = target;
                texture.ReadPixels(new Rect(0, 0, 640, 360), 0, 0); texture.Apply();
                File.WriteAllBytes(Path.GetFullPath(Path.Combine(Application.dataPath, "..", filename)), texture.EncodeToPNG());
                foreach (Color32 pixel in texture.GetPixels32())
                    Require(pixel.r <= 2 && pixel.g <= 2 && pixel.b <= 2, "The supposedly black transition contains visible world/UI pixels: " +
                        filename + ", RGB=" + pixel + ", camera=" + camera.name + ", near=" + camera.nearClipPlane +
                        ", canvas=" + canvas.pixelRect + ", camera rect=" + camera.rect);
            }
            finally
            {
                canvas.renderMode = mode; canvas.worldCamera = worldCamera; canvas.planeDistance = distance;
                camera.targetTexture = priorTarget; camera.aspect = aspect; camera.projectionMatrix = projection; RenderTexture.active = active;
                target.Release(); Object.DestroyImmediate(target); Object.DestroyImmediate(texture);
            }
        }

        private static void Require(bool condition, string message)
        { if (!condition) throw new InvalidOperationException(message); }
    }
}
