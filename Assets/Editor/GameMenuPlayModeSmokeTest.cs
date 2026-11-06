using System;
using System.IO;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Mapping;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace DiviniumShardana.Editor
{
    [InitializeOnLoad]
    public static class GameMenuPlayModeSmokeTest
    {
        private const string RunningKey = "divinium.game_menu_smoke.running";
        private const string ErrorKey = "divinium.game_menu_smoke.error";
        private const string CheatRoomScenePath = "Assets/Scenes/CheatRoom.unity";

        private static GameMenuController controller;
        private static GameMenuView view;
        private static MapSystemController mapSystem;
        private static Camera mainCamera;
        private static int frame;
        private static TestPhase phase;

        static GameMenuPlayModeSmokeTest()
        {
            EditorApplication.playModeStateChanged -= HandlePlayModeStateChanged;
            EditorApplication.playModeStateChanged += HandlePlayModeStateChanged;
            EditorApplication.update -= Tick;
        }

        [MenuItem("DIVINIUM/Game Menu/Run Play Mode Smoke Test")]
        public static void Run()
        {
            SessionState.SetBool(RunningKey, true);
            SessionState.EraseString(ErrorKey);
            EditorSceneManager.OpenScene(CheatRoomScenePath);
            var saveSession = UnityEngine.Object.FindFirstObjectByType<GameSaveSession>(FindObjectsInactive.Include);
            if (saveSession != null)
            {
                var data = new SerializedObject(saveSession);
                foreach (string field in new[] { "loadActiveSlotOnStart", "autoSaveOnQuit", "autoSaveOnPause" })
                    data.FindProperty(field).boolValue = false;
                data.ApplyModifiedPropertiesWithoutUndo();
            }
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
                Finish(
                    string.IsNullOrEmpty(error) ? 0 : 1,
                    string.IsNullOrEmpty(error)
                        ? "Game menu Play Mode smoke test passed."
                        : "Game menu Play Mode smoke test failed: " + error);
            }
        }

        private static void BeginTest()
        {
            try
            {
                GameSaveSession session =
                    UnityEngine.Object.FindFirstObjectByType<GameSaveSession>(FindObjectsInactive.Include);
                if (session != null)
                {
                    session.gameObject.SetActive(false);
                }

                controller =
                    UnityEngine.Object.FindFirstObjectByType<GameMenuController>(FindObjectsInactive.Include);
                mapSystem =
                    UnityEngine.Object.FindFirstObjectByType<MapSystemController>(FindObjectsInactive.Include);
                view = controller != null ? controller.View : null;
                mainCamera = Camera.main;

                Require(controller != null, "GameMenuController is missing from Gameplay.");
                Require(
                    UnityEngine.Object.FindObjectsByType<GameMenuController>(
                        FindObjectsInactive.Include,
                        FindObjectsSortMode.None).Length == 1,
                    "Gameplay must contain exactly one GameMenuController.");
                Require(view != null && view.HasCoreReferences(), "GameMenuView is incomplete.");
                Require(view.HasMissionReferences(), "GameMenuView mission references are incomplete.");
                Require(view.HasInventoryReferences(), "GameMenuView inventory references are incomplete.");
                Require(view.HasPartyReferences(), "GameMenuView party references are incomplete.");
                Require(mapSystem != null && mapSystem.AreaDefinition != null, "Map system is unavailable.");
                Require(mainCamera != null, "Gameplay has no main camera.");
                Require(!controller.IsOpen && !view.rootGroup.gameObject.activeSelf,
                    "Game menu should start disabled.");
                ValidateOpenMenuBindings();

                controller.OpenGameMenu();
                frame = 0;
                phase = TestPhase.OpenSettle;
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
                    case TestPhase.OpenSettle:
                        if (!controller.IsTransitioning)
                        {
                            TestOpenState();
                            view.mapZoomSlider.value = 0.65f;
                            frame = 0;
                            phase = TestPhase.ZoomSettle;
                        }
                        else Require(++frame < 240, "Game menu opening fade did not settle.");
                        break;

                    case TestPhase.ZoomSettle:
                        if (++frame >= 5)
                        {
                            TestZoomAndSelection();
                            mapSystem.MapCamera.Render();
                            CaptureMenu("GameMenu_16x9.png", 1280, 720);
                            CaptureMenu("GameMenu_Ultrawide.png", 1720, 720);
                            CaptureMenu("GameMenu_LowResolution.png", 800, 600);
                            controller.CloseGameMenu();
                            frame = 0;
                            phase = TestPhase.CloseSettle;
                        }
                        break;

                    case TestPhase.CloseSettle:
                        if (!controller.IsTransitioning && !GameMenuController.IsAnyOpen && !view.rootGroup.gameObject.activeSelf)
                        {
                            TestClosedState();
                            controller.OpenGameMenu();
                            Require(GameMenuController.TryHandleBackInput(),
                                "Shared back handling did not consume the open game menu.");
                            Require(!controller.IsOpen, "Shared back handling did not close the game menu.");
                            Complete();
                        }
                        else Require(++frame < 240, "Game menu closing fade did not settle.");
                        break;
                }
            }
            catch (Exception exception)
            {
                Fail(exception);
            }
        }

        private static void TestOpenState()
        {
            Require(controller.IsOpen, "Game menu did not open.");
            Require(view.rootGroup.gameObject.activeSelf &&
                    view.rootGroup.alpha > 0.99f &&
                    view.rootGroup.interactable &&
                    view.rootGroup.blocksRaycasts,
                "Game menu root is not fully active.");
            Require(GameplayTimeCoordinator.IsPaused && Mathf.Approximately(Time.timeScale, 0f),
                "Opening the game menu did not pause gameplay.");
            Require(CursorStateCoordinator.ShouldShowCursor,
                "Opening the game menu did not request a visible cursor.");
            Require(
                EventSystem.current != null &&
                EventSystem.current.currentSelectedGameObject == view.mapTabButton.gameObject,
                "Game menu did not move keyboard/controller focus to the Map tab.");
            Require(mapSystem.IsFullMapMode, "Map system did not enter full-map mode.");
            Require(
                view.fullMapView.MapImage.texture == mapSystem.MapTexture &&
                view.fullMapView.FogImage.texture == mapSystem.FogTexture,
                "Full map does not share the minimap textures.");
            int expectedVisibleMarkers = 0;
            for (int i = 0;
                i < mapSystem.AreaDefinition.Markers.Count;
                i++)
            {
                if (mapSystem.IsMarkerVisible(
                    mapSystem.AreaDefinition.Markers[i],
                    MapPresentationMode.FullMap))
                {
                    expectedVisibleMarkers++;
                }
            }
            Require(
                mapSystem.AreaDefinition.Markers.Count > 0 &&
                view.fullMapView.VisibleMarkerCount ==
                    expectedVisibleMarkers,
                "Full-map markers do not respect their visibility settings " +
                "(expected " + expectedVisibleMarkers + ", found " +
                view.fullMapView.VisibleMarkerCount + ").");
            Require(CountActiveLocationButtons() == expectedVisibleMarkers,
                "Known-locations list does not match visible map markers.");
            Require(view.mapTabButton.interactable, "Map tab should be available.");
            Require(
                view.missionsTabButton.interactable &&
                view.inventoryTabButton.interactable &&
                view.partyTabButton.interactable,
                "All four implemented Game Menu tabs should be available.");
            Require(
                view.mapTabButton.transform.parent.GetComponent<HorizontalLayoutGroup>() != null,
                "Top tabs are not controlled by a HorizontalLayoutGroup.");
            Require(
                view.markerListContent.GetComponent<VerticalLayoutGroup>() != null,
                "Known locations are not controlled by a VerticalLayoutGroup.");
            Require(
                !string.IsNullOrWhiteSpace(view.mapAreaNameText.text) &&
                !string.IsNullOrWhiteSpace(view.mapExplorationText.text),
                "Localized map status text is missing.");
            UiTextReadabilityAssertions.AssertVisibleTextFits(
                view.mapPanel,
                "Game Menu map panel");
            UiTextReadabilityAssertions.AssertSiblingTextDoesNotOverlap(
                view.mapPanel,
                "Game Menu map panel");
        }

        private static void TestZoomAndSelection()
        {
            Require(Mathf.Abs(mapSystem.FullMapZoom - 0.65f) < 0.001f,
                "Map zoom slider is not connected to the map camera.");
            float fittedSize = Mathf.Max(
                mapSystem.AreaDefinition.WorldBounds.extents.z,
                mapSystem.AreaDefinition.WorldBounds.extents.x /
                ((float)mapSystem.MapTexture.width / mapSystem.MapTexture.height)) * 1.05f;
            Require(mapSystem.MapCamera.orthographicSize < fittedSize,
                "Map camera did not zoom in.");
            Require(view.mapZoomValueText.text == "165%", "Zoom value label is incorrect.");

            Button[] locationButtons = view.markerListContent.GetComponentsInChildren<Button>(false);
            Require(locationButtons.Length >= 1, "No selectable known location was created.");
            locationButtons[locationButtons.Length - 1].onClick.Invoke();
            Require(!string.IsNullOrWhiteSpace(view.selectedMarkerNameText.text),
                "Selecting a map marker did not update its details.");
            Require(!string.IsNullOrWhiteSpace(view.selectedMarkerDescriptionText.text),
                "Selected marker description is missing.");
        }

        private static void TestClosedState()
        {
            Require(!controller.IsOpen && !view.rootGroup.gameObject.activeSelf,
                "Game menu did not disable its root when closed.");
            Require(!GameplayTimeCoordinator.IsPaused && Mathf.Approximately(Time.timeScale, 1f),
                "Closing the game menu did not resume gameplay.");
            Require(!CursorStateCoordinator.ShouldShowCursor,
                "Closing the game menu did not release its cursor request.");
            Require(!mapSystem.IsFullMapMode, "Map system remained in full-map mode after closing.");
        }

        private static int CountActiveLocationButtons()
        {
            Button[] buttons = view.markerListContent.GetComponentsInChildren<Button>(true);
            int count = 0;
            for (int i = 0; i < buttons.Length; i++)
            {
                if (buttons[i].gameObject.activeSelf)
                {
                    count++;
                }
            }
            return count;
        }

        private static void ValidateOpenMenuBindings()
        {
            InputAction openMenuAction =
                InputSystem.actions?.FindAction("Player/OpenGameMenu", false);
            Require(openMenuAction != null, "Player/OpenGameMenu input action is missing.");

            bool hasKeyboardTab = false;
            bool hasGamepadSelect = false;
            for (int i = 0; i < openMenuAction.bindings.Count; i++)
            {
                string path = openMenuAction.bindings[i].path;
                hasKeyboardTab |= string.Equals(
                    path,
                    "<Keyboard>/tab",
                    StringComparison.OrdinalIgnoreCase);
                hasGamepadSelect |= string.Equals(
                    path,
                    "<Gamepad>/select",
                    StringComparison.OrdinalIgnoreCase);
            }
            Require(hasKeyboardTab, "OpenGameMenu is not bound to keyboard Tab.");
            Require(
                hasGamepadSelect,
                "OpenGameMenu is not bound to gamepad Select/View.");
        }

        private static void CaptureMenu(string fileName, int width, int height)
        {
            Canvas canvas = view.canvas;
            RenderMode previousMode = canvas.renderMode;
            Camera previousWorldCamera = canvas.worldCamera;
            float previousPlaneDistance = canvas.planeDistance;
            RenderTexture previousTarget = mainCamera.targetTexture;
            RenderTexture previousActive = RenderTexture.active;
            var renderTexture = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            var texture = new Texture2D(width, height, TextureFormat.RGB24, false);
            try
            {
                mapSystem.MapCamera.Render();
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = mainCamera;
                canvas.planeDistance = 1f;
                mainCamera.targetTexture = renderTexture;
                Canvas.ForceUpdateCanvases();
                mainCamera.Render();
                Canvas.ForceUpdateCanvases();
                mainCamera.Render();
                RenderTexture.active = renderTexture;
                texture.ReadPixels(new Rect(0f, 0f, width, height), 0, 0);
                texture.Apply();
                File.WriteAllBytes(Path.Combine(Path.GetTempPath(), fileName), texture.EncodeToPNG());
                Require(ContainsFinishedMenu(texture),
                    "Game menu visual composition is incomplete at " + width + "x" + height + ".");
            }
            finally
            {
                canvas.renderMode = previousMode;
                canvas.worldCamera = previousWorldCamera;
                canvas.planeDistance = previousPlaneDistance;
                mainCamera.targetTexture = previousTarget;
                RenderTexture.active = previousActive;
                renderTexture.Release();
                UnityEngine.Object.DestroyImmediate(renderTexture);
                UnityEngine.Object.DestroyImmediate(texture);
            }
        }

        private static bool ContainsFinishedMenu(Texture2D texture)
        {
            int darkPixels = 0;
            int goldPixels = 0;
            int tealPixels = 0;
            int variedMapPixels = 0;
            Color previousMapPixel = texture.GetPixel(
                Mathf.FloorToInt(texture.width * 0.12f),
                Mathf.FloorToInt(texture.height * 0.45f));

            for (int y = 0; y < texture.height; y += 4)
            {
                for (int x = 0; x < texture.width; x += 4)
                {
                    Color pixel = texture.GetPixel(x, y);
                    float luminance =
                        pixel.r * 0.2126f +
                        pixel.g * 0.7152f +
                        pixel.b * 0.0722f;
                    if (luminance < 0.12f)
                    {
                        darkPixels++;
                    }
                    if (pixel.r > 0.45f && pixel.g > 0.28f &&
                        pixel.r > pixel.b * 1.35f)
                    {
                        goldPixels++;
                    }
                    if (pixel.g > 0.28f && pixel.b > 0.25f &&
                        pixel.g > pixel.r * 1.25f)
                    {
                        tealPixels++;
                    }
                    if (x < texture.width * 0.72f && y > texture.height * 0.08f &&
                        y < texture.height * 0.82f &&
                        ColorDistance(pixel, previousMapPixel) > 0.09f)
                    {
                        variedMapPixels++;
                    }
                    if (x < texture.width * 0.72f)
                    {
                        previousMapPixel = pixel;
                    }
                }
            }

            return darkPixels > 1000 &&
                goldPixels > 20 &&
                tealPixels > 10 &&
                variedMapPixels > 100;
        }

        private static float ColorDistance(Color left, Color right)
        {
            return Mathf.Abs(left.r - right.r) +
                Mathf.Abs(left.g - right.g) +
                Mathf.Abs(left.b - right.b);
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
            OpenSettle,
            ZoomSettle,
            CloseSettle
        }
    }
}
