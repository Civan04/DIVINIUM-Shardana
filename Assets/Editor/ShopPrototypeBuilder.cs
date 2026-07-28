using System;
using System.Collections.Generic;
using DiviniumShardana.Economy;
using DiviniumShardana.Inventory;
using DiviniumShardana.SaveSystem;
using UnityEditor;
using UnityEditor.Localization;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Localization.Tables;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    public static class ShopPrototypeBuilder
    {
        private const string GameplayScenePath =
            "Assets/Scenes/Gameplay.unity";
        private const string PrefabPath =
            "Assets/Prefabs/UI/ShopView.prefab";
        private const string EconomyDataFolder =
            "Assets/GameData/Economy";
        private const string ShopAssetPath =
            EconomyDataFolder + "/prototype_supply_shop.asset";
        private const string ItemCatalogPath =
            "Assets/GameData/Items/ItemCatalog.asset";
        private const string HeadingFontPath =
            "Assets/Fonts/Alegreya/static/Alegreya-Medium.ttf";
        private const string BodyFontPath =
            "Assets/Fonts/Alegraya_Sans_SC/AlegreyaSansSC-Medium.ttf";

        private static readonly Color Background =
            new Color(0.008f, 0.011f, 0.014f, 0.99f);
        private static readonly Color Surface =
            new Color(0.025f, 0.03f, 0.04f, 0.98f);
        private static readonly Color SurfaceRaised =
            new Color(0.04f, 0.047f, 0.055f, 0.98f);
        private static readonly Color Gold =
            new Color(0.76f, 0.53f, 0.16f, 1f);
        private static readonly Color Cyan =
            new Color(0.04f, 0.66f, 0.68f, 1f);
        private static readonly Color PrimaryText =
            new Color(0.9137f, 0.8667f, 0.7608f, 1f);
        private static readonly Color SecondaryText =
            new Color(0.66f, 0.65f, 0.61f, 1f);

        private static Font headingFont;
        private static Font bodyFont;

        [MenuItem("DIVINIUM/Economy/Rebuild Prototype Shop")]
        public static void RebuildPrototypeShop()
        {
            headingFont = AssetDatabase.LoadAssetAtPath<Font>(
                HeadingFontPath);
            bodyFont = AssetDatabase.LoadAssetAtPath<Font>(BodyFontPath);
            if (headingFont == null || bodyFont == null)
            {
                throw new MissingReferenceException(
                    "Shop fonts are missing.");
            }

            EnsureFolder("Assets/GameData", "Economy");
            ShopDefinition shop = CreateOrUpdateShopDefinition();
            CreateOrUpdateLocalization();
            GameObject prefab = CreateShopPrefab();
            InstallInGameplay(prefab, shop);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log(
                "Prototype shop rebuilt, localized and installed in Gameplay.");
        }

        public static void RebuildFromCommandLine()
        {
            try
            {
                RebuildPrototypeShop();
                if (Application.isBatchMode)
                {
                    EditorApplication.Exit(0);
                }
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                if (Application.isBatchMode)
                {
                    EditorApplication.Exit(1);
                }
                throw;
            }
        }

        private static ShopDefinition CreateOrUpdateShopDefinition()
        {
            ItemCatalog catalog = AssetDatabase.LoadAssetAtPath<ItemCatalog>(
                ItemCatalogPath);
            if (catalog == null)
            {
                throw new MissingReferenceException(
                    "ItemCatalog is missing.");
            }

            var stock = new List<ShopStockEntry>
            {
                Stock(catalog, "linen_bandage"),
                Stock(catalog, "clear_infusion"),
                Stock(catalog, "bronze_powder"),
                Stock(catalog, "still_water"),
                Stock(catalog, "golden_sip"),
                Stock(catalog, "taut_cord"),
                Stock(
                    catalog,
                    "medicinal_poultice",
                    8,
                    "shop.donigala_stock"),
                Stock(
                    catalog,
                    "purified_salt",
                    3,
                    "shop.limited_stock"),
                Stock(
                    catalog,
                    "waking_salts",
                    3,
                    "shop.limited_stock"),
                Stock(
                    catalog,
                    "resonant_fragment",
                    3,
                    "shop.rare_stock"),
                Stock(
                    catalog,
                    "three_villages_preparation",
                    2,
                    "shop.rare_stock")
            };

            ShopDefinition shop =
                AssetDatabase.LoadAssetAtPath<ShopDefinition>(
                    ShopAssetPath);
            if (shop == null)
            {
                shop = ScriptableObject.CreateInstance<ShopDefinition>();
                AssetDatabase.CreateAsset(shop, ShopAssetPath);
            }
            shop.Configure(
                "prototype_supply_shop",
                "Shardana Supply Exchange",
                "Scambio Rifornimenti Shardana",
                "Trade weighed Bronze for medicines and battle supplies.",
                "Scambia Bronzo pesato con medicine e rifornimenti da battaglia.",
                stock);
            EditorUtility.SetDirty(shop);
            return shop;
        }

        private static ShopStockEntry Stock(
            ItemCatalog catalog,
            string itemId,
            int purchaseLimit = 0,
            string requiredFlag = "")
        {
            ItemDefinition item = catalog.Find(itemId);
            if (item == null)
            {
                throw new MissingReferenceException(
                    "Shop item is missing: " + itemId + ".");
            }

            var entry = new ShopStockEntry();
            entry.Configure(
                item,
                purchaseLimit,
                requiredFlag,
                false);
            return entry;
        }

        private static GameObject CreateShopPrefab()
        {
            GameObject root = new GameObject(
                "ShopView",
                typeof(RectTransform),
                typeof(Canvas),
                typeof(CanvasScaler),
                typeof(GraphicRaycaster),
                typeof(ShopView),
                typeof(ShopController));
            SetLayerRecursively(root, 5);
            RectTransform rootRect = root.GetComponent<RectTransform>();
            rootRect.localScale = Vector3.one;

            Canvas canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 270;
            CanvasScaler scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode =
                CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            ShopView view = root.GetComponent<ShopView>();
            ShopController controller = root.GetComponent<ShopController>();
            GameObject overlay = CreatePanel(
                root.transform,
                "Shop Overlay",
                Vector2.zero,
                Vector2.one,
                Vector2.zero,
                Vector2.zero,
                Background);
            overlay.AddComponent<CanvasGroup>();
            view.root = overlay;

            BuildHeader(overlay.transform, view);
            BuildStock(overlay.transform, view);
            BuildDetails(overlay.transform, view);
            BuildFooter(overlay.transform, view);
            controller.Configure(view);
            overlay.SetActive(false);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(
                root,
                PrefabPath);
            Object.DestroyImmediate(root);
            if (prefab == null)
            {
                throw new InvalidOperationException(
                    "Could not create ShopView prefab.");
            }
            return prefab;
        }

        private static void BuildHeader(
            Transform parent,
            ShopView view)
        {
            CreatePanel(
                parent,
                "Header Band",
                new Vector2(0f, 0.81f),
                Vector2.one,
                Vector2.zero,
                Vector2.zero,
                Surface);
            CreatePanel(
                parent,
                "Header Accent",
                new Vector2(0f, 0.805f),
                new Vector2(1f, 0.81f),
                Vector2.zero,
                Vector2.zero,
                Gold);

            view.shopNameText = CreateText(
                parent,
                "Shop Name",
                "SHOP",
                headingFont,
                38,
                Gold,
                TextAnchor.MiddleLeft,
                new Vector2(0.035f, 0.895f),
                new Vector2(0.64f, 0.975f),
                Vector2.zero,
                Vector2.zero,
                FontStyle.Bold);
            view.shopDescriptionText = CreateText(
                parent,
                "Shop Description",
                "Description",
                bodyFont,
                19,
                SecondaryText,
                TextAnchor.UpperLeft,
                new Vector2(0.037f, 0.825f),
                new Vector2(0.67f, 0.9f),
                Vector2.zero,
                Vector2.zero);
            view.bronzeLabelText = CreateText(
                parent,
                "Bronze Label",
                "BRONZE",
                bodyFont,
                15,
                SecondaryText,
                TextAnchor.MiddleRight,
                new Vector2(0.69f, 0.9f),
                new Vector2(0.84f, 0.96f),
                Vector2.zero,
                Vector2.zero);
            view.bronzeValueText = CreateText(
                parent,
                "Bronze Value",
                "0",
                headingFont,
                30,
                PrimaryText,
                TextAnchor.MiddleRight,
                new Vector2(0.69f, 0.84f),
                new Vector2(0.84f, 0.91f),
                Vector2.zero,
                Vector2.zero,
                FontStyle.Bold);
            view.closeButton = CreateButton(
                parent,
                "Close Button",
                "X",
                new Vector2(0.91f, 0.87f),
                new Vector2(0.965f, 0.955f),
                Vector2.zero,
                Vector2.zero,
                out Text closeLabel,
                24,
                SurfaceRaised,
                Gold);
            view.closeButtonLabel = closeLabel;
        }

        private static void BuildStock(
            Transform parent,
            ShopView view)
        {
            CreatePanel(
                parent,
                "Stock Band",
                new Vector2(0f, 0.08f),
                new Vector2(0.425f, 0.805f),
                Vector2.zero,
                Vector2.zero,
                Surface);
            CreatePanel(
                parent,
                "Stock Divider",
                new Vector2(0.424f, 0.08f),
                new Vector2(0.427f, 0.805f),
                Vector2.zero,
                Vector2.zero,
                Cyan);
            view.stockTitleText = CreateText(
                parent,
                "Stock Title",
                "AVAILABLE GOODS",
                headingFont,
                24,
                Cyan,
                TextAnchor.MiddleLeft,
                new Vector2(0.035f, 0.735f),
                new Vector2(0.39f, 0.79f),
                Vector2.zero,
                Vector2.zero,
                FontStyle.Bold);

            GameObject scrollObject = CreatePanel(
                parent,
                "Stock Scroll",
                new Vector2(0.03f, 0.115f),
                new Vector2(0.4f, 0.73f),
                Vector2.zero,
                Vector2.zero,
                new Color(0f, 0f, 0f, 0.004f));
            ScrollRect scrollRect = scrollObject.AddComponent<ScrollRect>();
            GameObject viewport = CreatePanel(
                scrollObject.transform,
                "Viewport",
                Vector2.zero,
                Vector2.one,
                Vector2.zero,
                new Vector2(-18f, 0f),
                new Color(0f, 0f, 0f, 0.004f));
            Mask mask = viewport.AddComponent<Mask>();
            mask.showMaskGraphic = false;

            GameObject contentObject = CreateRect(
                viewport.transform,
                "Content",
                new Vector2(0f, 1f),
                Vector2.one,
                Vector2.zero,
                Vector2.zero);
            RectTransform content =
                contentObject.GetComponent<RectTransform>();
            content.pivot = new Vector2(0.5f, 1f);
            VerticalLayoutGroup layout =
                contentObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 8f;
            layout.padding = new RectOffset(0, 6, 0, 6);
            layout.childControlHeight = true;
            layout.childControlWidth = true;
            layout.childForceExpandHeight = false;
            layout.childForceExpandWidth = true;
            ContentSizeFitter fitter =
                contentObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit =
                ContentSizeFitter.FitMode.PreferredSize;

            Scrollbar scrollbar = CreateScrollbar(scrollObject.transform);
            scrollRect.viewport = viewport.GetComponent<RectTransform>();
            scrollRect.content = content;
            scrollRect.horizontal = false;
            scrollRect.vertical = true;
            scrollRect.movementType = ScrollRect.MovementType.Clamped;
            scrollRect.scrollSensitivity = 30f;
            scrollRect.verticalScrollbar = scrollbar;
            scrollRect.verticalScrollbarVisibility =
                ScrollRect.ScrollbarVisibility.AutoHide;
            view.stockScrollRect = scrollRect;
            view.stockContent = content;
            view.stockItemTemplate = CreateStockTemplate(content);
        }

        private static ShopStockButtonView CreateStockTemplate(
            RectTransform parent)
        {
            GameObject item = CreatePanel(
                parent,
                "Stock Item Template",
                Vector2.zero,
                Vector2.one,
                Vector2.zero,
                Vector2.zero,
                SurfaceRaised);
            LayoutElement element = item.AddComponent<LayoutElement>();
            element.preferredHeight = 88f;
            element.flexibleHeight = 0f;
            Button button = item.AddComponent<Button>();
            button.targetGraphic = item.GetComponent<Image>();
            ConfigureButtonColors(button);

            Image accent = CreatePanel(
                item.transform,
                "Accent",
                Vector2.zero,
                new Vector2(0.008f, 1f),
                Vector2.zero,
                Vector2.zero,
                Gold).GetComponent<Image>();
            Image icon = CreatePanel(
                item.transform,
                "Icon",
                new Vector2(0.035f, 0.18f),
                new Vector2(0.14f, 0.82f),
                Vector2.zero,
                Vector2.zero,
                Cyan).GetComponent<Image>();
            Text title = CreateText(
                item.transform,
                "Title",
                "Item",
                headingFont,
                19,
                PrimaryText,
                TextAnchor.MiddleLeft,
                new Vector2(0.17f, 0.49f),
                new Vector2(0.69f, 0.9f),
                Vector2.zero,
                Vector2.zero,
                FontStyle.Bold);
            Text availability = CreateText(
                item.transform,
                "Availability",
                "Common stock",
                bodyFont,
                15,
                SecondaryText,
                TextAnchor.MiddleLeft,
                new Vector2(0.17f, 0.08f),
                new Vector2(0.69f, 0.5f),
                Vector2.zero,
                Vector2.zero);
            Text price = CreateText(
                item.transform,
                "Price",
                "40 Bronze",
                bodyFont,
                15,
                Gold,
                TextAnchor.MiddleRight,
                new Vector2(0.68f, 0.15f),
                new Vector2(0.96f, 0.85f),
                Vector2.zero,
                Vector2.zero);

            ShopStockButtonView view =
                item.AddComponent<ShopStockButtonView>();
            view.Configure(
                button,
                item.GetComponent<Image>(),
                accent,
                icon,
                title,
                availability,
                price);
            item.SetActive(false);
            return view;
        }

        private static void BuildDetails(
            Transform parent,
            ShopView view)
        {
            CreatePanel(
                parent,
                "Detail Band",
                new Vector2(0.427f, 0.08f),
                new Vector2(1f, 0.805f),
                Vector2.zero,
                Vector2.zero,
                Background);
            CreatePanel(
                parent,
                "Detail Icon Frame",
                new Vector2(0.465f, 0.66f),
                new Vector2(0.54f, 0.785f),
                Vector2.zero,
                Vector2.zero,
                SurfaceRaised);
            view.detailIcon = CreatePanel(
                parent,
                "Detail Icon",
                new Vector2(0.477f, 0.68f),
                new Vector2(0.528f, 0.765f),
                Vector2.zero,
                Vector2.zero,
                Cyan).GetComponent<Image>();
            view.detailNameText = CreateText(
                parent,
                "Detail Name",
                "ITEM",
                headingFont,
                32,
                PrimaryText,
                TextAnchor.LowerLeft,
                new Vector2(0.56f, 0.71f),
                new Vector2(0.95f, 0.79f),
                Vector2.zero,
                Vector2.zero,
                FontStyle.Bold);
            view.detailCategoryText = CreateText(
                parent,
                "Detail Category",
                "CONSUMABLE | COMMON",
                bodyFont,
                15,
                Cyan,
                TextAnchor.UpperLeft,
                new Vector2(0.562f, 0.66f),
                new Vector2(0.95f, 0.715f),
                Vector2.zero,
                Vector2.zero);
            view.detailDescriptionText = CreateText(
                parent,
                "Detail Description",
                "Description",
                headingFont,
                20,
                SecondaryText,
                TextAnchor.UpperLeft,
                new Vector2(0.465f, 0.48f),
                new Vector2(0.95f, 0.64f),
                Vector2.zero,
                Vector2.zero);

            view.ownedLabelText = CreateInfoLabel(
                parent,
                "Owned Label",
                "OWNED",
                0.46f);
            view.ownedValueText = CreateInfoValue(
                parent,
                "Owned Value",
                "0",
                0.46f);
            view.remainingLabelText = CreateInfoLabel(
                parent,
                "Remaining Label",
                "SHOP STOCK",
                0.405f);
            view.remainingValueText = CreateInfoValue(
                parent,
                "Remaining Value",
                "Unlimited",
                0.405f);
            view.unitPriceLabelText = CreateInfoLabel(
                parent,
                "Unit Price Label",
                "UNIT PRICE",
                0.35f);
            view.unitPriceValueText = CreateInfoValue(
                parent,
                "Unit Price Value",
                "40 Bronze",
                0.35f);

            view.quantityLabelText = CreateText(
                parent,
                "Quantity Label",
                "QUANTITY",
                bodyFont,
                15,
                SecondaryText,
                TextAnchor.MiddleLeft,
                new Vector2(0.465f, 0.24f),
                new Vector2(0.6f, 0.31f),
                Vector2.zero,
                Vector2.zero);
            view.decreaseQuantityButton = CreateButton(
                parent,
                "Decrease Quantity",
                "-",
                new Vector2(0.61f, 0.235f),
                new Vector2(0.65f, 0.305f),
                Vector2.zero,
                Vector2.zero,
                out Text decreaseLabel,
                24,
                SurfaceRaised,
                Cyan);
            view.decreaseQuantityLabel = decreaseLabel;
            view.quantityValueText = CreateText(
                parent,
                "Quantity Value",
                "1",
                headingFont,
                24,
                PrimaryText,
                TextAnchor.MiddleCenter,
                new Vector2(0.652f, 0.235f),
                new Vector2(0.705f, 0.305f),
                Vector2.zero,
                Vector2.zero,
                FontStyle.Bold);
            view.increaseQuantityButton = CreateButton(
                parent,
                "Increase Quantity",
                "+",
                new Vector2(0.707f, 0.235f),
                new Vector2(0.747f, 0.305f),
                Vector2.zero,
                Vector2.zero,
                out Text increaseLabel,
                22,
                SurfaceRaised,
                Cyan);
            view.increaseQuantityLabel = increaseLabel;
            view.purchaseButton = CreateButton(
                parent,
                "Purchase Button",
                "PURCHASE",
                new Vector2(0.77f, 0.225f),
                new Vector2(0.95f, 0.315f),
                Vector2.zero,
                Vector2.zero,
                out Text purchaseLabel,
                18,
                new Color(0.18f, 0.14f, 0.07f, 1f),
                Gold);
            view.purchaseButtonLabel = purchaseLabel;
            view.feedbackText = CreateText(
                parent,
                "Feedback",
                string.Empty,
                bodyFont,
                16,
                SecondaryText,
                TextAnchor.MiddleLeft,
                new Vector2(0.465f, 0.135f),
                new Vector2(0.95f, 0.21f),
                Vector2.zero,
                Vector2.zero);
        }

        private static Text CreateInfoLabel(
            Transform parent,
            string name,
            string text,
            float centerY)
        {
            return CreateText(
                parent,
                name,
                text,
                bodyFont,
                16,
                SecondaryText,
                TextAnchor.MiddleLeft,
                new Vector2(0.465f, centerY - 0.025f),
                new Vector2(0.65f, centerY + 0.025f),
                Vector2.zero,
                Vector2.zero);
        }

        private static Text CreateInfoValue(
            Transform parent,
            string name,
            string text,
            float centerY)
        {
            return CreateText(
                parent,
                name,
                text,
                headingFont,
                20,
                PrimaryText,
                TextAnchor.MiddleRight,
                new Vector2(0.67f, centerY - 0.025f),
                new Vector2(0.95f, centerY + 0.025f),
                Vector2.zero,
                Vector2.zero,
                FontStyle.Bold);
        }

        private static void BuildFooter(
            Transform parent,
            ShopView view)
        {
            CreatePanel(
                parent,
                "Footer Divider",
                new Vector2(0f, 0.075f),
                new Vector2(1f, 0.08f),
                Vector2.zero,
                Vector2.zero,
                Gold);
            view.helpText = CreateText(
                parent,
                "Help",
                "Bronze represents weighed fragments and tradable materials.",
                bodyFont,
                17,
                SecondaryText,
                TextAnchor.MiddleLeft,
                new Vector2(0.035f, 0.012f),
                new Vector2(0.95f, 0.065f),
                Vector2.zero,
                Vector2.zero);
        }

        private static Scrollbar CreateScrollbar(Transform parent)
        {
            GameObject root = CreatePanel(
                parent,
                "Scrollbar",
                new Vector2(0.975f, 0f),
                Vector2.one,
                Vector2.zero,
                Vector2.zero,
                new Color(0.08f, 0.09f, 0.1f, 1f));
            Scrollbar scrollbar = root.AddComponent<Scrollbar>();
            GameObject slidingArea = CreateRect(
                root.transform,
                "Sliding Area",
                Vector2.zero,
                Vector2.one,
                new Vector2(2f, 2f),
                new Vector2(-2f, -2f));
            Image handle = CreatePanel(
                slidingArea.transform,
                "Handle",
                Vector2.zero,
                Vector2.one,
                Vector2.zero,
                Vector2.zero,
                Gold).GetComponent<Image>();
            scrollbar.handleRect = handle.rectTransform;
            scrollbar.targetGraphic = handle;
            scrollbar.direction = Scrollbar.Direction.BottomToTop;
            scrollbar.size = 0.3f;
            ConfigureSelectableColors(scrollbar);
            return scrollbar;
        }

        private static Button CreateButton(
            Transform parent,
            string name,
            string label,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 offsetMin,
            Vector2 offsetMax,
            out Text labelText,
            int fontSize,
            Color background,
            Color foreground)
        {
            GameObject buttonObject = CreatePanel(
                parent,
                name,
                anchorMin,
                anchorMax,
                offsetMin,
                offsetMax,
                background);
            Button button = buttonObject.AddComponent<Button>();
            button.targetGraphic = buttonObject.GetComponent<Image>();
            ConfigureButtonColors(button);
            labelText = CreateText(
                buttonObject.transform,
                "Label",
                label,
                bodyFont,
                fontSize,
                foreground,
                TextAnchor.MiddleCenter,
                Vector2.zero,
                Vector2.one,
                new Vector2(6f, 3f),
                new Vector2(-6f, -3f),
                FontStyle.Bold);
            return button;
        }

        private static void ConfigureButtonColors(Button button)
        {
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.14f, 1.14f, 1.14f, 1f);
            colors.pressedColor = new Color(0.72f, 0.72f, 0.72f, 1f);
            colors.selectedColor = new Color(1.08f, 1.08f, 1.08f, 1f);
            colors.disabledColor = new Color(0.35f, 0.35f, 0.35f, 0.65f);
            colors.colorMultiplier = 1f;
            colors.fadeDuration = 0.08f;
            button.colors = colors;
            Navigation navigation = button.navigation;
            navigation.mode = Navigation.Mode.Automatic;
            button.navigation = navigation;
        }

        private static void ConfigureSelectableColors(Selectable selectable)
        {
            ColorBlock colors = selectable.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.12f, 1.12f, 1.12f, 1f);
            colors.pressedColor = new Color(0.72f, 0.72f, 0.72f, 1f);
            colors.selectedColor = new Color(1.08f, 1.08f, 1.08f, 1f);
            colors.disabledColor = new Color(0.35f, 0.35f, 0.35f, 0.65f);
            selectable.colors = colors;
        }

        private static Text CreateText(
            Transform parent,
            string name,
            string value,
            Font font,
            int fontSize,
            Color color,
            TextAnchor alignment,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 offsetMin,
            Vector2 offsetMax,
            FontStyle style = FontStyle.Normal)
        {
            GameObject textObject = new GameObject(
                name,
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Text));
            textObject.layer = 5;
            textObject.transform.SetParent(parent, false);
            SetRect(
                textObject.GetComponent<RectTransform>(),
                anchorMin,
                anchorMax,
                offsetMin,
                offsetMax);
            Text text = textObject.GetComponent<Text>();
            text.text = value;
            text.font = font;
            text.fontSize = fontSize;
            text.fontStyle = style;
            text.color = color;
            text.alignment = alignment;
            text.raycastTarget = false;
            text.supportRichText = false;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = Mathf.Min(10, fontSize);
            text.resizeTextMaxSize = fontSize;
            return text;
        }

        private static GameObject CreatePanel(
            Transform parent,
            string name,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 offsetMin,
            Vector2 offsetMax,
            Color color)
        {
            GameObject panel = new GameObject(
                name,
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image));
            panel.layer = 5;
            panel.transform.SetParent(parent, false);
            SetRect(
                panel.GetComponent<RectTransform>(),
                anchorMin,
                anchorMax,
                offsetMin,
                offsetMax);
            Image image = panel.GetComponent<Image>();
            image.color = color;
            return panel;
        }

        private static GameObject CreateRect(
            Transform parent,
            string name,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 offsetMin,
            Vector2 offsetMax)
        {
            GameObject child = new GameObject(name, typeof(RectTransform));
            child.layer = 5;
            child.transform.SetParent(parent, false);
            SetRect(
                child.GetComponent<RectTransform>(),
                anchorMin,
                anchorMax,
                offsetMin,
                offsetMax);
            return child;
        }

        private static void SetRect(
            RectTransform rect,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 offsetMin,
            Vector2 offsetMax)
        {
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
            rect.localScale = Vector3.one;
            rect.localRotation = Quaternion.identity;
        }

        private static void InstallInGameplay(
            GameObject prefab,
            ShopDefinition shop)
        {
            Scene scene = EditorSceneManager.OpenScene(
                GameplayScenePath,
                OpenSceneMode.Single);

            ShopController existingController =
                Object.FindFirstObjectByType<ShopController>(
                    FindObjectsInactive.Include);
            if (existingController != null)
            {
                Object.DestroyImmediate(
                    existingController.gameObject);
            }
            GameObject existingTerminal = GameObject.Find(
                "Prototype Shop Terminal");
            if (existingTerminal != null)
            {
                Object.DestroyImmediate(existingTerminal);
            }

            InventorySaveComponent inventory =
                Object.FindFirstObjectByType<InventorySaveComponent>(
                    FindObjectsInactive.Include);
            GameProgressSaveComponent progress =
                Object.FindFirstObjectByType<GameProgressSaveComponent>(
                    FindObjectsInactive.Include);
            if (inventory == null || progress == null)
            {
                throw new MissingReferenceException(
                    "Gameplay save components are incomplete.");
            }

            ShopService service =
                inventory.GetComponent<ShopService>();
            if (service == null)
            {
                service = inventory.gameObject.AddComponent<ShopService>();
            }
            service.Configure(inventory, progress);
            EditorUtility.SetDirty(service);

            GameObject ui = (GameObject)PrefabUtility.InstantiatePrefab(
                prefab,
                scene);
            ui.name = "Shop UI";
            ShopView view = ui.GetComponent<ShopView>();
            ShopController controller = ui.GetComponent<ShopController>();
            controller.Configure(view, service);
            EditorUtility.SetDirty(controller);

            GameObject referenceTerminal = GameObject.Find(
                "Weather Terminal");
            Transform terminalParent =
                referenceTerminal != null
                    ? referenceTerminal.transform.parent
                    : null;
            GameObject terminal = GameObject.CreatePrimitive(
                PrimitiveType.Cube);
            terminal.name = "Prototype Shop Terminal";
            terminal.transform.SetParent(terminalParent, false);
            terminal.transform.localPosition =
                new Vector3(0f, 0.7f, 6f);
            terminal.transform.localScale =
                new Vector3(1.2f, 1.4f, 1.2f);
            if (referenceTerminal != null)
            {
                Renderer sourceRenderer =
                    referenceTerminal.GetComponent<Renderer>();
                Renderer renderer = terminal.GetComponent<Renderer>();
                if (sourceRenderer != null && renderer != null)
                {
                    renderer.sharedMaterial =
                        sourceRenderer.sharedMaterial;
                }
            }
            ShopInteractable interactable =
                terminal.AddComponent<ShopInteractable>();
            interactable.Configure(shop, terminal.transform);
            EditorUtility.SetDirty(interactable);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static void CreateOrUpdateLocalization()
        {
            var entries = new Dictionary<string, LocalizedPair>
            {
                ["prompt.open"] = Pair("Open shop", "Apri negozio"),
                ["bronze"] = Pair("Bronze", "Bronzo"),
                ["stock"] = Pair("Available goods", "Merce disponibile"),
                ["close"] = Pair("Close", "Chiudi"),
                ["owned"] = Pair("Owned", "Posseduti"),
                ["remaining"] = Pair("Shop stock", "Scorte negozio"),
                ["unit_price"] = Pair("Unit price", "Prezzo unitario"),
                ["quantity"] = Pair("Quantity", "Quantita"),
                ["help"] = Pair(
                    "Bronze represents weighed fragments and tradable materials.",
                    "Il Bronzo rappresenta frammenti pesati e materiali di scambio."),
                ["unlimited"] = Pair("Unlimited", "Illimitate"),
                ["purchase"] = Pair(
                    "Purchase - {0} Bronze",
                    "Acquista - {0} Bronzo"),
                ["feedback.purchased"] = Pair(
                    "Purchase completed.",
                    "Acquisto completato."),
                ["locked"] = Pair(
                    "This good is not available yet.",
                    "Questa merce non e ancora disponibile."),
                ["out_of_stock"] = Pair(
                    "This good is sold out.",
                    "Questa merce e esaurita."),
                ["inventory_full"] = Pair(
                    "You cannot carry any more of this good.",
                    "Non puoi trasportare altre unita di questa merce."),
                ["insufficient_bronze"] = Pair(
                    "Not enough Bronze.",
                    "Bronzo insufficiente."),
                ["not_purchasable"] = Pair(
                    "This good cannot be purchased.",
                    "Questa merce non puo essere acquistata."),
                ["invalid_request"] = Pair(
                    "The purchase could not be completed.",
                    "Impossibile completare l'acquisto."),
                ["locked_short"] = Pair("Locked", "Bloccato"),
                ["out_of_stock_short"] = Pair("Sold out", "Esaurito"),
                ["remaining_short"] = Pair(
                    "{0} remaining",
                    "{0} rimasti"),
                ["common_stock"] = Pair(
                    "Common stock",
                    "Scorta comune"),
                ["category.consumable"] = Pair(
                    "Consumable",
                    "Consumabile"),
                ["category.talisman"] = Pair(
                    "Talisman",
                    "Talismano"),
                ["category.key_item"] = Pair(
                    "Key item",
                    "Oggetto chiave"),
                ["rarity.common"] = Pair("Common", "Comune"),
                ["rarity.rare"] = Pair("Rare", "Raro"),
                ["rarity.unique"] = Pair("Unique", "Unico")
            };
            SetStringTableEntries("UI_Shop", entries);
            SetStringTableEntries(
                "GameData",
                new Dictionary<string, LocalizedPair>
                {
                    ["shop.prototype_supply_shop.name"] = Pair(
                        "Shardana Supply Exchange",
                        "Scambio Rifornimenti Shardana"),
                    ["shop.prototype_supply_shop.description"] = Pair(
                        "Trade weighed Bronze for medicines and battle supplies.",
                        "Scambia Bronzo pesato con medicine e rifornimenti da battaglia.")
                });
        }

        private static void SetStringTableEntries(
            string collectionName,
            IReadOnlyDictionary<string, LocalizedPair> entries)
        {
            var collection =
                LocalizationEditorSettings.GetStringTableCollection(
                    collectionName);
            if (collection == null)
            {
                string directory =
                    "Assets/Localization/Tables/" + collectionName;
                EnsureFolder(
                    "Assets/Localization/Tables",
                    collectionName);
                collection =
                    LocalizationEditorSettings.CreateStringTableCollection(
                        collectionName,
                        directory);
            }

            SetTableEntries(
                collection.GetTable("en") as StringTable,
                entries,
                false);
            SetTableEntries(
                collection.GetTable("it") as StringTable,
                entries,
                true);
        }

        private static void SetTableEntries(
            StringTable table,
            IReadOnlyDictionary<string, LocalizedPair> entries,
            bool italian)
        {
            if (table == null)
            {
                throw new MissingReferenceException(
                    "Localization table is missing.");
            }

            foreach (KeyValuePair<string, LocalizedPair> pair in entries)
            {
                StringTableEntry entry = table.GetEntry(pair.Key);
                string value =
                    italian ? pair.Value.Italian : pair.Value.English;
                if (entry == null)
                {
                    table.AddEntry(pair.Key, value);
                }
                else
                {
                    entry.Value = value;
                }
            }
            EditorUtility.SetDirty(table);
            EditorUtility.SetDirty(table.SharedData);
        }

        private static LocalizedPair Pair(
            string english,
            string italian)
        {
            return new LocalizedPair(english, italian);
        }

        private static void EnsureFolder(
            string parent,
            string folderName)
        {
            string path = parent + "/" + folderName;
            if (!AssetDatabase.IsValidFolder(path))
            {
                AssetDatabase.CreateFolder(parent, folderName);
            }
        }

        private static void SetLayerRecursively(
            GameObject root,
            int layer)
        {
            root.layer = layer;
            for (int i = 0; i < root.transform.childCount; i++)
            {
                SetLayerRecursively(
                    root.transform.GetChild(i).gameObject,
                    layer);
            }
        }

        private readonly struct LocalizedPair
        {
            public LocalizedPair(string english, string italian)
            {
                English = english;
                Italian = italian;
            }

            public string English { get; }
            public string Italian { get; }
        }
    }
}
