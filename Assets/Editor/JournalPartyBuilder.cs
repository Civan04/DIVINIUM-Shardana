using System;
using DiviniumShardana.UI;
using UnityEditor;
using UnityEditor.Localization;
using UnityEngine;
using UnityEngine.Localization.Tables;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    public static class JournalPartyBuilder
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

        [MenuItem("DIVINIUM/Game Menu/Build Eight-Slot Party Overview")]
        public static void Apply()
        {
            var root = PrefabUtility.LoadPrefabContents(GameMenuHeaderBuilder.PrefabPath);
            try
            {
                var view = root.GetComponent<GameMenuView>();
                var page = (RectTransform)view.partyPanel.transform;
                foreach (var shadow in page.GetComponentsInChildren<Shadow>(true)) Object.DestroyImmediate(shadow);
                var layout = page.GetComponent<VerticalLayoutGroup>();
                layout.padding = new RectOffset(28, 28, 24, 20); layout.spacing = 16;
                layout.childControlWidth = layout.childControlHeight = layout.childForceExpandWidth = true; layout.childForceExpandHeight = false;
                if (!view.HasPartyOverview) CreatePages(view, page);
                StyleOverview(view);
                StyleCard(view);
                StyleDetails(view);
                PanelTransitionCoordinator.SetVisibleImmediate(view.partyOverviewPanel, true);
                PanelTransitionCoordinator.SetVisibleImmediate(view.partyCharacterPanel, false);
                PrefabUtility.SaveAsPrefabAsset(root, GameMenuHeaderBuilder.PrefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            AddTranslations(); AssetDatabase.SaveAssets();
            Debug.Log("PARTY OVERVIEW UPDATED: four active/four reserve tiles and separate character page; existing stats, techniques, Talismans and roster service reused.");
        }

        private static void CreatePages(GameMenuView view, RectTransform page)
        {
            var activeColumn = (RectTransform)view.partySlotsContent.parent;
            var oldBody = (RectTransform)view.partyRosterScrollRect.transform.parent.parent;
            var details = (RectTransform)view.partyDetailsRoot.transform.parent;
            view.partyOverviewPanel = Group("Party Overview", page);
            view.partyCharacterPanel = Group("Party Character Page", page);
            var columns = Node("Party Columns", view.partyOverviewPanel.transform, typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            StretchLayout(columns); columns.GetComponent<HorizontalLayoutGroup>().spacing = 28;
            Configure(columns.GetComponent<HorizontalLayoutGroup>(), false);
            activeColumn.SetParent(columns, false);
            var reserve = Node("Reserve Party Band", columns, typeof(VerticalLayoutGroup), typeof(LayoutElement));
            var header = Object.Instantiate(view.partyActiveTitleText.transform.parent.gameObject, reserve, false);
            view.partyReserveTitleText = header.transform.Find("Title").GetComponent<Text>();
            view.partyReserveCountText = header.transform.Find("Count").GetComponent<Text>();
            view.partyReserveSlotsContent = Node("Reserve Slots", reserve, typeof(VerticalLayoutGroup), typeof(LayoutElement));
            details.SetParent(view.partyCharacterPanel.transform, false);
            oldBody.gameObject.SetActive(false);
            var footer = Node("Party Overview Footer", view.partyOverviewPanel.transform, typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            Height(footer.gameObject, 52); Configure(footer.GetComponent<HorizontalLayoutGroup>(), false);
            footer.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = false;
            view.partyOverviewBackButton = Object.Instantiate(view.inventoryBackButton, footer, false);
            view.partyOverviewBackButton.name = "Back To Game";
            view.partyOverviewStatusText = Object.Instantiate(view.partyFeedbackText, footer, false);
            view.partyOverviewStatusText.name = "Formation Selection"; view.partyOverviewStatusText.text = string.Empty;
        }

        private static void StyleOverview(GameMenuView view)
        {
            foreach (var content in new[] { view.partySlotsContent, view.partyReserveSlotsContent })
            {
                var column = (RectTransform)content.parent;
                var image = column.GetComponent<Image>(); if (image != null) image.color = Color.clear;
                StretchLayout(column); var columnLayout = column.GetComponent<LayoutElement>();
                columnLayout.minWidth = columnLayout.preferredWidth = 0; columnLayout.flexibleWidth = 1;
                var vertical = column.GetComponent<VerticalLayoutGroup>(); Configure(vertical, true);
                vertical.padding = new RectOffset(); vertical.spacing = 12;
                var old = content.GetComponent<HorizontalLayoutGroup>(); if (old != null) Object.DestroyImmediate(old);
                var slots = content.GetComponent<VerticalLayoutGroup>() ?? content.gameObject.AddComponent<VerticalLayoutGroup>();
                Configure(slots, true); slots.spacing = 12; StretchLayout(content);
                var header = column.GetChild(0); Height(header.gameObject, 44);
                foreach (var text in header.GetComponentsInChildren<Text>(true)) Style(text, 28, DiviniumUiPalette.MutedGold(view));
            }
            Style(view.partyOverviewStatusText, 26, DiviniumUiPalette.Parchment(view));
            var statusLayout = view.partyOverviewStatusText.GetComponent<LayoutElement>();
            statusLayout.minWidth = 0; statusLayout.preferredWidth = -1; statusLayout.flexibleWidth = 1;
            statusLayout.minHeight = statusLayout.preferredHeight = 52; statusLayout.flexibleHeight = 0;
            StyleCommand(view.partyOverviewBackButton, "UI/Cancel", 220);
        }

        private static void StyleCard(GameMenuView view)
        {
            var card = view.partySlotTemplate;
            var fields = new SerializedObject(card);
            var member = (GameObject)fields.FindProperty("memberContentRoot").objectReferenceValue;
            var name = (Text)fields.FindProperty("nameText").objectReferenceValue;
            var role = (Text)fields.FindProperty("roleText").objectReferenceValue;
            var level = (Text)fields.FindProperty("levelText").objectReferenceValue;
            var health = (Text)fields.FindProperty("healthText").objectReferenceValue;
            var slider = (Slider)fields.FindProperty("healthSlider").objectReferenceValue;
            var portrait = (Image)fields.FindProperty("portraitImage").objectReferenceValue;
            ((Text)fields.FindProperty("slotText").objectReferenceValue).gameObject.SetActive(false);
            role.gameObject.SetActive(false);
            Height(card.gameObject, 152);
            card.GetComponent<LayoutElement>().minHeight = 116;
            card.GetComponent<LayoutElement>().flexibleHeight = 1;
            var horizontal = member.GetComponent<HorizontalLayoutGroup>(); Configure(horizontal, false);
            horizontal.childForceExpandWidth = false;
            horizontal.padding = new RectOffset(18, 18, 8, 8); horizontal.spacing = 20; horizontal.childAlignment = TextAnchor.MiddleLeft;
            var frame = portrait.transform.parent.GetComponent<LayoutElement>();
            frame.minWidth = frame.preferredWidth = 100;
            frame.minHeight = frame.preferredHeight = 84; frame.flexibleHeight = 0;
            portrait.transform.parent.GetComponent<Image>().color = Color.clear;
            var info = (RectTransform)role.transform.parent;
            var stack = info.GetComponent<VerticalLayoutGroup>(); Configure(stack, false); stack.spacing = 2;
            var identity = info.Find("Identity Row") as RectTransform;
            if (identity == null) identity = Node("Identity Row", info, typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            identity.SetAsFirstSibling(); Height(identity.gameObject, 44); Configure(identity.GetComponent<HorizontalLayoutGroup>(), false);
            identity.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = false;
            name.transform.SetParent(identity, false); level.transform.SetParent(identity, false);
            var nameLayout = name.GetComponent<LayoutElement>() ?? name.gameObject.AddComponent<LayoutElement>();
            nameLayout.minWidth = 0; nameLayout.preferredWidth = -1; nameLayout.flexibleWidth = 1;
            var levelLayout = level.GetComponent<LayoutElement>() ?? level.gameObject.AddComponent<LayoutElement>();
            levelLayout.minWidth = levelLayout.preferredWidth = 120; levelLayout.flexibleWidth = 0;
            Style(name, 32, DiviniumUiPalette.PrimaryText(view)); Style(level, 25, DiviniumUiPalette.InactiveText(view)); level.alignment = TextAnchor.MiddleRight;
            card.Button.targetGraphic = name;
            var colors = card.Button.colors; colors.normalColor = colors.selectedColor = colors.pressedColor = Color.white;
            colors.highlightedColor = DiviniumUiPalette.MutedGold(view); card.Button.colors = colors;
            var selection = card.GetComponent<MenuSelectionVisual>();
            selection.Configure(selection.Theme, card.Button, name, selection.Accent, null);
            Height(name.gameObject, 44); Height(level.gameObject, 44);
            Style(health, 26, DiviniumUiPalette.PrimaryText(view)); Height(health.gameObject, 38);
            Height(slider.gameObject, 8); slider.interactable = false;
            StyleBar(slider, view);
            var conditions = (Text)fields.FindProperty("conditionText").objectReferenceValue;
            if (conditions == null)
            {
                conditions = Object.Instantiate(role, info, false); conditions.name = "Conditions"; conditions.gameObject.SetActive(true);
                fields.FindProperty("conditionText").objectReferenceValue = conditions; fields.ApplyModifiedPropertiesWithoutUndo();
            }
            Style(conditions, 23, DiviniumUiPalette.Parchment(view)); Height(conditions.gameObject, 34);
            var vitals = info.Find("Vitals Row") as RectTransform;
            if (vitals == null) vitals = Node("Vitals Row", info, typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            Height(vitals.gameObject, 38); Configure(vitals.GetComponent<HorizontalLayoutGroup>(), false);
            vitals.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = false;
            vitals.GetComponent<HorizontalLayoutGroup>().spacing = 20;
            health.transform.SetParent(vitals, false); conditions.transform.SetParent(vitals, false);
            vitals.SetSiblingIndex(identity.GetSiblingIndex() + 1); slider.transform.SetAsLastSibling();
            var healthLayout = health.GetComponent<LayoutElement>();
            healthLayout.minWidth = healthLayout.preferredWidth = 180; healthLayout.flexibleWidth = 0;
            var conditionsLayout = conditions.GetComponent<LayoutElement>();
            conditionsLayout.minWidth = 0; conditionsLayout.preferredWidth = -1; conditionsLayout.flexibleWidth = 1;
            conditions.alignment = TextAnchor.MiddleRight;
            Style((Text)fields.FindProperty("emptyText").objectReferenceValue, 27, DiviniumUiPalette.InactiveText(view));
        }

        private static void StyleDetails(GameMenuView view)
        {
            var pane = (RectTransform)view.partyDetailsRoot.transform.parent;
            StretchLayout(pane); pane.GetComponent<Image>().color = DiviniumUiPalette.WithAlpha(DiviniumUiPalette.Abyss(view), .7f);
            var stack = view.partyDetailsRoot.GetComponent<VerticalLayoutGroup>();
            stack.padding = new RectOffset(28, 28, 16, 16); stack.spacing = 16;
            var identity = view.partyPortraitImage.transform.parent.parent;
            var identityLayout = identity.GetComponent<LayoutElement>();
            identityLayout.minHeight = 180; identityLayout.preferredHeight = -1; identityLayout.flexibleHeight = 0;
            identity.GetComponent<Image>().color = Color.clear;
            var portrait = view.partyPortraitImage.transform.parent.GetComponent<LayoutElement>();
            portrait.minWidth = portrait.preferredWidth = 112;
            view.partyPortraitImage.transform.parent.GetComponent<Image>().color = Color.clear;
            foreach (var text in identity.GetComponentsInChildren<Text>(true)) Style(text, 26, DiviniumUiPalette.PrimaryText(view));
            Style(view.partyNameText, 38, DiviniumUiPalette.PrimaryText(view)); NaturalHeight(view.partyNameText, 52);
            NaturalHeight(view.partyRoleText, 44);
            var state = view.partyLevelText.transform.parent;
            var stateRow = state.GetComponent<HorizontalLayoutGroup>(); if (stateRow != null) Object.DestroyImmediate(stateRow);
            var stateStack = state.GetComponent<VerticalLayoutGroup>() ?? state.gameObject.AddComponent<VerticalLayoutGroup>();
            Configure(stateStack, false); stateStack.spacing = 2;
            var stateLayout = state.GetComponent<LayoutElement>(); stateLayout.minHeight = 0; stateLayout.preferredHeight = -1; stateLayout.flexibleHeight = 0;
            Style(view.partyLevelText, 24, DiviniumUiPalette.InactiveText(view)); NaturalHeight(view.partyLevelText, 36);
            Style(view.partyActiveStateText, 24, DiviniumUiPalette.Parchment(view)); NaturalHeight(view.partyActiveStateText, 40);
            foreach (var text in new[] { view.partyLevelText, view.partyActiveStateText })
            {
                var element = text.GetComponent<LayoutElement>(); element.minWidth = 0; element.preferredWidth = -1; element.flexibleWidth = 1;
            }
            var scroll = view.partyDetailsScrollRect;
            scroll.GetComponent<LayoutElement>().minHeight = 0; scroll.scrollSensitivity = 40;
            var follow = scroll.GetComponent<SettingsScrollView>() ?? scroll.gameObject.AddComponent<SettingsScrollView>();
            follow.Configure(scroll, scroll.viewport, scroll.content);
            var content = scroll.content.GetComponent<VerticalLayoutGroup>(); content.spacing = 14;
            foreach (var text in scroll.content.GetComponentsInChildren<Text>(true)) Style(text, 26, DiviniumUiPalette.PrimaryText(view));
            var descriptionFitter = view.partyDescriptionText.GetComponent<ContentSizeFitter>();
            if (descriptionFitter != null) Object.DestroyImmediate(descriptionFitter);
            NaturalHeight(view.partyDescriptionText, 64); Style(view.partyDescriptionText, 28, DiviniumUiPalette.PrimaryText(view));
            foreach (var title in new[] { view.partyStatsTitleText, view.partyTechniquesTitleText })
            { Style(title, 27, DiviniumUiPalette.MutedGold(view)); Height(title.gameObject, 40); }
            foreach (var header in new[] { view.partyHealthLabelText.transform.parent, view.partyExperienceLabelText.transform.parent })
            {
                NaturalLayout(header.gameObject, 40);
                NaturalLayout(header.parent.gameObject, 0);
            }
            var healthValue = view.partyHealthValueText.GetComponent<LayoutElement>();
            healthValue.minWidth = healthValue.preferredWidth = 200;
            var experienceValue = view.partyExperienceValueText.GetComponent<LayoutElement>();
            experienceValue.minWidth = experienceValue.preferredWidth = 300;
            Height(view.partyHealthSlider.gameObject, 10); Height(view.partyExperienceSlider.gameObject, 10);
            StyleBar(view.partyHealthSlider, view); StyleBar(view.partyExperienceSlider, view);
            foreach (var axis in view.partyStatRadarAxisLabels) Style(axis, 23, DiviniumUiPalette.MutedGold(view));
            Height(view.partyTechniqueTemplate.gameObject, 72);
            // The parent content layout owns these sections; fixed legacy heights
            // or a second fitter can place the Talisman over the fourth technique.
            var techniquesFitter = view.partyTechniquesContent.GetComponent<ContentSizeFitter>();
            if (techniquesFitter != null) Object.DestroyImmediate(techniquesFitter);
            NaturalLayout(view.partyTechniquesContent.gameObject, 0);
            var actions = (RectTransform)view.partyCompositionButton.transform.parent.parent;
            var commands = (RectTransform)view.partyCompositionButton.transform.parent;
            view.partyTalismanLabelText.transform.parent.SetParent(scroll.content, false);
            view.partyTalismanEffectText.transform.SetParent(scroll.content, false);
            Height(view.partyTalismanLabelText.transform.parent.gameObject, 60);
            Style(view.partyTalismanLabelText, 25, DiviniumUiPalette.MutedGold(view));
            var talismanLabel = view.partyTalismanLabelText.GetComponent<LayoutElement>();
            talismanLabel.minWidth = 150; talismanLabel.preferredWidth = 180;
            foreach (var text in view.partyTalismanDropdown.GetComponentsInChildren<Text>(true)) Style(text, 26, DiviniumUiPalette.PrimaryText(view));
            Height(view.partyTalismanDropdown.itemText.GetComponentInParent<Toggle>(true).gameObject, 52);
            NaturalHeight(view.partyTalismanEffectText, 48); Style(view.partyTalismanEffectText, 25, DiviniumUiPalette.Parchment(view));
            var footer = actions.GetComponent<LayoutElement>(); footer.minHeight = 0; footer.preferredHeight = -1; footer.flexibleHeight = 0;
            actions.GetComponent<Image>().color = Color.clear;
            view.partyFeedbackText.transform.SetParent(actions, false); view.partyFeedbackText.transform.SetAsFirstSibling();
            NaturalHeight(view.partyFeedbackText, 0); Style(view.partyFeedbackText, 25, DiviniumUiPalette.InactiveText(view));
            commands.SetAsLastSibling(); Height(commands.gameObject, 52);
            commands.GetComponent<HorizontalLayoutGroup>().spacing = 24;
            if (view.partyDetailsBackButton == null)
            {
                view.partyDetailsBackButton = Object.Instantiate(view.inventoryBackButton, commands, false);
                view.partyDetailsBackButton.name = "Back To Party";
            }
            if (view.partyMoveButton == null)
            {
                view.partyMoveButton = Object.Instantiate(view.partyCompositionButton, commands, false);
                view.partyMoveButton.name = "Change Active Position";
            }
            view.partyDetailsBackButton.transform.SetAsFirstSibling();
            StyleCommand(view.partyDetailsBackButton, "UI/Cancel", 220);
            StyleCommand(view.partyCompositionButton, "UI/Submit", 380);
            StyleCommand(view.partyMoveButton, "UI/Submit", 360);
        }

        private static void AddTranslations()
        {
            var collection = LocalizationEditorSettings.GetStringTableCollection("UI_GameMenu");
            string[][] entries = {
                new[] { "party.reserves", "Reserves", "Riserve" },
                new[] { "party.send_to_reserve", "Move to reserves", "Metti in riserva" },
                new[] { "party.reserves_full", "Reserves full", "Riserve complete" },
                new[] { "party.swap_member", "Swap member", "Scambia membro" },
                new[] { "party.choose_replacement", "Choose an active slot", "Scegli uno slot attivo" },
                new[] { "party.reorder", "Change position", "Cambia posizione" } };
            for (int i = 1; i <= 2; i++)
            {
                var table = (StringTable)collection.GetTable(i == 1 ? "en" : "it");
                foreach (var entry in entries)
                    if (table.GetEntry(entry[0]) == null)
                    { table.AddEntry(entry[0], entry[i]); EditorUtility.SetDirty(table); EditorUtility.SetDirty(table.SharedData); }
            }
        }

        private static CanvasGroup Group(string name, RectTransform parent)
        {
            var rect = Node(name, parent, typeof(CanvasGroup), typeof(VerticalLayoutGroup), typeof(LayoutElement));
            StretchLayout(rect); Configure(rect.GetComponent<VerticalLayoutGroup>(), false); rect.GetComponent<VerticalLayoutGroup>().spacing = 16;
            return rect.GetComponent<CanvasGroup>();
        }
        private static RectTransform Node(string name, Transform parent, params Type[] components)
        {
            var node = new GameObject(name, typeof(RectTransform)); node.transform.SetParent(parent, false);
            foreach (var type in components) node.AddComponent(type);
            return (RectTransform)node.transform;
        }
        private static void Configure(HorizontalOrVerticalLayoutGroup group, bool expandHeight)
        {
            group.childControlWidth = group.childControlHeight = group.childForceExpandWidth = true;
            group.childForceExpandHeight = expandHeight;
        }
        private static void StretchLayout(RectTransform rect)
        {
            var layout = rect.GetComponent<LayoutElement>() ?? rect.gameObject.AddComponent<LayoutElement>();
            layout.minHeight = 0; layout.preferredHeight = -1; layout.flexibleHeight = 1;
        }
        private static void Height(GameObject node, float height)
        {
            var layout = node.GetComponent<LayoutElement>() ?? node.AddComponent<LayoutElement>();
            layout.minHeight = layout.preferredHeight = height; layout.flexibleHeight = 0;
        }
        private static void NaturalHeight(Text text, float min)
        {
            NaturalLayout(text.gameObject, min);
        }
        private static void NaturalLayout(GameObject node, float min)
        {
            var layout = node.GetComponent<LayoutElement>() ?? node.AddComponent<LayoutElement>();
            layout.minHeight = min; layout.preferredHeight = -1; layout.flexibleHeight = 0;
        }
        private static void Style(Text text, int size, Color color)
        { text.fontSize = text.resizeTextMaxSize = size; text.resizeTextMinSize = 22; text.resizeTextForBestFit = true; text.color = color; }
        private static void StyleCommand(Button button, string action, float width)
        {
            Height(button.gameObject, 52);
            var layout = button.GetComponent<LayoutElement>(); layout.minWidth = layout.preferredWidth = width; layout.flexibleWidth = 0;
            var label = button.GetComponentInChildren<Text>(true); Style(label, 26, DiviniumUiPalette.PrimaryText(button));
            label.rectTransform.anchorMin = Vector2.zero; label.rectTransform.anchorMax = Vector2.one;
            label.rectTransform.offsetMin = new Vector2(24, 6); label.rectTransform.offsetMax = new Vector2(-64, -6);
            var hint = button.GetComponent<UICommandGlyph>(); hint.Configure(button, hint.Glyph, label, action, true);
        }
        private static void StyleBar(Slider slider, GameMenuView view)
        {
            slider.navigation = new Navigation { mode = Navigation.Mode.None };
            foreach (var rect in new[] { slider.transform.Find("Background") as RectTransform, slider.fillRect.parent as RectTransform })
            { rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero; }
            slider.fillRect.anchorMin = new Vector2(slider.fillRect.anchorMin.x, 0); slider.fillRect.anchorMax = new Vector2(slider.fillRect.anchorMax.x, 1);
            slider.fillRect.offsetMin = slider.fillRect.offsetMax = Vector2.zero;
            slider.transform.Find("Background").GetComponent<Image>().color = DiviniumUiPalette.Slate(view);
        }
    }
}
