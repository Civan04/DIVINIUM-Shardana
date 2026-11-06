using System;
using System.Collections;
using System.Linq;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Settings;
using DiviniumShardana.UI;
using UnityEngine;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;

namespace DiviniumShardana.Editor
{
    internal static class GameMenuPresentationPlayModeChecks
    {
        public static IEnumerator Verify(GameMenuController menu, GameMenuView view)
        {
            var original = GameSettingsStore.Load(); var settings = original.Clone();
            var locale = LocalizationSettings.SelectedLocale;
            try
            {
                settings.reduceMotion = false; GameSettingsStore.Save(settings);
                menu.OpenGameMenu();
                Require(menu.IsOpen && menu.IsTransitioning && view.rootGroup.gameObject.activeSelf &&
                    view.rootGroup.alpha < 1 && !view.rootGroup.interactable, "Journal has no opening fade/input lock.");
                Require(GameplayTimeCoordinator.IsPaused && CursorStateCoordinator.ShouldShowCursor, "Opening released world/cursor ownership.");
                yield return Wait(() => !menu.IsTransitioning, "Journal opening fade did not finish.");
                foreach (string language in new[] { "it", "en" })
                {
                    LocalizationSettings.SelectedLocale = LocalizationSettings.AvailableLocales.Locales.First(value => value.Identifier.Code == language);
                    foreach (var page in new[] { 0, 1, 2, 3 })
                    {
                        var outgoing = Panels(view).First(group => group.gameObject.activeSelf);
                        var incoming = Panels(view)[page];
                        switch (page)
                        {
                            case 0: menu.ShowMapPanel(); break;
                            case 1: menu.ShowMissionsPanel(); break;
                            case 2: menu.ShowInventoryPanel(); break;
                            case 3: menu.ShowPartyPanel(); break;
                        }
                        if (outgoing != incoming)
                        {
                            Require(outgoing.gameObject.activeSelf && !incoming.gameObject.activeSelf && !outgoing.interactable,
                                "Incoming page activated before the outgoing page faded away.");
                            double end = UnityEditor.EditorApplication.timeSinceStartup + 3;
                            while (outgoing.gameObject.activeSelf)
                            {
                                Require(!incoming.gameObject.activeSelf, "Journal pages overlap during fade-out.");
                                Require(UnityEditor.EditorApplication.timeSinceStartup < end, "Page fade-out stalled."); yield return null;
                            }
                        }
                        yield return Wait(() => !menu.IsTransitioning, "Journal page exchange stalled.");
                        Require(Panels(view).Count(group => group.gameObject.activeSelf) == 1 && incoming.gameObject.activeSelf,
                            "Journal left an inactive page alive.");
                        foreach (var size in new[] { new Vector2Int(640, 480), new Vector2Int(1920, 1080), new Vector2Int(2560, 1080) })
                            yield return ChapterOnePanoramaPlayModeChecks.Capture("JournalChrome_" + page + "_" + language + "_" + size.x + ".png",
                                size.x, size.y, () => CheckHeader(view));
                    }
                }
                menu.ShowMapPanel(); menu.ShowPartyPanel(); menu.ShowInventoryPanel();
                yield return Wait(() => !menu.IsTransitioning, "Rapid tab input stalled.");
                Require(view.inventoryPanel.gameObject.activeSelf && Panels(view).Count(group => group.gameObject.activeSelf) == 1,
                    "Rapid input did not leave only the final requested page active.");
                menu.ShowPartyPanel(); menu.CloseGameMenu();
                Require(!menu.IsOpen && GameMenuController.IsAnyOpen && view.rootGroup.gameObject.activeSelf &&
                    !view.rootGroup.interactable && GameplayTimeCoordinator.IsPaused && CursorStateCoordinator.ShouldShowCursor,
                    "World/cursor ownership was released before the closing fade ended.");
                Require(GameMenuController.TryHandleBackInput(), "Repeated Back escaped a closing journal.");
                menu.OpenGameMenu(); Require(!menu.IsOpen, "Reopening interrupted the closing fade.");
                yield return Wait(() => !GameMenuController.IsAnyOpen, "Closing fade did not release the journal.");
                Require(!view.rootGroup.gameObject.activeSelf && !GameplayTimeCoordinator.IsPaused && !CursorStateCoordinator.ShouldShowCursor,
                    "Journal was not fully deactivated after the fade.");
                settings.reduceMotion = true; GameSettingsStore.Save(settings);
                menu.OpenGameMenu(); menu.ShowMissionsPanel();
                Require(!menu.IsTransitioning && view.rootGroup.alpha == 1 && view.missionsPanel.gameObject.activeSelf,
                    "Reduced motion did not switch immediately.");
                menu.CloseGameMenu(); Require(!GameMenuController.IsAnyOpen && !view.rootGroup.gameObject.activeSelf, "Reduced-motion closing was not immediate.");
                settings.reduceMotion = false; GameSettingsStore.Save(settings);
                menu.OpenGameMenu(); menu.enabled = false;
                Require(!GameMenuController.IsAnyOpen && !view.rootGroup.gameObject.activeSelf && !GameplayTimeCoordinator.IsPaused &&
                    !CursorStateCoordinator.ShouldShowCursor, "Disabling mid-fade leaked world/cursor ownership.");
                menu.enabled = true;
                menu.OpenGameMenu(); yield return Wait(() => !menu.IsTransitioning, "Journal cannot reopen after disable.");
                menu.CloseGameMenu(); yield return Wait(() => !GameMenuController.IsAnyOpen, "Final cleanup did not close the journal.");
                Debug.Log("JOURNAL PRESENTATION PASS: opening/closing fade, sequential inactive pages, rapid tabs/Back, ownership cleanup, reduced motion, compact header IT/EN at three viewports.");
            }
            finally
            {
                if (GameMenuController.IsAnyOpen) { menu.enabled = false; menu.enabled = true; }
                LocalizationSettings.SelectedLocale = locale; GameSettingsStore.Save(original);
            }
        }

