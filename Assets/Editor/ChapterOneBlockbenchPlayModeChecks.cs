using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DiviniumShardana.Editor
{
    [InitializeOnLoad]
    public static class ChapterOneBlockbenchPlayModeChecks
    {
        private const string Key = "divinium.blockbench_pilot.";
        private static int frame;
        private static double deadline;

        static ChapterOneBlockbenchPlayModeChecks() => EditorApplication.playModeStateChanged += OnState;

        public static void RunFromCommandLine()
        {
            RunScene(ChapterOneBlockbenchPilotBuilder.PreviewPath, false);
        }

        public static void RunDarkStoneFromCommandLine()
        {
            RunScene(ChapterOneCellsArtBuilder.PreviewPath, true);
        }

        private static void RunScene(string path, bool dark)
        {
            SessionState.SetBool(Key + "dark", dark);
            SessionState.SetBool(Key + "running", true); SessionState.EraseString(Key + "error");
            EditorSceneManager.OpenScene(path);
            EditorApplication.EnterPlaymode();
        }

        private static void OnState(PlayModeStateChange state)
        {
            if (!SessionState.GetBool(Key + "running", false)) return;
            if (state == PlayModeStateChange.EnteredPlayMode)
            {
                frame = 0; deadline = EditorApplication.timeSinceStartup + 60;
                EditorApplication.update += Tick;
            }
            if (state == PlayModeStateChange.EnteredEditMode)
            {
                SessionState.SetBool(Key + "running", false);
                string error = SessionState.GetString(Key + "error", "");
                Debug.Log(string.IsNullOrEmpty(error)
                    ? "BLOCKBENCH PLAY MODE PASSED: actual character capsule crosses opening, piers/walls/lintel block, feet and pixel materials, three rendered viewports."
                    : "BLOCKBENCH PLAY MODE FAILED: " + error);
                EditorApplication.Exit(string.IsNullOrEmpty(error) ? 0 : 1);
            }
        }

        private static void Tick()
        {
            try
            {
                Require(EditorApplication.timeSinceStartup < deadline, "Blockbench art check timed out.");
                if (++frame < 12) return;
                foreach (string name in new[] { "Kaelo", "Jonah" })
                {
                    var character = GameObject.Find(name + " - scale reference");
                    var sprite = character.GetComponentInChildren<SpriteRenderer>();
                    Require(sprite.sprite != null && sprite.sprite.pixelsPerUnit == 32 && sprite.color == Color.white,
                        name + " scale/texture changed.");
                    Require(sprite.transform.localPosition == Vector3.zero, name + " feet are detached.");
                }
                Physics.SyncTransforms();
                bool dark = SessionState.GetBool(Key + "dark", false);
                Require(Physics.Raycast(new Vector3(0, 2.1f, 2), Vector3.down, out var floor, 3)
                    && Mathf.Abs(floor.point.y) < 0.01f, "Portal floor is missing or opening blocked.");
                Require(Physics.Raycast(new Vector3(0, dark ? 2.975f : 2.7f, 0), Vector3.forward, 3), "Lintel has no collision.");
                CheckWalk(0, true); CheckWalk(dark ? -1.1f : -.65f, true); CheckWalk(dark ? 1.1f : .65f, true);
                CheckWalk(dark ? -1.8f : -1.5f, false); CheckWalk(dark ? 1.8f : 1.5f, false); CheckWalk(4, false);
                string prefix = dark ? "DarkStoneCellsVeins" : "BlockbenchCells";
                Capture(prefix + "1080.png", 1920, 1080, 3.3f);
                Capture(prefix + "Low.png", 640, 480, 3.3f);
                Capture(prefix + "Ultrawide.png", 1720, 720, 3.3f);
                EditorApplication.update -= Tick; EditorApplication.ExitPlaymode();
            }
            catch (Exception error)
            {
                SessionState.SetString(Key + "error", error.ToString()); Debug.LogException(error);
                EditorApplication.update -= Tick; EditorApplication.ExitPlaymode();
            }
        }

        private static void CheckWalk(float x, bool shouldCross)
        {
            var probe = new GameObject("Temporary capsule collision probe");
            try
            {
                probe.transform.position = new Vector3(x, 0.01f, 0);
                var capsule = probe.AddComponent<CharacterController>();
                capsule.height = 1.7f; capsule.radius = 0.28f; capsule.center = new Vector3(0, 0.85f, 0);
                capsule.skinWidth = 0.02f; Physics.SyncTransforms();
                for (int i = 0; i < 60; i++) capsule.Move(new Vector3(0, -0.03f, 0.07f));
                Require(shouldCross ? probe.transform.position.z > 3.5f : probe.transform.position.z < 1.6f,
                    "Incorrect doorway/wall collision at x=" + x);
                Require(Mathf.Abs(probe.transform.position.y) < 0.05f, "Character falls through the art floor.");
            }
            finally { UnityEngine.Object.DestroyImmediate(probe); }
        }

        private static void Capture(string filename, int width, int height, float size)
        {
            var camera = Camera.main; camera.orthographicSize = size;
            var target = RenderTexture.GetTemporary(width, height, 24);
            var texture = new Texture2D(width, height, TextureFormat.RGB24, false);
            var previousTarget = camera.targetTexture; var previousActive = RenderTexture.active; float previousAspect = camera.aspect;
            try
            {
                camera.targetTexture = target; camera.aspect = (float)width/height; camera.Render(); RenderTexture.active = target;
                texture.ReadPixels(new Rect(0, 0, width, height), 0, 0); texture.Apply();
                Require(texture.GetPixels32().Where((pixel, i) => i % 127 == 0)
                    .Select(pixel => pixel.r + "," + pixel.g + "," + pixel.b).Distinct().Count() > 30, "Blank preview: " + filename);
                File.WriteAllBytes(Path.GetFullPath(Path.Combine(Application.dataPath, "..", filename)), texture.EncodeToPNG());
            }
            finally
            {
                camera.targetTexture = previousTarget; camera.aspect = previousAspect; RenderTexture.active = previousActive;
                UnityEngine.Object.DestroyImmediate(texture); RenderTexture.ReleaseTemporary(target);
            }
        }

        private static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }
    }
}
