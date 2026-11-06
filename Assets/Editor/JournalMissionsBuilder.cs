using System;
using System.IO;
using System.Linq;
using DiviniumShardana.Combat;
using DiviniumShardana.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    public static class JournalMissionsBuilder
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

        [MenuItem("DIVINIUM/Game Menu/Refine Mission Presentation")]
        public static void Apply()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<GameIconCatalog>(GameIconsBuilder.CatalogPath);
            var experience = GameIconsBuilder.EnsureIcon("experience", 32);
            if (catalog.AddIfMissing("experience", experience)) EditorUtility.SetDirty(catalog);
            var root = PrefabUtility.LoadPrefabContents(GameMenuHeaderBuilder.PrefabPath);
            try
            {
                var view = root.GetComponent<GameMenuView>();
                var page = (RectTransform)view.missionsPanel.transform;
                foreach (var shadow in page.GetComponentsInChildren<Shadow>(true)) Object.DestroyImmediate(shadow);
                foreach (var text in page.GetComponentsInChildren<Text>(true))
                    StyleText(text, 26, DiviniumUiPalette.PrimaryText(text));
                var layout = page.GetComponent<HorizontalLayoutGroup>();
                layout.padding = new RectOffset(28, 28, 24, 20); layout.spacing = 28;
                var lists = (RectTransform)view.trackedQuestSection.root.parent;
                lists.GetComponent<Image>().color = Color.clear;
                var listLayout = lists.GetComponent<VerticalLayoutGroup>();
                listLayout.padding = new RectOffset(4, 4, 0, 0); listLayout.spacing = 12;
                listLayout.childForceExpandHeight = false;
                foreach (var section in new[] { view.trackedQuestSection, view.assignedQuestSection, view.completedQuestSection })
                    StyleSection(section, catalog);
                view.trackedQuestSection.expandedHeight = 176;
                view.assignedQuestSection.expandedHeight = 316;
                view.completedQuestSection.expandedHeight = 264;

                var pane = (RectTransform)view.questDetailsRoot.transform.parent;
                pane.GetComponent<Image>().color = DiviniumUiPalette.WithAlpha(DiviniumUiPalette.Abyss(view), .7f);
                var content = view.questDetailsScrollRect.content;
                var details = content.GetComponent<VerticalLayoutGroup>();
                details.padding = new RectOffset(28, 28, 12, 20); details.spacing = 16;
                StyleText(view.questNameText, 38, DiviniumUiPalette.PrimaryText(view));
                var nameLayout = view.questNameText.GetComponent<LayoutElement>();
                nameLayout.minHeight = nameLayout.preferredHeight = 64; nameLayout.flexibleHeight = 0;
                StyleText(view.questCategoryText, 23, DiviniumUiPalette.MutedGold(view));
                StyleText(view.questStateText, 22, DiviniumUiPalette.InactiveText(view));
                StyleText(view.questLocationText, 25, DiviniumUiPalette.InactiveText(view));
                StyleText(view.questLevelText, 23, DiviniumUiPalette.InactiveText(view));
                StyleText(view.questDescriptionText, 28, DiviniumUiPalette.PrimaryText(view));
                foreach (var title in new[] { view.questObjectivesTitleText, view.questRewardsTitleText })
                    StyleText(title, 26, DiviniumUiPalette.MutedGold(view));
                view.questProgressLabelText.transform.parent.gameObject.SetActive(false);
                view.questProgressSlider.gameObject.SetActive(false);
                foreach (var divider in content.GetComponentsInChildren<Image>(true).Where(image => image.name.EndsWith("Divider")))
                    divider.color = DiviniumUiPalette.WithAlpha(DiviniumUiPalette.Bronze(view), .55f);
                StyleObjective(view);
                StyleRewards(view);
                StyleFooter(view);
                PrefabUtility.SaveAsPrefabAsset(root, GameMenuHeaderBuilder.PrefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            AssetDatabase.SaveAssets();
            Debug.Log("MISSION PRESENTATION UPDATED: compact sections, crisp typography, selected/tracked distinction, checklist, reward icons and fixed binding-aware footer. Quest definitions and progression unchanged.");
        }

        private static void StyleSection(GameMenuQuestSectionView section, GameIconCatalog icons)
        {
            section.root.GetComponent<Image>().color = Color.clear;
            section.layoutElement.minHeight = 56;
            section.layoutElement.flexibleHeight = 0;
            var group = section.root.GetComponent<VerticalLayoutGroup>(); group.spacing = 8;
            section.headerButton.GetComponent<Image>().color = Color.clear;
            StyleText(section.titleText, 27, DiviniumUiPalette.Parchment(section.titleText));
            StyleText(section.countText, 23, DiviniumUiPalette.InactiveText(section.countText));
            StyleText(section.chevronText, 23, DiviniumUiPalette.MutedGold(section.chevronText));
            section.scrollRect.scrollSensitivity = 40; section.scrollRect.movementType = ScrollRect.MovementType.Clamped;
            var autoScroll = section.scrollRect.GetComponent<SettingsScrollView>() ?? section.scrollRect.gameObject.AddComponent<SettingsScrollView>();
            autoScroll.Configure(section.scrollRect, section.scrollRect.viewport, section.listContent);
            section.scrollRect.verticalScrollbar.gameObject.SetActive(true);
            section.scrollRect.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
            var rows = section.listContent.GetComponent<VerticalLayoutGroup>(); rows.spacing = 6;
            var row = section.itemTemplate;
            var rowLayout = row.GetComponent<LayoutElement>(); rowLayout.minHeight = rowLayout.preferredHeight = 104;
            rowLayout.flexibleHeight = 0;
            var fields = new SerializedObject(row);
            var title = (Text)fields.FindProperty("titleText").objectReferenceValue;
            var metadata = (Text)fields.FindProperty("metadataText").objectReferenceValue;
            var tracked = (GameObject)fields.FindProperty("trackedIndicator").objectReferenceValue;
            var trackedLabel = (Text)fields.FindProperty("trackedIndicatorText").objectReferenceValue;
            title.transform.SetParent(row.transform, false); metadata.transform.SetParent(row.transform, false);
            tracked.transform.SetParent(row.transform, false);
            trackedLabel.gameObject.SetActive(false);
            var icon = tracked.GetComponent<Image>(); icon.sprite = icons.Find("map_quest");
            icon.color = Color.white; icon.preserveAspect = true; icon.raycastTarget = false;
            Pin((RectTransform)tracked.transform, new Vector2(1, .5f), new Vector2(-16, 0), new Vector2(30, 30));
            Stretch(title.rectTransform, new Vector2(0, .4f), Vector2.one, new Vector2(20, 0), new Vector2(-60, -4));
            Stretch(metadata.rectTransform, Vector2.zero, new Vector2(1, .4f), new Vector2(20, 4), new Vector2(-20, 0));
            StyleText(title, 27, DiviniumUiPalette.PrimaryText(row)); title.alignment = TextAnchor.MiddleLeft;
            StyleText(metadata, 22, DiviniumUiPalette.InactiveText(row)); metadata.alignment = TextAnchor.MiddleLeft;
            row.Button.targetGraphic = title;
            var colors = row.Button.colors;
            colors.normalColor = colors.selectedColor = Color.white;
            colors.highlightedColor = DiviniumUiPalette.MutedGold(row); colors.pressedColor = Color.white;
            row.Button.colors = colors;
            var background = (Image)fields.FindProperty("background").objectReferenceValue;
            background.color = Color.clear; background.raycastTarget = true;
            var state = (Image)fields.FindProperty("stateAccent").objectReferenceValue;
            state.rectTransform.anchorMin = new Vector2(0, .15f); state.rectTransform.anchorMax = new Vector2(0, .85f);
            state.rectTransform.offsetMin = Vector2.zero; state.rectTransform.offsetMax = new Vector2(3, 0);
        }

        private static void StyleObjective(GameMenuView view)
        {
            var row = view.questObjectiveTemplate;
            var fields = new SerializedObject(row);
            var indicator = (Image)fields.FindProperty("stateIndicator").objectReferenceValue;
            var description = (Text)fields.FindProperty("descriptionText").objectReferenceValue;
            var progress = (Text)fields.FindProperty("progressText").objectReferenceValue;
            var layout = row.GetComponent<LayoutElement>(); layout.minHeight = layout.preferredHeight = 80; layout.flexibleHeight = 0;
            var horizontal = row.GetComponent<HorizontalLayoutGroup>();
            if (horizontal != null)
            {
                horizontal.spacing = 16; horizontal.padding = new RectOffset(8, 8, 8, 8);
                horizontal.childAlignment = TextAnchor.MiddleLeft;
                horizontal.childForceExpandHeight = false;
                var boxLayout = indicator.GetComponent<LayoutElement>() ?? indicator.gameObject.AddComponent<LayoutElement>();
                boxLayout.minWidth = boxLayout.preferredWidth = boxLayout.minHeight = boxLayout.preferredHeight = 28;
                var textLayout = description.GetComponent<LayoutElement>() ?? description.gameObject.AddComponent<LayoutElement>();
                textLayout.minWidth = 0; textLayout.flexibleWidth = 1;
                var progressLayout = progress.GetComponent<LayoutElement>() ?? progress.gameObject.AddComponent<LayoutElement>();
                progressLayout.minWidth = progressLayout.preferredWidth = 90;
            }
            Pin(indicator.rectTransform, new Vector2(0, .5f), new Vector2(8, 0), new Vector2(28, 28));
            indicator.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd"); indicator.type = Image.Type.Sliced;
            var mark = indicator.transform.Find("Completed Mark")?.GetComponent<Image>();
            if (mark == null)
            {
                var node = new GameObject("Completed Mark", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                node.transform.SetParent(indicator.transform, false); mark = node.GetComponent<Image>();
            }
            mark.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Checkmark.psd");
            if (mark.sprite == null) throw new InvalidOperationException("Built-in objective checkmark is missing.");
            mark.color = DiviniumUiPalette.Abyss(view); mark.raycastTarget = false;
            Stretch(mark.rectTransform, Vector2.zero, Vector2.one, new Vector2(4, 4), new Vector2(-4, -4));
            fields.FindProperty("completedMark").objectReferenceValue = mark; fields.ApplyModifiedPropertiesWithoutUndo();
            Stretch(description.rectTransform, Vector2.zero, Vector2.one, new Vector2(52, 6), new Vector2(-110, -6));
            StyleText(description, 27, DiviniumUiPalette.PrimaryText(view));
            Pin(progress.rectTransform, new Vector2(1, .5f), new Vector2(-8, 0), new Vector2(90, 60));
            StyleText(progress, 24, DiviniumUiPalette.InactiveText(view));
        }

        private static void StyleRewards(GameMenuView view)
        {
            if (view.questRewardsContent == null)
            {
                var node = new GameObject("Reward Rows", typeof(RectTransform), typeof(VerticalLayoutGroup));
                node.transform.SetParent(view.questRewardsText.transform.parent, false);
                view.questRewardsContent = (RectTransform)node.transform;
                view.questRewardsContent.SetSiblingIndex(view.questRewardsText.transform.GetSiblingIndex());
                var group = node.GetComponent<VerticalLayoutGroup>();
                group.childControlWidth = group.childControlHeight = true; group.childForceExpandWidth = true;
                group.childForceExpandHeight = false; group.spacing = 6;
                var combat = AssetDatabase.LoadAssetAtPath<GameObject>(CombatCommandHubBuilder.PrefabPath).GetComponent<CombatView>();
                view.questRewardTemplate = Object.Instantiate(combat.rewardsView.rowTemplate, node.transform, false);
                view.questRewardTemplate.name = "Mission Reward Template";
                view.questRewardTemplate.gameObject.SetActive(false);
            }
            var row = view.questRewardTemplate;
            foreach (var shadow in row.GetComponentsInChildren<Shadow>(true)) Object.DestroyImmediate(shadow);
            var layout = row.GetComponent<LayoutElement>(); layout.minHeight = layout.preferredHeight = 64; layout.flexibleHeight = 0;
            var horizontal = row.GetComponent<HorizontalLayoutGroup>();
            horizontal.padding = new RectOffset(4, 8, 6, 6); horizontal.spacing = 12;
            var iconLayout = row.icon.GetComponent<LayoutElement>();
            iconLayout.minWidth = iconLayout.preferredWidth = iconLayout.minHeight = iconLayout.preferredHeight = 36;
            var amountLayout = row.amountText.GetComponent<LayoutElement>();
            amountLayout.minWidth = amountLayout.preferredWidth = 108;
            var nameLayout = row.nameText.transform.parent.GetComponent<LayoutElement>(); nameLayout.minWidth = 0;
            StyleText(row.nameText, 27, DiviniumUiPalette.PrimaryText(view));
            StyleText(row.amountText, 26, DiviniumUiPalette.MutedGold(view));
            row.detailText.gameObject.SetActive(false);
        }

        private static void StyleFooter(GameMenuView view)
        {
            var actions = view.questTrackButton.transform.parent;
            var layout = view.questTrackButton.GetComponent<LayoutElement>();
            layout.minWidth = layout.preferredWidth = 320; layout.minHeight = layout.preferredHeight = 52; layout.flexibleHeight = 0;
            StyleText(view.questTrackButtonLabel, 26, DiviniumUiPalette.PrimaryText(view));
            var hint = view.questTrackButton.GetComponent<UICommandGlyph>();
            hint.Configure(view.questTrackButton, hint.Glyph, view.questTrackButtonLabel, "UI/Submit", true);
            if (view.questBackButton == null)
            {
                view.questBackButton = Object.Instantiate(view.questTrackButton, actions, false);
                view.questBackButton.name = "Back To Game"; view.questBackButton.transform.SetSiblingIndex(0);
                var label = view.questBackButton.GetComponentInChildren<Text>(true);
                var localized = label.GetComponent<MainMenuLocalizedText>() ?? label.gameObject.AddComponent<MainMenuLocalizedText>();
                localized.Configure(label, "Back", "Indietro", "UI_Common", "common.back"); label.text = "Indietro";
                var backHint = view.questBackButton.GetComponent<UICommandGlyph>();
                backHint.Configure(view.questBackButton, backHint.Glyph, label, "UI/Cancel", true);
            }
            var backLayout = view.questBackButton.GetComponent<LayoutElement>();
            backLayout.minWidth = backLayout.preferredWidth = 220;
        }

        private static void StyleText(Text text, int size, Color color)
        {
            text.fontSize = size; text.resizeTextForBestFit = true; text.resizeTextMaxSize = size;
            text.resizeTextMinSize = Mathf.Min(size, 22); text.color = color;
        }

        private static void Stretch(RectTransform rect, Vector2 min, Vector2 max, Vector2 insetMin, Vector2 insetMax)
        { rect.anchorMin = min; rect.anchorMax = max; rect.offsetMin = insetMin; rect.offsetMax = insetMax; }

        private static void Pin(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
        { rect.anchorMin = rect.anchorMax = rect.pivot = anchor; rect.anchoredPosition = position; rect.sizeDelta = size; }
    }
}
