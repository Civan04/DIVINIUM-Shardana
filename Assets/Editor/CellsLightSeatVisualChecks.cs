using System;
using System.Linq;
using System.Reflection;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Story;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DiviniumShardana.Editor
{
    public static class CellsLightSeatVisualChecks
    {
        public static void Run()
        {
            try
            {
                VeinsRefinementBuilder.Guard();
                var scene = EditorSceneManager.OpenScene(ChapterOneCellsArtBuilder.ScenePath);
                var nodes = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).ToArray();
                foreach (var canvas in nodes.Select(t => t.GetComponent<Canvas>()).Where(c => c != null)) canvas.enabled = false;
                var camera = nodes.Select(t => t.GetComponent<Camera>()).Single(c => c != null && c.CompareTag("MainCamera"));
                var director = nodes.Select(t => t.GetComponent<CellsOpeningDirector>()).Single(d => d != null);
                var data = new SerializedObject(director);
                var seat = (Transform)data.FindProperty("seatedPosition").objectReferenceValue;
                var player = (PlayerMotor)data.FindProperty("player").objectReferenceValue;
                var presenter = (PlayerSpritePresenter)data.FindProperty("sprite").objectReferenceValue;
                var offset = data.FindProperty("seatedVisualOffset").vector3Value;
                player.transform.SetPositionAndRotation(seat.position, seat.rotation);
                var follow = camera.GetComponent<ZoneCameraController>(); follow.Target.GetComponent<CellsCameraFraming>().Refresh(); follow.SnapToActiveProfile();
                var presenterData = new SerializedObject(presenter); presenterData.FindProperty("targetCamera").objectReferenceValue = camera.transform; presenterData.ApplyModifiedPropertiesWithoutUndo();
                var tick = typeof(PlayerSpritePresenter).GetMethod("LateUpdate", BindingFlags.Instance | BindingFlags.NonPublic);
                presenter.PlayPose(PlayerSpritePose.Seated, float.MaxValue, seat.forward, offset); tick.Invoke(presenter, null);
                foreach (var size in new[] { new Vector2Int(1920,1080), new Vector2Int(640,480), new Vector2Int(2560,1080) })
                    FirePaletteVisualChecks.Capture(camera, "CellsWarmSeated" + size.x, size.x, size.y);
                presenter.PlayPose(PlayerSpritePose.StandUp, float.MaxValue, seat.forward, offset); presenter.SetPoseProgress(.5f); tick.Invoke(presenter, null);
                FirePaletteVisualChecks.Capture(camera, "CellsWarmStandingUp", 1920, 1080);
                presenter.ClearPose(); tick.Invoke(presenter, null);
                FirePaletteVisualChecks.Capture(camera, "CellsWarmStanding", 1920, 1080);
                camera.transform.position = new Vector3(4, 1.7f, -.5f); camera.transform.LookAt(new Vector3(4, 1.7f, 3)); camera.fieldOfView = 75;
                FirePaletteVisualChecks.Capture(camera, "CellsWarmCorridor", 1920, 1080);
                Debug.Log("CELLS WARM SEAT VISUAL: seated/stand-up/standing and corridor, no source sprite or scene saved."); EditorApplication.Exit(0);
            }
            catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
        }
    }
}
