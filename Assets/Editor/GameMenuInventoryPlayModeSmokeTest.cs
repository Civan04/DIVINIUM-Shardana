using System;
using System.IO;
using System.Reflection;
using DiviniumShardana.Inventory;
using DiviniumShardana.Party;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;

namespace DiviniumShardana.Editor
{
    [InitializeOnLoad]
    public static class GameMenuInventoryPlayModeSmokeTest
    {
        private const string RunningKey = "divinium.game_menu_inventory_smoke.running";
        private const string ErrorKey = "divinium.game_menu_inventory_smoke.error";
        private const string ExitWhenFinishedKey =
            "divinium.game_menu_inventory_smoke.exit_when_finished";
        private const string CheatRoomScenePath = "Assets/Scenes/CheatRoom.unity";

        private static GameMenuController controller;
        private static GameMenuView view;
        private static InventorySaveComponent inventory;
        private static PartyRosterComponent party;
        private static Locale previousLocale;
        private static int previousScreenWidth;
        private static int previousScreenHeight;
        private static EditorWindow gameViewWindow;
        private static int previousGameViewSizeIndex = -1;
        private static int frame;
        private static TestPhase phase;

        static GameMenuInventoryPlayModeSmokeTest()
        {
            EditorApplication.playModeStateChanged -= HandlePlayModeStateChanged;
            EditorApplication.playModeStateChanged += HandlePlayModeStateChanged;
            EditorApplication.update -= Tick;
        }

        [MenuItem("DIVINIUM/Game Menu/Run Inventory Play Mode Smoke Test")]
        public static void Run()
        {
            SessionState.SetBool(RunningKey, true);
            SessionState.EraseString(ErrorKey);
            EditorSceneManager.OpenScene(CheatRoomScenePath);
            var saveSession = UnityEngine.Object.FindFirstObjectByType<GameSaveSession>(FindObjectsInactive.Include);
            if (saveSession != null)
            {
                var data = new SerializedObject(saveSession);
                data.FindProperty("loadActiveSlotOnStart").boolValue = false;
                data.FindProperty("autoSaveOnQuit").boolValue = false;
                data.FindProperty("autoSaveOnPause").boolValue = false;
                data.ApplyModifiedPropertiesWithoutUndo();
            }
            EditorApplication.EnterPlaymode();
        }

        public static void RunFromCommandLine()
        {
            SessionState.SetBool(ExitWhenFinishedKey, true);
            Run();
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
                        ? "Game menu Inventory Play Mode smoke test passed."
                        : "Game menu Inventory Play Mode smoke test failed: " + error);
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

                LocalizationSettings.InitializationOperation.WaitForCompletion();
                controller =
                    UnityEngine.Object.FindFirstObjectByType<GameMenuController>(
                        FindObjectsInactive.Include);
                view = controller != null ? controller.View : null;
                inventory =
                    UnityEngine.Object.FindFirstObjectByType<InventorySaveComponent>(
                        FindObjectsInactive.Include);
                party =
                    UnityEngine.Object.FindFirstObjectByType<PartyRosterComponent>(
                        FindObjectsInactive.Include);
                previousLocale = LocalizationSettings.SelectedLocale;
                previousScreenWidth = Screen.width;
                previousScreenHeight = Screen.height;
                CaptureGameViewSettings();

                Require(controller != null, "GameMenuController is missing.");
                Require(view != null && view.HasInventoryReferences(),
                    "Inventory view references are incomplete.");
                Require(inventory != null && inventory.Catalog != null,
                    "Inventory or ItemCatalog is missing.");
                Require(party != null && party.CharacterCatalog != null,
                    "Party roster or CharacterCatalog is missing.");

