using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DiviniumShardana.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DiviniumShardana.Editor
{
    public static class CellsKitVisualChecks
    {
        [Serializable] private sealed class Shot { public string name; public Vector3 camera, foot, head; }
        [Serializable] private sealed class Report { public List<Shot> shots = new List<Shot>(); }
        public static void Run()
        {
            try
            {
                VeinsRefinementBuilder.Guard();
                var scene = EditorSceneManager.OpenScene(ChapterOneCellsArtBuilder.ScenePath);
                var nodes = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).ToArray();
                foreach (var canvas in nodes.Select(t => t.GetComponent<Canvas>()).Where(c => c != null)) canvas.enabled = false;
                var camera = nodes.Select(t => t.GetComponent<Camera>()).Single(c => c != null && c.CompareTag("MainCamera"));
                var follow = camera.GetComponent<ZoneCameraController>();
                var player = nodes.Select(t => t.GetComponent<PlayerMotor>()).Single(p => p != null);
                var framing = follow.Target.GetComponent<CellsCameraFraming>();
                var report = new Report();
                foreach (var point in new[] { ("Bed", new Vector3(-1.15f, 0, -5.5f)), ("Deposit", new Vector3(-.9f, 0, -3.4f)),
                    ("Grate", new Vector3(0, 0, -1.6f)), ("Rear", new Vector3(1.4f, 0, -6.2f)) })
                {
                    player.transform.position = point.Item2; framing.Refresh(); follow.SnapToActiveProfile();
                    foreach (var size in new[] { new Vector2Int(1920,1080), new Vector2Int(640,480), new Vector2Int(2560,1080) })
                    {
                        string name = "Cells" + point.Item1 + size.x;
                        FirePaletteVisualChecks.Capture(camera, name, size.x, size.y);
                        report.shots.Add(new Shot { name = name, camera = camera.transform.position,
                            foot = camera.WorldToViewportPoint(point.Item2), head = camera.WorldToViewportPoint(point.Item2 + Vector3.up * 1.8f) });
                    }
                }
                camera.transform.position = new Vector3(4, 18, -5); camera.transform.LookAt(new Vector3(4, 0, -2));
                camera.orthographic = true; camera.orthographicSize = 7;
                FirePaletteVisualChecks.Capture(camera, "CellsKitOverview", 1920, 1080);
                File.WriteAllText("CellsKitVisual.json", JsonUtility.ToJson(report, true));
                Debug.Log("CELLS KIT VISUAL: native renders and projection report, no scene saved.");
                EditorApplication.Exit(0);
            }
            catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
        }
    }
}
