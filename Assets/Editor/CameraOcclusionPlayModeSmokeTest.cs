using System;
using DiviniumShardana.Gameplay;
using DiviniumShardana.SaveSystem;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DiviniumShardana.Editor
{
    [InitializeOnLoad]
    public static class CameraOcclusionPlayModeSmokeTest
    {
        private const string RunningKey =
            "divinium.camera_occlusion_smoke.running";
        private const string ErrorKey =
            "divinium.camera_occlusion_smoke.error";
        private const string ExitWhenFinishedKey =
            "divinium.camera_occlusion_smoke.exit";
        private const string CheatRoomScenePath =
            "Assets/Scenes/CheatRoom.unity";

        private static ZoneCameraController cameraController;
        private static PlayerMotor motor;
        private static CharacterController characterController;
        private static GameObject obstacle;
        private static float obstructedDistance;
        private static float phaseStartedAt;
        private static int frame;
        private static TestPhase phase;

        static CameraOcclusionPlayModeSmokeTest()
        {
            EditorApplication.playModeStateChanged -= HandlePlayModeStateChanged;
            EditorApplication.playModeStateChanged += HandlePlayModeStateChanged;
            EditorApplication.update -= Tick;
        }

        [MenuItem("DIVINIUM/Gameplay/Run Camera Occlusion Smoke Test")]
        public static void Run()
        {
            SessionState.SetBool(RunningKey, true);
            SessionState.EraseString(ErrorKey);
            EditorSceneManager.OpenScene(CheatRoomScenePath);
            EditorApplication.EnterPlaymode();
        }

        public static void RunFromCommandLine()
        {
            SessionState.SetBool(ExitWhenFinishedKey, true);
            Run();
        }

        private static void HandlePlayModeStateChanged(
            PlayModeStateChange state)
        {
            if (!SessionState.GetBool(RunningKey, false))
            {
                return;
            }

            if (state == PlayModeStateChange.EnteredPlayMode)
            {
                BeginTest();
                return;
            }

            if (state == PlayModeStateChange.EnteredEditMode)
            {
                string error = SessionState.GetString(ErrorKey, string.Empty);
                Finish(
                    string.IsNullOrEmpty(error) ? 0 : 1,
                    string.IsNullOrEmpty(error)
                        ? "Camera occlusion Play Mode smoke test passed."
                        : "Camera occlusion Play Mode smoke test failed: " +
                            error);
            }
        }

        private static void BeginTest()
        {
            try
            {
                GameSaveSession saveSession =
                    UnityEngine.Object.FindFirstObjectByType<GameSaveSession>(
                        FindObjectsInactive.Include);
                if (saveSession != null)
                {
                    saveSession.gameObject.SetActive(false);
                }

                cameraController =
                    UnityEngine.Object.FindFirstObjectByType<
                        ZoneCameraController>();
                motor = UnityEngine.Object.FindFirstObjectByType<PlayerMotor>();
                characterController = motor != null
                    ? motor.GetComponent<CharacterController>()
                    : null;
                obstacle = GameObject.Find(
                    CheatRoomSceneOrganizer.OcclusionObstacleName);

                Require(cameraController != null,
                    "ZoneCameraController is missing.");
                Require(motor != null && characterController != null,
                    "The Player camera test dependencies are missing.");
                Require(obstacle != null &&
                    obstacle.GetComponent<Collider>() != null,
                    "The camera occlusion test wall is missing.");
                Require(cameraController.AvoidObstructions,
                    "Camera occlusion avoidance is disabled.");
                Camera controlledCamera =
                    cameraController.GetComponent<Camera>();
                Require(controlledCamera != null,
                    "The ZoneCameraController has no Camera component.");
                float originalAspect = controlledCamera.aspect;
                float standardProbeRadius =
                    cameraController.EffectiveObstructionProbeRadius;
                controlledCamera.aspect = 1720f / 720f;
                Require(
                    cameraController.EffectiveObstructionProbeRadius >=
                    standardProbeRadius - 0.001f,
                    "The occlusion probe became narrower in ultrawide.");
                controlledCamera.aspect = originalAspect;

                motor.enabled = false;
                obstacle.SetActive(true);
                Teleport(AnchorPosition(
                    CheatRoomSceneOrganizer.OcclusionTestAnchorName));
                cameraController.SnapToActiveProfile();
                frame = 0;
                phase = TestPhase.Obstructed;
                EditorApplication.update -= Tick;
                EditorApplication.update += Tick;
            }
            catch (Exception exception)
            {
                Fail(exception);
            }
        }

        private static void Tick()
        {
            if (!EditorApplication.isPlaying)
            {
                EditorApplication.update -= Tick;
                return;
            }

            try
            {
                switch (phase)
                {
                    case TestPhase.Obstructed:
                        if (++frame >= 6)
                        {
                            ValidateObstructedCamera();
                            obstacle.SetActive(false);
                            Physics.SyncTransforms();
                            frame = 0;
                            phaseStartedAt = Time.realtimeSinceStartup;
                            phase = TestPhase.Recovery;
                        }
                        break;

                    case TestPhase.Recovery:
                        if (Time.realtimeSinceStartup - phaseStartedAt >= 1.5f)
                        {
                            ValidateRecoveredCamera();
                            TeleportToZone("Top-Down Camera Zone");
                            cameraController.SnapToActiveProfile();
                            frame = 0;
                            phase = TestPhase.TopDownProfile;
                        }
                        break;

                    case TestPhase.TopDownProfile:
                        if (++frame >= 5)
                        {
                            ValidateProfile("TopDown");
                            TeleportToZone("Close Camera Zone");
                            cameraController.SnapToActiveProfile();
                            frame = 0;
                            phase = TestPhase.CloseProfile;
                        }
                        break;

                    case TestPhase.CloseProfile:
                        if (++frame >= 5)
                        {
                            ValidateProfile("Close");
                            Complete();
                        }
                        break;
                }
            }
            catch (Exception exception)
            {
                Fail(exception);
            }
        }

        private static void ValidateObstructedCamera()
        {
            CameraProfile profile = cameraController.ActiveProfile;
            Require(profile != null && profile.name.Contains("DefaultBehind"),
                "The occlusion station is not using the default profile.");
            float desiredDistance = DesiredDistance(profile);
            obstructedDistance = cameraController.CurrentCameraDistance;
            Require(cameraController.IsViewObstructed,
                "The wall did not obstruct the camera trace.");
            Require(obstructedDistance < desiredDistance - 1f,
                "The camera did not move close enough to clear the wall.");
            Require(Vector3.Distance(
                    cameraController.transform.position,
                    cameraController.ResolvedPosition) < 0.1f,
                "The camera did not reach the collision-safe position.");
        }

        private static void ValidateRecoveredCamera()
        {
            CameraProfile profile = cameraController.ActiveProfile;
            float desiredDistance = DesiredDistance(profile);
            Require(!cameraController.IsViewObstructed,
                "The camera remained obstructed after removing the wall.");
            Require(cameraController.CurrentCameraDistance >
                    obstructedDistance + 1f,
                "The camera did not move back after the view cleared.");
            Require(Mathf.Abs(
                    cameraController.CurrentCameraDistance -
                    desiredDistance) < 0.05f,
                "The recovered target distance is incorrect.");
            Require(Vector3.Distance(
                    cameraController.transform.position,
                    cameraController.UnobstructedPosition) < 0.12f,
                "The camera did not smoothly return to its profile position. " +
                "Remaining distance=" +
                Vector3.Distance(
                    cameraController.transform.position,
                    cameraController.UnobstructedPosition) + ".");
        }

        private static void ValidateProfile(string expectedName)
        {
            CameraProfile profile = cameraController.ActiveProfile;
            Require(profile != null && profile.name.Contains(expectedName),
                expectedName + " camera profile was not selected.");
            Require(!cameraController.IsViewObstructed,
                expectedName + " camera profile detected a false obstruction.");
            Require(Mathf.Abs(
                    cameraController.CurrentCameraDistance -
                    DesiredDistance(profile)) < 0.05f,
                expectedName + " camera distance was modified in open space.");
        }

        private static float DesiredDistance(CameraProfile profile)
        {
            return Vector3.Distance(
                motor.transform.position + profile.LookOffset,
                motor.transform.position + profile.WorldOffset);
        }

        private static void TeleportToZone(string zoneName)
        {
            GameObject zone = GameObject.Find(zoneName);
            Require(zone != null, zoneName + " is missing.");
            Vector3 position = zone.transform.position;
            position.y = AnchorPosition(
                CheatRoomSceneOrganizer.PlayerSpawnAnchorName).y;
            Teleport(position);
        }

        private static void Teleport(Vector3 position)
        {
            bool wasEnabled = characterController.enabled;
            characterController.enabled = false;
            motor.transform.SetPositionAndRotation(
                position,
                Quaternion.identity);
            characterController.enabled = wasEnabled;
            Physics.SyncTransforms();
            cameraController.RefreshActiveZones(motor);
        }

        private static Vector3 AnchorPosition(string anchorName)
        {
            GameObject anchor = GameObject.Find(anchorName);
            Require(anchor != null, "CheatRoom test anchor is missing: " +
                anchorName + ".");
            return anchor.transform.position;
        }

        private static void Complete()
        {
            obstacle.SetActive(true);
            EditorApplication.update -= Tick;
            EditorApplication.ExitPlaymode();
        }

        private static void Fail(Exception exception)
        {
            if (obstacle != null)
            {
                obstacle.SetActive(true);
            }
            SessionState.SetString(ErrorKey, exception.ToString());
            EditorApplication.update -= Tick;
            if (EditorApplication.isPlaying)
            {
                EditorApplication.ExitPlaymode();
            }
            else
            {
                Finish(1, "Camera occlusion Play Mode smoke test failed: " +
                    exception);
            }
        }

        private static void Require(bool condition, string message)
        {
            if (!condition)
            {
                throw new InvalidOperationException(message);
            }
        }

        private static void Finish(int exitCode, string message)
        {
            SessionState.EraseBool(RunningKey);
            bool exitWhenFinished = SessionState.GetBool(
                ExitWhenFinishedKey,
                false);
            SessionState.EraseBool(ExitWhenFinishedKey);
            SessionState.EraseString(ErrorKey);
            if (exitCode == 0)
            {
                Debug.Log(message);
            }
            else
            {
                Debug.LogError(message);
            }
            if (Application.isBatchMode || exitWhenFinished)
            {
                EditorApplication.Exit(exitCode);
            }
        }

        private enum TestPhase
        {
            Obstructed,
            Recovery,
            TopDownProfile,
            CloseProfile
        }
    }
}
