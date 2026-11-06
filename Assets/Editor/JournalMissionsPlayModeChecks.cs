using System;
using System.Collections;
using System.Linq;
using DiviniumShardana.Combat;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Settings;
using DiviniumShardana.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Localization.Settings;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    internal static class JournalMissionsPlayModeChecks
    {
        public static IEnumerator Verify()
        {
            yield return WorldMapPlayModeChecks.Wait(() => GameSaveSession.IsGameplayReady && LocalizationSettings.InitializationOperation.IsDone, "CheatRoom not ready.");
            var menu = Object.FindFirstObjectByType<GameMenuController>(); var view = menu.View;
            var log = Object.FindFirstObjectByType<QuestLogSaveComponent>();
            var baseline = new GameSaveData(); log.CaptureSave(baseline);
            var starting = log.StartingQuestIds.ToArray(); string previouslyTracked = log.TrackedQuestId;
            var devices = InputSystem.devices.Where(device => device.enabled).ToArray();
            var routing = InputSystem.settings.editorInputBehaviorInPlayMode; var background = InputSystem.settings.backgroundBehavior;
            bool runInBackground = Application.runInBackground;
            var locale = LocalizationSettings.SelectedLocale;
            Mouse mouse = null; Gamepad pad = null;
            try
            {
                Application.runInBackground = true;
                InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                foreach (var device in devices) InputSystem.DisableDevice(device);
                mouse = InputSystem.AddDevice<Mouse>(); pad = InputSystem.AddDevice<Gamepad>();
                log.ConfigureStartingQuests(log.Catalog.Quests.Where(q => q != null).Select(q => q.QuestId).ToArray(), "prototype_orientation");
                log.RestoreSave(new GameSaveData());
                menu.OpenGameMenu(); yield return WorldMapPlayModeChecks.Wait(() => !menu.IsTransitioning, "Journal did not open.");
                menu.ShowMissionsPanel(); yield return WorldMapPlayModeChecks.Wait(() => !menu.IsTransitioning, "Mission page did not settle.");
                Require(view.questRewardsContent.GetComponentsInChildren<CombatRewardRowView>().Any(row => row.icon.sprite != null), "Reward icons are missing.");
                var rows = view.assignedQuestSection.listContent.GetComponentsInChildren<GameMenuQuestListItem>();
                var weather = rows.Single(row => row.name.EndsWith("prototype_weather_trials"));
                view.assignedQuestSection.scrollRect.GetComponent<SettingsScrollView>().EnsureVisible(weather.Button);
                yield return WorldMapPlayModeChecks.Click(mouse, (RectTransform)weather.transform);
                Require(view.questNameText.text == log.FindDefinition("prototype_weather_trials").DisplayName.Resolve(),
                    "Pointer did not select the visible weather mission.");
                Require(log.TrackedQuestId == "prototype_orientation", "Inspecting a mission changed tracking.");
                yield return WorldMapPlayModeChecks.Click(mouse, (RectTransform)view.questTrackButton.transform);
                Require(log.TrackedQuestId == "prototype_weather_trials", "Track command did not update the selected mission.");
                var scroll = view.assignedQuestSection.scrollRect;
                scroll.verticalNormalizedPosition = 1;
                yield return WorldMapPlayModeChecks.Delay(.1f);
                var assigned = view.assignedQuestSection.listContent.GetComponentsInChildren<GameMenuQuestListItem>();
                Require(assigned.Length > 4, "Long-list fixture is missing.");
                Vector2 pointer = RectTransformUtility.WorldToScreenPoint(null, assigned[0].transform.position);
                InputSystem.QueueStateEvent(mouse, new MouseState { position = pointer, scroll = new Vector2(0, -120) });
                yield return WorldMapPlayModeChecks.Delay(.2f);
                Require(scroll.verticalNormalizedPosition < .99f, "Mouse wheel is intercepted by a mission row.");
                InputSystem.QueueStateEvent(mouse, new MouseState { position = Vector2.one });
                EventSystem.current.SetSelectedGameObject(assigned[0].gameObject);
                for (int i = 1; i < assigned.Length; i++) yield return WorldMapPlayModeChecks.Pad(pad, GamepadButton.DpadDown);
                Require(EventSystem.current.currentSelectedGameObject == assigned[assigned.Length - 1].gameObject,
                    "Controller cannot traverse the whole mission list.");
                var lastBounds = RectTransformUtility.CalculateRelativeRectTransformBounds(scroll.viewport, assigned[assigned.Length - 1].transform);
                Require(lastBounds.min.y >= scroll.viewport.rect.yMin - 1 && lastBounds.max.y <= scroll.viewport.rect.yMax + 1,
                    "Selected mission is clipped after controller scrolling.");
                foreach (string language in new[] { "it", "en" })
                {
                    LocalizationSettings.SelectedLocale = LocalizationSettings.AvailableLocales.Locales.Single(l => l.Identifier.Code == language);
                    yield return WorldMapPlayModeChecks.Delay(.15f);
                    foreach (var size in new[] { new Vector2Int(640, 480), new Vector2Int(1280, 720), new Vector2Int(1920, 1080), new Vector2Int(2560, 1080) })
                        yield return ChapterOnePanoramaPlayModeChecks.Capture("JournalMissions_" + language + "_" + size.x + ".png", size.x, size.y, () => CheckLayout(view));
                }
                var snapshot = new GameSaveData(); log.CaptureSave(snapshot);
                log.TrackQuest("prototype_orientation"); log.RestoreSave(GameSaveManager.Clone(snapshot));
                Require(log.TrackedQuestId == "prototype_weather_trials", "Tracking did not survive the save roundtrip.");
                EventSystem.current.SetSelectedGameObject(view.questBackButton.gameObject);
                yield return WorldMapPlayModeChecks.Pad(pad, GamepadButton.South);
                yield return WorldMapPlayModeChecks.Wait(() => !GameMenuController.IsAnyOpen, "Footer Back did not close the journal.");
                Debug.Log("JOURNAL MISSIONS PASS: native pointer selection and tracking, distinct selected/tracked states, reward icons, fixed binding-aware footer, IT/EN at four viewports and tracking save roundtrip. Quest rules unchanged.");
            }
            finally
            {
                if (GameMenuController.IsAnyOpen) { menu.enabled = false; menu.enabled = true; }
                log.ConfigureStartingQuests(starting, previouslyTracked); log.RestoreSave(baseline); LocalizationSettings.SelectedLocale = locale;
                if (mouse != null) InputSystem.RemoveDevice(mouse); if (pad != null) InputSystem.RemoveDevice(pad);
                foreach (var device in devices) if (device.added) InputSystem.EnableDevice(device);
                InputSystem.settings.editorInputBehaviorInPlayMode = routing; InputSystem.settings.backgroundBehavior = background;
                Application.runInBackground = runInBackground;
            }
        }

        private static void CheckLayout(GameMenuView view)
        {
            UiTextReadabilityAssertions.AssertVisibleTextFits(view.missionsPanel, "Mission presentation");
            UiTextReadabilityAssertions.AssertSiblingTextDoesNotOverlap(view.missionsPanel, "Mission presentation");
            Require(!view.questProgressSlider.gameObject.activeInHierarchy, "Redundant progress bar returned.");
            var track = Bounds((RectTransform)view.questTrackButton.transform); var back = Bounds((RectTransform)view.questBackButton.transform);
            Require(!track.Overlaps(back) && track.yMin >= 0 && back.yMin >= 0, "Footer actions overlap or leave the screen.");
            Require(track.height <= 56 && back.height <= 56, "Footer actions changed height.");
            foreach (var section in new[] { view.trackedQuestSection, view.assignedQuestSection, view.completedQuestSection })
                Require(section.root.rect.height <= section.expandedHeight + 1, "Mission section stretches beyond its content limit.");
            var glyph = view.questTrackButton.GetComponent<UICommandGlyph>(); glyph.Refresh();
            Require(glyph.Glyph.IsShowingGlyph, "Track command has no binding icon.");
        }
        private static Rect Bounds(RectTransform rect)
        { var p = new Vector3[4]; rect.GetWorldCorners(p); return Rect.MinMaxRect(p[0].x, p[0].y, p[2].x, p[2].y); }
        private static void Require(bool value, string message) { if (!value) throw new InvalidOperationException(message); }
    }
}
