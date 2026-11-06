using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using DiviniumShardana.Mapping;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Settings;
using DiviniumShardana.UI;
using DiviniumShardana.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Localization.Settings;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    internal static class WorldMapPlayModeChecks
    {
        public static IEnumerator Verify()
        {
            yield return Wait(() => GameSaveSession.IsGameplayReady && LocalizationSettings.InitializationOperation.IsDone, "Scene not ready.");
            var menu = Object.FindFirstObjectByType<GameMenuController>(); var view = menu.View;
            var map = MapSystemController.Instance; var travel = Object.FindFirstObjectByType<FastTravelService>();
            var progress = Object.FindFirstObjectByType<GameProgressSaveComponent>();
            var baseline = new GameSaveData(); travel.CaptureSave(baseline); progress.CaptureSave(baseline);
            var locale = LocalizationSettings.SelectedLocale; var position = map.Player.position;
            var preferences = GameSettingsStore.Load(); var testPreferences = preferences.Clone();
            var devices = InputSystem.devices.Where(device => device.enabled).ToArray();
            var routing = InputSystem.settings.editorInputBehaviorInPlayMode; var background = InputSystem.settings.backgroundBehavior;
            bool runInBackground = Application.runInBackground;
            Mouse mouse = null; Keyboard keyboard = null; Gamepad pad = null;
            try
            {
                testPreferences.reduceMotion = false; GameSettingsStore.Save(testPreferences);
                Application.runInBackground = true;
                InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                foreach (var device in devices) InputSystem.DisableDevice(device);
                mouse = InputSystem.AddDevice<Mouse>(); keyboard = InputSystem.AddDevice<Keyboard>(); pad = InputSystem.AddDevice<Gamepad>();
                LocalizationSettings.SelectedLocale = LocalizationSettings.AvailableLocales.Locales.First(item => item.Identifier.Code == "it");
                yield return Delay(.1f);
                travel.RestoreSave(new GameSaveData());
                menu.OpenGameMenu(); yield return Wait(() => !menu.IsTransitioning, "Open stalled.");
                Require(view.localMapRoot.gameObject.activeInHierarchy && !view.worldMapRoot.gameObject.activeSelf, "Default is not Zona.");
                Require(!view.mapFastTravelButton.gameObject.activeSelf, "Local marker teleport is still exposed.");
                var legacy = map.AreaDefinition.Markers.First(); var playerBefore = map.Player.position;
                Require(!travel.TryFastTravel(legacy) && map.Player.position == playerBefore, "Legacy marker moved player.");
                menu.ShowWorldMap(true);
                Require(view.localMapRoot.gameObject.activeSelf && !view.worldMapRoot.gameObject.activeSelf,
                    "World view activated before local fade-out.");
                while (view.localMapRoot.gameObject.activeSelf)
                { Require(!view.worldMapRoot.gameObject.activeSelf, "Both map views are active during fade-out."); yield return null; }
                yield return Wait(() => !menu.IsTransitioning, "World fade-in stalled.");
                menu.ShowWorldMap(false); yield return Wait(() => !menu.IsTransitioning, "Local fade-in stalled.");
                yield return Click(mouse, view.worldMapButton.transform as RectTransform);
                yield return Wait(() => !menu.IsTransitioning && view.worldMapRoot.gameObject.activeSelf, "Mouse did not open Mondo.");
                Require(!view.localMapRoot.gameObject.activeSelf && view.worldMapView.artwork.sprite != null, "Local view overlaps world.");
                Require(!view.markerListContent.GetComponentsInChildren<UnityEngine.UI.Button>().Any(button => button.name.StartsWith("Inn - ")),
                    "Unknown city identity leaked.");
                yield return ChapterOnePanoramaPlayModeChecks.Capture("WorldMap_Unknown_it_1920.png", 1920, 1080, null, _ => CheckLayout(view));
                yield return Click(mouse, view.mapDestinationsButton.transform as RectTransform);
                Require(view.mapDestinationsPopup.gameObject.activeSelf, "Pinned destinations are not visible.");
                yield return Click(mouse, view.worldMapButton.transform as RectTransform);
                yield return Wait(() => !menu.IsTransitioning, "Pinned list blocked the map mode button.");
                Require(menu.IsOpen && view.mapDestinationsPopup.gameObject.activeSelf, "Map interaction dismissed the pinned list.");
                menu.CloseGameMenu(); yield return Wait(() => !GameMenuController.IsAnyOpen, "Close stalled.");
                foreach (var inn in Object.FindObjectsByType<InnInteractable>(FindObjectsSortMode.None).Where(inn => inn.RegistersFastTravelVisit))
                {
                    Place(map.Player, inn.InteractionTransform.position);
                    if (!travel.IsInnVisited(inn.City.CityId)) VerifyDiscoveryWriteFailure(travel, inn);
                    travel.RegisterInnVisited(inn);
                    Require(travel.IsInnVisited(inn.City.CityId), "Physical inn visit did not register.");
                }
                Place(map.Player, position);
                progress.UnlockFlag(GameProgressFlags.SaDomuFound);
                var saved = new GameSaveData(); travel.CaptureSave(saved); travel.RestoreSave(new GameSaveData()); travel.RestoreSave(GameSaveManager.Clone(saved));
                Require(view.worldMapView.definition.Locations.Where(location => location.Kind == WorldMapLocationKind.Inn)
                    .All(location => travel.IsInnVisited(location.CityId)), "Inn save roundtrip failed.");
                menu.OpenGameMenu(); yield return Wait(() => !menu.IsTransitioning, "Reopen stalled.");
                yield return Delay(.2f);
                EventSystem.current.SetSelectedGameObject(view.localMapButton.gameObject);
                InputSystem.QueueStateEvent(mouse, new MouseState { position = Vector2.one }); yield return Delay(.1f);
                yield return Key(keyboard, UnityEngine.InputSystem.Key.RightArrow);
                Require(EventSystem.current.currentSelectedGameObject == view.worldMapButton.gameObject,
                    "Right did not select Mondo; selected=" + EventSystem.current.currentSelectedGameObject?.name);
                yield return Key(keyboard, UnityEngine.InputSystem.Key.Enter);
                yield return Wait(() => !menu.IsTransitioning && view.worldMapRoot.gameObject.activeSelf, "Keyboard cannot switch to Mondo.");
                foreach (string language in new[] { "it", "en" })
                {
                    LocalizationSettings.SelectedLocale = LocalizationSettings.AvailableLocales.Locales.First(item => item.Identifier.Code == language);
                    yield return Delay(.1f);
                    foreach (var size in new[] { new Vector2Int(640, 480), new Vector2Int(1920, 1080), new Vector2Int(2560, 1080) })
                    {
                        yield return ChapterOnePanoramaPlayModeChecks.Capture("WorldMap_" + language + "_" + size.x + ".png", size.x, size.y, () => CheckLayout(view));
                        yield return Click(mouse, view.mapDestinationsButton.transform as RectTransform);
                        Require(view.mapDestinationsPopup.gameObject.activeSelf, "Cannot open destinations.");
                        yield return ChapterOnePanoramaPlayModeChecks.Capture("MapOverlay_Destinations_" + language + "_" + size.x + ".png", size.x, size.y, () => CheckLayout(view));
                        var row = view.markerListContent.GetComponentsInChildren<UnityEngine.UI.Button>().First(button => button.name == "Destination - salinas");
                        Vector3 beforeSelection = map.Player.position;
                        yield return Click(mouse, row.transform as RectTransform);
                        Require(view.mapDestinationsPopup.gameObject.activeSelf && view.mapSelectionPanel.gameObject.activeSelf &&
                            map.Player.position == beforeSelection, "Selection travelled immediately or hid the pinned list.");
                        yield return ChapterOnePanoramaPlayModeChecks.Capture("MapOverlay_Details_" + language + "_" + size.x + ".png", size.x, size.y, () => CheckLayout(view));
                        yield return Key(keyboard, UnityEngine.InputSystem.Key.Escape);
                        Require(menu.IsOpen && !view.mapSelectionPanel.gameObject.activeSelf, "Back did not close selection independently.");
                    }
                }
                progress.UnlockFlag("GF05_GATE_CAMP_OPEN");
                yield return Click(mouse, view.mapDestinationsButton.transform as RectTransform);
                var list = view.markerListContent.GetComponentInParent<UnityEngine.UI.ScrollRect>();
                list.verticalNormalizedPosition = 1; yield return Delay(.1f);
                var rows = view.markerListContent.GetComponentsInChildren<UnityEngine.UI.Button>();
                Require(rows.Length == 5, "House/camp did not join the discovered destination list.");
                Vector2 listPoint = Point(rows[0].transform as RectTransform);
                InputSystem.QueueStateEvent(mouse, new MouseState { position = listPoint, scroll = new Vector2(0, -120) }); yield return Delay(.2f);
                Require(list.verticalNormalizedPosition < .99f, "Mouse wheel over a destination row does not scroll.");
                EventSystem.current.SetSelectedGameObject(rows[0].gameObject);
                InputSystem.QueueStateEvent(mouse, new MouseState { position = Vector2.one }); yield return Delay(.1f);
                for (int i = 0; i < 4; i++) yield return Pad(pad, GamepadButton.DpadDown);
                Require(EventSystem.current.currentSelectedGameObject == rows[4].gameObject && list.verticalNormalizedPosition < .1f,
                    "Controller selection does not keep the final destination visible.");
                yield return Pad(pad, GamepadButton.East);
                Require(menu.IsOpen && view.mapDestinationsPopup.gameObject.activeSelf &&
                    EventSystem.current.currentSelectedGameObject == view.worldMapButton.gameObject,
                    "Controller Cancel did not return focus from the pinned list.");
                Require(!view.mapFastTravelButton.interactable, "Missing city scenes became travelable.");
                var worldLocation = view.worldMapView.definition.Locations[0];
                Require(travel.GetAvailability(worldLocation) == FastTravelAvailability.Locked, "C1 travel gate was bypassed.");
                progress.UnlockFlag(GameProgressFlags.FastTravelUnlocked);
                Require(travel.GetAvailability(worldLocation) == FastTravelAvailability.ArrivalUnavailable && !travel.TryFastTravel(worldLocation), "Unconfigured route became usable.");
                yield return Delay(.2f);
                Vector2 point = Point(view.worldMapRoot.transform as RectTransform);
                InputSystem.QueueStateEvent(mouse, new MouseState { position = point, scroll = new Vector2(0, 1) }); yield return Delay(.2f);
                Require(view.worldMapView.Zoom > 0 && view.mapZoomSlider.value > 0, "Mouse wheel did not zoom world map.");
                view.mapZoomSlider.value = 1; yield return null;
                var hits = new System.Collections.Generic.List<RaycastResult>();
                EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = point }, hits);
                Debug.Log("World map pan diagnostic: point=" + point + " zoom=" + view.worldMapView.Zoom +
                    " content=" + view.worldMapView.scroll.content.rect.size + " viewport=" + view.worldMapView.scroll.viewport.rect.size +
                    " hits=" + string.Join(",", hits.Take(4).Select(hit => hit.gameObject.name + ":" + ExecuteEvents.GetEventHandler<IDragHandler>(hit.gameObject)?.name)));
                Vector2 before = view.worldMapView.scroll.content.anchoredPosition;
                InputSystem.QueueStateEvent(mouse, new MouseState { position = point }.WithButton(MouseButton.Left)); yield return Delay(.1f);
                InputSystem.QueueStateEvent(mouse, new MouseState { position = point + new Vector2(120, 60) }.WithButton(MouseButton.Left)); yield return Delay(.1f);
                InputSystem.QueueStateEvent(mouse, new MouseState { position = point + new Vector2(180, 90) }.WithButton(MouseButton.Left)); yield return Delay(.1f);
                InputSystem.QueueStateEvent(mouse, new MouseState { position = point + new Vector2(180, 90) }); yield return Delay(.1f);
                Require(Vector2.Distance(before, view.worldMapView.scroll.content.anchoredPosition) > 1,
                    "World map cannot pan by drag: before=" + before + " after=" + view.worldMapView.scroll.content.anchoredPosition);
                EventSystem.current.SetSelectedGameObject(view.localMapButton.gameObject);
                yield return Pad(pad, GamepadButton.South);
                yield return Wait(() => !menu.IsTransitioning && view.localMapRoot.gameObject.activeSelf, "Controller cannot restore Zona.");
                Require(!view.worldMapRoot.gameObject.activeSelf && view.fullMapView.MapImage.texture == map.MapTexture,
                    "World view overwrote local textures.");
                yield return Pad(pad, GamepadButton.DpadDown);
                Require(EventSystem.current.currentSelectedGameObject != null &&
                    EventSystem.current.currentSelectedGameObject.GetComponent<MapMarkerVisual>() != null,
                    "Controller cannot reach local map markers without the old sidebar.");
                yield return Pad(pad, GamepadButton.South);
                Require(view.mapSelectionPanel.gameObject.activeSelf, "Controller cannot inspect a local marker.");
                yield return Pad(pad, GamepadButton.East);
                Require(menu.IsOpen && !view.mapSelectionPanel.gameObject.activeSelf &&
                    EventSystem.current.currentSelectedGameObject == view.localMapButton.gameObject,
                    "Controller Back did not restore local map focus.");
                yield return Pad(pad, GamepadButton.DpadRight); yield return Pad(pad, GamepadButton.South);
                yield return Wait(() => !menu.IsTransitioning && view.worldMapRoot.gameObject.activeSelf, "D-pad cannot select Mondo.");
                yield return Pad(pad, GamepadButton.DpadLeft); yield return Pad(pad, GamepadButton.South);
                yield return Wait(() => !menu.IsTransitioning && view.localMapRoot.gameObject.activeSelf, "D-pad cannot restore Zona.");
                yield return ChapterOnePanoramaPlayModeChecks.Capture("WorldMap_Zone_en_1920.png", 1920, 1080, () => CheckLayout(view));
                menu.ShowWorldMap(true); menu.CloseGameMenu(); yield return Wait(() => !GameMenuController.IsAnyOpen, "Closing during map fade stalled.");
                menu.OpenGameMenu(); yield return Wait(() => !menu.IsTransitioning, "Cannot reopen after map fade cancellation.");
                Require(view.localMapRoot.gameObject.activeSelf && !view.worldMapRoot.gameObject.activeSelf, "Reopen retained hidden map transition.");
                Debug.Log("WORLD MAP CHECKS PASS: physical inn fixtures and save roundtrip; no fake production city travel; pointer/keyboard/virtual controller; aspect fit, wheel/slider zoom and drag; IT/EN three viewports.");
            }
            finally
            {
                if (GameMenuController.IsAnyOpen) { menu.enabled = false; menu.enabled = true; }
                travel.RestoreSave(baseline); progress.RestoreSave(baseline); Place(map.Player, position);
                LocalizationSettings.SelectedLocale = locale;
                GameSettingsStore.Save(preferences);
                foreach (var device in new InputDevice[] { mouse, keyboard, pad }) if (device != null) InputSystem.RemoveDevice(device);
                foreach (var device in devices) if (device.added) InputSystem.EnableDevice(device);
                InputSystem.settings.editorInputBehaviorInPlayMode = routing; InputSystem.settings.backgroundBehavior = background;
                Application.runInBackground = runInBackground;
            }
        }
        private static void CheckLayout(GameMenuView view)
        {
            Canvas.ForceUpdateCanvases();
            var content = view.worldMapView.scroll.content;
            float expected = view.worldMapView.artwork.sprite.rect.width / view.worldMapView.artwork.sprite.rect.height;
            if (view.worldMapRoot.gameObject.activeInHierarchy)
                Require(Mathf.Abs(content.rect.width / content.rect.height - expected) < .01f, "World artwork is distorted.");
            Require(view.localMapButton.transform.position.x < view.worldMapButton.transform.position.x, "Mode buttons overlap.");
            Require(Bounds(view.worldMapRoot.transform as RectTransform).yMax < Bounds(view.mapTabButton.transform as RectTransform).yMin,
                "Map surface overlaps journal tabs: surface=" + Bounds(view.worldMapRoot.transform as RectTransform) +
                    " tab=" + Bounds(view.mapTabButton.transform as RectTransform) + " page=" + Bounds(view.mapPanel.transform as RectTransform));
            Require(Bounds(view.worldMapRoot.transform as RectTransform).width > Bounds(view.mapPanel.transform as RectTransform).width * .9f,
                "Map surface still reserves a sidebar: root=" + Bounds(view.worldMapRoot.transform as RectTransform) +
                    " page=" + Bounds(view.mapPanel.transform as RectTransform) + " chain=" +
                    string.Join(" / ", view.worldMapRoot.GetComponentsInParent<RectTransform>().Select(rect => rect.name + ":" + rect.rect.size)));
            var labels = new[] { view.localMapLabel, view.worldMapLabel, view.mapDestinationsLabel,
                view.mapAreaNameText, view.mapExplorationText, view.mapZoomValueText, view.knownLocationsTitleText,
                view.selectedMarkerCategoryText, view.selectedMarkerNameText, view.selectedMarkerDescriptionText,
                view.mapFastTravelStatusText, view.mapFastTravelButtonLabel }
                .Where(text => text.isActiveAndEnabled && !string.IsNullOrEmpty(text.text) && !text.canvasRenderer.cull).ToArray();
            for (int i = 0; i < labels.Length; i++) for (int j = i + 1; j < labels.Length; j++)
                Require(!Bounds(labels[i].rectTransform).Overlaps(Bounds(labels[j].rectTransform)),
                    "Map text rectangles overlap: " + labels[i].name + "/" + labels[j].name);
            Require(view.mapZoomSlider.handleRect.rect.height <= 26, "Zoom handle stretches across the control.");
            if (view.mapDestinationsPopup.gameObject.activeInHierarchy)
                foreach (var row in view.markerListContent.GetComponentsInChildren<MapDestinationRow>())
                {
                    string id = row.name.Substring("Destination - ".Length);
                    Require(row.label.text == view.worldMapView.definition.Find(id).Name, "Destination row shortened a locality name: " + id);
                    Require(row.label.preferredHeight <= row.label.rectTransform.rect.height + 1,
                        "Destination name is clipped: " + row.label.text + " height=" + row.label.preferredHeight +
                        " available=" + row.label.rectTransform.rect.height);
                }
        }
        private static Rect Bounds(RectTransform rect)
        { var points = new Vector3[4]; rect.GetWorldCorners(points); return Rect.MinMaxRect(points[0].x, points[0].y, points[2].x, points[2].y); }
        private static void VerifyDiscoveryWriteFailure(FastTravelService travel, InnInteractable inn)
        {
            var storageField = typeof(GameSaveManager).GetField("storageOverride", BindingFlags.Static | BindingFlags.NonPublic);
            var saveField = typeof(GameSaveSession).GetField("currentSave", BindingFlags.Instance | BindingFlags.NonPublic);
            var session = Object.FindFirstObjectByType<GameSaveSession>();
            object storageBefore = storageField.GetValue(null); var saveBefore = session.CurrentSave;
            bool hadSlot = PlayerPrefs.HasKey(GameSaveManager.ActiveSlotPreferenceKey); int slotBefore = GameSaveManager.ActiveSlotIndex;
            string folder = Path.Combine(Path.GetTempPath(), "divinium-world-map-" + Guid.NewGuid().ToString("N"));
            var storage = new GameSaveStorage(folder); Directory.CreateDirectory(folder);
            int changed = 0; Action notification = () => changed++;
            travel.DestinationsChanged += notification;
            try
            {
                storageField.SetValue(null, storage);
                var seed = GameSaveManager.CreateNewGame(0, session.gameObject.scene.name, "Isolated inn fixture");
                Require(seed != null, "Could not create isolated inn save."); saveField.SetValue(session, seed);
                Require(session.SaveNow(), "Could not capture inn fixture owners.");
                string path = storage.GetPath(0), before = File.ReadAllText(path);
                Directory.CreateDirectory(path + ".tmp");
                Require(!travel.RegisterInnVisited(inn) && !travel.IsInnVisited(inn.City.CityId) && changed == 0 &&
                    File.ReadAllText(path) == before, "Failed inn write leaked a visit/notification or modified the prior save.");
                Directory.Delete(path + ".tmp");
                Require(travel.RegisterInnVisited(inn) && changed == 1 && !travel.RegisterInnVisited(inn), "Inn visit retry failed/duplicated.");
                travel.RestoreSave(GameSaveManager.Load(0)); Require(travel.IsInnVisited(inn.City.CityId), "Successful inn visit was not persisted.");
                Debug.Log("WORLD MAP DURABILITY PASS: rejected write rollback, unchanged old save, retry and disk reload for " + inn.City.CityId);
            }
            finally
            {
                travel.DestinationsChanged -= notification; saveField.SetValue(session, saveBefore);
                storageField.SetValue(null, storageBefore); Directory.Delete(folder, true);
                if (hadSlot) GameSaveManager.ActiveSlotIndex = slotBefore;
                else PlayerPrefs.DeleteKey(GameSaveManager.ActiveSlotPreferenceKey);
                PlayerPrefs.Save();
            }
        }
        internal static void Place(Transform player, Vector3 position)
        {
            var body = player.GetComponent<CharacterController>(); bool wasEnabled = body != null && body.enabled;
            if (wasEnabled) body.enabled = false; player.position = position; if (wasEnabled) body.enabled = true;
            Physics.SyncTransforms();
        }
        private static Vector2 Point(RectTransform rect) => RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center));
        internal static IEnumerator Click(Mouse mouse, RectTransform rect)
        {
            yield return Delay(.08f);
            Vector2 point = Point(rect); InputSystem.QueueStateEvent(mouse, new MouseState { position = point }); yield return Delay(.1f);
            InputSystem.QueueStateEvent(mouse, new MouseState { position = point }.WithButton(MouseButton.Left)); yield return Delay(.1f);
            InputSystem.QueueStateEvent(mouse, new MouseState { position = point }); yield return Delay(.1f);
        }
        internal static IEnumerator Key(Keyboard keyboard, UnityEngine.InputSystem.Key key)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key)); yield return Delay(.1f);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState()); yield return Delay(.1f);
        }
        internal static IEnumerator Pad(Gamepad pad, GamepadButton button)
        {
            InputSystem.QueueStateEvent(pad, new GamepadState().WithButton(button)); yield return Delay(.1f);
            InputSystem.QueueStateEvent(pad, new GamepadState()); yield return Delay(.1f);
        }
        internal static IEnumerator Delay(float seconds)
        { double end = EditorApplication.timeSinceStartup + seconds; while (EditorApplication.timeSinceStartup < end) yield return null; }
        internal static IEnumerator Wait(Func<bool> condition, string message)
        { double end = EditorApplication.timeSinceStartup + 8; while (!condition()) { Require(EditorApplication.timeSinceStartup < end, message); yield return null; } }
        private static void Require(bool value, string message) { if (!value) throw new InvalidOperationException(message); }
    }
}
