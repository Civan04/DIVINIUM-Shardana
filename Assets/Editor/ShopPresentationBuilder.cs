using System;
using DiviniumShardana.Economy;
using DiviniumShardana.Inventory;
using DiviniumShardana.UI;
using UnityEditor;
using UnityEditor.Localization;
using UnityEngine;
using UnityEngine.Localization.Tables;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    public static class ShopPresentationBuilder
    {
        public const string PrefabPath = "Assets/Prefabs/UI/ShopView.prefab";

        public static void ApplyFromCommandLine()
        {
            try
            {
                if (!Application.isBatchMode || Application.companyName != "Divinium Save Verification" ||
                    Application.productName != "Isolated C1 Save Tests")
                    throw new InvalidOperationException("Use the isolated verification project.");
                Apply();
                EditorApplication.Exit(0);
            }
            catch (Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
        }

        [MenuItem("DIVINIUM/Economy/Refine Shop Presentation")]
        public static void Apply()
        {
            var root = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                var view = root.GetComponent<ShopView>();
                var theme = root.GetComponent<DiviniumUiThemeContext>().Theme;
                foreach (var shadow in view.root.GetComponentsInChildren<Shadow>(true)) Object.DestroyImmediate(shadow);
                foreach (string name in new[] { "Header Band", "Header Accent", "Gold Rule", "Cyan Rule", "Stock Band", "Stock Divider",
                    "Detail Band", "Detail Icon Frame", "Footer Divider" })
                    if (view.root.transform.Find(name) is Transform obsolete) obsolete.gameObject.SetActive(false);
                view.rootGroup = view.root.GetComponent<CanvasGroup>();
                view.root.GetComponent<Image>().color = new Color(.015f, .02f, .03f, 1f);
                var panel = Node("Commerce Panel", view.root.transform, typeof(Image), typeof(CanvasGroup), typeof(VerticalLayoutGroup));
                panel.anchorMin = new Vector2(.04f, .055f); panel.anchorMax = new Vector2(.96f, .945f);
                panel.offsetMin = panel.offsetMax = Vector2.zero;
                panel.GetComponent<Image>().color = DiviniumUiPalette.Abyss(view);
                Frame(panel);
                view.commercePanel = panel.GetComponent<CanvasGroup>();
                Vertical(panel, 24, 16);
                var header = Horizontal("Shop Header", panel, 100, 24);
                Natural(header.gameObject, 100);
                var heading = Group("Shop Identity", header);
                Flexible(heading.gameObject);
                Move(view.shopNameText, heading, theme.MenuFont, 36, view, 48);
                Move(view.shopDescriptionText, heading, theme.BodyFont, 25, view, 36);
                view.shopDescriptionText.color = DiviniumUiPalette.InactiveText(view);
                var wallet = Horizontal("Shop Wallet", header, -1, 12);
                Width(wallet.gameObject, 300);
                var coin = Node("Bronze Icon", wallet, typeof(Image), typeof(LayoutElement));
                var icon = coin.GetComponent<Image>();
                icon.sprite = AssetDatabase.LoadAssetAtPath<GameIconCatalog>(GameIconsBuilder.CatalogPath).Find("bronze");
                icon.preserveAspect = true; icon.raycastTarget = false; Width(coin.gameObject, 36); Height(coin.gameObject, 36);
                Move(view.bronzeLabelText, wallet, theme.MenuFont, 25, view, 40); Width(view.bronzeLabelText.gameObject, 88);
                Move(view.bronzeValueText, wallet, theme.BodyFont, 28, view, 40); Flexible(view.bronzeValueText.gameObject);
                view.bronzeValueText.alignment = TextAnchor.MiddleRight;
                var modes = Horizontal("Trade Modes", panel, 56, 16);
                view.buyModeButton = CommandClone(view, "Buy Mode", modes, view.buyModeButton, out view.buyModeLabel);
                view.sellModeButton = CommandClone(view, "Sell Mode", modes, view.sellModeButton, out view.sellModeLabel);
                var body = Horizontal("Shop Body", panel, -1, 28); Flexible(body.gameObject, true);
                body.GetComponent<HorizontalLayoutGroup>().childForceExpandHeight = true;
                var stock = Group("Stock Pane", body); Flexible(stock.gameObject); Width(stock.gameObject, 600);
                Move(view.stockTitleText, stock, theme.MenuFont, 26, view, 42);
                view.stockTitleText.color = DiviniumUiPalette.MutedGold(view);
                view.stockScrollRect.transform.SetParent(stock, false); Flexible(view.stockScrollRect.gameObject, true);
                view.stockScrollRect.content.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(0, 8, 0, 8);
                ConfigureScroll(view.stockScrollRect, view);
                StyleRow(view, theme);
                var details = Group("Details Pane", body); Flexible(details.gameObject);
                view.detailsScrollRect = Scroll("Details Scroll", details, view.detailsScrollRect, view);
                view.detailsContent = view.detailsScrollRect.content.gameObject;
                var itemHeader = Horizontal("Item Identity", view.detailsScrollRect.content, 112, 20);
                Natural(itemHeader.gameObject, 112);
                view.detailIcon.transform.SetParent(itemHeader, false); Width(view.detailIcon.gameObject, 96); Height(view.detailIcon.gameObject, 96);
                view.detailIcon.raycastTarget = false;
                var itemTitle = Group("Item Title", itemHeader); Flexible(itemTitle.gameObject);
                Move(view.detailNameText, itemTitle, theme.MenuFont, 34, view, 58);
                Move(view.detailCategoryText, itemTitle, theme.BodyFont, 24, view, 36);
                view.detailCategoryText.color = DiviniumUiPalette.MutedGold(view);
                Move(view.detailDescriptionText, view.detailsScrollRect.content, theme.BodyFont, 28, view, 100);
                Info(view, "Owned", view.ownedLabelText, view.ownedValueText, theme);
                Info(view, "Remaining", view.remainingLabelText, view.remainingValueText, theme);
                Info(view, "Unit Price", view.unitPriceLabelText, view.unitPriceValueText, theme);
                var quantity = Horizontal("Transaction Quantity", details, 60, 16); view.quantityRoot = quantity.gameObject;
                Move(view.quantityLabelText, quantity, theme.MenuFont, 25, view, 40); Flexible(view.quantityLabelText.gameObject);
                foreach (var button in new[] { view.decreaseQuantityButton, view.increaseQuantityButton })
                { button.transform.SetParent(quantity, false); Width(button.gameObject, 60); StyleCommand(button, theme, view, false); }
                Move(view.quantityValueText, quantity, theme.BodyFont, 30, view, 50); Width(view.quantityValueText.gameObject, 100);
                view.quantityValueText.alignment = TextAnchor.MiddleCenter;
                view.increaseQuantityButton.transform.SetAsLastSibling();
                view.purchaseButton.transform.SetParent(details, false); Height(view.purchaseButton.gameObject, 64);
                StyleCommand(view.purchaseButton, theme, view);
                Move(view.feedbackText, details, theme.BodyFont, 25, view, 64);
                view.emptyText = Label("Empty Stock", stock, view.emptyText, theme.BodyFont, 28, view, 100);
                view.emptyText.transform.SetAsFirstSibling(); view.emptyText.transform.SetSiblingIndex(1);
                view.emptyText.gameObject.SetActive(false);
                var footer = Horizontal("Shop Footer", panel, 60, 28);
                Move(view.helpText, footer, theme.BodyFont, 23, view, 44); Flexible(view.helpText.gameObject);
                view.closeButton.transform.SetParent(footer, false); Width(view.closeButton.gameObject, 250);
                StyleCommand(view.closeButton, theme, view);
                view.closeButtonLabel.gameObject.SetActive(true);
                var glyph = view.closeButton.GetComponent<UICommandGlyph>();
                glyph.Configure(view.closeButton, glyph.Glyph, view.closeButtonLabel, "UI/Cancel", true);
                BuildConfirmation(view, theme);
                view.root.SetActive(false);
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            AddTranslations(); ApplyApprovedSalePrices(); AssetDatabase.SaveAssets();
            Debug.Log("SHOP PRESENTATION UPDATED: authored trade window, uniform rows, scrollable details, transaction confirmation and effective command glyphs. No scenes or item catalog rebuilt.");
        }

        private static void BuildConfirmation(ShopView view, DiviniumUiTheme theme)
        {
            var panel = Node("Transaction Confirmation", view.root.transform, typeof(Image), typeof(CanvasGroup), typeof(VerticalLayoutGroup));
            panel.anchorMin = new Vector2(.26f, .28f); panel.anchorMax = new Vector2(.74f, .72f);
            panel.offsetMin = panel.offsetMax = Vector2.zero; panel.GetComponent<Image>().color = DiviniumUiPalette.Abyss(view);
            Frame(panel); Vertical(panel, 36, 24);
            panel.GetComponent<VerticalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;
            view.confirmationPanel = panel.GetComponent<CanvasGroup>();
            view.confirmationText = Label("Transaction Summary", panel, view.confirmationText, theme.BodyFont, 32, view, 120);
            Flexible(view.confirmationText.gameObject, true); view.confirmationText.alignment = TextAnchor.MiddleCenter;
            var actions = Horizontal("Confirmation Actions", panel, 64, 24);
            view.cancelButton = CommandClone(view, "Cancel Transaction", actions, view.cancelButton, out view.cancelLabel);
            view.confirmButton = CommandClone(view, "Confirm Transaction", actions, view.confirmButton, out view.confirmLabel);
            var glyph = view.cancelButton.GetComponent<UICommandGlyph>();
            glyph.Configure(view.cancelButton, glyph.Glyph, view.cancelLabel, "UI/Cancel", true);
            panel.gameObject.SetActive(false);
        }

        private static void StyleRow(ShopView view, DiviniumUiTheme theme)
        {
            var row = view.stockItemTemplate; Height(row.gameObject, 176);
            var group = row.GetComponent<HorizontalLayoutGroup>() ?? row.gameObject.AddComponent<HorizontalLayoutGroup>();
            Configure(group); group.padding = new RectOffset(16, 16, 10, 10); group.spacing = 16;
            var fields = new SerializedObject(row);
            var icon = (Image)fields.FindProperty("icon").objectReferenceValue;
            var title = (Text)fields.FindProperty("titleText").objectReferenceValue;
            var availability = (Text)fields.FindProperty("availabilityText").objectReferenceValue;
            var price = (Text)fields.FindProperty("priceText").objectReferenceValue;
            Width(icon.gameObject, 56); Height(icon.gameObject, 56); icon.raycastTarget = false;
            var labels = Group("Stock Labels", row.transform); Flexible(labels.gameObject);
            labels.GetComponent<VerticalLayoutGroup>().spacing = 2;
            labels.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(16, 16, 4, 4);
            Move(title, labels, theme.MenuFont, 28, view, 56);
            Move(availability, labels, theme.BodyFont, 23, view, 36);
            Move(price, labels, theme.BodyFont, 24, view, 36); price.color = DiviniumUiPalette.MutedGold(view);
            var accent = (Image)fields.FindProperty("accent").objectReferenceValue;
            Ignore(accent.gameObject); accent.raycastTarget = false;
            var rect = accent.rectTransform; rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.up;
            rect.pivot = new Vector2(0, .5f); rect.sizeDelta = new Vector2(3, 0); rect.anchoredPosition = Vector2.zero;
            row.Button.targetGraphic = title;
            var colors = row.Button.colors; colors.normalColor = colors.pressedColor = colors.selectedColor = Color.white;
            colors.highlightedColor = DiviniumUiPalette.MutedGold(view); row.Button.colors = colors;
        }

        private static void Info(ShopView view, string name, Text label, Text value, DiviniumUiTheme theme)
        {
            var row = Horizontal(name + " Row", view.detailsScrollRect.content, -1, 20); Natural(row.gameObject, 52);
            Move(label, row, theme.MenuFont, 24, view, 40); Width(label.gameObject, 220);
            label.color = DiviniumUiPalette.MutedGold(view);
            Move(value, row, theme.BodyFont, 27, view, 40); Flexible(value.gameObject);
            value.alignment = TextAnchor.MiddleRight;
        }

        private static ScrollRect Scroll(string name, Transform parent, ScrollRect existing, ShopView view)
        {
            if (existing != null)
            {
                ConfigureScroll(existing, view);
                return existing;
            }
            var rect = Node(name, parent, typeof(Image), typeof(ScrollRect), typeof(LayoutElement)); Flexible(rect.gameObject, true);
            rect.GetComponent<Image>().color = new Color(0, 0, 0, .004f);
            var viewport = Node("Viewport", rect, typeof(Image), typeof(Mask)); Stretch(viewport);
            viewport.GetComponent<Mask>().showMaskGraphic = false;
            var content = Node("Content", viewport, typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            content.anchorMin = Vector2.up; content.anchorMax = Vector2.one; content.pivot = Vector2.up; content.sizeDelta = Vector2.zero;
            Vertical(content, 4, 16); content.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var scroll = rect.GetComponent<ScrollRect>(); scroll.viewport = viewport; scroll.content = content;
            ConfigureScroll(scroll, view); return scroll;
        }

        private static void ConfigureScroll(ScrollRect scroll, ShopView view)
        {
            scroll.horizontal = false; scroll.vertical = true; scroll.scrollSensitivity = 40;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            if (scroll.verticalScrollbar == null)
            {
                scroll.verticalScrollbar = Object.Instantiate(view.stockScrollRect.verticalScrollbar, scroll.transform, false);
                scroll.verticalScrollbar.name = "Scrollbar";
            }
            scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
            var barRect = (RectTransform)scroll.verticalScrollbar.transform;
            barRect.anchorMin = Vector2.right; barRect.anchorMax = Vector2.one; barRect.pivot = new Vector2(1, .5f);
            barRect.sizeDelta = new Vector2(10, 0); barRect.anchoredPosition = Vector2.zero;
            scroll.verticalScrollbar.GetComponent<Image>().color = DiviniumUiPalette.Slate(view);
            scroll.verticalScrollbar.handleRect.GetComponent<Image>().color = DiviniumUiPalette.Bronze(view);
            var sliding = scroll.verticalScrollbar.handleRect.parent as RectTransform;
            if (sliding != barRect) Stretch(sliding);
            var handle = scroll.verticalScrollbar.handleRect;
            handle.offsetMin = handle.offsetMax = Vector2.zero;
            scroll.viewport.offsetMax = new Vector2(-18, 0);
            var follow = scroll.GetComponent<SettingsScrollView>() ?? scroll.gameObject.AddComponent<SettingsScrollView>();
            follow.Configure(scroll, scroll.viewport, scroll.content);
        }

        private static Button CommandClone(ShopView view, string name, Transform parent, Button existing, out Text label)
        {
            var button = existing != null ? existing : Object.Instantiate(view.purchaseButton, parent, false);
            button.name = name; button.transform.SetParent(parent, false);
            label = button.GetComponentInChildren<Text>(true);
            Flexible(button.gameObject); StyleCommand(button, DiviniumUiThemeContext.Resolve(view), view);
            button.onClick = new Button.ButtonClickedEvent();
            return button;
        }

        private static void StyleCommand(Button button, DiviniumUiTheme theme, ShopView view, bool hasGlyph = true)
        {
            var element = Element(button.gameObject);
            element.minHeight = Math.Max(52, element.minHeight);
            var label = button.GetComponentInChildren<Text>(true); label.gameObject.SetActive(true);
            label.font = theme.MenuFont; label.fontSize = label.resizeTextMaxSize = 28; label.resizeTextMinSize = 22;
            label.resizeTextForBestFit = true; label.color = DiviniumUiPalette.PrimaryText(view); label.alignment = TextAnchor.MiddleCenter;
            Stretch(label.rectTransform); label.rectTransform.offsetMin = new Vector2(20, 6);
            label.rectTransform.offsetMax = new Vector2(hasGlyph ? -96 : -20, -6);
            var accent = button.transform.Find("Accent"); if (accent != null) accent.gameObject.SetActive(false);
            button.GetComponent<Image>().color = DiviniumUiPalette.WithAlpha(DiviniumUiPalette.Slate(view), .4f);
            button.targetGraphic = label;
            var colors = button.colors; colors.normalColor = colors.pressedColor = colors.selectedColor = Color.white;
            colors.highlightedColor = DiviniumUiPalette.MutedGold(view); button.colors = colors;
            var glyph = button.GetComponent<UICommandGlyph>();
            if (hasGlyph && glyph != null)
            {
                glyph.Configure(button, glyph.Glyph, label, "UI/Submit", false);
                var rect = (RectTransform)glyph.Glyph.transform;
                rect.anchorMin = rect.anchorMax = new Vector2(1, .5f); rect.pivot = new Vector2(.5f, .5f);
                rect.sizeDelta = new Vector2(40, 40); rect.anchoredPosition = new Vector2(-28, 0);
            }
        }

        private static Text Label(string name, Transform parent, Text existing, Font font, int size, ShopView view, float min)
        {
            var text = existing != null ? existing : Node(name, parent, typeof(Text), typeof(LayoutElement)).GetComponent<Text>();
            Move(text, parent, font, size, view, min); return text;
        }
        private static void Move(Text text, Transform parent, Font font, int size, ShopView view, float min)
        {
            text.transform.SetParent(parent, false); text.transform.localScale = Vector3.one;
            text.font = font; text.fontSize = text.resizeTextMaxSize = size; text.resizeTextMinSize = Math.Min(size, 22);
            text.resizeTextForBestFit = true; text.horizontalOverflow = HorizontalWrapMode.Wrap; text.verticalOverflow = VerticalWrapMode.Truncate;
            text.color = DiviniumUiPalette.PrimaryText(view); text.alignment = TextAnchor.MiddleLeft; text.raycastTarget = false;
            Natural(text.gameObject, min);
        }
        private static RectTransform Group(string name, Transform parent)
        { var rect = Node(name, parent, typeof(VerticalLayoutGroup), typeof(LayoutElement)); Vertical(rect, 0, 8); Natural(rect.gameObject, 0); return rect; }
        private static RectTransform Horizontal(string name, Transform parent, float height, float spacing)
        {
            var rect = Node(name, parent, typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            var group = rect.GetComponent<HorizontalLayoutGroup>(); Configure(group); group.spacing = spacing;
            Height(rect.gameObject, height); return rect;
        }
        private static void Vertical(RectTransform rect, int padding, float spacing)
        { var group = rect.GetComponent<VerticalLayoutGroup>(); Configure(group); group.padding = new RectOffset(padding,padding,padding,padding); group.spacing = spacing; }
        private static void Configure(HorizontalOrVerticalLayoutGroup group)
        { group.childControlWidth = group.childControlHeight = true; group.childForceExpandWidth = group is VerticalLayoutGroup; group.childForceExpandHeight = false; group.childAlignment = TextAnchor.MiddleLeft; }
        private static RectTransform Node(string name, Transform parent, params Type[] components)
        {
            var rect = parent.Find(name) as RectTransform;
            if (rect == null) { rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>(); rect.SetParent(parent, false); }
            foreach (var type in components) if (rect.GetComponent(type) == null) rect.gameObject.AddComponent(type);
            rect.localScale = Vector3.one; return rect;
        }
        private static LayoutElement Element(GameObject go) => go.GetComponent<LayoutElement>() ?? go.AddComponent<LayoutElement>();
        private static void Natural(GameObject go, float min) { var e = Element(go); e.minHeight = min; e.preferredHeight = -1; e.flexibleHeight = 0; }
        private static void Height(GameObject go, float height) { Natural(go, Math.Max(0, height)); Element(go).preferredHeight = height; }
        private static void Width(GameObject go, float width) { var e = Element(go); e.minWidth = e.preferredWidth = width; e.flexibleWidth = 0; }
        private static void Flexible(GameObject go, bool vertical = false)
        { var e = Element(go); if (vertical) { e.minHeight = e.preferredHeight = 0; e.flexibleHeight = 1; } else { e.minWidth = e.preferredWidth = 0; e.flexibleWidth = 1; } }
        private static void Ignore(GameObject go) => Element(go).ignoreLayout = true;
        private static void Stretch(RectTransform rect) { rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero; }
        private static void Frame(RectTransform rect) => Ignore(CellsPresentationBuilder.Border(rect.GetComponent<Image>()));

        private static void AddTranslations()
        {
            string[][] rows = {
                new[]{"mode.buy", "Buy", "Acquista"}, new[]{"mode.sell", "Sell", "Vendi"},
                new[]{"bag", "Your goods", "La tua borsa"}, new[]{"empty", "There are no goods here.", "Non ci sono oggetti da mostrare."},
                new[]{"sell_price", "Sale price", "Prezzo di vendita"}, new[]{"sell", "Sell - {0} Bronze", "Vendi - {0} Bronzo"},
                new[]{"back", "Back", "Indietro"}, new[]{"confirm", "Confirm", "Conferma"}, new[]{"cancel", "Cancel", "Annulla"},
                new[]{"confirm.buy", "Buy {0} x{1} for {2} Bronze?", "Acquistare {0} x{1} per {2} Bronzo?"},
                new[]{"confirm.sell", "Sell {0} x{1} for {2} Bronze?", "Vendere {0} x{1} per {2} Bronzo?"},
                new[]{"feedback.sold", "Sale completed.", "Vendita completata."},
                new[]{"not_sellable", "This good cannot be sold.", "Questo oggetto non pu\u00f2 essere venduto."},
                new[]{"bronze_full", "You cannot carry any more Bronze.", "Hai raggiunto il limite di Bronzo."},
                new[]{"changed", "The goods or price have changed. Check the transaction again.", "Gli oggetti o il prezzo sono cambiati. Ricontrolla la transazione."},
                new[]{"sellable_quantity", "{0} available", "{0} disponibili"}};
            var collection = LocalizationEditorSettings.GetStringTableCollection("UI_Shop");
            for (int language = 1; language <= 2; language++)
            {
                var table = (StringTable)collection.GetTable(language == 1 ? "en" : "it");
                foreach (var row in rows) if (table.GetEntry(row[0]) == null)
                { table.AddEntry(row[0], row[language]); EditorUtility.SetDirty(table); EditorUtility.SetDirty(table.SharedData); }
            }
        }

        private static void ApplyApprovedSalePrices()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<ItemCatalog>("Assets/GameData/Items/ItemCatalog.asset");
            foreach (var item in catalog.Items)
            {
                if (item == null || item.Category != ItemCategory.Consumable || item.SalePrice >= 0) continue;
                int price;
                switch (item.ItemId)
                {
                    case "vein_core": price = 150; break;
                    case "preserved_breath": price = 200; break;
                    case "memory_fragment": price = 250; break;
                    default:
                        if (!item.IsPurchasable) continue;
                        price = item.PurchasePrice / 2; break;
                }
                item.ConfigureSalePrice(price); EditorUtility.SetDirty(item);
            }
        }
    }
}
