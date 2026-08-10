using System;
using System.Collections.Generic;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Mapping;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DiviniumShardana.Editor
{
    [InitializeOnLoad]
    public static class FastTravelPlayModeSmokeTest
    {
        private const string RunningKey =
            "divinium.fast_travel_smoke.running";
        private const string ErrorKey =
            "divinium.fast_travel_smoke.error";
        private const string CheatRoomScenePath =
            "Assets/Scenes/CheatRoom.unity";

        private static FastTravelService service;
        private static GameProgressSaveComponent progress;
        private static GameMenuController menu;
        private static GameMenuView view;
        private static MapAreaDefinition area;
        private static Transform player;
        private static CharacterController characterController;
        private static int frame;

        static FastTravelPlayModeSmokeTest()
        {
            EditorApplication.playModeStateChanged -=
                HandlePlayModeStateChanged;
            EditorApplication.playModeStateChanged +=
                HandlePlayModeStateChanged;
            EditorApplication.update -= Tick;
        }

        [MenuItem("DIVINIUM/Map/Run Fast Travel Play Mode Smoke Test")]
        public static void Run()
        {
            SessionState.SetBool(RunningKey, true);
            SessionState.EraseString(ErrorKey);
            EditorSceneManager.OpenScene(CheatRoomScenePath);
            EditorApplication.EnterPlaymode();
        }

        public static void RunFromCommandLine()
        {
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
                string error =
                    SessionState.GetString(ErrorKey, string.Empty);
                Finish(
                    string.IsNullOrEmpty(error) ? 0 : 1,
                    string.IsNullOrEmpty(error)
                        ? "Fast travel Play Mode smoke test passed."
                        : "Fast travel Play Mode smoke test failed: " +
                          error);
            }
        }

        private static void BeginTest()
        {
            try
            {
                GameSaveSession session =
                    UnityEngine.Object.FindFirstObjectByType<GameSaveSession>(
                        FindObjectsInactive.Include);
                if (session != null)
                {
                    session.gameObject.SetActive(false);
                }

                service =
                    UnityEngine.Object.FindFirstObjectByType<FastTravelService>(
                        FindObjectsInactive.Include);
                progress =
                    UnityEngine.Object.FindFirstObjectByType<GameProgressSaveComponent>(
                        FindObjectsInactive.Include);
                menu =
                    UnityEngine.Object.FindFirstObjectByType<GameMenuController>(
                        FindObjectsInactive.Include);
                view = menu != null ? menu.View : null;
                area = MapSystemController.Instance?.AreaDefinition;
                player = MapSystemController.Instance?.Player;
                characterController =
                    player != null
                        ? player.GetComponent<CharacterController>()
                        : null;

                Require(service != null,
                    "FastTravelService is missing from Gameplay.");
                Require(progress != null,
                    "GameProgressSaveComponent is unavailable.");
                Require(menu != null && view != null,
                    "Game Menu fast travel UI is unavailable.");
                Require(
                    view.mapFastTravelStatusText != null &&
                    view.mapFastTravelButton != null &&
                    view.mapFastTravelButtonLabel != null,
                    "Game Menu fast travel references are incomplete.");
                Require(area != null && player != null,
                    "Map area or player is unavailable.");
                Require(
                    area.Markers.Count >= 3 &&
                    CountFastTravelDestinations(area) == 3,
                    "Prototype fast travel destinations are incomplete.");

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
                if (++frame < 8)
                {
                    return;
                }

                RunAssertions();
                Complete();
            }
            catch (Exception exception)
            {
                Fail(exception);
            }
        }

        private static void RunAssertions()
        {
            MapMarkerDefinition central =
                FindMarker("central_hall");
            MapMarkerDefinition weather =
                FindMarker("weather_terminal");
            MapMarkerDefinition shard =
                FindMarker("shard_console");
            Require(
                central.FastTravelPoint &&
                weather.FastTravelPoint &&
                shard.FastTravelPoint,
                "Prototype markers are not configured as destinations.");

            Teleport(central.FastTravelArrivalPosition);
            service.RestoreSave(new GameSaveData());
            Require(service.VisitedDestinationCount == 1,
                "The initial destination was not registered.");
            Require(
                service.GetAvailability(central) ==
                FastTravelAvailability.Locked,
                "Fast travel should be locked before the story flag.");

            progress.UnlockFlag(
                GameProgressFlags.FastTravelUnlocked);
            Require(service.IsUnlocked,
                "The canonical fast travel flag did not unlock the service.");
            Require(
                service.GetAvailability(central) ==
                FastTravelAvailability.CurrentDestination,
                "The current destination state is incorrect.");
            Require(
                service.GetAvailability(weather) ==
                FastTravelAvailability.NotVisited,
                "An unvisited destination should require travel on foot.");

            Teleport(weather.FastTravelArrivalPosition);
            Require(service.RefreshVisitedDestinations() == 1,
                "A destination reached on foot was not registered.");
            Require(service.VisitedDestinationCount == 2,
                "Visited destination count is incorrect.");

            var capturedSave = new GameSaveData();
            service.CaptureSave(capturedSave);
            Require(
                capturedSave.customData.Exists(
                    entry => entry != null &&
                    entry.key ==
                    "map.fast_travel.visited_destinations"),
                "Visited destinations were not written to save data.");

            Teleport(new Vector3(12f, 0f, -8f));
            service.RestoreSave(new GameSaveData());
            Require(service.VisitedDestinationCount == 0,
                "Restoring empty data did not clear visited destinations.");
            service.RestoreSave(capturedSave);
            Require(
                service.IsDestinationVisited(central) &&
                service.IsDestinationVisited(weather) &&
                !service.IsDestinationVisited(shard),
                "Visited destinations were not restored correctly.");

            Teleport(central.FastTravelArrivalPosition);
            Require(
                service.GetAvailability(weather) ==
                FastTravelAvailability.Available,
                "A visited remote destination is not available.");
            Require(service.TryFastTravel(weather),
                "Fast travel did not move the player.");
            Require(
                PlanarDistance(
                    player.position,
                    weather.FastTravelArrivalPosition) < 0.05f,
                "Player arrived at the wrong position.");

            menu.OpenGameMenu();
            Require(menu.IsOpen,
                "Game Menu did not open for the fast travel UI test.");
            Require(
                view.mapFastTravelButton.gameObject.activeSelf &&
                view.mapFastTravelButton.interactable,
                "The selected visited destination is not actionable.");
            Require(
                !string.IsNullOrWhiteSpace(
                    view.mapFastTravelStatusText.text) &&
                !string.IsNullOrWhiteSpace(
                    view.mapFastTravelButtonLabel.text),
                "Fast travel UI text is missing.");

            view.mapFastTravelButton.onClick.Invoke();
            Require(!menu.IsOpen,
                "Successful fast travel did not close the Game Menu.");
            Require(
                PlanarDistance(
                    player.position,
                    central.FastTravelArrivalPosition) < 0.05f,
                "Game Menu travel selected the wrong destination.");
            Require(
                !GameplayTimeCoordinator.IsPaused &&
                Mathf.Approximately(Time.timeScale, 1f),
                "Fast travel left gameplay paused.");
        }

        private static MapMarkerDefinition FindMarker(
            string markerId)
        {
            IReadOnlyList<MapMarkerDefinition> markers =
                area.Markers;
            for (int i = 0; i < markers.Count; i++)
            {
                if (string.Equals(
                        markers[i].MarkerId,
                        markerId,
                        StringComparison.OrdinalIgnoreCase))
                {
                    return markers[i];
                }
            }
            throw new InvalidOperationException(
                "Marker '" + markerId + "' is missing.");
        }

        private static int CountFastTravelDestinations(
            MapAreaDefinition mapArea)
        {
            int count = 0;
            IReadOnlyList<MapMarkerDefinition> markers =
                mapArea.Markers;
            for (int i = 0; i < markers.Count; i++)
            {
                if (markers[i]?.FastTravelPoint == true)
                {
                    count++;
                }
            }
            return count;
        }

        private static void Teleport(Vector3 position)
        {
            bool wasEnabled =
                characterController != null &&
                characterController.enabled;
            if (wasEnabled)
            {
                characterController.enabled = false;
            }
            player.position = position;
            if (wasEnabled)
            {
                characterController.enabled = true;
            }
        }

        private static float PlanarDistance(
            Vector3 first,
            Vector3 second)
        {
            return Vector2.Distance(
                new Vector2(first.x, first.z),
                new Vector2(second.x, second.z));
        }

        private static void Complete()
        {
            EditorApplication.update -= Tick;
            EditorApplication.ExitPlaymode();
        }

        private static void Fail(Exception exception)
        {
            SessionState.SetString(
                ErrorKey,
                exception.GetBaseException().Message);
            Debug.LogException(exception);
            EditorApplication.update -= Tick;
            if (EditorApplication.isPlaying)
            {
                EditorApplication.ExitPlaymode();
            }
            else
            {
                Finish(1, "Fast travel test failed: " +
                    exception.GetBaseException().Message);
            }
        }

        private static void Require(
            bool condition,
            string message)
        {
            if (!condition)
            {
                throw new InvalidOperationException(message);
            }
        }

        private static void Finish(int exitCode, string message)
        {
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
    }
}
