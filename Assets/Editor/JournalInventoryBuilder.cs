using System;
using System.Linq;
using DiviniumShardana.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    public static class JournalInventoryBuilder
    {
        public static void ApplyFromCommandLine()
        {
            try
            {
                if (!Application.isBatchMode || Application.companyName != "Divinium Save Verification" ||
                    Application.productName != "Isolated C1 Save Tests") throw new InvalidOperationException("Use the isolated verification project.");
                Apply(); EditorApplication.Exit(0);
            }
            catch (Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
        }

        [MenuItem("DIVINIUM/Game Menu/Refine Inventory Presentation")]
        public static void Apply()
        {
            var root = PrefabUtility.LoadPrefabContents(GameMenuHeaderBuilder.PrefabPath);
            try
            {
                var view = root.GetComponent<GameMenuView>();
                var page = (RectTransform)view.inventoryPanel.transform;
                foreach (var shadow in page.GetComponentsInChildren<Shadow>(true)) Object.DestroyImmediate(shadow);
                foreach (var text in page.GetComponentsInChildren<Text>(true)) StyleText(text, 26, DiviniumUiPalette.PrimaryText(view));
                var old = page.GetComponent<HorizontalLayoutGroup>();
                if (old != null) Object.DestroyImmediate(old);
                var vertical = page.GetComponent<VerticalLayoutGroup>() ?? page.gameObject.AddComponent<VerticalLayoutGroup>();
                vertical.padding = new RectOffset(28, 28, 24, 20); vertical.spacing = 20;
                vertical.childControlWidth = vertical.childControlHeight = vertical.childForceExpandWidth = true;
                vertical.childForceExpandHeight = false;
                var list = (RectTransform)view.inventoryListScrollRect.transform.parent;
                var details = (RectTransform)view.inventoryDetailsRoot.transform.parent;
                var toolbar = Band(page, "Inventory Toolbar", 60);
                toolbar.transform.SetAsFirstSibling();
                toolbar.GetComponent<HorizontalLayoutGroup>().spacing = 16;
                foreach (var dropdown in new[] { view.inventoryCategoryDropdown, view.inventoryUsageDropdown, view.inventorySortDropdown })
                {
                    dropdown.transform.SetParent(toolbar, false); StyleDropdown(dropdown);
                    var layout = dropdown.GetComponent<LayoutElement>();
                    layout.minWidth = layout.preferredWidth = 0; layout.flexibleWidth = 1;
                }
                StyleWallet(view, toolbar);
                var body = Band(page, "Inventory Body", -1);
                var bodyLayout = body.GetComponent<LayoutElement>(); bodyLayout.minHeight = 0; bodyLayout.flexibleHeight = 1;
                body.GetComponent<HorizontalLayoutGroup>().spacing = 28;
                list.SetParent(body, false); details.SetParent(body, false);
                var listLayout = list.GetComponent<LayoutElement>();
                listLayout.minWidth = listLayout.preferredWidth = 480; listLayout.flexibleWidth = 0;
                list.GetComponent<Image>().color = Color.clear;
                list.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(4, 4, 0, 0);
                StyleText(view.inventoryCountText, 24, DiviniumUiPalette.InactiveText(view));
                Height(view.inventoryCountText.gameObject, 40);
                StyleList(view);
                details.GetComponent<Image>().color = DiviniumUiPalette.WithAlpha(DiviniumUiPalette.Abyss(view), .7f);
                var detailLayout = details.GetComponent<LayoutElement>(); detailLayout.minWidth = detailLayout.preferredWidth = 0; detailLayout.flexibleWidth = 1;
                var detailGroup = details.GetComponent<VerticalLayoutGroup>();
                detailGroup.padding = new RectOffset(28, 28, 12, 12); detailGroup.spacing = 12;
                StyleDetails(view);
                StyleFooter(view, details);
                PrefabUtility.SaveAsPrefabAsset(root, GameMenuHeaderBuilder.PrefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            AssetDatabase.SaveAssets();
            Debug.Log("INVENTORY PRESENTATION UPDATED: toolbar, uniform scrollable rows, readable item details, target HP/status and fixed glyph commands. No item definitions or save rules changed.");
        }

        private static void StyleWallet(GameMenuView view, RectTransform toolbar)
        {
            var wallet = (RectTransform)view.inventoryBronzeLabelText.transform.parent;
            wallet.SetParent(toolbar, false); wallet.GetComponent<Image>().color = Color.clear;
            var layout = wallet.GetComponent<LayoutElement>(); layout.minWidth = layout.preferredWidth = 320; layout.flexibleWidth = 0;
            var group = wallet.GetComponent<HorizontalLayoutGroup>(); group.padding = new RectOffset(4, 4, 4, 4);
            var icon = wallet.Find("Bronze Icon")?.GetComponent<Image>();
            if (icon == null)
            {
                icon = new GameObject("Bronze Icon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(LayoutElement)).GetComponent<Image>();
                icon.transform.SetParent(wallet, false); icon.transform.SetAsFirstSibling();
            }
            icon.sprite = AssetDatabase.LoadAssetAtPath<GameIconCatalog>(GameIconsBuilder.CatalogPath).Find("bronze");
            icon.preserveAspect = true; icon.raycastTarget = false;
            var iconLayout = icon.GetComponent<LayoutElement>();
            iconLayout.minWidth = iconLayout.preferredWidth = iconLayout.minHeight = iconLayout.preferredHeight = 32;
            StyleText(view.inventoryBronzeLabelText, 25, DiviniumUiPalette.MutedGold(view));
            StyleText(view.inventoryBronzeValueText, 28, DiviniumUiPalette.PrimaryText(view));
            var value = view.inventoryBronzeValueText.GetComponent<LayoutElement>(); value.minWidth = value.preferredWidth = 170;
        }

        private static void StyleList(GameMenuView view)
        {
            var scroll = view.inventoryListScrollRect;
            scroll.scrollSensitivity = 40; scroll.movementType = ScrollRect.MovementType.Clamped;
            AddScrollbar(scroll, view);
            var follow = scroll.GetComponent<SettingsScrollView>() ?? scroll.gameObject.AddComponent<SettingsScrollView>();
            follow.Configure(scroll, scroll.viewport, scroll.content);
            var row = view.inventoryItemTemplate; Height(row.gameObject, 136);
            var group = row.GetComponent<HorizontalLayoutGroup>();
            group.padding = new RectOffset(8, 8, 6, 6); group.spacing = 12; group.childAlignment = TextAnchor.MiddleLeft;
            group.childForceExpandHeight = false;
            var fields = new SerializedObject(row);
            var title = (Text)fields.FindProperty("titleText").objectReferenceValue;
            var metadata = (Text)fields.FindProperty("metadataText").objectReferenceValue;
            var equipped = (Text)fields.FindProperty("equippedText").objectReferenceValue;
            var quantity = (Text)fields.FindProperty("quantityText").objectReferenceValue;
            var icon = (Image)fields.FindProperty("iconImage").objectReferenceValue;
            var frame = icon.transform.parent.GetComponent<LayoutElement>();
            frame.minWidth = frame.preferredWidth = frame.minHeight = frame.preferredHeight = 56;
            icon.transform.parent.GetComponent<Image>().color = Color.clear;
            StyleText(title, 27, DiviniumUiPalette.PrimaryText(view)); Height(title.gameObject, 56);
            StyleText(metadata, 22, DiviniumUiPalette.InactiveText(view)); Height(metadata.gameObject, 32);
            StyleText(equipped, 22, DiviniumUiPalette.MutedGold(view)); Height(equipped.gameObject, 30);
            StyleText(quantity, 26, DiviniumUiPalette.PrimaryText(view));
            var count = quantity.GetComponent<LayoutElement>(); count.minWidth = count.preferredWidth = 58;
            row.Button.targetGraphic = title;
            var colors = row.Button.colors; colors.normalColor = colors.selectedColor = colors.pressedColor = Color.white;
            colors.highlightedColor = DiviniumUiPalette.MutedGold(view); row.Button.colors = colors;
        }

        private static void StyleDetails(GameMenuView view)
        {
            AddScrollbar(view.inventoryDetailsScrollRect, view);
            StyleText(view.inventoryEmptyStateText, 28, DiviniumUiPalette.InactiveText(view));
            var content = view.inventoryDetailsScrollRect.content.GetComponent<VerticalLayoutGroup>();
            content.padding = new RectOffset(0, 0, 4, 12); content.spacing = 12;
            var header = view.inventoryNameText.transform.parent.parent;
            Height(header.gameObject, 120);
            var frame = view.inventoryIconImage.transform.parent.GetComponent<LayoutElement>();
            frame.minWidth = frame.preferredWidth = frame.minHeight = frame.preferredHeight = 112;
            view.inventoryIconImage.transform.parent.GetComponent<Image>().color = Color.clear;
            StyleText(view.inventoryNameText, 36, DiviniumUiPalette.PrimaryText(view)); Height(view.inventoryNameText.gameObject, 76);
            StyleText(view.inventoryCategoryText, 23, DiviniumUiPalette.MutedGold(view)); Height(view.inventoryCategoryText.gameObject, 36);
            StyleText(view.inventoryRarityText, 22, DiviniumUiPalette.InactiveText(view));
            var rarity = view.inventoryRarityText.GetComponent<LayoutElement>(); rarity.minWidth = rarity.preferredWidth = 120;
            StyleText(view.inventoryDescriptionText, 28, DiviniumUiPalette.PrimaryText(view)); NaturalHeight(view.inventoryDescriptionText, 80);
            var labels = new[] { view.inventoryQuantityLabelText, view.inventoryUsageLabelText, view.inventoryEffectLabelText, view.inventoryPriceLabelText };
            var values = new[] { view.inventoryQuantityValueText, view.inventoryUsageValueText, view.inventoryEffectValueText, view.inventoryPriceValueText };
            for (int i = 0; i < labels.Length; i++)
            {
                StyleText(labels[i], 23, DiviniumUiPalette.MutedGold(view)); Height(labels[i].gameObject, 36);
                StyleText(values[i], 27, DiviniumUiPalette.PrimaryText(view)); NaturalHeight(values[i], 40);
                var parent = labels[i].transform.parent;
                var old = parent.GetComponent<VerticalLayoutGroup>(); if (old != null) Object.DestroyImmediate(old);
                var row = parent.GetComponent<HorizontalLayoutGroup>() ?? parent.gameObject.AddComponent<HorizontalLayoutGroup>();
                row.spacing = 16; row.childAlignment = TextAnchor.MiddleLeft;
                row.childControlWidth = row.childControlHeight = true; row.childForceExpandWidth = row.childForceExpandHeight = false;
                var labelLayout = labels[i].GetComponent<LayoutElement>(); labelLayout.minWidth = labelLayout.preferredWidth = 220; labelLayout.flexibleWidth = 0;
                var valueLayout = values[i].GetComponent<LayoutElement>(); valueLayout.minWidth = 0; valueLayout.flexibleWidth = 1;
                var block = parent.GetComponent<LayoutElement>(); block.minHeight = 56; block.preferredHeight = -1; block.flexibleHeight = 0;
            }
            StyleText(view.inventoryEquippedText, 25, DiviniumUiPalette.MutedGold(view)); NaturalHeight(view.inventoryEquippedText, 0);
            foreach (var divider in view.inventoryDetailsScrollRect.content.GetComponentsInChildren<Image>(true).Where(image => image.name.EndsWith("Divider")))
                divider.color = DiviniumUiPalette.WithAlpha(DiviniumUiPalette.Bronze(view), .55f);
        }

        private static void StyleFooter(GameMenuView view, RectTransform pane)
        {
            var commands = (RectTransform)view.inventoryUseButton.transform.parent;
            var footer = (RectTransform)commands.parent;
            footer.SetParent(pane, false); footer.SetAsLastSibling();
            footer.GetComponent<Image>().color = Color.clear;
            var footerLayout = footer.GetComponent<LayoutElement>(); footerLayout.minHeight = 0; footerLayout.preferredHeight = -1; footerLayout.flexibleHeight = 0;
            var vertical = footer.GetComponent<VerticalLayoutGroup>(); vertical.padding = new RectOffset(0, 0, 8, 0); vertical.spacing = 12;
            view.inventoryTargetRoot.transform.SetParent(footer, false); view.inventoryTargetRoot.transform.SetAsFirstSibling();
            var target = view.inventoryTargetRoot;
            var old = target.GetComponent<HorizontalLayoutGroup>(); if (old != null) Object.DestroyImmediate(old);
            var group = target.GetComponent<VerticalLayoutGroup>() ?? target.AddComponent<VerticalLayoutGroup>();
            group.spacing = 4; group.childControlWidth = group.childControlHeight = group.childForceExpandWidth = true; group.childForceExpandHeight = false;
            var targetLayout = target.GetComponent<LayoutElement>(); targetLayout.minHeight = 0; targetLayout.preferredHeight = -1; targetLayout.flexibleHeight = 0;
            var targetHeader = Band((RectTransform)target.transform, "Target Selector", 48); targetHeader.SetAsFirstSibling();
            view.inventoryTargetLabelText.transform.SetParent(targetHeader, false);
            view.inventoryTargetDropdown.transform.SetParent(targetHeader, false); StyleDropdown(view.inventoryTargetDropdown);
            Height(view.inventoryTargetDropdown.gameObject, 48);
            var labelLayout = view.inventoryTargetLabelText.GetComponent<LayoutElement>(); labelLayout.minWidth = labelLayout.preferredWidth = 140;
            StyleText(view.inventoryTargetLabelText, 23, DiviniumUiPalette.MutedGold(view));
            view.inventoryTargetHealthText.transform.SetParent(target.transform, false);
            StyleText(view.inventoryTargetHealthText, 25, DiviniumUiPalette.PrimaryText(view)); Height(view.inventoryTargetHealthText.gameObject, 40);
            view.inventoryTargetHealthText.alignment = TextAnchor.MiddleLeft;
            var health = view.inventoryTargetHealthText.GetComponent<LayoutElement>(); health.minWidth = health.preferredWidth = -1; health.flexibleWidth = 1;
            if (view.inventoryTargetHealthSlider == null)
            {
                view.inventoryTargetHealthSlider = Object.Instantiate(view.partyHealthSlider, target.transform, false);
                view.inventoryTargetHealthSlider.name = "Target HP Bar";
            }
            Height(view.inventoryTargetHealthSlider.gameObject, 10);
            view.inventoryTargetHealthSlider.interactable = false;
            view.inventoryTargetHealthSlider.navigation = new Navigation { mode = Navigation.Mode.None };
            var background = (RectTransform)view.inventoryTargetHealthSlider.transform.Find("Background");
            var fillArea = view.inventoryTargetHealthSlider.fillRect.parent as RectTransform;
            foreach (var rect in new[] { background, fillArea })
            {
                rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
                rect.offsetMin = rect.offsetMax = Vector2.zero;
            }
            background.GetComponent<Image>().color = DiviniumUiPalette.Slate(view);
            var fill = view.inventoryTargetHealthSlider.fillRect;
            fill.anchorMin = new Vector2(fill.anchorMin.x, 0); fill.anchorMax = new Vector2(fill.anchorMax.x, 1);
            fill.offsetMin = fill.offsetMax = Vector2.zero;
            fill.GetComponent<Image>().color = DiviniumUiPalette.NaturalAccent(view);
            if (view.inventoryTargetStatusText == null)
            {
                view.inventoryTargetStatusText = Object.Instantiate(view.inventoryTargetHealthText, target.transform, false);
                view.inventoryTargetStatusText.name = "Target Conditions"; view.inventoryTargetStatusText.text = string.Empty;
            }
            StyleText(view.inventoryTargetStatusText, 23, DiviniumUiPalette.Parchment(view)); NaturalHeight(view.inventoryTargetStatusText, 0);
            view.inventoryTargetStatusText.alignment = TextAnchor.MiddleLeft;
            view.inventoryFeedbackText.transform.SetSiblingIndex(1);
            StyleText(view.inventoryFeedbackText, 24, DiviniumUiPalette.InactiveText(view)); NaturalHeight(view.inventoryFeedbackText, 40);
            commands.SetAsLastSibling(); Height(commands.gameObject, 52);
            if (view.inventoryBackButton == null)
            {
                view.inventoryBackButton = Object.Instantiate(view.questBackButton, commands, false);
                view.inventoryBackButton.name = "Back To Game";
            }
            view.inventoryBackButton.transform.SetAsFirstSibling();
            var spacer = commands.Find("Command Spacer");
            if (spacer == null)
            {
                spacer = new GameObject("Command Spacer", typeof(RectTransform), typeof(LayoutElement)).transform;
                spacer.SetParent(commands, false);
                spacer.GetComponent<LayoutElement>().flexibleWidth = 1;
            }
            spacer.SetSiblingIndex(1);
            foreach (var button in new[] { view.inventoryBackButton, view.inventoryUseButton })
            {
                Height(button.gameObject, 52);
                var layout = button.GetComponent<LayoutElement>(); layout.minWidth = layout.preferredWidth = 220; layout.flexibleWidth = 0;
                var label = button.GetComponentInChildren<Text>(true);
                StyleText(label, 26, DiviniumUiPalette.PrimaryText(view));
                var hint = button.GetComponent<UICommandGlyph>();
                hint.Configure(button, hint.Glyph, label, button == view.inventoryBackButton ? "UI/Cancel" : "UI/Submit", true);
            }
        }

        private static void StyleDropdown(Dropdown dropdown)
        {
            Height(dropdown.gameObject, 60);
            foreach (var text in dropdown.GetComponentsInChildren<Text>(true)) StyleText(text, text == dropdown.captionText ? 26 : 24, DiviniumUiPalette.PrimaryText(dropdown));
            var row = dropdown.itemText.GetComponentInParent<Toggle>(true); Height(row.gameObject, 52);
            var template = dropdown.template; template.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 240);
        }

        private static void AddScrollbar(ScrollRect scroll, GameMenuView view)
        {
            if (scroll.verticalScrollbar == null)
            {
                scroll.verticalScrollbar = Object.Instantiate(view.assignedQuestSection.scrollRect.verticalScrollbar, scroll.transform, false);
                scroll.verticalScrollbar.name = "Inventory Scrollbar";
            }
            scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
            scroll.viewport.offsetMax = new Vector2(-16, scroll.viewport.offsetMax.y);
        }

        private static RectTransform Band(RectTransform parent, string name, float height)
        {
            var rect = parent.Find(name) as RectTransform;
            if (rect == null)
            {
                rect = new GameObject(name, typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement)).GetComponent<RectTransform>();
                rect.SetParent(parent, false);
            }
            var group = rect.GetComponent<HorizontalLayoutGroup>();
            group.childControlWidth = group.childControlHeight = group.childForceExpandHeight = true; group.childForceExpandWidth = false;
            Height(rect.gameObject, height);
            return rect;
        }

        private static void Height(GameObject node, float height)
        {
            var layout = node.GetComponent<LayoutElement>() ?? node.AddComponent<LayoutElement>();
            layout.minHeight = height < 0 ? 0 : height; layout.preferredHeight = height; layout.flexibleHeight = 0;
        }

        private static void NaturalHeight(Text text, float minimum)
        {
            var layout = text.GetComponent<LayoutElement>() ?? text.gameObject.AddComponent<LayoutElement>();
            layout.minHeight = minimum; layout.preferredHeight = -1; layout.flexibleHeight = 0;
        }

        private static void StyleText(Text text, int size, Color color)
        {
            text.fontSize = text.resizeTextMaxSize = size; text.resizeTextForBestFit = true; text.resizeTextMinSize = 22;
            text.color = color;
        }
    }
}
