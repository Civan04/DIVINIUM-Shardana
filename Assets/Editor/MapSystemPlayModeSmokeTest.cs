using System;
using System.IO;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Mapping;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Settings;
using DiviniumShardana.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace DiviniumShardana.Editor
{
    [InitializeOnLoad]
    public static class MapSystemPlayModeSmokeTest
    {
        private const string RunningKey = "divinium.map_system_smoke.running";
        private const string ErrorKey = "divinium.map_system_smoke.error";
        private const string CheatRoomScenePath = "Assets/Scenes/CheatRoom.unity";

        private static MapSystemController controller;
        private static MapDiscoverySaveComponent saveComponent;
        private static MapView minimapView;
        private static WorldEnvironmentController environment;
        private static Transform player;
        private static CharacterController characterController;
        private static Camera mainCamera;
        private static Canvas hudCanvas;
        private static Vector3 initialMapCameraPosition;
        private static Vector3 firstRevealedPosition;
        private static Vector3 secondRevealedPosition;
        private static float initialExploredFraction;
        private static bool minimapOrientationExisted;
        private static int originalMinimapOrientation;
        private static int frame;
        private static TestPhase phase;

        static MapSystemPlayModeSmokeTest()
        {
            EditorApplication.playModeStateChanged -= HandlePlayModeStateChanged;
            EditorApplication.playModeStateChanged += HandlePlayModeStateChanged;
            EditorApplication.update -= Tick;
        }

        [MenuItem("DIVINIUM/Map/Run Map System Play Mode Smoke Test")]
        public static void Run()
        {
            SessionState.SetBool(RunningKey, true);
            SessionState.EraseString(ErrorKey);
            EditorSceneManager.OpenScene(CheatRoomScenePath);
            EditorApplication.EnterPlaymode();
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
                    ? "Map system Play Mode smoke test passed."
                    : "Map system Play Mode smoke test failed: " + error);
            }
        }

        private static void BeginTest()
        {
            try
            {
                GameSaveSession session = UnityEngine.Object.FindFirstObjectByType<GameSaveSession>(FindObjectsInactive.Include);
                if (session != null)
                {
                    session.gameObject.SetActive(false);
                }

                controller = UnityEngine.Object.FindFirstObjectByType<MapSystemController>(FindObjectsInactive.Include);
                saveComponent = UnityEngine.Object.FindFirstObjectByType<MapDiscoverySaveComponent>(FindObjectsInactive.Include);
                MapView[] mapViews = UnityEngine.Object.FindObjectsByType<MapView>(
                    FindObjectsInactive.Include,
                    FindObjectsSortMode.None);
                for (int i = 0; i < mapViews.Length; i++)
                {
                    if (mapViews[i].PresentationMode == MapPresentationMode.Minimap)
                    {
                        minimapView = mapViews[i];
                        break;
                    }
                }
                environment = UnityEngine.Object.FindFirstObjectByType<WorldEnvironmentController>(FindObjectsInactive.Include);
                mainCamera = Camera.main;
                player = GameObject.FindGameObjectWithTag("Player")?.transform;
                characterController = player != null ? player.GetComponent<CharacterController>() : null;
                hudCanvas = minimapView != null ? minimapView.GetComponentInParent<Canvas>() : null;

                minimapOrientationExisted = PlayerPrefs.HasKey(
                    GameSettingsKeys.MinimapOrientation);
                originalMinimapOrientation = PlayerPrefs.GetInt(
                    GameSettingsKeys.MinimapOrientation,
                    0);
                PlayerPrefs.SetInt(GameSettingsKeys.MinimapOrientation, 0);

                Require(controller != null, "MapSystemController is missing from Gameplay.");
                Require(UnityEngine.Object.FindObjectsByType<MapSystemController>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length == 1,
                    "Gameplay must contain exactly one MapSystemController.");
                Require(saveComponent != null, "MapDiscoverySaveComponent is missing from Gameplay.");
                Require(minimapView != null && minimapView.HasCoreReferences, "Minimap MapView is incomplete.");
                Require(environment != null, "WorldEnvironmentController is missing from Gameplay.");
                Require(player != null && characterController != null, "Gameplay player is unavailable for map testing.");
                Require(mainCamera != null && hudCanvas != null, "Map HUD has no main camera or Canvas.");

                environment.BeginDay("prologue_day_01", 0f);
                environment.SetPhase(TimeOfDayPhase.Afternoon, 0f);
                environment.SetWeatherOverride("clear", 0f);
                controller.SetFullMapMode(false);
                Teleport(Vector3.zero, Quaternion.identity);
                controller.ClearDiscovery(false);
                firstRevealedPosition = player.position;
                controller.RevealAt(firstRevealedPosition);
                controller.RefreshFogNow();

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
                        if (++frame >= 10)
                        {
                            TestInitialConfiguration();
                            initialMapCameraPosition = controller.MapCamera.transform.position;
                            initialExploredFraction = controller.ExploredFraction;
                            secondRevealedPosition = new Vector3(8f, 0f, 8f);
                            Teleport(secondRevealedPosition, Quaternion.Euler(0f, 90f, 0f));
                            controller.RevealAt(secondRevealedPosition);
                            controller.RefreshFogNow();
                            frame = 0;
                            phase = TestPhase.FollowMovedPlayer;
                        }
                        break;

                    case TestPhase.FollowMovedPlayer:
                        if (++frame >= 6)
                        {
                            TestDynamicFollowAndSave();
                            PlayerPrefs.SetInt(
                                GameSettingsKeys.MinimapOrientation,
                                1);
                            Teleport(
                                secondRevealedPosition,
                                Quaternion.Euler(0f, 45f, 0f));
                            frame = 0;
                            phase = TestPhase.RotatingMinimap;
                        }
                        break;

                    case TestPhase.RotatingMinimap:
                        if (++frame >= 4)
                        {
                            TestRotatingMinimap();
                            controller.SetFullMapMode(true);
                            frame = 0;
                            phase = TestPhase.FullMapMode;
                        }
                        break;

                    case TestPhase.FullMapMode:
                        if (++frame >= 4)
                        {
                            TestFullMapMode();
                            controller.SetFullMapMode(false);
                            Teleport(Vector3.zero, Quaternion.identity);
                            controller.RefreshFogNow();
                            frame = 0;
                            phase = TestPhase.VisualSettle;
                        }
                        break;

                    case TestPhase.VisualSettle:
                        if (++frame >= 8)
                        {
                            controller.MapCamera.Render();
                            Require(RenderTextureHasVariation(controller.MapTexture), "Minimap camera output is blank or visually flat.");
                            CaptureHud("MinimapHUD_16x9.png", 1280, 720);
                            CaptureHud("MinimapHUD_Ultrawide.png", 1720, 720);
                            CaptureHud("MinimapHUD_LowResolution.png", 800, 600);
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

        private static void TestInitialConfiguration()
        {
            Require(controller.AreaDefinition != null && controller.AreaDefinition.AreaId == "gameplay_cheat_room",
                "Gameplay map area definition is missing or incorrect.");
            Require(controller.MapTexture != null && controller.MapTexture.IsCreated(), "Runtime minimap RenderTexture was not created.");
            Require(controller.MapTexture.width == 512 && controller.MapTexture.height == 320,
                "Minimap RenderTexture dimensions are unexpected.");
            Require(controller.FogTexture != null && controller.FogTexture.width == controller.AreaDefinition.FogResolution,
                "Discovery fog texture was not created at the configured resolution.");
            Require(controller.MapCamera != null && controller.MapCamera.orthographic && controller.MapCamera.targetTexture == controller.MapTexture,
                "Minimap camera is not configured as an orthographic RenderTexture camera.");
            Require(minimapView.PresentationMode == MapPresentationMode.Minimap,
                "HUD MapView is not configured in minimap mode.");
            Require(minimapView.HasRotationRoot,
                "HUD MapView has no rotating content root.");
            Require(minimapView.MapImage.texture == controller.MapTexture && minimapView.FogImage.texture == controller.FogTexture,
                "HUD MapView is not bound to the shared map textures.");

            int hiddenLayer = LayerMask.NameToLayer("MinimapHidden");
            Require(hiddenLayer >= 0 && (controller.MapCamera.cullingMask & (1 << hiddenLayer)) == 0,
                "Minimap camera does not exclude the MinimapHidden layer.");
            Require((controller.MapCamera.cullingMask & (1 << LayerMask.NameToLayer("UI"))) == 0,
                "Minimap camera does not exclude the UI layer.");
            UniversalAdditionalCameraData cameraData = controller.MapCamera.GetComponent<UniversalAdditionalCameraData>();
            Require(cameraData != null && !cameraData.renderShadows && !cameraData.renderPostProcessing,
                "Minimap camera should render without shadows or post-processing.");
            Transform spriteVisual = player.Find("Sprite Visual");
            Require(spriteVisual != null && spriteVisual.gameObject.layer == hiddenLayer,
                "Player Sprite Visual is not hidden from the minimap camera.");

            Require(controller.IsWorldPositionDiscovered(firstRevealedPosition), "Player start area was not revealed.");
            Vector3 farPosition = controller.AreaDefinition.WorldBounds.max - new Vector3(1f, 0f, 1f);
            Require(!controller.IsWorldPositionDiscovered(farPosition), "A distant area started discovered unexpectedly.");
            Require(controller.ExploredFraction > 0f && controller.ExploredFraction < 0.5f,
                "Initial discovery percentage is outside a useful range.");
            Require(ReadFogAlpha(firstRevealedPosition) < 0.05f, "Current player area is still covered by fog.");
            Require(ReadFogAlpha(farPosition) > 0.8f, "Never-visited area is not sufficiently obscured.");

            VerticalLayoutGroup stack = hudCanvas.GetComponentInChildren<VerticalLayoutGroup>(true);
            Require(stack != null && stack.transform.name == "Map Status Stack", "Map and world status are not using the shared vertical HUD stack.");
            Require(hudCanvas.GetComponent<WorldEnvironmentDebugView>() != null,
                "Existing world environment status panel was not retained beneath the minimap.");
        }

        private static void TestDynamicFollowAndSave()
        {
            Vector3 mapCameraPosition = controller.MapCamera.transform.position;
            Require(Vector2.Distance(
                    new Vector2(initialMapCameraPosition.x, initialMapCameraPosition.z),
                    new Vector2(mapCameraPosition.x, mapCameraPosition.z)) > 1f,
                "Minimap camera did not follow the moved player.");
            Require(controller.IsWorldPositionDiscovered(firstRevealedPosition) && controller.IsWorldPositionDiscovered(secondRevealedPosition),
                "Dynamic discovery did not retain both visited locations.");
            Require(controller.ExploredFraction > initialExploredFraction,
                "Explored percentage did not increase after moving to a new area.");
            Require(minimapView.PlayerMarker.gameObject.activeSelf, "Player marker is not visible on the minimap.");
            Require(minimapView.PlayerMarker.anchorMin.x >= 0f && minimapView.PlayerMarker.anchorMin.x <= 1f &&
                    minimapView.PlayerMarker.anchorMin.y >= 0f && minimapView.PlayerMarker.anchorMin.y <= 1f,
                "Player marker is outside the minimap viewport.");

            float savedExploration = controller.ExploredFraction;
            var data = new GameSaveData();
            saveComponent.CaptureSave(data);
            SaveKeyValue discoveryEntry = data.customData.Find(entry => entry != null && entry.key == "map.discovery.gameplay_cheat_room");
            Require(discoveryEntry != null && discoveryEntry.value.Length > 100,
                "Map discovery was not serialized into save custom data.");

            controller.ClearDiscovery(false);
            Require(!controller.IsWorldPositionDiscovered(firstRevealedPosition) && !controller.IsWorldPositionDiscovered(secondRevealedPosition),
                "Clearing discovery did not reset the map grid.");
            saveComponent.RestoreSave(data);
            Require(controller.IsWorldPositionDiscovered(firstRevealedPosition) && controller.IsWorldPositionDiscovered(secondRevealedPosition),
                "Visited locations did not survive map save round trip.");
            Require(Mathf.Abs(controller.ExploredFraction - savedExploration) < 0.0001f,
                "Explored percentage changed after map save round trip.");
        }

        private static void TestFullMapMode()
        {
            Require(controller.IsFullMapMode, "Map controller did not enter full-map presentation mode.");
            Require(controller.MapCamera.orthographicSize > controller.AreaDefinition.MinimapOrthographicSize,
                "Full-map mode did not widen the map camera view.");
            Bounds bounds = controller.AreaDefinition.WorldBounds;
            Vector3 cameraPosition = controller.MapCamera.transform.position;
            Require(Mathf.Abs(cameraPosition.x - bounds.center.x) < 0.01f && Mathf.Abs(cameraPosition.z - bounds.center.z) < 0.01f,
                "Full-map mode is not centered on the configured area bounds.");
            Require(Mathf.Abs(minimapView.ContentRotationDegrees) < 0.01f &&
                Mathf.Abs(minimapView.ContentScale - 1f) < 0.01f,
                "Opening the full map did not reset minimap-only rotation.");
        }

        private static void TestRotatingMinimap()
        {
            Require(
                Mathf.Abs(Mathf.DeltaAngle(
                    minimapView.ContentRotationDegrees,
                    45f)) < 0.5f,
                "Rotating minimap did not follow the player's heading.");
            Require(minimapView.ContentScale > 1.1f,
                "Rotating minimap did not compensate its rectangular frame.");
            Require(Mathf.Abs(Mathf.DeltaAngle(
                    minimapView.PlayerMarker.localEulerAngles.z,
                    0f)) < 0.5f,
                "Player marker does not stay upright in rotating mode.");
        }

        private static float ReadFogAlpha(Vector3 worldPosition)
        {
            Vector2 normalized = controller.AreaDefinition.WorldToNormalized(worldPosition);
            int x = Mathf.Clamp(Mathf.FloorToInt(normalized.x * controller.FogTexture.width), 0, controller.FogTexture.width - 1);
            int y = Mathf.Clamp(Mathf.FloorToInt(normalized.y * controller.FogTexture.height), 0, controller.FogTexture.height - 1);
            return controller.FogTexture.GetPixel(x, y).a;
        }

        private static void Teleport(Vector3 position, Quaternion rotation)
        {
            bool wasEnabled = characterController.enabled;
            characterController.enabled = false;
            player.SetPositionAndRotation(position, rotation);
            characterController.enabled = wasEnabled;
            Physics.SyncTransforms();
        }

        private static bool RenderTextureHasVariation(RenderTexture renderTexture)
        {
            RenderTexture previous = RenderTexture.active;
            var texture = new Texture2D(renderTexture.width, renderTexture.height, TextureFormat.RGB24, false);
            try
            {
                RenderTexture.active = renderTexture;
                texture.ReadPixels(new Rect(0f, 0f, renderTexture.width, renderTexture.height), 0, 0);
                texture.Apply();
                float minimum = 1f;
                float maximum = 0f;
                for (int y = 0; y < texture.height; y += 8)
                {
                    for (int x = 0; x < texture.width; x += 8)
                    {
                        Color pixel = texture.GetPixel(x, y);
                        float luminance = pixel.r * 0.2126f + pixel.g * 0.7152f + pixel.b * 0.0722f;
                        minimum = Mathf.Min(minimum, luminance);
                        maximum = Mathf.Max(maximum, luminance);
                    }
                }
                return maximum - minimum > 0.08f;
            }
            finally
            {
                RenderTexture.active = previous;
                UnityEngine.Object.DestroyImmediate(texture);
            }
        }

        private static void CaptureHud(string fileName, int width, int height)
        {
            RenderMode previousMode = hudCanvas.renderMode;
            Camera previousWorldCamera = hudCanvas.worldCamera;
            float previousPlaneDistance = hudCanvas.planeDistance;
            RenderTexture previousTarget = mainCamera.targetTexture;
            RenderTexture previousActive = RenderTexture.active;
            var renderTexture = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            var texture = new Texture2D(width, height, TextureFormat.RGB24, false);
            try
            {
                controller.MapCamera.Render();
                hudCanvas.renderMode = RenderMode.ScreenSpaceCamera;
                hudCanvas.worldCamera = mainCamera;
                hudCanvas.planeDistance = 1f;
                mainCamera.targetTexture = renderTexture;
                Canvas.ForceUpdateCanvases();
                mainCamera.Render();
                Canvas.ForceUpdateCanvases();
                mainCamera.Render();
                RenderTexture.active = renderTexture;
                texture.ReadPixels(new Rect(0f, 0f, width, height), 0, 0);
                texture.Apply();
                File.WriteAllBytes(Path.Combine(Path.GetTempPath(), fileName), texture.EncodeToPNG());
                Require(ContainsMapHud(texture), "Minimap HUD is blank or missing its visual frame at " + width + "x" + height + ".");
            }
            finally
            {
                hudCanvas.renderMode = previousMode;
                hudCanvas.worldCamera = previousWorldCamera;
                hudCanvas.planeDistance = previousPlaneDistance;
                mainCamera.targetTexture = previousTarget;
                RenderTexture.active = previousActive;
                renderTexture.Release();
                UnityEngine.Object.DestroyImmediate(renderTexture);
                UnityEngine.Object.DestroyImmediate(texture);
            }
        }

        private static bool ContainsMapHud(Texture2D texture)
        {
            int darkPixels = 0;
            int goldPixels = 0;
            int minimumX = Mathf.FloorToInt(texture.width * 0.58f);
            int minimumY = Mathf.FloorToInt(texture.height * 0.5f);
            for (int y = minimumY; y < texture.height; y += 3)
            {
                for (int x = minimumX; x < texture.width; x += 3)
                {
                    Color pixel = texture.GetPixel(x, y);
                    float luminance = pixel.r * 0.2126f + pixel.g * 0.7152f + pixel.b * 0.0722f;
                    if (luminance < 0.09f)
                    {
                        darkPixels++;
                    }
                    if (pixel.r > 0.45f && pixel.r > pixel.b * 1.35f && pixel.g > 0.3f && pixel.g < 0.8f)
                    {
                        goldPixels++;
                    }
                }
            }
            return darkPixels > 100 && goldPixels > 4;
        }

        private static void Complete()
        {
            EditorApplication.update -= Tick;
            RestorePreferences();
            EditorApplication.ExitPlaymode();
        }

        private static void Fail(Exception exception)
        {
            EditorApplication.update -= Tick;
            RestorePreferences();
            SessionState.SetString(ErrorKey, exception.ToString());
            if (EditorApplication.isPlaying)
            {
                EditorApplication.ExitPlaymode();
            }
        }

        private static void RestorePreferences()
        {
            if (minimapOrientationExisted)
            {
                PlayerPrefs.SetInt(
                    GameSettingsKeys.MinimapOrientation,
                    originalMinimapOrientation);
            }
            else
            {
                PlayerPrefs.DeleteKey(GameSettingsKeys.MinimapOrientation);
            }
            PlayerPrefs.Save();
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
            if (exitCode == 0)
            {
                Debug.Log(message);
            }
            else
            {
                Debug.LogError(message);
            }
            if (Application.isBatchMode)
            {
                EditorApplication.Exit(exitCode);
            }
        }

        private enum TestPhase
        {
            InitialSettle,
            FollowMovedPlayer,
            RotatingMinimap,
            FullMapMode,
            VisualSettle
        }
    }
}