        private static CanvasGroup[] Panels(GameMenuView view) => new[] { view.mapPanel, view.missionsPanel, view.inventoryPanel, view.partyPanel };
        private static void CheckHeader(GameMenuView view)
        {
            Canvas.ForceUpdateCanvases();
            Require(!view.titleText.gameObject.activeSelf && string.IsNullOrEmpty(view.titleText.text), "Journal title returned after localization.");
            var header = view.mapTabButton.transform.parent.parent;
            Require(!header.GetComponentsInChildren<Text>().Any(text => text.gameObject.name == "Brand"), "Game branding remains visible in the journal.");
            var buttons = new[] { view.mapTabButton, view.missionsTabButton, view.inventoryTabButton, view.partyTabButton };
            float width = ((RectTransform)buttons[0].transform).rect.width;
            Bounds? previous = null;
            foreach (var button in buttons)
            {
                var rect = (RectTransform)button.transform;
                Require(Mathf.Abs(rect.rect.width - width) < 1, "Journal tabs do not have equal width.");
                var bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(header, rect);
                if (previous.HasValue) Require(bounds.min.x >= previous.Value.max.x, "Journal tabs overlap.");
                previous = bounds;
                Require(rect.rect.height >= 64, "Journal tab is too short.");
            }
            var close = RectTransformUtility.CalculateRelativeRectTransformBounds(header, view.closeButton.transform);
            Require(previous.Value.max.x < close.min.x, "Party tab overlaps Close.");
            UiTextReadabilityAssertions.AssertVisibleTextFits(header, "Journal header");
        }
        private static IEnumerator Wait(Func<bool> condition, string message)
        {
            double end = UnityEditor.EditorApplication.timeSinceStartup + 4;
            while (!condition()) { Require(UnityEditor.EditorApplication.timeSinceStartup < end, message); yield return null; }
            yield return null;
        }
        private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    }
}
