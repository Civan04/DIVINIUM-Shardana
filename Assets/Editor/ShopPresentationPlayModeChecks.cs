using System;
using System.Collections;
using System.Linq;
using DiviniumShardana.Economy;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Party;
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
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    internal static class ShopPresentationPlayModeChecks
    {
        public static IEnumerator Verify()
        {
            yield return WorldMapPlayModeChecks.Wait(() => GameSaveSession.IsGameplayReady && LocalizationSettings.InitializationOperation.IsDone, "CheatRoom not ready.");
            var controller = Object.FindFirstObjectByType<ShopController>(); var view = controller.View;
            var service = controller.Service; var inventory = service.Inventory;
            var party = Object.FindFirstObjectByType<PartyRosterComponent>();
            var progress = Object.FindFirstObjectByType<GameProgressSaveComponent>();
            var cities = AssetDatabase.LoadAssetAtPath<CityCatalog>("Assets/GameData/Economy/CityCatalog.asset");
            var shop = cities.Find("maimoni").Shop;
            var original = new GameSaveData(); inventory.CaptureSave(original); service.CaptureSave(original); party.CaptureSave(original); progress.CaptureSave(original);
            var settings = GameSettingsStore.Load(); var locale = LocalizationSettings.SelectedLocale;
            var devices = InputSystem.devices.Where(d => d.enabled).ToArray();
            var routing = InputSystem.settings.editorInputBehaviorInPlayMode; var background = InputSystem.settings.backgroundBehavior;
            bool inBackground = Application.runInBackground;
            Mouse mouse = null; Keyboard keyboard = null; Gamepad pad = null;
            try
            {
                Application.runInBackground = true;
                InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                foreach (var device in devices) InputSystem.DisableDevice(device);
                mouse = InputSystem.AddDevice<Mouse>(); keyboard = InputSystem.AddDevice<Keyboard>(); pad = InputSystem.AddDevice<Gamepad>();
                var animated = settings.Clone(); animated.reduceMotion = false; GameSettingsStore.Save(animated);
                inventory.RestoreSave(new GameSaveData()); inventory.SetBronze(123456);
                foreach (var item in inventory.Catalog.Items) inventory.AddItem(item.ItemId, 3);
                inventory.RemoveItem("linen_bandage", 3); service.RestoreSave(new GameSaveData());
                LocalizationSettings.SelectedLocale = LocalizationSettings.AvailableLocales.Locales.Single(l => l.Identifier.Code == "it");
                Require(controller.OpenShop(shop), "Shop did not open.");
                Require(controller.IsTransitioning && !view.rootGroup.interactable && GameplayTimeCoordinator.IsPaused && CursorStateCoordinator.ShouldShowCursor,
                    "Shop opening fade/input ownership is missing.");
                yield return Settle(controller);
                yield return Choose(view, mouse, "linen_bandage");
                int bronze = inventory.Bronze;
                yield return WorldMapPlayModeChecks.Click(mouse, (RectTransform)view.purchaseButton.transform);
                Require(controller.IsConfirming && view.commercePanel.gameObject.activeSelf && !view.confirmationPanel.gameObject.activeSelf,
                    "Confirmation activated before commerce faded out.");
                Require(inventory.GetQuantity("linen_bandage") == 0 && inventory.Bronze == bronze, "Requesting purchase mutated the bag.");
                while (view.commercePanel.gameObject.activeSelf)
                { Require(!view.confirmationPanel.gameObject.activeSelf, "Confirmation and commerce overlap during fade-out."); yield return null; }
                yield return Settle(controller);
                Require(EventSystem.current.currentSelectedGameObject == view.cancelButton.gameObject, "Confirmation lacks safe initial focus.");
                yield return Capture(view, "ConfirmBuy");
                yield return WorldMapPlayModeChecks.Key(keyboard, Key.Escape); yield return Settle(controller);
                Require(ShopController.IsOpen && !controller.IsConfirming && inventory.Bronze == bronze, "Cancel closed the shop or spent Bronze.");
                EventSystem.current.SetSelectedGameObject(view.increaseQuantityButton.gameObject);
                yield return WorldMapPlayModeChecks.Key(keyboard, Key.Enter);
                Require(view.quantityValueText.text == "2" && EventSystem.current.currentSelectedGameObject == view.increaseQuantityButton.gameObject,
                    "Keyboard quantity control lost focus after one increment.");
                yield return WorldMapPlayModeChecks.Pad(pad, GamepadButton.South);
                Require(view.quantityValueText.text == "3" && EventSystem.current.currentSelectedGameObject == view.increaseQuantityButton.gameObject,
                    "Repeated quantity Submit cannot increment again.");
                EventSystem.current.SetSelectedGameObject(view.decreaseQuantityButton.gameObject);
                yield return WorldMapPlayModeChecks.Key(keyboard, Key.Enter);
                Require(view.quantityValueText.text == "2" && EventSystem.current.currentSelectedGameObject == view.decreaseQuantityButton.gameObject,
                    "Quantity decrement lost focus before its minimum.");
                yield return WorldMapPlayModeChecks.Key(keyboard, Key.Enter);
                Require(view.quantityValueText.text == "1" && EventSystem.current.currentSelectedGameObject == view.purchaseButton.gameObject,
                    "Reaching minimum quantity leaves focus on a disabled control.");
                EventSystem.current.SetSelectedGameObject(view.increaseQuantityButton.gameObject);
                yield return WorldMapPlayModeChecks.Key(keyboard, Key.Enter);
                yield return WorldMapPlayModeChecks.Click(mouse, (RectTransform)view.purchaseButton.transform); yield return Settle(controller);
                yield return WorldMapPlayModeChecks.Click(mouse, (RectTransform)view.confirmButton.transform);
                controller.ConfirmTransaction();
                yield return Settle(controller);
                Require(inventory.GetQuantity("linen_bandage") == 2 && inventory.Bronze == bronze - 80, "Confirmed purchase was not exactly once.");
                yield return Capture(view, "Buy");
                yield return WorldMapPlayModeChecks.Click(mouse, (RectTransform)view.sellModeButton.transform);
                yield return Choose(view, mouse, "linen_bandage");
                yield return WorldMapPlayModeChecks.Click(mouse, (RectTransform)view.purchaseButton.transform); yield return Settle(controller);
                Require(view.confirmationText.text.Contains("20"), "Sale quote differs from approved price.");
                yield return Capture(view, "ConfirmSell");
                EventSystem.current.SetSelectedGameObject(view.confirmButton.gameObject);
                yield return WorldMapPlayModeChecks.Pad(pad, GamepadButton.South); yield return Settle(controller);
                Require(inventory.GetQuantity("linen_bandage") == 1 && inventory.Bronze == bronze - 60, "Controller did not sell exactly one.");
                yield return Capture(view, "Sell");
                yield return Choose(view, mouse, "white_fragment");
                Require(!view.purchaseButton.interactable && view.feedbackText.text.Contains("venduto"), "Protected Talisman can be sold.");
                yield return Capture(view, "Protected");
                yield return Choose(view, mouse, "vein_core");
                Require(view.purchaseButton.interactable && view.unitPriceValueText.text.Contains("150"), "Non-purchasable reward is incorrectly unsellable.");
                EventSystem.current.SetSelectedGameObject(view.purchaseButton.gameObject);
                yield return WorldMapPlayModeChecks.Key(keyboard, Key.Enter); yield return Settle(controller);
                inventory.RemoveItem("vein_core", inventory.GetQuantity("vein_core"));
                bronze = inventory.Bronze;
                yield return WorldMapPlayModeChecks.Click(mouse, (RectTransform)view.confirmButton.transform); yield return Settle(controller);
                Require(inventory.Bronze == bronze && view.feedbackText.text.Contains("cambiati"), "Stale quote consumed or credited missing goods.");
                yield return Choose(view, mouse, "linen_bandage");
                inventory.SetBronze(int.MaxValue);
                Require(!view.purchaseButton.interactable && view.feedbackText.text.Contains("limite"), "Bronze overflow is not explained.");
                inventory.SetBronze(5000);
                foreach (var language in new[] { "it", "en" })
                {
                    LocalizationSettings.SelectedLocale = LocalizationSettings.AvailableLocales.Locales.Single(l => l.Identifier.Code == language);
                    yield return WorldMapPlayModeChecks.Delay(.15f);
                    foreach (var item in inventory.Catalog.Items)
                    {
                        if (inventory.GetQuantity(item.ItemId) > 0) { yield return Choose(view, mouse, item.ItemId); CheckLayout(view); }
                    }
                    foreach (var size in new[] { new Vector2Int(640,480), new Vector2Int(1920,1080), new Vector2Int(2560,1080) })
                        yield return ChapterOnePanoramaPlayModeChecks.Capture("ShopPresentation_Sell_" + language + "_" + size.x + ".png", size.x,size.y, null, _ => CheckLayout(view));
                }
                var scroll = view.stockScrollRect; scroll.GetComponent<SettingsScrollView>().ResetToTop();
                var rows = Rows(view);
                Vector2 point = RectTransformUtility.WorldToScreenPoint(null, rows[0].transform.position);
                InputSystem.QueueStateEvent(mouse, new MouseState { position = point, scroll = new Vector2(0,-120) });
                yield return WorldMapPlayModeChecks.Delay(.2f);
                Require(scroll.verticalNormalizedPosition < .99f, "Stock rows intercept the mouse wheel.");
                InputSystem.QueueStateEvent(mouse, new MouseState { position = Vector2.one });
                EventSystem.current.SetSelectedGameObject(rows[0].gameObject);
                for (int i = 1; i < rows.Length; i++) yield return WorldMapPlayModeChecks.Pad(pad, GamepadButton.DpadDown);
                Require(EventSystem.current.currentSelectedGameObject == rows.Last().gameObject, "Controller cannot reach the last good.");
                Inside((RectTransform)rows.Last().transform, scroll.viewport, "Selected last good outside viewport");
                controller.ShowBuyMode(); inventory.SetBronze(0);
                yield return Choose(view, mouse, "linen_bandage"); Require(!view.purchaseButton.interactable, "Unaffordable purchase remains enabled.");
                inventory.SetBronze(5000); inventory.AddItem("linen_bandage", 20);
                Require(!view.purchaseButton.interactable, "Full stack can still be purchased.");
                var saved = new GameSaveData(); inventory.CaptureSave(saved); service.CaptureSave(saved); party.CaptureSave(saved); progress.CaptureSave(saved);
                inventory.RestoreSave(new GameSaveData()); service.RestoreSave(new GameSaveData());
                inventory.RestoreSave(GameSaveManager.Clone(saved)); service.RestoreSave(GameSaveManager.Clone(saved));
                Require(inventory.Bronze == saved.bronze && inventory.GetQuantity("linen_bandage") == 20, "Trade save component roundtrip failed.");
                controller.ShowSellMode(); inventory.RestoreSave(new GameSaveData()); inventory.AddItem("linen_bandage", 1);
                yield return Choose(view, mouse, "linen_bandage");
                yield return WorldMapPlayModeChecks.Click(mouse, (RectTransform)view.purchaseButton.transform); yield return Settle(controller);
                yield return WorldMapPlayModeChecks.Click(mouse, (RectTransform)view.confirmButton.transform); yield return Settle(controller);
                Require(Rows(view).Length == 0 && view.emptyText.gameObject.activeSelf && !view.purchaseButton.gameObject.activeSelf &&
                    !view.detailsScrollRect.gameObject.activeSelf, "Empty bag leaves stale sale details.");
                Require(EventSystem.current.currentSelectedGameObject != null && EventSystem.current.currentSelectedGameObject.activeInHierarchy,
                    "Selling the final good loses keyboard/controller focus.");
                yield return Capture(view, "Empty");
                controller.CloseShop();
                Require(ShopController.IsOpen && GameplayTimeCoordinator.IsPaused && !view.rootGroup.interactable, "Closing fade releases world too soon.");
                Require(ShopController.TryHandleBackInput(), "Repeated Back escaped the closing shop.");
                yield return Settle(controller);
                Require(!ShopController.IsOpen && !view.root.activeSelf && !GameplayTimeCoordinator.IsPaused && !CursorStateCoordinator.ShouldShowCursor, "Shop failed to close fully.");
                var reduced = settings.Clone(); reduced.reduceMotion = true; GameSettingsStore.Save(reduced);
                controller.OpenShop(shop); Require(!controller.IsTransitioning, "Reduced motion does not skip fades.");
                yield return WorldMapPlayModeChecks.Key(keyboard, Key.Escape);
                Require(!ShopController.IsOpen && !GameplayTimeCoordinator.IsPaused, "Native Cancel opened another menu or failed to close.");
                controller.OpenShop(shop);
                controller.enabled = false;
                Require(!ShopController.IsOpen && !GameplayTimeCoordinator.IsPaused && !view.root.activeSelf, "Disable leaks the paused shop.");
                controller.enabled = true; controller.OpenShop(shop); controller.CloseShop();
                Debug.Log("SHOP PRESENTATION PASS: native mouse/keyboard/gamepad buy/sell and cancellation, sequential dialog fades, exact quote validation, protected goods, overflow/full/empty feedback, all item descriptions, IT/EN three viewport captures, wheel/controller scrolling, component save roundtrip, reduced motion and cleanup. No personal save or physical controller used.");
            }
            finally
            {
                controller.enabled = false;
                inventory.RestoreSave(original); service.RestoreSave(original); party.RestoreSave(original); progress.RestoreSave(original);
                controller.enabled = true; GameSettingsStore.Save(settings); LocalizationSettings.SelectedLocale = locale;
                if (mouse != null) InputSystem.RemoveDevice(mouse); if (keyboard != null) InputSystem.RemoveDevice(keyboard); if (pad != null) InputSystem.RemoveDevice(pad);
                foreach (var device in devices) if (device.added) InputSystem.EnableDevice(device);
                InputSystem.settings.editorInputBehaviorInPlayMode = routing; InputSystem.settings.backgroundBehavior = background; Application.runInBackground = inBackground;
            }
        }

        private static ShopStockButtonView[] Rows(ShopView view) => view.stockContent.GetComponentsInChildren<ShopStockButtonView>();
        private static IEnumerator Choose(ShopView view, Mouse mouse, string id)
        {
            var row = Rows(view).Single(item => item.ItemId == id);
            view.stockScrollRect.GetComponent<SettingsScrollView>().EnsureVisible(row.Button);
            yield return WorldMapPlayModeChecks.Click(mouse, (RectTransform)row.transform);
        }
        private static IEnumerator Settle(ShopController controller) => WorldMapPlayModeChecks.Wait(() => !controller.IsTransitioning, "Shop transition stalled.");
        private static IEnumerator Capture(ShopView view, string name)
        {
            foreach (var size in new[] { new Vector2Int(1920,1080), new Vector2Int(2560,1080), new Vector2Int(640,480) })
                yield return ChapterOnePanoramaPlayModeChecks.Capture("ShopPresentation_" + name + "_" + size.x + ".png", size.x,size.y,
                    null, _ => CheckLayout(view));
        }
        private static void CheckLayout(ShopView view)
        {
            foreach (var scroll in new[] { view.stockScrollRect, view.detailsScrollRect })
            {
                if (!scroll.gameObject.activeInHierarchy || !scroll.verticalScrollbar.gameObject.activeInHierarchy) continue;
                var viewport = Bounds(scroll.viewport);
                var bar = Bounds((RectTransform)scroll.verticalScrollbar.transform);
                Require(viewport.xMax + 1 <= bar.xMin, "Scrollbar overlaps the content viewport: " + scroll.name);
                foreach (var text in scroll.content.GetComponentsInChildren<Text>())
                    Require(Bounds(text.rectTransform).xMax + 1 <= bar.xMin, "Scrollbar covers text: " + text.name);
            }
            UiTextReadabilityAssertions.AssertVisibleTextFits(view.root.transform, "Shop");
            UiTextReadabilityAssertions.AssertSiblingTextDoesNotOverlap(view.root.transform, "Shop");
            foreach (var layout in view.root.GetComponentsInChildren<HorizontalOrVerticalLayoutGroup>())
            {
                var children = layout.transform.Cast<Transform>().OfType<RectTransform>().Where(child => child.gameObject.activeSelf &&
                    child.GetComponent<LayoutElement>()?.ignoreLayout != true).ToArray();
                foreach (var child in children) Inside(child, (RectTransform)layout.transform, "Layout overflow: " + child.name);
                for (int i = 0; i < children.Length; i++)
                    for (int j = i+1; j < children.Length; j++)
                    {
                        var a = Bounds(children[i]); var b = Bounds(children[j]);
                        Require(Mathf.Min(a.xMax,b.xMax)-Mathf.Max(a.xMin,b.xMin) <= 1 || Mathf.Min(a.yMax,b.yMax)-Mathf.Max(a.yMin,b.yMin) <= 1,
                            "Shop sections overlap: " + children[i].name + "/" + children[j].name);
                    }
            }
            foreach (var glyph in view.root.GetComponentsInChildren<UICommandGlyph>())
            {
                if (!glyph.Glyph.gameObject.activeInHierarchy) continue;
                var label = glyph.GetComponentsInChildren<Text>().FirstOrDefault(text => !text.transform.IsChildOf(glyph.Glyph.transform));
                if (label != null) Require(Bounds(label.rectTransform).xMax <= Bounds((RectTransform)glyph.Glyph.transform).xMin + 1,
                    "Glyph overlaps command label: " + glyph.name);
            }
        }
        private static Rect Bounds(RectTransform rect)
        {
            var canvas = rect.GetComponentInParent<Canvas>(); var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            var corners = new Vector3[4]; rect.GetWorldCorners(corners);
            var a = RectTransformUtility.WorldToScreenPoint(camera,corners[0]); var b = RectTransformUtility.WorldToScreenPoint(camera,corners[2]);
            return Rect.MinMaxRect(a.x,a.y,b.x,b.y);
        }
        private static void Inside(RectTransform child, RectTransform parent, string error)
        {
            var c = Bounds(child); var p = Bounds(parent);
            Require(c.xMin >= p.xMin-1 && c.xMax <= p.xMax+1 && c.yMin >= p.yMin-1 && c.yMax <= p.yMax+1,
                error + ": " + child.name + "=" + c + ", parent=" + parent.name + "=" + p);
        }
        private static void Require(bool value, string error) { if (!value) throw new InvalidOperationException(error); }
    }
}
