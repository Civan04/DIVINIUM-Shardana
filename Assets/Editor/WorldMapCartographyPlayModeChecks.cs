using System;
using System.Collections;
using System.Linq;
using DiviniumShardana.Mapping;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Localization.Settings;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    internal static class WorldMapCartographyPlayModeChecks
    {
        public static IEnumerator Verify()
        {
            yield return WorldMapPlayModeChecks.Wait(() => GameSaveSession.IsGameplayReady && LocalizationSettings.InitializationOperation.IsDone, "Scene not ready.");
            var menu = Object.FindFirstObjectByType<GameMenuController>(); var view = menu.View; var world = view.worldMapView;
            var map = MapSystemController.Instance; var areaBefore = map.AreaDefinition; var player = map.Player;
            var minimap = Object.FindObjectsByType<MapView>(FindObjectsSortMode.None).First(item => item.PresentationMode == MapPresentationMode.Minimap);
            var progress = Object.FindFirstObjectByType<GameProgressSaveComponent>();
            var travel = Object.FindFirstObjectByType<FastTravelService>();
            var before = new GameSaveData(); progress.CaptureSave(before); travel.CaptureSave(before);
            Vector3 positionBefore = player.position;
            var locale = LocalizationSettings.SelectedLocale;
            var devices = InputSystem.devices.Where(device => device.enabled).ToArray();
            var routing = InputSystem.settings.editorInputBehaviorInPlayMode;
            var background = InputSystem.settings.backgroundBehavior;
            bool runInBackground = Application.runInBackground;
            Mouse mouse = null;
            Gamepad pad = null;
            try
            {
                Application.runInBackground = true;
                InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                foreach (var device in devices) InputSystem.DisableDevice(device);
                mouse = InputSystem.AddDevice<Mouse>();
                pad = InputSystem.AddDevice<Gamepad>();
                LocalizationSettings.SelectedLocale = LocalizationSettings.AvailableLocales.Locales.First(item => item.Identifier.Code == "it");
                progress.RestoreSave(new GameSaveData()); travel.RestoreSave(new GameSaveData());
                menu.OpenGameMenu(); yield return WorldMapPlayModeChecks.Wait(() => !menu.IsTransitioning, "Open stalled.");
                yield return WorldMapPlayModeChecks.Click(mouse, view.worldMapButton.transform as RectTransform);
                yield return WorldMapPlayModeChecks.Wait(() => !menu.IsTransitioning, "Mondo stalled.");
                Require(!world.HasPlayerPosition && !world.playerMarker.gameObject.activeSelf, "CheatRoom invented a geographic position.");
                Require(!world.GetComponentsInChildren<MapMarkerVisual>().Any(marker => marker.Definition != null), "Unknown city leaked.");
                Require(!view.markerListContent.GetComponentsInChildren<MapDestinationRow>().Any(), "Unknown locality leaked in the list.");

                foreach (var placement in world.definition.AreaPlacements)
                {
                    map.Configure(placement.Area, player, map.MapCamera, minimap);
                    Vector3 point = placement.Area.WorldBounds.center;
                    if (placement.Area.AreaId == "chapter01_veins") point = new Vector3(0, 0, -10);
                    WorldMapPlayModeChecks.Place(player, point); yield return null;
                    Require(world.HasPlayerPosition && world.playerMarker.gameObject.activeInHierarchy, "No marker for " + placement.Area.AreaId);
                    Require(placement.TryProject(point, out Vector2 expected) && Vector2.Distance(expected, world.PlayerMapPosition) < .00001f,
                        "Marker does not follow live Transform: " + placement.Area.AreaId);
                    world.SetZoom(1); yield return null;
                    Require(world.playerMarker.localScale == Vector3.one * .5f, "Zoom enlarged the position marker.");
                    world.SetZoom(0);
                }
                var veins = world.definition.AreaPlacements.Single(placement => placement.Area.AreaId == "chapter01_veins").Area;
                map.Configure(veins, player, map.MapCamera, minimap);
                WorldMapPlayModeChecks.Place(player, new Vector3(0, 0, -21)); yield return null;
                Vector2 start = world.PlayerMapPosition;
                WorldMapPlayModeChecks.Place(player, new Vector3(0, 0, 12)); yield return null;
                Require(Vector2.Distance(start, world.PlayerMapPosition) > .02f, "Walking along the route did not move the marker.");
                WorldMapPlayModeChecks.Place(player, new Vector3(0, 0, -21)); yield return null;
                Require(Vector2.Distance(start, world.PlayerMapPosition) < .00001f, "Backtracking did not return the marker.");
                WorldMapPlayModeChecks.Place(player, new Vector3(-18, 0, 55)); yield return null;
                Require(world.HasPlayerPosition, "Exterior branch lost the marker.");
                WorldMapPlayModeChecks.Place(player, new Vector3(0, 0, 8)); yield return null;

                // Reveal-only fixtures: no new chapter, inn visit event or travel unlock is authored here.
                foreach (var location in world.definition.Locations.Where(item => !item.IsTravelDestination)) progress.UnlockFlag(location.DiscoveryFlag);
                progress.UnlockFlag(GameProgressFlags.SaDomuFound);
                var visits = new GameSaveData(); visits.customData.Add(new SaveKeyValue { key = "map.fast_travel.visited_destinations",
                    value = "{\"version\":2,\"visitedDestinationIds\":[],\"visitedInnIds\":[\"salinas\",\"donigala\",\"maimoni\"]}" });
                travel.RestoreSave(visits); yield return WorldMapPlayModeChecks.Delay(.3f);
                Require(world.GetComponentsInChildren<MapMarkerVisual>().Count(marker => marker.Definition != null) == 9, "Revealed map does not have nine locality markers.");
                var listed = view.markerListContent.GetComponentsInChildren<MapDestinationRow>();
                Require(listed.Length == 9, "Discovered landmarks are missing from Destinations.");
                foreach (var location in world.definition.Locations.Where(item => !item.IsTravelDestination))
                {
                    var row = listed.Single(item => item.name == "Destination - " + location.Id);
                    Require(row.label.text == location.Name && row.icon.sprite == location.MarkerIcon,
                        "Landmark name or icon is wrong: " + location.Id);
                    EventSystem.current.SetSelectedGameObject(row.gameObject);
                    yield return WorldMapPlayModeChecks.Delay(.1f);
                    yield return WorldMapPlayModeChecks.Click(mouse, (RectTransform)row.transform);
                    Require(view.mapSelectionPanel.gameObject.activeSelf && view.selectedMarkerNameText.text == location.Name &&
                        !view.mapFastTravelButton.gameObject.activeSelf && !view.mapFastTravelButton.interactable,
                        "Landmark list selection lost its details or enabled teleport: " + location.Id);
                    yield return WorldMapPlayModeChecks.Pad(pad, GamepadButton.East);
                    Require(menu.IsOpen && view.mapDestinationsPopup.gameObject.activeInHierarchy, "Back dismissed the pinned list.");
                }
                yield return ChapterOnePanoramaPlayModeChecks.Capture("SinisMap_NewDestinations_1920.png", 1920, 1080);
                Require(!travel.IsUnlocked, "Map reveals granted fast travel.");
                InputSystem.QueueStateEvent(mouse, new MouseState { position = Vector2.one });
                EventSystem.current.SetSelectedGameObject(view.mapDestinationsButton.gameObject);
                yield return WorldMapPlayModeChecks.Pad(pad, GamepadButton.DpadLeft);
                Require(EventSystem.current.currentSelectedGameObject?.GetComponent<MapMarkerVisual>() != null,
                    "Controller cannot enter the world map markers.");
                yield return WorldMapPlayModeChecks.Pad(pad, GamepadButton.South);
                Require(view.mapSelectionPanel.gameObject.activeSelf, "Controller cannot inspect a world location.");
                yield return WorldMapPlayModeChecks.Pad(pad, GamepadButton.East);
                Require(!view.mapSelectionPanel.gameObject.activeSelf && menu.IsOpen, "Controller Back closed the journal.");
                foreach (var size in new[] { new Vector2Int(640, 480), new Vector2Int(1920, 1080), new Vector2Int(2560, 1080) })
                    yield return ChapterOnePanoramaPlayModeChecks.Capture("SinisMap_Fixture_" + size.x + ".png", size.x, size.y, () => {
                        Require(world.HasPlayerPosition && world.playerMarker.gameObject.activeInHierarchy, "Position disappeared after resize.");
                        Require(world.playerMarker.GetSiblingIndex() == world.playerMarker.parent.childCount - 1, "A destination covers the position marker.");
                        Require(world.scroll.content.rect.width * world.scroll.content.localScale.x >= world.scroll.viewport.rect.width - 1 &&
                            world.scroll.content.rect.height * world.scroll.content.localScale.y >= world.scroll.viewport.rect.height - 1,
                            "World map leaves letterbox bars.");
                        foreach (var marker in world.GetComponentsInChildren<MapMarkerVisual>().Where(item => item.Definition != null))
                        {
                            Vector2 uv = world.definition.Find(marker.Definition.MarkerId).Position;
                            var art = world.artwork.rectTransform;
                            Vector3 expected = art.rect.min + Vector2.Scale(uv, art.rect.size);
                            Vector3 actual = art.InverseTransformPoint(marker.IconImage.rectTransform.TransformPoint(marker.IconImage.rectTransform.rect.center));
                            Require(Vector3.Distance(expected, actual) < .1f, "Rendered locality icon is offset from its coordinate: " + marker.Definition.MarkerId);
                        }
                    });
                var agartha = world.GetComponentsInChildren<MapMarkerVisual>().Single(marker => marker.Definition?.MarkerId == "agartha");
                world.SetZoom(1);
                world.scroll.content.anchoredPosition = Vector2.zero;
                EventSystem.current.SetSelectedGameObject(agartha.Button.gameObject);
                yield return WorldMapPlayModeChecks.Delay(.2f);
                Require(world.scroll.content.anchoredPosition.sqrMagnitude > 1, "Focused landmark was not brought into view.");
                yield return WorldMapPlayModeChecks.Click(mouse, agartha.transform as RectTransform);
                Require(view.mapSelectionPanel.gameObject.activeSelf && view.selectedMarkerNameText.text == "Sa Cit\u00e0 de is Corrus", "Landmark cannot be inspected.");
                Require(!view.mapFastTravelButton.gameObject.activeSelf && !view.mapFastTravelButton.interactable,
                    "A landmark exposes a teleport command.");
                Require(EventSystem.current.currentSelectedGameObject == view.mapSelectionCloseButton.gameObject,
                    "Landmark focus moved to the hidden travel button.");
                yield return ChapterOnePanoramaPlayModeChecks.Capture("SinisMap_Landmark_1920.png", 1920, 1080);
                yield return MapControlsPlayModeChecks.Verify(menu, mouse, pad);
                menu.CloseGameMenu(); yield return WorldMapPlayModeChecks.Wait(() => !menu.IsTransitioning, "Close stalled.");
                Debug.Log("SINIS CARTOGRAPHY PASS: new clean texture and nine reveal-fixture landmarks, live C1 projection fixtures, backtracking, branch, zoom/resizing, no invented CheatRoom position or landmark teleports. Not a traversal of the four C1 scenes.");
            }
            finally
            {
                if (GameMenuController.IsAnyOpen) { menu.enabled = false; menu.enabled = true; }
                map.Configure(areaBefore, player, map.MapCamera, minimap); WorldMapPlayModeChecks.Place(player, positionBefore);
                progress.RestoreSave(before); travel.RestoreSave(before);
                LocalizationSettings.SelectedLocale = locale;
                if (mouse != null) InputSystem.RemoveDevice(mouse);
                if (pad != null) InputSystem.RemoveDevice(pad);
                foreach (var device in devices) if (device.added) InputSystem.EnableDevice(device);
                InputSystem.settings.editorInputBehaviorInPlayMode = routing; InputSystem.settings.backgroundBehavior = background;
                Application.runInBackground = runInBackground;
            }
        }

        private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    }
}
