using System;
using System.IO;
using DiviniumShardana.Gameplay;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Settings;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace DiviniumShardana.Editor
{
    [InitializeOnLoad]
    public static class GameplayPrototypePlayModeSmokeTest
    {
        private const string RunningKey = "divinium.gameplay_prototype_smoke.running";
        private const string ErrorKey = "divinium.gameplay_prototype_smoke.error";
        private const string ExitWhenFinishedKey =
            "divinium.gameplay_prototype_smoke.exit";
        private const string CheatRoomScenePath = "Assets/Scenes/CheatRoom.unity";

        private static PlayerMotor motor;
        private static PlayerInteraction interaction;
        private static PlayerSaveComponent playerSave;
        private static CharacterController characterController;
        private static ZoneCameraController cameraController;
        private static Camera mainCamera;
        private static Vector3 phaseStartPosition;
        private static int frame;
        private static TestPhase phase;

        static GameplayPrototypePlayModeSmokeTest()
        {
            EditorApplication.playModeStateChanged -= HandlePlayModeStateChanged;
            EditorApplication.playModeStateChanged += HandlePlayModeStateChanged;
            EditorApplication.update -= Tick;
        }

        [MenuItem("DIVINIUM/Gameplay/Run Prototype Play Mode Smoke Test")]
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

        private static void HandlePlayModeStateChanged(PlayModeStateChange state)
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
                Finish(string.IsNullOrEmpty(error) ? 0 : 1, string.IsNullOrEmpty(error)
                    ? "Gameplay prototype Play Mode smoke test passed."
                    : "Gameplay prototype Play Mode smoke test failed: " + error);
            }
        }

        private static void BeginTest()
        {
            try
            {
                GameSaveSession saveSession = UnityEngine.Object.FindFirstObjectByType<GameSaveSession>(FindObjectsInactive.Include);
                if (saveSession != null)
                {
                    saveSession.gameObject.SetActive(false);
                }

                motor = UnityEngine.Object.FindFirstObjectByType<PlayerMotor>();
                interaction = UnityEngine.Object.FindFirstObjectByType<PlayerInteraction>();
                playerSave = UnityEngine.Object.FindFirstObjectByType<PlayerSaveComponent>();
                characterController = motor != null ? motor.GetComponent<CharacterController>() : null;
                cameraController = UnityEngine.Object.FindFirstObjectByType<ZoneCameraController>();
                mainCamera = Camera.main;

                Require(motor != null, "PlayerMotor is missing from Gameplay.");
                Require(motor.GetComponent<PlayerInputReader>() != null, "PlayerInputReader is missing from Player.");
                Require(interaction != null, "PlayerInteraction is missing from Player.");
                Require(playerSave != null && playerSave.gameObject == motor.gameObject, "PlayerSaveComponent is not attached to the real Player.");
                Require(characterController != null, "CharacterController is missing from Player.");
                Require(UnityEngine.Object.FindObjectsByType<PlayerSaveComponent>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length == 1,
                    "Gameplay must contain exactly one PlayerSaveComponent.");
                Require(cameraController != null && mainCamera != null, "Zone camera is not configured.");
                AccessibilityRuntimeController accessibilityRuntime =
                    UnityEngine.Object.FindFirstObjectByType<
                        AccessibilityRuntimeController>(
                            FindObjectsInactive.Include);
                Require(accessibilityRuntime != null,
                    "Accessibility runtime controller was not bootstrapped.");
                if (SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null)
                {
                    Require(mainCamera.TryGetComponent(
                            out UniversalAdditionalCameraData cameraData) &&
                        cameraData.renderPostProcessing,
                        "Gameplay camera is not applying display calibration post-processing.");
                }
                Require(Mathf.Approximately(
                        AccessibilityRuntimeController.CurrentExposure,
                        GameSettingsStore.BrightnessExposure),
                    "Saved brightness was not applied to the runtime exposure.");
                Require(UnityEngine.Object.FindFirstObjectByType<InteractionPromptView>(FindObjectsInactive.Include) != null, "Gameplay interaction HUD is missing.");
                Require(GameObject.Find("Top-Down Camera Zone")?.GetComponent<CameraZone>() != null, "Top-down camera zone is missing.");
                Require(GameObject.Find("Close Camera Zone")?.GetComponent<CameraZone>() != null, "Close camera zone is missing.");
                ValidateInputActions();
                ValidateResponsiveHud();

                motor.enabled = false;
                Teleport(
                    AnchorPosition(
                        CheatRoomSceneOrganizer.PlayerSpawnAnchorName),
                    Quaternion.identity);
                phase = TestPhase.InitialSettle;
                frame = 0;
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
                    case TestPhase.InitialSettle:
                        if (++frame >= 5)
                        {
                            CameraProfile initialCameraProfile = cameraController.ActiveProfile;
                            Require(initialCameraProfile != null && initialCameraProfile.name.Contains("DefaultBehind"),
                                "Default camera profile was not selected. Active=" +
                                (initialCameraProfile != null ? initialCameraProfile.name : "<none>") +
                                ", playerPosition=" + motor.transform.position + ".");
                            Teleport(
                                AnchorPosition(
                                    CheatRoomSceneOrganizer.WalkStartAnchorName),
                                Quaternion.identity);
                            phaseStartPosition = motor.transform.position;
                            frame = 0;
                            phase = TestPhase.Walk;
                        }
                        break;

                    case TestPhase.Walk:
                        motor.SimulateMovement(Vector2.up, false, 1f / 60f);
                        if (++frame >= 45)
                        {
                            Require(Vector3.Distance(phaseStartPosition, motor.transform.position) > 1f, "Walking did not move the Player.");
                            Require(motor.CurrentSpeed <= motor.WalkSpeed + 0.1f, "Walking exceeded configured walk speed.");
                            Teleport(
                                AnchorPosition(
                                    CheatRoomSceneOrganizer.RunStartAnchorName),
                                Quaternion.identity);
                            phaseStartPosition = motor.transform.position;
                            frame = 0;
                            phase = TestPhase.Run;
                        }
                        break;

                    case TestPhase.Run:
                        motor.SimulateMovement(Vector2.up, true, 1f / 60f);
                        if (++frame >= 45)
                        {
                            Require(Vector3.Distance(phaseStartPosition, motor.transform.position) > 2f, "Running did not move the Player fast enough.");
                            Require(motor.CurrentSpeed > motor.WalkSpeed + 0.5f, "Sprint did not reach running speed.");
                            Teleport(
                                AnchorPosition(
                                    CheatRoomSceneOrganizer.GuideInteractionAnchorName),
                                Quaternion.identity);
                            frame = 0;
                            phase = TestPhase.Interaction;
                        }
                        break;

                    case TestPhase.Interaction:
                        if (++frame >= 4)
                        {
                            interaction.RefreshTarget();
                            Component interactionComponent =
                                interaction.CurrentTarget as Component;
                            Require(
                                interaction.CurrentTarget is
                                    Dialogue.NpcDialogueInteractable &&
                                interactionComponent != null &&
                                interactionComponent.gameObject.name ==
                                    "Guide Beacon",
                                "Guide Beacon was not selected after the interaction teleport. Actual=" +
                                (interactionComponent != null
                                    ? interactionComponent.gameObject.name
                                    : "<none>") + ".");
                            Require(interaction.TryInteract(), "Interaction command did not complete.");
                            Require(
                                Dialogue.DialogueController.IsDialogueActive,
                                "Guide Beacon did not start its assigned dialogue.");
                            UnityEngine.Object.FindFirstObjectByType<Dialogue.DialogueController>()?.AbortDialogue();
                            Require(!Dialogue.DialogueController.IsDialogueActive && Time.timeScale > 0f,
                                "Closing the interaction dialogue did not restore gameplay time.");
                            Teleport(
                                AnchorPosition(
                                    CheatRoomSceneOrganizer.TopDownEntryAnchorName),
                                Quaternion.identity);
                            frame = 0;
                            phase = TestPhase.TopDownZone;
                        }
                        break;

                    case TestPhase.TopDownZone:
                        motor.SimulateMovement(Vector2.up, false, 1f / 60f);
                        if (++frame >= 30)
                        {
                            cameraController.RefreshActiveZones(motor);
                            Require(cameraController.ActiveProfile != null && cameraController.ActiveProfile.name.Contains("TopDown"),
                                "Entering the top-down zone did not change camera profile.");
                            Teleport(
                                AnchorPosition(
                                    CheatRoomSceneOrganizer.CloseCameraEntryAnchorName),
                                Quaternion.identity);
                            frame = 0;
                            phase = TestPhase.CloseZone;
                        }
                        break;

                    case TestPhase.CloseZone:
                        motor.SimulateMovement(Vector2.up, false, 1f / 60f);
                        if (++frame >= 30)
                        {
                            cameraController.RefreshActiveZones(motor);
                            Require(cameraController.ActiveProfile != null && cameraController.ActiveProfile.name.Contains("Close"),
                                "Entering the close zone did not change camera profile.");
                            TestPlayerSaveRoundTrip();
                            Teleport(
                                AnchorPosition(
                                    CheatRoomSceneOrganizer.PlayerSpawnAnchorName),
                                Quaternion.identity);
                            cameraController.SnapToActiveProfile();
                            frame = 0;
                            phase = TestPhase.Capture;
                        }
                        break;

                    case TestPhase.Capture:
                        if (++frame >= 5)
                        {
                            CaptureCamera("GameplayPrototype_16x9.png", 1280, 720);
                            CaptureCamera("GameplayPrototype_Ultrawide.png", 1720, 720);
                            CaptureCamera("GameplayPrototype_LowResolution.png", 800, 600);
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

        private static void ValidateInputActions()
        {
            InputActionMap player = InputSystem.actions?.FindActionMap("Player", false);
            Require(player != null, "Project Input System has no Player action map.");
            Require(player.FindAction("Look", false) == null, "Look action should not exist in the fixed-camera prototype.");
            Require(player.FindAction("Jump", false) == null, "Jump action should not exist in the prototype.");
            Require(player.FindAction("Crouch", false) == null, "Crouch action should not exist in the prototype.");
            Require(player.FindAction("Move", false) != null, "Move action is missing.");
            Require(player.FindAction("Sprint", false) != null, "Sprint action is missing.");
            InputAction interactAction = player.FindAction("Interact", false);
            Require(interactAction != null && string.IsNullOrEmpty(interactAction.interactions), "Interact must respond to a normal button press.");
            InputAction gameMenu = player.FindAction("OpenGameMenu", false);
            Require(gameMenu != null, "OpenGameMenu action is missing.");
            Require(HasBinding(gameMenu, "<Keyboard>/tab"), "OpenGameMenu has no Tab binding.");
            Require(HasBinding(gameMenu, "<Gamepad>/select"), "OpenGameMenu has no Gamepad Select/View binding.");
            InputAction pause = player.FindAction("Pause", false);
            Require(pause != null, "Pause action is missing.");
            Require(HasBinding(pause, "<Keyboard>/escape"), "Pause has no Escape binding.");
            Require(HasBinding(pause, "<Gamepad>/start"), "Pause has no Gamepad Start/Menu binding.");
        }

        private static void ValidateResponsiveHud()
        {
            InteractionPromptView view = UnityEngine.Object.FindFirstObjectByType<InteractionPromptView>(FindObjectsInactive.Include);
            CanvasScaler scaler = view != null ? view.GetComponent<CanvasScaler>() : null;
            Require(scaler != null && scaler.uiScaleMode == CanvasScaler.ScaleMode.ScaleWithScreenSize,
                "Gameplay HUD is not configured for responsive scaling.");
            Require(scaler.referenceResolution == new Vector2(1920f, 1080f), "Gameplay HUD reference resolution is unexpected.");
            Require(view.BindingIcon != null &&
                view.InputGlyphCatalog != null,
                "Gameplay interaction HUD has no input glyph references.");

            view.SetPrompt("<Keyboard>/e", "E", "Interact");
            Require(view.BindingIcon.gameObject.activeSelf &&
                view.BindingIcon.sprite != null &&
                view.BindingIcon.sprite.name == "e",
                "Keyboard interaction glyph did not render.");
            view.SetPrompt(
                "<Gamepad>/buttonNorth",
                "Y",
                "Interact");
            Require(view.BindingIcon.gameObject.activeSelf &&
                view.BindingIcon.sprite != null &&
                view.BindingIcon.sprite.name == "xy",
                "Controller interaction glyph did not render.");
            view.HidePrompt();
        }

        private static bool HasBinding(InputAction action, string path)
        {
            for (int i = 0; i < action.bindings.Count; i++)
            {
                if (string.Equals(action.bindings[i].path, path, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }

        private static void TestPlayerSaveRoundTrip()
        {
            GameSaveData data = new GameSaveData();
            Vector3 expectedPosition = motor.transform.position;
            float expectedRotation = motor.transform.eulerAngles.y;
            playerSave.CaptureSave(data);
            Teleport(
                AnchorPosition(CheatRoomSceneOrganizer.SaveTestAnchorName),
                Quaternion.Euler(0f, 137f, 0f));
            playerSave.RestoreSave(data);
            Require(Vector3.Distance(motor.transform.position, expectedPosition) < 0.01f, "Player position did not restore from save data.");
            Require(Mathf.Abs(Mathf.DeltaAngle(motor.transform.eulerAngles.y, expectedRotation)) < 0.1f, "Player rotation did not restore from save data.");
        }

        private static void Teleport(Vector3 position, Quaternion rotation)
        {
            bool wasEnabled = characterController.enabled;
            characterController.enabled = false;
            motor.transform.SetPositionAndRotation(position, rotation);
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

        private static void CaptureCamera(string fileName, int width, int height)
        {
            string fullPath = Path.Combine(Path.GetTempPath(), fileName);
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath));
            RenderTexture renderTexture = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            Texture2D texture = new Texture2D(width, height, TextureFormat.RGB24, false);
            RenderTexture previousActive = RenderTexture.active;
            RenderTexture previousTarget = mainCamera.targetTexture;
            try
            {
                mainCamera.targetTexture = renderTexture;
                mainCamera.Render();
                RenderTexture.active = renderTexture;
                texture.ReadPixels(new Rect(0f, 0f, width, height), 0, 0);
                texture.Apply();
                Require(HasVisibleVariation(texture), "Camera capture is blank: " + fileName);
                File.WriteAllBytes(fullPath, texture.EncodeToPNG());
            }
            finally
            {
                mainCamera.targetTexture = previousTarget;
                RenderTexture.active = previousActive;
                UnityEngine.Object.DestroyImmediate(texture);
                renderTexture.Release();
                UnityEngine.Object.DestroyImmediate(renderTexture);
            }
        }

        private static bool HasVisibleVariation(Texture2D texture)
        {
            Color background = mainCamera.backgroundColor;
            int different = 0;
            int sampled = 0;
            for (int y = 0; y < texture.height; y += 24)
            {
                for (int x = 0; x < texture.width; x += 24)
                {
                    Color pixel = texture.GetPixel(x, y);
                    if (Mathf.Abs(pixel.r - background.r) + Mathf.Abs(pixel.g - background.g) + Mathf.Abs(pixel.b - background.b) > 0.08f)
                    {
                        different++;
                    }
                    sampled++;
                }
            }
            return sampled > 0 && different > sampled / 20;
        }

        private static void Complete()
        {
            EditorApplication.update -= Tick;
            EditorApplication.ExitPlaymode();
        }

        private static void Fail(Exception exception)
        {
            EditorApplication.update -= Tick;
            SessionState.SetString(ErrorKey, exception.ToString());
            if (EditorApplication.isPlaying)
            {
                EditorApplication.ExitPlaymode();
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
            EditorApplication.update -= Tick;
            SessionState.EraseBool(RunningKey);
            SessionState.EraseString(ErrorKey);
            bool exitWhenFinished =
                SessionState.GetBool(
                    ExitWhenFinishedKey,
                    false);
            SessionState.EraseBool(ExitWhenFinishedKey);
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
            InitialSettle,
            Walk,
            Run,
            Interaction,
            TopDownZone,
            CloseZone,
            Capture
        }
    }
}
