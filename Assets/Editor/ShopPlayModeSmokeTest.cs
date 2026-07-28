using System;
using System.IO;
using System.Reflection;
using DiviniumShardana.Economy;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.UI;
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
        private const string GameplayScenePath =
            "Assets/Scenes/Gameplay.unity";

        private static ShopController controller;
        private static ShopView view;
        private static ShopService service;
        private static ShopInteractable interactable;
        private static InventorySaveComponent inventory;
        private static GameProgressSaveComponent progress;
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
                GameplayScenePath);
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
                        ? "Shop Play Mode smoke test passed."
                        : "Shop Play Mode smoke test failed: " + error);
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
                interactable =
                    UnityEngine.Object.FindFirstObjectByType<
                        ShopInteractable>(
                        FindObjectsInactive.Include);
                inventory =
                    UnityEngine.Object.FindFirstObjectByType<
                        InventorySaveComponent>(
                        FindObjectsInactive.Include);
                progress =
                    UnityEngine.Object.FindFirstObjectByType<
                        GameProgressSaveComponent>(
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
                    inventory != null &&
                    progress != null &&
                    service.Inventory == inventory,
                    "Gameplay economy services are incomplete.");
                Require(
                    interactable.Shop.IsValid(out string shopError),
                    "Gameplay shop definition is invalid: " + shopError);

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
            Require(
                inventory.GetQuantity("linen_bandage") == 4 &&
                inventory.Bronze == 1840,
                "Multi-item purchase did not use the canonical total price.");

            ShopStockEntry limitedEntry =
                interactable.Shop.FindEntry("purified_salt");
            Require(
                limitedEntry != null &&
                service.TryPurchase(
                    interactable.Shop,
                    limitedEntry.Item.ItemId,
                    1).Failure == ShopPurchaseFailure.Locked,
                "Narrative stock was purchasable before its flag.");
            progress.UnlockFlag("shop.limited_stock");
            Require(
                service.GetMaximumPurchasableQuantity(
                    interactable.Shop,
                    limitedEntry) == 3,
                "Narrative flag did not unlock limited stock.");

            ShopPurchaseResult limitedPurchase =
                service.TryPurchase(
                    interactable.Shop,
                    limitedEntry.Item.ItemId,
                    3);
            Require(
                limitedPurchase.Success &&
                inventory.GetQuantity("purified_salt") == 3 &&
                service.GetRemainingStock(
                    interactable.Shop,
                    limitedEntry) == 0,
                "Limited stock purchase did not consume all three copies.");
            Require(
                service.TryPurchase(
                    interactable.Shop,
                    limitedEntry.Item.ItemId,
                    1).Failure == ShopPurchaseFailure.OutOfStock,
                "Sold-out limited stock accepted another purchase.");

            var captured = new GameSaveData();
            service.CaptureSave(captured);
            captured.EnsureDefaults();
            Require(
                captured.schemaVersion ==
                    GameSaveData.CurrentSchemaVersion &&
                captured.shopPurchases.Count == 1 &&
                captured.shopPurchases[0].purchasedQuantity == 3,
                "Shop stock state was not captured in schema v4.");
            service.RestoreSave(new GameSaveData());
            Require(
                service.GetRemainingStock(
                    interactable.Shop,
                    limitedEntry) == 3,
                "Fresh save did not reset limited stock.");
            service.RestoreSave(captured);
            Require(
                service.GetRemainingStock(
                    interactable.Shop,
                    limitedEntry) == 0,
                "Limited stock did not survive save restoration.");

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
        }

        private static void ValidateItalianLocalization()
        {
            inventory.RestoreSave(new GameSaveData());
            inventory.SetBronze(100);
            SetLocale("it");
            OpenShop();
            Require(
                view.stockTitleText.text == "Merce disponibile" &&
                view.closeButtonLabel.text == "X" &&
                view.shopNameText.text ==
                    "Scambio Rifornimenti Shardana",
                "Shop did not refresh from Unity Localization in Italian.");
            view.closeButton.onClick.Invoke();
            Require(
                !ShopController.IsOpen && Time.timeScale > 0f,
                "Italian shop did not close cleanly.");
        }

        private static void ValidateResponsiveLayout()
        {
            Canvas.ForceUpdateCanvases();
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
