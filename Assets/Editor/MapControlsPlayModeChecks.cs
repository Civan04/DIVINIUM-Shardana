using System;
using System.Collections;
using DiviniumShardana.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace DiviniumShardana.Editor
{
    internal static class MapControlsPlayModeChecks
    {
        public static IEnumerator Verify(GameMenuController menu, Mouse mouse, Gamepad pad)
        {
            var view = menu.View;
            var keyboard = InputSystem.AddDevice<Keyboard>();
            try
            {
                view.mapSelectionCloseButton.onClick.Invoke();
                Require(view.mapDestinationsPopup.gameObject.activeInHierarchy, "Destinations are not visible on entering Mondo.");
                view.mapZoomSlider.value = .4f;
                yield return WorldMapPlayModeChecks.Click(mouse, view.mapDestinationsButton.transform as RectTransform);
                Require(EventSystem.current.currentSelectedGameObject.transform.IsChildOf(view.markerListContent), "Destination header did not focus the list.");
                float before = view.mapZoomSlider.value;
                yield return WorldMapPlayModeChecks.Key(keyboard, Key.Equals);
                Require(view.mapZoomSlider.value > before, "Pinned list blocks zoom.");
                yield return WorldMapPlayModeChecks.Key(keyboard, Key.F);
                Require(view.mapDestinationsPopup.gameObject.activeSelf, "F hid the pinned list.");
                yield return WorldMapPlayModeChecks.Key(keyboard, Key.Escape);
                Require(menu.IsOpen && view.mapDestinationsPopup.gameObject.activeSelf && EventSystem.current.currentSelectedGameObject == view.worldMapButton.gameObject,
                    "Back from the list did not return focus to the map.");
                view.mapZoomSlider.value = .4f;
                Require(view.mapDestinationsButton.GetComponent<UICommandGlyph>() == null, "Pinned destinations still have a shortcut icon.");
                yield return WorldMapPlayModeChecks.Key(keyboard, Key.Equals);
                Require(Mathf.Abs(view.mapZoomSlider.value - .5f) < .001f, "+ did not zoom in once.");
                yield return WorldMapPlayModeChecks.Key(keyboard, Key.Minus);
                Require(Mathf.Abs(view.mapZoomSlider.value - .4f) < .001f, "- did not zoom out once.");
                yield return WorldMapPlayModeChecks.Key(keyboard, Key.NumpadPlus);
                yield return WorldMapPlayModeChecks.Key(keyboard, Key.NumpadMinus);
                Require(Mathf.Abs(view.mapZoomSlider.value - .4f) < .001f, "Numeric keypad zoom failed.");
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Equals));
                yield return WorldMapPlayModeChecks.Delay(.7f);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState()); yield return WorldMapPlayModeChecks.Delay(.1f);
                Require(view.mapZoomSlider.value >= .7f, "Held zoom did not repeat while paused.");
                var selectedBefore = EventSystem.current.currentSelectedGameObject;
                yield return WorldMapPlayModeChecks.Pad(pad, GamepadButton.North);
                Require(view.mapDestinationsPopup.gameObject.activeSelf && EventSystem.current.currentSelectedGameObject == selectedBefore,
                    "Obsolete destination shortcut is still active.");
                view.mapZoomSlider.value = .4f;
                yield return WorldMapPlayModeChecks.Pad(pad, GamepadButton.RightShoulder);
                Require(Mathf.Abs(view.mapZoomSlider.value - .5f) < .001f, "RB did not zoom in.");
                yield return WorldMapPlayModeChecks.Pad(pad, GamepadButton.LeftShoulder);
                Require(Mathf.Abs(view.mapZoomSlider.value - .4f) < .001f, "LB did not zoom out.");
                foreach (var button in new[] { view.mapZoomInButton, view.mapZoomOutButton })
                {
                    var glyph = button.GetComponent<UICommandGlyph>(); glyph.Refresh();
                    Require(glyph.Glyph.IsShowingGlyph, "Controller shortcut has no icon: " + button.name);
                }
                view.mapZoomSlider.value = 0;
                yield return WorldMapPlayModeChecks.Key(keyboard, Key.F);
                foreach (var size in new[] { new Vector2Int(640, 480), new Vector2Int(1920, 1080), new Vector2Int(2560, 1080) })
                    yield return ChapterOnePanoramaPlayModeChecks.Capture("MapControls_Destinations_" + size.x + ".png", size.x, size.y, () => CheckLayout(view));
                yield return WorldMapPlayModeChecks.Key(keyboard, Key.F);
                yield return WorldMapPlayModeChecks.Click(mouse, view.mapZoomInButton.transform as RectTransform);
                Require(view.mapZoomSlider.value > 0, "Pointer zoom stopped working.");
                menu.ShowWorldMap(false); yield return WorldMapPlayModeChecks.Wait(() => !menu.IsTransitioning, "Zona transition stalled.");
                view.mapZoomSlider.value = 0;
                yield return WorldMapPlayModeChecks.Key(keyboard, Key.Equals);
                Require(view.mapZoomSlider.value > 0, "Dedicated zoom does not work in Zona.");
                yield return WorldMapPlayModeChecks.Key(keyboard, Key.F);
                Require(!view.mapDestinationsPopup.gameObject.activeSelf, "Destinations opened in Zona.");
                menu.ShowMissionsPanel(); yield return WorldMapPlayModeChecks.Wait(() => !menu.IsTransitioning, "Mission transition stalled.");
                before = view.mapZoomSlider.value;
                yield return WorldMapPlayModeChecks.Key(keyboard, Key.F);
                yield return WorldMapPlayModeChecks.Key(keyboard, Key.Equals);
                Require(!view.mapDestinationsPopup.gameObject.activeSelf && Mathf.Approximately(before, view.mapZoomSlider.value), "Map shortcuts affect another tab.");
                foreach (var page in new[] { 1, 2, 3, 0 })
                {
                    if (page == 1) menu.ShowMissionsPanel();
                    else if (page == 2) menu.ShowInventoryPanel();
                    else if (page == 3) menu.ShowPartyPanel();
                    else menu.ShowMapPanel();
                    yield return WorldMapPlayModeChecks.Wait(() => !menu.IsTransitioning, "Tab transition stalled.");
                    var button = new[] { view.mapTabButton, view.missionsTabButton, view.inventoryTabButton, view.partyTabButton }[page];
                    foreach (var size in new[] { new Vector2Int(640, 480), new Vector2Int(1920, 1080), new Vector2Int(2560, 1080) })
                        yield return ChapterOnePanoramaPlayModeChecks.Capture("MapControls_Tab_" + page + "_" + size.x + ".png", size.x, size.y, () => CheckUnderline(view, button));
                }
                menu.ShowMapPanel(); yield return WorldMapPlayModeChecks.Wait(() => !menu.IsTransitioning, "Map transition stalled.");
                menu.ShowWorldMap(true); yield return WorldMapPlayModeChecks.Wait(() => !menu.IsTransitioning, "Mondo transition stalled.");
                yield return ChapterOnePanoramaPlayModeChecks.Capture("MapControls_World_1920.png", 1920, 1080, () => CheckLayout(view));
                menu.CloseGameMenu(); yield return WorldMapPlayModeChecks.Wait(() => !menu.IsTransitioning, "Journal close stalled.");
                before = view.mapZoomSlider.value;
                yield return WorldMapPlayModeChecks.Key(keyboard, Key.Equals);
                Require(!GameMenuController.IsAnyOpen && Mathf.Approximately(before, view.mapZoomSlider.value), "Closed journal reacts to shortcuts.");
                Debug.Log("MAP CONTROLS PASS: pinned equal-width bottom-right destinations without F, keyboard/gamepad zoom, hold repeat, selection and tab guards, glyphs, four aligned tab underlines at three viewports, pointer zoom and Zona/Mondo. No new settings page.");
            }
            finally { InputSystem.RemoveDevice(keyboard); }
        }

        private static void CheckLayout(GameMenuView view)
        {
            var zoom = Bounds((RectTransform)view.mapZoomSlider.transform.parent);
            var destinations = Bounds((RectTransform)view.mapDestinationsButton.transform);
            var map = Bounds((RectTransform)view.worldMapView.transform);
            Require(zoom.yMin > map.center.y, "Zoom is not top-right.");
            Require(!zoom.Overlaps(Bounds((RectTransform)view.localMapButton.transform.parent)), "Zoom overlaps map modes.");
            if (view.mapDestinationsPopup.gameObject.activeInHierarchy)
            {
                var popup = Bounds((RectTransform)view.mapDestinationsCloseButton.transform.parent);
                Require(popup.yMin >= map.yMin && popup.yMax < zoom.yMin && Mathf.Abs(popup.xMin - zoom.xMin) < 1 &&
                    Mathf.Abs(popup.xMax - zoom.xMax) < 1, "Pinned list is clipped or does not align with zoom.");
                Require(popup.center.y < map.center.y && popup.yMin < map.yMin + map.height * .05f, "Destinations are not in the bottom-right corner.");
                Require(popup.Contains(destinations.min) && popup.Contains(destinations.max), "Destination header lies outside its panel.");
                Require(!view.mapDestinationsCloseButton.gameObject.activeInHierarchy, "Pinned list still displays a close button.");
            }
            UiTextReadabilityAssertions.AssertVisibleTextFits(view.mapDestinationsPopup.transform, "Pinned destinations");
            Require(view.worldMapView.transform.Find("Geographic Attribution") == null, "Map still contains the old copyright label.");
        }

        private static void CheckUnderline(GameMenuView view, UnityEngine.UI.Button button)
        {
            var tab = Bounds((RectTransform)button.transform); var line = Bounds(view.tabUnderline);
            Require(Mathf.Abs(tab.xMin - line.xMin) < 1 && Mathf.Abs(tab.xMax - line.xMax) < 1,
                "Active-tab underline does not match " + button.name + ": tab=" + tab + " line=" + line);
        }

        private static Rect Bounds(RectTransform rect)
        {
            var corners = new Vector3[4]; rect.GetWorldCorners(corners);
            return Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y);
        }
        private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    }
}
