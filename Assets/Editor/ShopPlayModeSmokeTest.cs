using System;
using System.IO;
using System.Reflection;
using DiviniumShardana.Economy;
using DiviniumShardana.Party;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.UI;
using DiviniumShardana.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

namespace DiviniumShardana.Editor
{
    [InitializeOnLoad]
    public static class ShopPlayModeSmokeTest
    {
        private const string RunningKey =
            "divinium.shop_playmode_smoke.running";
        private const string ErrorKey =
            "divinium.shop_playmode_smoke.error";
        private const string ExitWhenFinishedKey =
            "divinium.shop_playmode_smoke.exit";
        private const string CheatRoomScenePath =
            "Assets/Scenes/CheatRoom.unity";
        private const string CityCatalogPath =
            "Assets/GameData/Economy/CityCatalog.asset";

        private static ShopController controller;
        private static ShopView view;
        private static ShopService service;
        private static ShopInteractable interactable;
        private static InnService innService;
        private static InnInteractable innInteractable;
        private static CityCatalog cityCatalog;
        private static InventorySaveComponent inventory;
        private static GameProgressSaveComponent progress;
        private static PartyRosterComponent party;
        private static Locale originalLocale;
        private static EditorWindow gameViewWindow;
        private static int originalGameViewSizeIndex = -1;
        private static int originalScreenWidth;
        private static int originalScreenHeight;
        private static int frame;
        private static TestPhase phase;

        static ShopPlayModeSmokeTest()
        {
            EditorApplication.playModeStateChanged -=
                HandlePlayModeStateChanged;
            EditorApplication.playModeStateChanged +=
                HandlePlayModeStateChanged;
            EditorApplication.update -= Tick;
        }

        [MenuItem("DIVINIUM/Economy/Run Shop Play Mode Smoke Test")]
        public static void Run()
        {
            SessionState.SetBool(RunningKey, true);
            SessionState.EraseString(ErrorKey);
            EditorSceneManager.OpenScene(
                CheatRoomScenePath);
            var session = UnityEngine.Object.FindFirstObjectByType<GameSaveSession>(FindObjectsInactive.Include);
            if (session != null)
            {
                var data = new SerializedObject(session);
                foreach (string field in new[] { "loadActiveSlotOnStart", "autoSaveOnQuit", "autoSaveOnPause" })
                    data.FindProperty(field).boolValue = false;
                data.ApplyModifiedPropertiesWithoutUndo();
            }
            EditorApplication.EnterPlaymode();
        }

        public static void RunFromCommandLine()
        {
            SessionState.SetBool(ExitWhenFinishedKey, true);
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
                string error = SessionState.GetString(
                    ErrorKey,
                    string.Empty);
                Finish(
                    string.IsNullOrEmpty(error) ? 0 : 1,
                    string.IsNullOrEmpty(error)
                        ? "City commerce Play Mode smoke test passed."
                        : "City commerce Play Mode smoke test failed: " +
                            error);
            }
        }

