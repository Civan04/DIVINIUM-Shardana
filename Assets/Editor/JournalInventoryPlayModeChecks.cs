using System;
using System.Collections;
using System.Linq;
using DiviniumShardana.Inventory;
using DiviniumShardana.Party;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    internal static class JournalInventoryPlayModeChecks
    {
        public static IEnumerator Verify()
        {
            yield return WorldMapPlayModeChecks.Wait(() => GameSaveSession.IsGameplayReady && LocalizationSettings.InitializationOperation.IsDone, "CheatRoom is not ready.");
            var menu = Object.FindFirstObjectByType<GameMenuController>(); var view = menu.View;
            var inventory = Object.FindFirstObjectByType<InventorySaveComponent>();
            var party = Object.FindFirstObjectByType<PartyRosterComponent>();
            var baseline = new GameSaveData(); inventory.CaptureSave(baseline); party.CaptureSave(baseline);
            var locale = LocalizationSettings.SelectedLocale;
            var devices = InputSystem.devices.Where(d => d.enabled).ToArray();
            var routing = InputSystem.settings.editorInputBehaviorInPlayMode; var background = InputSystem.settings.backgroundBehavior;
            bool runInBackground = Application.runInBackground;
            Mouse mouse = null; Keyboard keyboard = null; Gamepad pad = null;
            try
            {
                Application.runInBackground = true;
                InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                foreach (var d in devices) InputSystem.DisableDevice(d);
                mouse = InputSystem.AddDevice<Mouse>(); keyboard = InputSystem.AddDevice<Keyboard>(); pad = InputSystem.AddDevice<Gamepad>();
                inventory.RestoreSave(new GameSaveData()); inventory.SetBronze(123456);
                foreach (var item in inventory.Catalog.Items) inventory.AddItem(item.ItemId, 3);
                party.Recruit("jonah", 3, true); party.Recruit("arua", 3, true); party.Recruit("silar", 3, true);
                party.SetCurrentHealth("kaelo", 20); party.SetCurrentHealth("jonah", 1);
                Require(party.TryEquipTalisman("kaelo", "white_fragment", inventory), "Could not equip the test Talisman.");
                party.ReplacePersistentStatuses("kaelo", new[] { new PartyStatusSaveData { statusId = "bleeding", remainingRounds = 3 }, new PartyStatusSaveData { statusId = "fracture", remainingRounds = 3 } });
                LocalizationSettings.SelectedLocale = LocalizationSettings.AvailableLocales.Locales.Single(l => l.Identifier.Code == "it");
                menu.OpenGameMenu(); yield return WorldMapPlayModeChecks.Wait(() => !menu.IsTransitioning, "Journal did not open.");
                menu.ShowInventoryPanel(); yield return WorldMapPlayModeChecks.Wait(() => !menu.IsTransitioning, "Inventory did not settle.");
                yield return ChooseItem(view, mouse, "linen_bandage");
                Require(view.inventoryTargetHealthSlider.gameObject.activeInHierarchy && view.inventoryTargetStatusText.text.Contains("Sanguinamento") &&
                    view.inventoryTargetStatusText.text.Contains("Frattura"), "Target HP or persistent conditions are missing.");
                foreach (string language in new[] { "it", "en" })
                {
                    LocalizationSettings.SelectedLocale = LocalizationSettings.AvailableLocales.Locales.Single(l => l.Identifier.Code == language);
                    yield return WorldMapPlayModeChecks.Delay(.15f);
                    foreach (var size in new[] { new Vector2Int(640, 480), new Vector2Int(1280, 720), new Vector2Int(1920, 1080), new Vector2Int(2560, 1080) })
                        yield return ChapterOnePanoramaPlayModeChecks.Capture("JournalInventory_" + language + "_" + size.x + ".png", size.x, size.y, () => CheckLayout(view));
                }
                foreach (string id in Rows(view).Select(Id).ToArray())
                {
                    yield return ChooseItem(view, mouse, id);
                    CheckLayout(view);
                }
                yield return ChooseItem(view, mouse, "linen_bandage");
                int hp = party.FindMember("kaelo").currentHealth, count = Quantity(inventory, "linen_bandage");
                yield return WorldMapPlayModeChecks.Click(mouse, (RectTransform)view.inventoryUseButton.transform);
                Require(Quantity(inventory, "linen_bandage") == count - 1 && party.FindMember("kaelo").currentHealth > hp, "Pointer use did not consume exactly one healing item.");
                Require(Mathf.Abs(view.inventoryTargetHealthSlider.value - (float)party.FindMember("kaelo").currentHealth / party.GetMaximumHealth(party.FindMember("kaelo"))) < .001f, "Target HP bar is stale after use.");
                EventSystem.current.SetSelectedGameObject(view.inventoryUseButton.gameObject);
                yield return WorldMapPlayModeChecks.Key(keyboard, Key.Enter);
                Require(Quantity(inventory, "linen_bandage") == count - 2, "Keyboard Submit did not use exactly one item.");
                yield return ChooseOption(view.inventoryTargetDropdown, 1, mouse);
                Require(view.inventoryTargetHealthText.text.Contains("1 /"), "Changing target did not display Jonah's health.");
                yield return ChooseOption(view.inventoryCategoryDropdown, 2, mouse);
                Require(Rows(view).All(row => inventory.FindDefinition(Id(row)).Category == ItemCategory.Talisman), "Talisman filter includes another category.");
                yield return ChooseItem(view, mouse, "white_fragment");
                Require(view.inventoryEquippedText.text.Contains("Kaelo"), "Equipped Talisman loses its owner label.");
                Require(!view.inventoryUseButton.gameObject.activeSelf && !view.inventoryTargetRoot.activeSelf, "A Talisman exposes consumable commands.");
                yield return ChapterOnePanoramaPlayModeChecks.Capture("JournalInventory_Talisman_640.png", 640, 480, () => CheckLayout(view));
                yield return ChooseOption(view.inventoryCategoryDropdown, 3, mouse);
                Require(Rows(view).Length == 0 && view.inventoryEmptyStateText.gameObject.activeSelf && view.inventoryBackButton.gameObject.activeInHierarchy, "Empty filter hides Back or leaves stale details.");
                yield return ChapterOnePanoramaPlayModeChecks.Capture("JournalInventory_Empty_640.png", 640, 480, () => CheckLayout(view));
                yield return ChooseOption(view.inventoryCategoryDropdown, 0, mouse);
                yield return ChooseOption(view.inventoryUsageDropdown, 2, mouse);
                Require(Rows(view).All(row => inventory.FindDefinition(Id(row)) is ConsumableItemDefinition c && c.CanUseIn(ItemUsageContext.Combat)), "Combat filter includes an unusable item.");
                yield return ChooseOption(view.inventoryUsageDropdown, 0, mouse);
                yield return ChooseOption(view.inventorySortDropdown, 2, mouse);
                var quantities = Rows(view).Select(row => Quantity(inventory, Id(row))).ToArray();
                Require(quantities.SequenceEqual(quantities.OrderByDescending(n => n)), "Quantity sorting is incorrect.");
                var scroll = view.inventoryListScrollRect; scroll.GetComponent<SettingsScrollView>().ResetToTop();
                var rows = Rows(view);
                Vector2 point = RectTransformUtility.WorldToScreenPoint(null, rows[0].transform.position);
                InputSystem.QueueStateEvent(mouse, new MouseState { position = point, scroll = new Vector2(0, -120) });
                yield return WorldMapPlayModeChecks.Delay(.2f);
                Require(scroll.verticalNormalizedPosition < .99f, "Mouse wheel is intercepted by an inventory row.");
                InputSystem.QueueStateEvent(mouse, new MouseState { position = Vector2.one });
                EventSystem.current.SetSelectedGameObject(rows[0].gameObject);
                for (int i = 1; i < rows.Length; i++) yield return WorldMapPlayModeChecks.Pad(pad, GamepadButton.DpadDown);
                Require(EventSystem.current.currentSelectedGameObject == rows[rows.Length - 1].gameObject, "Controller cannot reach the last item.");
                var bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(scroll.viewport, rows[rows.Length - 1].transform);
                Require(bounds.min.y >= scroll.viewport.rect.yMin - 1 && bounds.max.y <= scroll.viewport.rect.yMax + 1, "Controller focus remains outside the viewport.");
                yield return ChooseItem(view, mouse, "clear_infusion");
                yield return ChooseOption(view.inventoryTargetDropdown, 0, mouse);
                int statuses = party.FindMember("kaelo").statuses.Count;
                int infusions = Quantity(inventory, "clear_infusion");
                yield return WorldMapPlayModeChecks.Click(mouse, (RectTransform)view.inventoryUseButton.transform);
                Require(Quantity(inventory, "clear_infusion") == infusions - 1 && party.FindMember("kaelo").statuses.Count == statuses - 1,
                    "Purification does not consume one item and remove one common status.");
                party.SetCurrentHealth("kaelo", party.GetMaximumHealth(party.FindMember("kaelo")));
                yield return ChooseItem(view, mouse, "linen_bandage");
                Require(!view.inventoryUseButton.interactable, "Healing remains enabled at full health.");
                int remaining = Quantity(inventory, "linen_bandage");
                yield return WorldMapPlayModeChecks.Click(mouse, (RectTransform)view.inventoryUseButton.transform);
                Require(Quantity(inventory, "linen_bandage") == remaining, "Disabled healing consumes an item.");
                yield return ChooseItem(view, mouse, "memory_fragment");
                yield return ChooseOption(view.inventoryTargetDropdown, 1, mouse);
                Require(!view.inventoryUseButton.interactable, "Jonah's Memory Fragment restriction is bypassed.");
                party.SetCurrentHealth("kaelo", 1);
                yield return ChooseItem(view, mouse, "linen_bandage");
                yield return ChooseOption(view.inventoryTargetDropdown, 0, mouse);
                yield return WorldMapPlayModeChecks.Click(mouse, (RectTransform)view.inventoryUseButton.transform);
                Require(Quantity(inventory, "linen_bandage") == 0 && EventSystem.current.currentSelectedGameObject != null &&
                    EventSystem.current.currentSelectedGameObject.activeInHierarchy, "Consuming the last item leaves focus on a hidden command.");
                yield return ChooseItem(view, mouse, "bronze_powder");
                Require(!view.inventoryUseButton.gameObject.activeSelf, "Combat-only item can be used from the journal.");
                var snapshot = new GameSaveData(); inventory.CaptureSave(snapshot); party.CaptureSave(snapshot);
                inventory.RestoreSave(new GameSaveData()); party.SetCurrentHealth("kaelo", 1);
                inventory.RestoreSave(GameSaveManager.Clone(snapshot)); party.RestoreSave(GameSaveManager.Clone(snapshot));
                Require(inventory.Bronze == snapshot.bronze && Quantity(inventory, "linen_bandage") == 0 &&
                    party.FindMember("kaelo").currentHealth == snapshot.party.members.Single(m => m.characterId == "kaelo").currentHealth,
                    "Inventory and target state did not survive the save component roundtrip.");
                EventSystem.current.SetSelectedGameObject(view.inventoryBackButton.gameObject);
                yield return WorldMapPlayModeChecks.Pad(pad, GamepadButton.South);
                yield return WorldMapPlayModeChecks.Wait(() => !GameMenuController.IsAnyOpen, "Back command did not close the journal.");
                Debug.Log("JOURNAL INVENTORY PASS: native mouse/keyboard/gamepad UI, filters, sorting, long-list wheel/focus, healing consumption and HP/status refresh, empty state, final-item focus, IT/EN four viewports and save component roundtrip. No item rules changed.");
            }
            finally
            {
                if (GameMenuController.IsAnyOpen) { menu.enabled = false; menu.enabled = true; }
                inventory.RestoreSave(baseline); party.RestoreSave(baseline); LocalizationSettings.SelectedLocale = locale;
                if (mouse != null) InputSystem.RemoveDevice(mouse); if (keyboard != null) InputSystem.RemoveDevice(keyboard); if (pad != null) InputSystem.RemoveDevice(pad);
                foreach (var d in devices) if (d.added) InputSystem.EnableDevice(d);
                InputSystem.settings.editorInputBehaviorInPlayMode = routing; InputSystem.settings.backgroundBehavior = background; Application.runInBackground = runInBackground;
            }
        }

        private static GameMenuInventoryListItem[] Rows(GameMenuView view) => view.inventoryListContent.GetComponentsInChildren<GameMenuInventoryListItem>();
        private static string Id(GameMenuInventoryListItem row) => row.name.Substring("Inventory Item - ".Length);
        private static int Quantity(InventorySaveComponent inventory, string id) => inventory.Items.FirstOrDefault(item => item.itemId == id)?.quantity ?? 0;
        private static IEnumerator ChooseItem(GameMenuView view, Mouse mouse, string id)
        {
            var row = Rows(view).Single(item => Id(item) == id);
            view.inventoryListScrollRect.GetComponent<SettingsScrollView>().EnsureVisible(row.Button);
            yield return WorldMapPlayModeChecks.Click(mouse, (RectTransform)row.transform);
        }
        private static IEnumerator ChooseOption(Dropdown dropdown, int index, Mouse mouse)
        {
            yield return WorldMapPlayModeChecks.Click(mouse, (RectTransform)dropdown.transform);
            UiTextReadabilityAssertions.AssertVisibleTextFits(dropdown.transform, "Inventory dropdown");
            var option = dropdown.GetComponentsInChildren<Toggle>().Single(item => item.name.StartsWith("Item " + index + ":"));
            var scroll = option.GetComponentInParent<ScrollRect>();
            if (scroll != null) scroll.verticalNormalizedPosition = index == 0 ? 1 : 0;
            yield return WorldMapPlayModeChecks.Click(mouse, (RectTransform)option.transform);
            Require(dropdown.value == index, "Native dropdown selection failed: " + dropdown.name);
            yield return WorldMapPlayModeChecks.Delay(.25f);
        }
        private static void CheckLayout(GameMenuView view)
        {
            string backLabel = LocalizationSettings.SelectedLocale.Identifier.Code == "it" ? "Indietro" : "Back";
            foreach (var button in new[] { view.inventoryBackButton, view.questBackButton })
                Require(button.GetComponentInChildren<MainMenuLocalizedText>(true).TargetText.text == backLabel, "Journal Back command ignores the selected locale.");
            UiTextReadabilityAssertions.AssertVisibleTextFits(view.inventoryPanel, "Inventory presentation");
            UiTextReadabilityAssertions.AssertSiblingTextDoesNotOverlap(view.inventoryPanel, "Inventory presentation");
            var buttons = new[] { view.inventoryCategoryDropdown, view.inventoryUsageDropdown, view.inventorySortDropdown };
            var first = Bounds((RectTransform)buttons[0].transform);
            for (int i = 1; i < buttons.Length; i++)
            {
                var next = Bounds((RectTransform)buttons[i].transform);
                Require(Mathf.Abs(first.yMin - next.yMin) < 1 && Mathf.Abs(first.height - next.height) < 1, "Toolbar controls are misaligned.");
            }
            var back = Bounds((RectTransform)view.inventoryBackButton.transform);
            Require(back.yMin >= 0 && back.height > 0, "Back leaves the screen.");
            if (view.inventoryUseButton.gameObject.activeInHierarchy)
                Require(!back.Overlaps(Bounds((RectTransform)view.inventoryUseButton.transform)), "Use and Back overlap.");
            foreach (var row in Rows(view)) Require(Mathf.Abs(((RectTransform)row.transform).rect.height - 136) < 1, "Inventory row height is not uniform.");
            var selected = EventSystem.current?.currentSelectedGameObject?.GetComponent<GameMenuInventoryListItem>();
            if (selected != null)
            {
                var viewport = view.inventoryListScrollRect.viewport;
                var bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(viewport, selected.transform);
                Require(bounds.min.y >= viewport.rect.yMin - 1 && bounds.max.y <= viewport.rect.yMax + 1, "Resizing hides the selected inventory item.");
            }
        }
        private static Rect Bounds(RectTransform rect) { var p = new Vector3[4]; rect.GetWorldCorners(p); return Rect.MinMaxRect(p[0].x, p[0].y, p[2].x, p[2].y); }
        private static void Require(bool value, string message) { if (!value) throw new InvalidOperationException(message); }
    }
}