                SetLocale("en");
                PreparePrototypeInventory();
                controller.OpenGameMenu();
                controller.ShowInventoryPanel();
                frame = 0;
                phase = TestPhase.InitialSettle;
                EditorApplication.update -= Tick;
                EditorApplication.update += Tick;
            }
            catch (Exception exception)
            {
                Fail(exception);
            }
        }

        private static void PreparePrototypeInventory()
        {
            inventory.RestoreSave(new GameSaveData());
            party.RestoreSave(new GameSaveData { party = new PartySaveData() });
            inventory.AddBronze(475);
            AddItem("linen_bandage", 3);
            AddItem("clear_infusion", 2);
            AddItem("memory_fragment", 1);
            AddItem("bronze_powder", 4);
            AddItem("salt_crystal", 1);
            AddItem("bare_stone", 1);
            Require(party.SetCurrentHealth("kaelo", 40),
                "Could not prepare Kaelo's test health.");
            Require(party.TryEquipTalisman("kaelo", "salt_crystal", inventory),
                "Could not equip the prototype Talisman.");
        }

        private static void AddItem(string itemId, int quantity)
        {
            Require(
                inventory.TryAddItem(itemId, quantity, out int accepted, out _) &&
                accepted == quantity,
                "Could not add prototype inventory item: " + itemId);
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
                        frame++;
                        if (HasPanelTransitionSettled(
                            view.inventoryPanel,
                            view.mapPanel))
                        {
                            TestInitialInventoryPanel();
                            SetResolution(1280, 720);
                            frame = 0;
                            phase = TestPhase.Capture16By9;
                        }
                        else if (frame >= 240)
                        {
                            throw new InvalidOperationException(
                                "Inventory panel transition did not settle.");
                        }
                        break;

                    case TestPhase.Capture16By9:
                        if (++frame >= 5)
                        {
                            TestResponsiveLayout();
                            RequestScreenshot("GameMenu_Inventory_16x9.png");
                            frame = 0;
                            phase = TestPhase.Validate16By9;
                        }
                        break;

                    case TestPhase.Validate16By9:
                        if (++frame >= 3)
                        {
                            ValidateScreenshot("GameMenu_Inventory_16x9.png", 1280, 720);
                            SetResolution(1720, 720);
                            frame = 0;
                            phase = TestPhase.CaptureUltrawide;
                        }
                        break;

                    case TestPhase.CaptureUltrawide:
                        if (++frame >= 5)
                        {
                            TestResponsiveLayout();
                            RequestScreenshot("GameMenu_Inventory_Ultrawide.png");
                            frame = 0;
                            phase = TestPhase.ValidateUltrawide;
                        }
                        break;

                    case TestPhase.ValidateUltrawide:
                        if (++frame >= 3)
                        {
                            ValidateScreenshot(
                                "GameMenu_Inventory_Ultrawide.png",
                                1720,
                                720);
                            SetResolution(800, 600);
                            frame = 0;
                            phase = TestPhase.CaptureLowResolution;
                        }
                        break;

                    case TestPhase.CaptureLowResolution:
                        if (++frame >= 5)
                        {
                            TestResponsiveLayout();
                            RequestScreenshot("GameMenu_Inventory_LowResolution.png");
                            frame = 0;
                            phase = TestPhase.ValidateLowResolution;
                        }
                        break;

                    case TestPhase.ValidateLowResolution:
                        if (++frame >= 3)
                        {
                            ValidateScreenshot(
                                "GameMenu_Inventory_LowResolution.png",
                                800,
                                600);
                            TestFiltersAndHealing();
                            RequestScreenshot("GameMenu_Inventory_Use_LowResolution.png");
                            frame = 0;
                            phase = TestPhase.HealingSettle;
                        }
                        break;

                    case TestPhase.HealingSettle:
                        if (++frame >= 3)
                        {
                            ValidateScreenshot(
                                "GameMenu_Inventory_Use_LowResolution.png",
                                800,
                                600);
                            TestMemoryFragmentAndUnsupportedStatus();
                            TestTalismanAndSorting();
                            TestSaveRoundTrip();
                            SetLocale("it");
                            frame = 0;
                            phase = TestPhase.LocaleSettle;
                        }
                        break;

                    case TestPhase.LocaleSettle:
                        if (++frame >= 5)
                        {
                            TestItalianLocalization();
                            LocalizationSettings.SelectedLocale = previousLocale;
                            RestoreResolution();
                            controller.CloseGameMenu();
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

        private static void TestInitialInventoryPanel()
        {
            Require(controller.IsOpen, "Game menu did not remain open.");
            Require(
                view.inventoryPanel.gameObject.activeSelf &&
                !view.mapPanel.gameObject.activeSelf &&
                !view.missionsPanel.gameObject.activeSelf,
                "Inventory panel did not replace the other panels.");
            Require(view.inventoryTabButton.interactable,
                "Inventory tab is not available.");
            Require(
                EventSystem.current != null &&
                EventSystem.current.currentSelectedGameObject != null,
                "Inventory panel has no keyboard/controller focus.");
            Require(view.inventoryBronzeValueText.text == "475",
                "Bronze balance is not displayed.");
            Require(CountActiveInventoryItems() == 6,
                "Inventory list does not match the prototype data.");
            Require(view.inventoryCountText.text.StartsWith("6", StringComparison.Ordinal),
                "Inventory count is incorrect.");
            Require(
                view.inventoryPanel.GetComponent<HorizontalLayoutGroup>() != null &&
                view.inventoryListContent.GetComponent<VerticalLayoutGroup>() != null,
                "Inventory layout groups are incomplete.");
            Require(view.inventoryNameText.text == "Bronze Powder",
                "Name sorting did not select the first item.");
            Require(view.inventoryEquippedText.text == string.Empty,
                "An unequipped Talisman was marked as equipped.");
        }

        private static void TestResponsiveLayout()
        {
            Canvas.ForceUpdateCanvases();
            UiTextReadabilityAssertions.AssertVisibleTextFits(
                view.inventoryPanel,
                "Game Menu inventory panel");
            UiTextReadabilityAssertions.AssertSiblingTextDoesNotOverlap(
                view.inventoryPanel,
                "Game Menu inventory panel");
            RectTransform listPane =
                view.inventoryListScrollRect.transform.parent as RectTransform;
            RectTransform detailsPane =
                view.inventoryDetailsRoot.transform.parent as RectTransform;
            Require(
                listPane != null &&
                detailsPane != null &&
                listPane.rect.width >= 245f &&
                detailsPane.rect.width >= 355f,
                "Inventory columns became too narrow at " +
                Screen.width + "x" + Screen.height + ".");
            Require(
                IsFullyInside(
                    view.inventoryDetailsRoot.GetComponent<RectTransform>(),
                    detailsPane),
                "Inventory details exceed their pane at " +
                Screen.width + "x" + Screen.height + ".");

            var panelCorners = new Vector3[4];
            var tabCorners = new Vector3[4];
            listPane.GetWorldCorners(panelCorners);
            view.inventoryTabButton.GetComponent<RectTransform>().GetWorldCorners(tabCorners);
            Require(
                panelCorners[2].y <= tabCorners[0].y - 4f,
                "Inventory content overlaps the top tab bar at " +
                Screen.width + "x" + Screen.height + ".");
        }

        private static void TestFiltersAndHealing()
        {
            view.inventoryCategoryDropdown.value = 1;
            view.inventoryUsageDropdown.value = 1;
            Require(CountActiveInventoryItems() == 3,
                "Exploration consumable filters should show three items.");

            FindInventoryItem("linen_bandage").Button.onClick.Invoke();
            Require(view.inventoryNameText.text == "Linen Bandage",
                "Selecting Linen Bandage did not update details.");
            Require(view.inventoryUseButton.gameObject.activeSelf &&
                    view.inventoryUseButton.interactable,
                "Valid exploration healing item is not usable.");
            Require(view.inventoryTargetHealthText.text.Contains("40 / 132"),
                "Selected target health is incorrect before healing.");
            view.inventoryUseButton.onClick.Invoke();
            Require(inventory.GetQuantity("linen_bandage") == 2,
                "Successful item use did not consume one Bandage.");
            Require(party.FindMember("kaelo").currentHealth == 73,
                "Linen Bandage did not restore 25% maximum HP.");
        }

        private static void TestMemoryFragmentAndUnsupportedStatus()
        {
            FindInventoryItem("memory_fragment").Button.onClick.Invoke();
            Require(view.inventoryTargetDropdown.options.Count == 2,
                "Active party targets were not populated.");
            view.inventoryTargetDropdown.value = 1;
            Require(!view.inventoryUseButton.interactable,
                "Memory Fragment should be restricted for Jonah.");
            view.inventoryTargetDropdown.value = 0;
            Require(view.inventoryUseButton.interactable,
                "Memory Fragment should be valid for Kaelo.");
            int healthBeforeLevel = party.FindMember("kaelo").currentHealth;
            view.inventoryUseButton.onClick.Invoke();
            Require(inventory.GetQuantity("memory_fragment") == 0 &&
                    party.FindMember("kaelo").level == 2,
                "Memory Fragment did not grant one level or was not consumed.");
            Require(party.FindMember("kaelo").currentHealth == healthBeforeLevel,
                "A level-up unexpectedly healed Kaelo.");

            FindInventoryItem("clear_infusion").Button.onClick.Invoke();
            Require(!view.inventoryUseButton.interactable,
                "Status-removal item should wait for persistent combat statuses.");
            Require(!string.IsNullOrWhiteSpace(view.inventoryFeedbackText.text),
                "Unavailable status effect has no explanatory feedback.");
        }

        private static void TestTalismanAndSorting()
        {
            view.inventoryUsageDropdown.value = 0;
            view.inventoryCategoryDropdown.value = 2;
            Require(CountActiveInventoryItems() == 2,
                "Talisman filter should show two owned Talismans.");
            FindInventoryItem("salt_crystal").Button.onClick.Invoke();
            Require(view.inventoryEquippedText.text.Contains("Kaelo"),
                "Equipped Talisman does not identify its owner.");
            Require(!view.inventoryUseButton.gameObject.activeSelf,
                "Talisman incorrectly exposes the consumable Use command.");

            view.inventoryCategoryDropdown.value = 0;
            view.inventorySortDropdown.value = 2;
            GameMenuInventoryListItem first =
                view.inventoryListContent.GetComponentInChildren<GameMenuInventoryListItem>(false);
            Require(
                first != null &&
                first.gameObject.name.EndsWith("bronze_powder", StringComparison.OrdinalIgnoreCase),
                "Quantity sorting did not place the largest stack first.");
        }

        private static void TestSaveRoundTrip()
        {
            var save = new GameSaveData();
            inventory.CaptureSave(save);
            party.CaptureSave(save);
            inventory.SetBronze(0);
            inventory.RemoveItem("bronze_powder", 4);
            party.SetCurrentHealth("kaelo", 1);
            inventory.RestoreSave(save);
            party.RestoreSave(save);
            Require(
                inventory.Bronze == 475 &&
                inventory.GetQuantity("bronze_powder") == 4 &&
                inventory.GetQuantity("linen_bandage") == 2,
                "Inventory save round trip lost currency or quantities.");
            Require(
                party.FindMember("kaelo").level == 2 &&
                party.FindMember("kaelo").currentHealth ==
                    save.party.members.Find(member => member.characterId == "kaelo").currentHealth &&
                party.FindMember("kaelo").equippedTalismanId == "salt_crystal",
                "Inventory-related party state did not survive the save round trip.");
        }

        private static void TestItalianLocalization()
        {
            view.inventoryCategoryDropdown.value = 1;
            view.inventoryUsageDropdown.value = 0;
            view.inventorySortDropdown.value = 0;
            FindInventoryItem("linen_bandage").Button.onClick.Invoke();
            Require(view.inventoryNameText.text == "Fascia di lino",
                "Item data did not localize to Italian.");
            Require(view.inventoryQuantityLabelText.text == "Quantità",
                "Inventory labels did not localize to Italian.");
            Require(
                view.inventoryCategoryDropdown.options[1].text == "Consumabili",
                "Inventory filter options did not localize to Italian.");
        }

        private static GameMenuInventoryListItem FindInventoryItem(string itemId)
        {
            GameMenuInventoryListItem[] items =
                view.inventoryListContent.GetComponentsInChildren<GameMenuInventoryListItem>(false);
            for (int i = 0; i < items.Length; i++)
            {
                if (items[i].gameObject.name.EndsWith(
                    itemId,
                    StringComparison.OrdinalIgnoreCase))
                {
                    return items[i];
                }
            }
            throw new InvalidOperationException("Missing inventory list item: " + itemId);
        }

        private static int CountActiveInventoryItems()
        {
            return view.inventoryListContent.GetComponentsInChildren<
                GameMenuInventoryListItem>(false).Length;
        }

        private static void SetLocale(string code)
        {
            for (int i = 0; i < LocalizationSettings.AvailableLocales.Locales.Count; i++)
            {
                Locale locale = LocalizationSettings.AvailableLocales.Locales[i];
                if (locale.Identifier.Code.StartsWith(code, StringComparison.OrdinalIgnoreCase))
                {
                    LocalizationSettings.SelectedLocale = locale;
                    return;
                }
            }
            throw new InvalidOperationException("Missing locale: " + code);
        }

        private static void SetResolution(int width, int height)
        {
            if (!Application.isBatchMode)
            {
                Type gameViewType = typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView");
                gameViewWindow ??= EditorWindow.GetWindow(gameViewType);
                MethodInfo setCustomResolution = gameViewType.GetMethod(
                    "SetCustomResolution",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                Require(setCustomResolution != null,
                    "Unity GameView.SetCustomResolution is unavailable.");
                setCustomResolution.Invoke(
                    gameViewWindow,
                    new object[]
                    {
                        new Vector2(Mathf.Max(640, width), Mathf.Max(480, height)),
                        "DIVINIUM Inventory Test"
                    });
                gameViewWindow.Repaint();
                return;
            }

            Screen.SetResolution(
                Mathf.Max(640, width),
                Mathf.Max(480, height),
                FullScreenMode.Windowed);
        }

        private static void CaptureGameViewSettings()
        {
            if (Application.isBatchMode)
            {
                return;
            }
            Type gameViewType = typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView");
            gameViewWindow = EditorWindow.GetWindow(gameViewType);
            PropertyInfo selectedSize = gameViewType.GetProperty(
                "selectedSizeIndex",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (selectedSize != null)
            {
                previousGameViewSizeIndex = (int)selectedSize.GetValue(gameViewWindow);
            }
        }

        private static void RestoreResolution()
        {
            if (!Application.isBatchMode &&
                gameViewWindow != null &&
                previousGameViewSizeIndex >= 0)
            {
                Type gameViewType = typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView");
                PropertyInfo selectedSize = gameViewType.GetProperty(
                    "selectedSizeIndex",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                selectedSize?.SetValue(gameViewWindow, previousGameViewSizeIndex);
                gameViewWindow.Repaint();
                return;
            }
            Screen.SetResolution(
                Mathf.Max(640, previousScreenWidth),
                Mathf.Max(480, previousScreenHeight),
                FullScreenMode.Windowed);
        }

        private static bool IsFullyInside(RectTransform child, RectTransform parent)
        {
            var childCorners = new Vector3[4];
            var parentCorners = new Vector3[4];
            child.GetWorldCorners(childCorners);
            parent.GetWorldCorners(parentCorners);
            const float tolerance = 1f;
            return childCorners[0].x >= parentCorners[0].x - tolerance &&
                childCorners[0].y >= parentCorners[0].y - tolerance &&
                childCorners[2].x <= parentCorners[2].x + tolerance &&
                childCorners[2].y <= parentCorners[2].y + tolerance;
        }

        private static void RequestScreenshot(string fileName)
        {
            if (Application.isBatchMode)
            {
                return;
            }
            string path = Path.Combine(Path.GetTempPath(), fileName);
            if (File.Exists(path))
            {
                File.Delete(path);
            }
            ScreenCapture.CaptureScreenshot(path);
        }

        private static void ValidateScreenshot(
            string fileName,
            int expectedWidth,
            int expectedHeight)
        {
            if (Application.isBatchMode)
            {
                return;
            }
            string path = Path.Combine(Path.GetTempPath(), fileName);
            Require(File.Exists(path), "Screenshot was not created: " + fileName);
            var texture = new Texture2D(2, 2, TextureFormat.RGB24, false);
            try
            {
                Require(texture.LoadImage(File.ReadAllBytes(path)),
                    "Screenshot could not be read: " + fileName);
                Require(
                    texture.width == expectedWidth &&
                    texture.height == expectedHeight,
                    "Screenshot resolution is " + texture.width + "x" + texture.height +
                    " instead of " + expectedWidth + "x" + expectedHeight + ".");
                Require(ContainsInventoryComposition(texture),
                    "Inventory composition is incomplete at " +
                    expectedWidth + "x" + expectedHeight + ".");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(texture);
            }
        }

        private static bool ContainsInventoryComposition(Texture2D texture)
        {
            int darkPixels = 0;
            int goldPixels = 0;
            int tealPixels = 0;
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
                }
            }
            return darkPixels > 1000 && goldPixels > 20 && tealPixels > 10;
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

        private static bool HasPanelTransitionSettled(
            CanvasGroup visible,
            CanvasGroup hidden)
        {
            return visible != null && visible.gameObject.activeSelf &&
                visible.alpha > 0.999f && visible.interactable &&
                visible.blocksRaycasts && hidden != null &&
                !hidden.gameObject.activeSelf;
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
            bool exitWhenFinished = SessionState.GetBool(ExitWhenFinishedKey, false);
            SessionState.EraseBool(ExitWhenFinishedKey);
            if (exitCode == 0)
            {
                Debug.Log(message);
            }
            else
            {
                Debug.LogError(message);
            }
            if (Application.isBatchMode || exitWhenFinished)
            {
                EditorApplication.Exit(exitCode);
            }
        }

        private enum TestPhase
        {
            InitialSettle,
            Capture16By9,
            Validate16By9,
            CaptureUltrawide,
            ValidateUltrawide,
            CaptureLowResolution,
            ValidateLowResolution,
            HealingSettle,
            LocaleSettle
        }
    }
}