        private static void BeginTest()
        {
            try
            {
                GameSaveSession saveSession =
                    UnityEngine.Object.FindFirstObjectByType<GameSaveSession>(
                        FindObjectsInactive.Include);
                if (saveSession != null)
                {
                    saveSession.gameObject.SetActive(false);
                }

                LocalizationSettings.InitializationOperation
                    .WaitForCompletion();
                originalLocale = LocalizationSettings.SelectedLocale;
                originalScreenWidth = Screen.width;
                originalScreenHeight = Screen.height;
                CaptureGameViewSettings();

                controller =
                    UnityEngine.Object.FindFirstObjectByType<ShopController>(
                        FindObjectsInactive.Include);
                view = controller != null ? controller.View : null;
                service =
                    UnityEngine.Object.FindFirstObjectByType<ShopService>(
                        FindObjectsInactive.Include);
                GameObject salinasShopTerminal =
                    GameObject.Find("salinas Shop Terminal");
                interactable = salinasShopTerminal != null
                    ? salinasShopTerminal.GetComponent<ShopInteractable>()
                    : null;
                innService =
                    UnityEngine.Object.FindFirstObjectByType<InnService>(
                        FindObjectsInactive.Include);
                GameObject salinasInnTerminal =
                    GameObject.Find("salinas Inn Terminal");
                innInteractable = salinasInnTerminal != null
                    ? salinasInnTerminal.GetComponent<InnInteractable>()
                    : null;
                cityCatalog =
                    AssetDatabase.LoadAssetAtPath<CityCatalog>(
                        CityCatalogPath);
                inventory =
                    UnityEngine.Object.FindFirstObjectByType<
                        InventorySaveComponent>(
                        FindObjectsInactive.Include);
                progress =
                    UnityEngine.Object.FindFirstObjectByType<
                        GameProgressSaveComponent>(
                        FindObjectsInactive.Include);
                party =
                    UnityEngine.Object.FindFirstObjectByType<
                        PartyRosterComponent>(
                        FindObjectsInactive.Include);

                Require(
                    controller != null &&
                    controller.enabled &&
                    view != null &&
                    view.HasCoreReferences,
                    "Gameplay shop UI is incomplete.");
                Require(
                    service != null &&
                    interactable != null &&
                    interactable.Shop != null &&
                    interactable.City != null &&
                    inventory != null &&
                    progress != null &&
                    service.Inventory == inventory,
                    "Gameplay economy services are incomplete.");
                Require(
                    interactable.Shop.IsValid(out string shopError),
                    "Gameplay shop definition is invalid: " + shopError);
                Require(
                    cityCatalog != null,
                    "City catalog is missing.");
                Require(
                    cityCatalog.IsValid(out string cityError),
                    "City catalog is invalid: " + cityError);
                Require(
                    innService != null &&
                    innInteractable != null &&
                    innInteractable.City == interactable.City &&
                    party != null &&
                    party.ActiveCharacterIds.Count > 0 &&
                    innService.Party == party &&
                    innService.Progress == progress &&
                    innService.Inventory == inventory,
                    "Gameplay inn services are incomplete.");
                ValidateCityProgression();
                var presentation = new SerializedObject(controller);
                presentation.FindProperty("usePanelTransitions").boolValue = false;
                presentation.ApplyModifiedPropertiesWithoutUndo();

                inventory.RestoreSave(new GameSaveData());
                inventory.SetBronze(2000);
                progress.RestoreSave(new GameSaveData());
                service.RestoreSave(new GameSaveData());
                SetLocale("en");
                frame = 0;
                phase = TestPhase.SceneSettle;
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
                    case TestPhase.SceneSettle:
                        if (++frame >= 5)
                        {
                            SetResolution(1280, 720);
                            frame = 0;
                            phase = TestPhase.Open16By9;
                        }
                        break;

                    case TestPhase.Open16By9:
                        if (++frame >= 5)
                        {
                            OpenShop();
                            ValidateOpenShop();
                            ValidateResponsiveLayout();
                            RequestScreenshot("Shop_16x9.png");
                            frame = 0;
                            phase = TestPhase.Validate16By9;
                        }
                        break;

                    case TestPhase.Validate16By9:
                        if (++frame >= 3)
                        {
                            ValidateScreenshot(
                                "Shop_16x9.png",
                                1280,
                                720);
                            SetResolution(1720, 720);
                            frame = 0;
                            phase = TestPhase.CaptureUltrawide;
                        }
                        break;

                    case TestPhase.CaptureUltrawide:
                        if (++frame >= 12)
                        {
                            ValidateResponsiveLayout();
                            RequestScreenshot("Shop_Ultrawide.png");
                            frame = 0;
                            phase = TestPhase.ValidateUltrawide;
                        }
                        break;

                    case TestPhase.ValidateUltrawide:
                        if (++frame >= 3)
                        {
                            ValidateScreenshot(
                                "Shop_Ultrawide.png",
                                1720,
                                720);
                            SetResolution(800, 600);
                            frame = 0;
                            phase = TestPhase.CaptureLowResolution;
                        }
                        break;

                    case TestPhase.CaptureLowResolution:
                        if (++frame >= 12)
                        {
                            ValidateResponsiveLayout();
                            RequestScreenshot(
                                "Shop_LowResolution.png");
                            frame = 0;
                            phase = TestPhase.ValidateLowResolution;
                        }
                        break;

                    case TestPhase.ValidateLowResolution:
                        if (++frame >= 3)
                        {
                            ValidateScreenshot(
                                "Shop_LowResolution.png",
                                800,
                                600);
                            RunTransactionAssertions();
                            frame = 0;
                            phase = TestPhase.ValidateItalian;
                        }
                        break;

                    case TestPhase.ValidateItalian:
                        if (++frame >= 3)
                        {
                            ValidateItalianLocalization();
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

        private static void OpenShop()
        {
            Require(
                interactable.CanInteract(null),
                "Prototype shop terminal is not interactable.");
            Require(
                string.IsNullOrEmpty(interactable.Interact(null)),
                "Prototype shop terminal returned an opening error.");
        }

        private static void ValidateOpenShop()
        {
            Canvas.ForceUpdateCanvases();
            Require(
                ShopController.IsOpen &&
                controller.ActiveShop == interactable.Shop &&
                view.root.activeSelf,
                "Shop did not open its scene-driven view.");
            Require(
                Time.timeScale == 0f &&
                CursorStateCoordinator.ShouldShowCursor,
                "Shop did not pause the world and request the cursor.");
            ShopStockButtonView[] items =
                view.stockContent.GetComponentsInChildren<
                    ShopStockButtonView>(false);
            Require(
                items.Length == interactable.Shop.Stock.Count,
                "Shop stock UI does not match its definition.");
            Require(
                view.purchaseButton.interactable &&
                inventory.Bronze == 2000 &&
                !string.IsNullOrWhiteSpace(
                    view.bronzeValueText.text),
                "The first common good is not ready for purchase.");
        }

        private static void RunTransactionAssertions()
        {
            view.purchaseButton.onClick.Invoke();
            view.confirmButton.onClick.Invoke();
            Require(
                inventory.GetQuantity("linen_bandage") == 1 &&
                inventory.Bronze == 1960 &&
                view.feedbackText.text == "Purchase completed.",
                "Single-item purchase did not update inventory, Bronze and feedback.");

            view.increaseQuantityButton.onClick.Invoke();
            view.increaseQuantityButton.onClick.Invoke();
            Require(
                view.quantityValueText.text == "3",
                "Purchase quantity controls did not reach three.");
            view.purchaseButton.onClick.Invoke();
            view.confirmButton.onClick.Invoke();
            Require(
                inventory.GetQuantity("linen_bandage") == 4 &&
                inventory.Bronze == 1840,
                "Multi-item purchase did not use the canonical total price.");

            ShopStockEntry limitedEntry =
                cityCatalog.Find("donigala").Shop.FindEntry(
                    "purified_salt");
            ShopDefinition limitedShop =
                cityCatalog.Find("donigala").Shop;
            Require(
                limitedEntry != null &&
                service.GetMaximumPurchasableQuantity(
                    limitedShop,
                    limitedEntry) == 3,
                "Donigala limited stock was not immediately available in its city.");

            ShopPurchaseResult limitedPurchase =
                service.TryPurchase(
                    limitedShop,
                    limitedEntry.Item.ItemId,
                    3);
            Require(
                limitedPurchase.Success &&
                inventory.GetQuantity("purified_salt") == 3 &&
                service.GetRemainingStock(
                    limitedShop,
                    limitedEntry) == 0,
                "City-specific limited stock did not consume all three copies.");
            Require(
                service.TryPurchase(
                    limitedShop,
                    limitedEntry.Item.ItemId,
                    1).Failure == ShopPurchaseFailure.OutOfStock,
                "Sold-out city stock accepted another purchase.");

            var captured = new GameSaveData();
            service.CaptureSave(captured);
            captured.EnsureDefaults();
            Require(
                captured.schemaVersion ==
                    GameSaveData.CurrentSchemaVersion &&
                captured.shopPurchases.Count == 1 &&
                captured.shopPurchases[0].purchasedQuantity == 3,
                "City shop stock was not captured in schema v4.");
            service.RestoreSave(new GameSaveData());
            Require(
                service.GetRemainingStock(
                    limitedShop,
                    limitedEntry) == 3,
                "Fresh save did not reset city stock.");
            service.RestoreSave(captured);
            Require(
                service.GetRemainingStock(
                    limitedShop,
                    limitedEntry) == 0,
                "City shop stock did not survive save restoration.");

            inventory.SetBronze(0);
            Require(
                service.TryPurchase(
                    interactable.Shop,
                    "linen_bandage",
                    1).Failure ==
                    ShopPurchaseFailure.InsufficientBronze,
                "Shop accepted a purchase without enough Bronze.");
            inventory.SetBronze(10000);
            inventory.TryAddItem(
                "linen_bandage",
                20,
                out _,
                out _);
            Require(
                inventory.GetQuantity("linen_bandage") == 20 &&
                service.TryPurchase(
                    interactable.Shop,
                    "linen_bandage",
                    1).Failure == ShopPurchaseFailure.InventoryFull,
                "Shop ignored the canonical item stack cap.");

            Require(
                ShopController.TryHandleBackInput() &&
                !ShopController.IsOpen &&
                !view.root.activeSelf &&
                Time.timeScale > 0f,
                "Back did not close the shop and resume exploration.");

            RunInnAssertions();
        }

        private static void ValidateItalianLocalization()
        {
            inventory.RestoreSave(new GameSaveData());
            inventory.SetBronze(100);
            SetLocale("it");
            OpenShop();
            Require(
                view.stockTitleText.text == "Merce disponibile" &&
                view.closeButtonLabel.text == "Indietro" &&
                view.shopNameText.text ==
                    "Rifornitore di Salinas",
                "Shop did not refresh from Unity Localization in Italian.");
            view.closeButton.onClick.Invoke();
            Require(
                !ShopController.IsOpen && Time.timeScale > 0f,
                "Italian shop did not close cleanly.");

            CityDefinition salinas = cityCatalog.Find("salinas");
            progress.UnlockFlag(salinas.AllianceProgressFlag);
            PartyMemberSaveData member =
                party.FindMember(party.ActiveCharacterIds[0]);
            party.SetCurrentHealth(member.characterId, 1);
            string innMessage = innInteractable.Interact(null);
            Require(
                innInteractable.GetPrompt() ==
                    "Riposa alla locanda - Gratis" &&
                innMessage.StartsWith(
                    "Il party ha riposato gratuitamente a " + salinas.DisplayName.Resolve() + ".",
                    StringComparison.Ordinal) &&
                member.currentHealth == party.GetMaximumHealth(member),
                "Inn did not refresh from Unity Localization in Italian.");
        }

        private static void ValidateCityProgression()
        {
            CityDefinition salinas = cityCatalog.Find("salinas");
            CityDefinition donigala = cityCatalog.Find("donigala");
            CityDefinition maimoni = cityCatalog.Find("maimoni");
            Require(
                cityCatalog.Cities.Count == 3 &&
                salinas != null &&
                donigala != null &&
                maimoni != null &&
                salinas.AllianceProgressFlag ==
                    GameProgressFlags.SalinasAllied &&
                donigala.AllianceProgressFlag ==
                    GameProgressFlags.DonigalaAllied &&
                maimoni.AllianceProgressFlag ==
                    GameProgressFlags.MaimoniAllied &&
                salinas.InnRestPrice == 40 &&
                donigala.InnRestPrice == 80 &&
                maimoni.InnRestPrice == 120 &&
                salinas.Shop.Stock.Count == 4 &&
                donigala.Shop.Stock.Count == 9 &&
                maimoni.Shop.Stock.Count == 11,
                "Prototype city tiers do not expose the expected cumulative stock.");
            Require(
                salinas.Shop.FindEntry("medicinal_poultice") == null &&
                donigala.Shop.FindEntry("medicinal_poultice") != null &&
                maimoni.Shop.FindEntry("medicinal_poultice") != null &&
                maimoni.Shop.FindEntry(
                    "three_villages_preparation") != null,
                "Stronger goods do not appear in the intended later cities.");

            for (int i = 0; i < cityCatalog.Cities.Count; i++)
            {
                CityDefinition city = cityCatalog.Cities[i];
                Require(
                    !string.IsNullOrWhiteSpace(
                        city.AllianceProgressFlag),
                    "A city is missing its alliance flag.");
                for (int j = 0; j < city.Shop.Stock.Count; j++)
                {
                    Require(
                        city.Shop.Stock[j].RequiredProgressFlag ==
                            (city.CityId == "maimoni" && city.Shop.Stock[j].Item.ItemId == "three_villages_preparation"
                                ? GameProgressFlags.MaimoniAllied.ToLowerInvariant() : string.Empty),
                        "Stock gates differ from the approved city/Preparato rules.");
                }
            }
        }

        private static void RunInnAssertions()
        {
            CityDefinition salinas = cityCatalog.Find("salinas");
            Require(
                salinas != null &&
                innInteractable.CanInteract(null),
                "Salinas inn terminal is not interactable.");

            for (int i = 0; i < party.ActiveCharacterIds.Count; i++)
            {
                PartyMemberSaveData member =
                    party.FindMember(party.ActiveCharacterIds[i]);
                party.SetCurrentHealth(member.characterId, 1);
            }

            progress.RestoreSave(new GameSaveData());
            inventory.SetBronze(salinas.InnRestPrice - 1);
            string insufficientMessage =
                innInteractable.Interact(null);
            Require(
                innInteractable.GetPrompt() ==
                    "Rest at the inn - 40 Bronze" &&
                insufficientMessage.Contains(
                    "You need 40 Bronze to rest at " + salinas.DisplayName.Resolve() + ".",
                    StringComparison.Ordinal) &&
                !innService.IsFreeRestUnlocked(salinas) &&
                inventory.Bronze == salinas.InnRestPrice - 1 &&
                ActivePartyIsWounded(),
                "Paid inn ignored an insufficient Bronze balance.");

            inventory.SetBronze(salinas.InnRestPrice + 25);
            InnRestResult paidResult =
                innService.TryRest(salinas);
            Require(
                paidResult.Status == InnRestStatus.Rested &&
                !paidResult.WasFree &&
                paidResult.RequiredPrice == salinas.InnRestPrice &&
                paidResult.PricePaid == salinas.InnRestPrice &&
                paidResult.RestoredHealth > 0 &&
                paidResult.RestoredMembers ==
                    party.ActiveCharacterIds.Count &&
                inventory.Bronze == 25 &&
                !ActivePartyIsWounded(),
                "Paid inn did not charge once and heal the full party.");
            int bronzeBeforeHealthyRest = inventory.Bronze;
            Require(
                innService.TryRest(salinas).Status ==
                    InnRestStatus.AlreadyRested &&
                inventory.Bronze == bronzeBeforeHealthyRest,
                "Inn charged an already healthy party.");

            for (int i = 0; i < party.ActiveCharacterIds.Count; i++)
            {
                PartyMemberSaveData member =
                    party.FindMember(party.ActiveCharacterIds[i]);
                party.SetCurrentHealth(member.characterId, 1);
            }
            inventory.SetBronze(0);
            progress.UnlockFlag(GameProgressFlags.SalinasAllied);
            InnRestResult freeResult = innService.TryRest(salinas);
            Require(
                freeResult.Status == InnRestStatus.Rested &&
                freeResult.WasFree &&
                freeResult.RequiredPrice == 0 &&
                freeResult.PricePaid == 0 &&
                inventory.Bronze == 0 &&
                !ActivePartyIsWounded(),
                "Allied inn was not free or did not heal the party.");

            var capturedProgress = new GameSaveData();
            progress.CaptureSave(capturedProgress);
            capturedProgress.EnsureDefaults();
            progress.RestoreSave(new GameSaveData());
            Require(
                !innService.IsFreeRestUnlocked(salinas),
                "Fresh progress incorrectly retained city alliance.");
            progress.RestoreSave(capturedProgress);
            Require(
                innService.IsFreeRestUnlocked(salinas),
                "City alliance did not survive save restoration.");

            var legacyProgress = new GameSaveData
            {
                unlockedFlags =
                    new System.Collections.Generic.List<string>
                    {
                        "city.salinas.allied"
                    }
            };
            progress.RestoreSave(legacyProgress);
            Require(
                progress.HasFlag(GameProgressFlags.SalinasAllied) &&
                innService.IsFreeRestUnlocked(salinas),
                "Legacy city alliance did not migrate.");
            var migratedProgress = new GameSaveData();
            progress.CaptureSave(migratedProgress);
            Require(
                migratedProgress.unlockedFlags.Contains(
                    "gf02_salinas_allied") &&
                !migratedProgress.unlockedFlags.Contains(
                    "city.salinas.allied"),
                "Legacy city alliance was not saved under its canonical flag.");
        }

        private static bool ActivePartyIsWounded()
        {
            for (int i = 0; i < party.ActiveCharacterIds.Count; i++)
            {
                PartyMemberSaveData member =
                    party.FindMember(party.ActiveCharacterIds[i]);
                if (member != null &&
                    member.currentHealth <
                        party.GetMaximumHealth(member))
                {
                    return true;
                }
            }
            return false;
        }

        private static void ValidateResponsiveLayout()
        {
            Canvas.ForceUpdateCanvases();
            UiTextReadabilityAssertions.AssertVisibleTextFits(
                view,
                "Shop");
            UiTextReadabilityAssertions.AssertSiblingTextDoesNotOverlap(
                view,
                "Shop");
            RectTransform root =
                view.root.GetComponent<RectTransform>();
            RectTransform stock =
                view.stockScrollRect.GetComponent<RectTransform>();
            RectTransform purchase =
                view.purchaseButton.GetComponent<RectTransform>();
            RectTransform close =
                view.closeButton.GetComponent<RectTransform>();
            Require(
                root != null &&
                stock != null &&
                purchase != null &&
                close != null &&
                IsInside(stock, root) &&
                IsInside(purchase, root) &&
                IsInside(close, root),
                "Shop controls escaped the viewport at " +
                Screen.width + "x" + Screen.height + ".");
            Require(
                stock.rect.width >= 250f &&
                purchase.rect.width >= 130f &&
                purchase.rect.height >= 42f,
                "Shop layout collapsed at " +
                Screen.width + "x" + Screen.height + ".");
        }

        private static bool IsInside(
            RectTransform child,
            RectTransform parent)
        {
            var childCorners = new Vector3[4];
            var parentCorners = new Vector3[4];
            child.GetWorldCorners(childCorners);
            parent.GetWorldCorners(parentCorners);
            const float tolerance = 1f;
            return childCorners[0].x >=
                    parentCorners[0].x - tolerance &&
                childCorners[0].y >=
                    parentCorners[0].y - tolerance &&
                childCorners[2].x <=
                    parentCorners[2].x + tolerance &&
                childCorners[2].y <=
                    parentCorners[2].y + tolerance;
        }

        private static void SetLocale(string code)
        {
            for (int i = 0;
                 i < LocalizationSettings.AvailableLocales.Locales.Count;
                 i++)
            {
                Locale locale =
                    LocalizationSettings.AvailableLocales.Locales[i];
                if (locale.Identifier.Code.StartsWith(
                    code,
                    StringComparison.OrdinalIgnoreCase))
                {
                    LocalizationSettings.SelectedLocale = locale;
                    PlayerPrefs.SetString("divinium.language", code);
                    return;
                }
            }
            throw new InvalidOperationException(
                "Missing locale: " + code);
        }

        private static void SetResolution(int width, int height)
        {
            if (Application.isBatchMode)
            {
                return;
            }

            Type gameViewType =
                typeof(EditorWindow).Assembly.GetType(
                    "UnityEditor.GameView");
            gameViewWindow ??= EditorWindow.GetWindow(gameViewType);
            MethodInfo setCustomResolution =
                gameViewType.GetMethod(
                    "SetCustomResolution",
                    BindingFlags.Instance |
                    BindingFlags.Public |
                    BindingFlags.NonPublic);
            Require(
                setCustomResolution != null,
                "Unity GameView.SetCustomResolution is unavailable.");
            setCustomResolution.Invoke(
                gameViewWindow,
                new object[]
                {
                    new Vector2(width, height),
                    "DIVINIUM Shop Test"
                });
            gameViewWindow.Repaint();
        }

        private static void CaptureGameViewSettings()
        {
            if (Application.isBatchMode)
            {
                return;
            }
            Type gameViewType =
                typeof(EditorWindow).Assembly.GetType(
                    "UnityEditor.GameView");
            gameViewWindow = EditorWindow.GetWindow(gameViewType);
            PropertyInfo selectedSize =
                gameViewType.GetProperty(
                    "selectedSizeIndex",
                    BindingFlags.Instance |
                    BindingFlags.Public |
                    BindingFlags.NonPublic);
            if (selectedSize != null)
            {
                originalGameViewSizeIndex =
                    (int)selectedSize.GetValue(gameViewWindow);
            }
        }

        private static void RestoreResolution()
        {
            if (!Application.isBatchMode &&
                gameViewWindow != null &&
                originalGameViewSizeIndex >= 0)
            {
                Type gameViewType =
                    typeof(EditorWindow).Assembly.GetType(
                        "UnityEditor.GameView");
                PropertyInfo selectedSize =
                    gameViewType.GetProperty(
                        "selectedSizeIndex",
                        BindingFlags.Instance |
                        BindingFlags.Public |
                        BindingFlags.NonPublic);
                selectedSize?.SetValue(
                    gameViewWindow,
                    originalGameViewSizeIndex);
                gameViewWindow.Repaint();
                return;
            }
            Screen.SetResolution(
                Mathf.Max(640, originalScreenWidth),
                Mathf.Max(480, originalScreenHeight),
                FullScreenMode.Windowed);
        }

        private static void RequestScreenshot(string fileName)
        {
            if (Application.isBatchMode)
            {
                return;
            }
            string path = Path.Combine(
                Path.GetTempPath(),
                fileName);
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

            string path = Path.Combine(
                Path.GetTempPath(),
                fileName);
            Require(
                File.Exists(path),
                "Screenshot was not created: " + fileName);
            var texture =
                new Texture2D(2, 2, TextureFormat.RGB24, false);
            try
            {
                Require(
                    texture.LoadImage(File.ReadAllBytes(path)),
                    "Screenshot could not be read: " + fileName);
                Require(
                    texture.width == expectedWidth &&
                    texture.height == expectedHeight,
                    "Shop screenshot has the wrong resolution: " +
                    texture.width + "x" + texture.height + ".");
                Require(
                    ContainsShopPalette(texture),
                    "Shop palette or content is missing at " +
                    expectedWidth + "x" + expectedHeight + ".");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(texture);
            }
        }

        private static bool ContainsShopPalette(Texture2D texture)
        {
            int dark = 0;
            int cyan = 0;
            int gold = 0;
            for (int y = 0; y < texture.height; y += 4)
            {
                for (int x = 0; x < texture.width; x += 4)
                {
                    Color pixel = texture.GetPixel(x, y);
                    float luminance =
                        pixel.r * 0.2126f +
                        pixel.g * 0.7152f +
                        pixel.b * 0.0722f;
                    if (luminance < 0.1f)
                    {
                        dark++;
                    }
                    if (pixel.g > 0.28f &&
                        pixel.b > 0.25f &&
                        pixel.g > pixel.r * 1.25f)
                    {
                        cyan++;
                    }
                    if (pixel.r > 0.42f &&
                        pixel.g > 0.25f &&
                        pixel.r > pixel.b * 1.35f)
                    {
                        gold++;
                    }
                }
            }
            return dark > 900 && cyan > 8 && gold > 8;
        }

        private static void Complete()
        {
            Cleanup();
            EditorApplication.update -= Tick;
            EditorApplication.ExitPlaymode();
        }

        private static void Fail(Exception exception)
        {
            Cleanup();
            EditorApplication.update -= Tick;
            SessionState.SetString(ErrorKey, exception.ToString());
            if (EditorApplication.isPlaying)
            {
                EditorApplication.ExitPlaymode();
            }
        }

        private static void Cleanup()
        {
            if (originalLocale != null)
            {
                LocalizationSettings.SelectedLocale = originalLocale;
            }
            RestoreResolution();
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

        private static void Finish(
            int exitCode,
            string message)
        {
            EditorApplication.update -= Tick;
            SessionState.EraseBool(RunningKey);
            SessionState.EraseString(ErrorKey);
            bool exitWhenFinished =
                SessionState.GetBool(
                    ExitWhenFinishedKey,
                    false);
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
            SceneSettle,
            Open16By9,
            Validate16By9,
            CaptureUltrawide,
            ValidateUltrawide,
            CaptureLowResolution,
            ValidateLowResolution,
            ValidateItalian
        }
    }
}
