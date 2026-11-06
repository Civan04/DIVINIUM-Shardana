using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using DiviniumShardana.Mapping;
using DiviniumShardana.Dialogue;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Story;
using DiviniumShardana.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    internal static class WorldMapHomeTravelPlayModeChecks
    {
        public static IEnumerator Verify()
        {
            yield return WorldMapPlayModeChecks.Wait(() => GameSaveSession.IsGameplayReady, "Source not ready.");
            var session = Object.FindFirstObjectByType<GameSaveSession>();
            var storageField = typeof(GameSaveManager).GetField("storageOverride", BindingFlags.Static | BindingFlags.NonPublic);
            object previousStorage = storageField.GetValue(null);
            bool hadSlot = PlayerPrefs.HasKey(GameSaveManager.ActiveSlotPreferenceKey); int previousSlot = GameSaveManager.ActiveSlotIndex;
            string directory = Path.Combine(Path.GetTempPath(), "divinium-home-travel-" + Guid.NewGuid().ToString("N"));
            var storage = new GameSaveStorage(directory); Directory.CreateDirectory(directory);
            var devices = InputSystem.devices.Where(device => device.enabled).ToArray();
            var routing = InputSystem.settings.editorInputBehaviorInPlayMode;
            var background = InputSystem.settings.backgroundBehavior;
            bool runInBackground = Application.runInBackground;
            Mouse mouse = null;
            try
            {
                Application.runInBackground = true;
                InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                foreach (var device in devices) InputSystem.DisableDevice(device);
                mouse = InputSystem.AddDevice<Mouse>();
                storageField.SetValue(null, storage);
                var fixture = JsonUtility.FromJson<GameSaveData>(File.ReadAllText(ChapterOneIntegralPlayModeChecks.CompletedSavePath));
                // Only this isolated fixture gains the C3 travel flag; production C1 cannot grant it.
                fixture.slotIndex = 0; fixture.sceneName = session.gameObject.scene.name;
                fixture.player.position = new SerializableVector3(MapSystemController.Instance.Player.position);
                fixture.unlockedFlags.Add(GameProgressFlags.FastTravelUnlocked.ToLowerInvariant());
                Require(GameSaveManager.Save(fixture), "Could not stage the isolated C1-derived fixture.");
                GameSaveManager.SetActiveSlot(0); Require(session.LoadActiveSlot(), "Could not restore fixture into CheatRoom.");
                yield return WorldMapPlayModeChecks.Delay(.2f);
                var menu = Object.FindFirstObjectByType<GameMenuController>(); var view = menu.View;
                var home = view.worldMapView.definition.Find("ft_sa_domu");
                menu.OpenGameMenu(); yield return WorldMapPlayModeChecks.Wait(() => !menu.IsTransitioning, "Journal open stalled.");
                yield return WorldMapPlayModeChecks.Click(mouse, view.worldMapButton.transform as RectTransform);
                yield return WorldMapPlayModeChecks.Wait(() => !menu.IsTransitioning, "World map stalled.");
                yield return WorldMapPlayModeChecks.Click(mouse, view.mapDestinationsButton.transform as RectTransform);
                var row = view.markerListContent.GetComponentsInChildren<UnityEngine.UI.Button>().Single(button => button.name == "Destination - ft_sa_domu");
                Vector3 beforeSelection = MapSystemController.Instance.Player.position;
                yield return WorldMapPlayModeChecks.Click(mouse, row.transform as RectTransform);
                Require(MapSystemController.Instance.Player.position == beforeSelection && view.mapFastTravelButton.interactable,
                    "Selecting Home travelled immediately or the valid route stayed disabled.");
                string original = File.ReadAllText(storage.GetPath(0));
                Directory.CreateDirectory(storage.GetPath(0) + ".tmp");
                yield return WorldMapPlayModeChecks.Click(mouse, view.mapFastTravelButton.transform as RectTransform);
                Require(menu.IsOpen && !LoadingScreen.IsLoading && SceneManager.GetActiveScene().name == "CheatRoom" &&
                    File.ReadAllText(storage.GetPath(0)) == original, "Failed transition write lost source state.");
                Directory.Delete(storage.GetPath(0) + ".tmp");
                yield return WorldMapPlayModeChecks.Click(mouse, view.mapFastTravelButton.transform as RectTransform);
                double deadline = EditorApplication.timeSinceStartup + 40;
                while (LoadingScreen.IsLoading || SceneManager.GetActiveScene().name != "Chapter01_SaDomu" || !GameSaveSession.IsGameplayReady)
                { Require(EditorApplication.timeSinceStartup < deadline, "Home scene transition did not finish."); yield return null; }
                session = Object.FindFirstObjectByType<GameSaveSession>();
                var arrival = Object.FindObjectsByType<SceneArrivalPoint>(FindObjectsSortMode.None).Single(point => point.ArrivalId == "sa_domu_entry");
                Require(Vector3.Distance(MapSystemController.Instance.Player.position, arrival.ArrivalPosition) < .25f,
                    "Home travel arrived away from the validated point.");
                Require(!DialogueController.IsDialogueActive && !NarrativeSlideshowController.IsPlaying && !GameMenuController.IsAnyOpen,
                    "Home travel replayed C1 narration or retained the journal.");
                Require(session.SaveNow(), "Could not persist arrival.");
                var persisted = GameSaveManager.Load(0);
                Require(persisted.sceneName == "Chapter01_SaDomu" && string.IsNullOrEmpty(SceneArrivalCoordinator.GetPendingArrival(persisted)) &&
                    persisted.unlockedFlags.Contains(GameProgressFlags.FastTravelUnlocked.ToLowerInvariant()) &&
                    persisted.bronze == fixture.bronze && JsonUtility.ToJson(persisted.party) == JsonUtility.ToJson(fixture.party),
                    "Home arrival save lost progression, party or currency.");
                Require(session.LoadActiveSlot(), "Could not reload arrival save.");
                yield return WorldMapPlayModeChecks.Delay(.2f);
                Require(Vector3.Distance(MapSystemController.Instance.Player.position, arrival.ArrivalPosition) < .25f &&
                    Object.FindFirstObjectByType<FastTravelService>().GetAvailability(home) == FastTravelAvailability.CurrentDestination,
                    "Arrival reload lost placement or allowed same-scene Home teleport.");
                menu = Object.FindFirstObjectByType<GameMenuController>(); view = menu.View;
                menu.OpenGameMenu(); yield return WorldMapPlayModeChecks.Wait(() => !menu.IsTransitioning, "Home journal stalled.");
                yield return WorldMapPlayModeChecks.Click(mouse, view.worldMapButton.transform as RectTransform);
                yield return WorldMapPlayModeChecks.Wait(() => !menu.IsTransitioning, "Home Mondo stalled.");
                var liveMap = MapSystemController.Instance;
                Require(view.worldMapView.HasPlayerPosition && view.worldMapView.playerMarker.gameObject.activeInHierarchy &&
                    view.worldMapView.definition.TryProjectPlayer(liveMap.AreaDefinition, liveMap.Player.position, out Vector2 expected) &&
                    Vector2.Distance(view.worldMapView.PlayerMapPosition, expected) < .00001f,
                    "World position marker did not restore in the actual Sa domu scene.");
                yield return ChapterOnePanoramaPlayModeChecks.Capture("SinisMap_ActualHomeReload_1920.png", 1920, 1080);
                menu.CloseGameMenu(); yield return WorldMapPlayModeChecks.Wait(() => !menu.IsTransitioning, "Home journal close stalled.");
                Debug.Log("WORLD MAP HOME TRAVEL PASS: actual UI selection/confirm, failed write retains source, retry, scene load, validated placement, no C1 replay, disk reload and same-scene guard. C3 flag is fixture-only.");
            }
            finally
            {
                session = Object.FindFirstObjectByType<GameSaveSession>();
                if (session != null)
                {
                    var data = new SerializedObject(session);
                    data.FindProperty("autoSaveOnQuit").boolValue = false; data.FindProperty("autoSaveOnPause").boolValue = false;
                    data.FindProperty("autoSaveIntervalSeconds").floatValue = 0; data.ApplyModifiedPropertiesWithoutUndo();
                }
                storageField.SetValue(null, previousStorage); Directory.Delete(directory, true);
                if (hadSlot) GameSaveManager.ActiveSlotIndex = previousSlot; else PlayerPrefs.DeleteKey(GameSaveManager.ActiveSlotPreferenceKey);
                PlayerPrefs.Save();
                if (mouse != null) InputSystem.RemoveDevice(mouse);
                foreach (var device in devices) if (device.added) InputSystem.EnableDevice(device);
                InputSystem.settings.editorInputBehaviorInPlayMode = routing; InputSystem.settings.backgroundBehavior = background;
                Application.runInBackground = runInBackground;
            }
        }
        private static void Require(bool value, string message) { if (!value) throw new InvalidOperationException(message); }
    }
}
