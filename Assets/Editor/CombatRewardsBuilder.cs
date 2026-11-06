using System;
using DiviniumShardana.Combat;
using DiviniumShardana.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    public static class CombatRewardsBuilder
    {
        public static void ApplyFromCommandLine()
        {
            try
            {
                if (!Application.isBatchMode || Application.companyName != "Divinium Save Verification" ||
                    Application.productName != "Isolated C1 Save Tests") throw new InvalidOperationException("Use the isolated verification project.");
                Build(); AssetDatabase.SaveAssets(); EditorApplication.Exit(0);
            }
            catch (Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
        }

        [MenuItem("DIVINIUM/Combat/Install Structured Rewards Panel")]
        public static void Build()
        {
            AddTexts();
            var root = PrefabUtility.LoadPrefabContents(CombatCommandHubBuilder.PrefabPath);
            try
            {
                var combat = root.GetComponent<CombatView>();
                if (combat.rewardsView != null && combat.rewardsView.HasCoreReferences)
                {
                    bool changed = false;
                    if (combat.resultContinueButton.transform.GetSiblingIndex() < combat.rewardsView.scroll.transform.parent.GetSiblingIndex())
                    {
                        combat.resultContinueButton.transform.SetAsLastSibling();
                        changed = true;
                    }
                    if (combat.resultContinueLabel.fontSize < 24) { combat.resultContinueLabel.fontSize = 28; changed = true; }
                    if (changed) PrefabUtility.SaveAsPrefabAsset(root, CombatCommandHubBuilder.PrefabPath);
                    return;
                }
                var panel = (RectTransform)combat.resultRoot.transform;
                foreach (Transform child in panel) child.gameObject.SetActive(false);
                var image = combat.resultRoot.GetComponent<Image>() ?? combat.resultRoot.AddComponent<Image>();
                image.color = DiviniumUiPalette.WithAlpha(DiviniumUiPalette.Abyss(combat), .97f);
                Place(panel, new Vector2(.13f, .08f), new Vector2(.87f, .92f));
                var layout = panel.GetComponent<VerticalLayoutGroup>() ?? panel.gameObject.AddComponent<VerticalLayoutGroup>();
                Setup(layout, 10); layout.padding = new RectOffset(24, 24, 20, 20);
                var view = panel.gameObject.AddComponent<CombatRewardsView>(); combat.rewardsView = view;
                Move(combat.resultTitleText.rectTransform, panel);
                combat.resultTitleText.fontSize = 42; combat.resultTitleText.alignment = TextAnchor.MiddleLeft;
                combat.resultTitleText.horizontalOverflow = HorizontalWrapMode.Wrap;
                combat.resultTitleText.verticalOverflow = VerticalWrapMode.Overflow;
                combat.resultTitleText.raycastTarget = false;
                Move(combat.resultBodyText.rectTransform, panel);
                combat.resultBodyText.fontSize = 26; combat.resultBodyText.alignment = TextAnchor.UpperLeft;
                combat.resultBodyText.horizontalOverflow = HorizontalWrapMode.Wrap;
                combat.resultBodyText.verticalOverflow = VerticalWrapMode.Overflow;
                combat.resultBodyText.raycastTarget = false;
                var bronze = Node("Bronze - encounter only", panel);
                var horizontal = bronze.gameObject.AddComponent<HorizontalLayoutGroup>();
                horizontal.childControlWidth = horizontal.childControlHeight = true;
                horizontal.childForceExpandWidth = true; horizontal.childForceExpandHeight = false; horizontal.spacing = 16;
                view.bronzeSection = bronze.gameObject;
                view.bronzeTitle = Label("Bronze heading", bronze, combat.resultContinueLabel, 28);
                view.bronzeTitle.color = DiviniumUiPalette.MutedGold(combat);
                view.bronzeValue = Label("Bronze value", bronze, combat.resultBodyText, 30);
                view.bronzeValue.alignment = TextAnchor.MiddleRight;
                var area = Node("Scrollable rewards area", panel);
                var flex = area.gameObject.AddComponent<LayoutElement>(); flex.minHeight = 80; flex.flexibleHeight = 1;
                var scrollRoot = Node("Reward ScrollRect", area); Place(scrollRoot, Vector2.zero, Vector2.one);
                view.scroll = scrollRoot.gameObject.AddComponent<ScrollRect>();
                view.scroll.horizontal = false; view.scroll.vertical = true; view.scroll.scrollSensitivity = 48;
                view.scroll.movementType = ScrollRect.MovementType.Clamped;
                var viewport = Node("Viewport - mouse wheel target", scrollRoot);
                Place(viewport, Vector2.zero, Vector2.one); viewport.offsetMax = new Vector2(-22, 0);
                var target = viewport.gameObject.AddComponent<Image>(); target.color = Color.clear; target.raycastTarget = true;
                viewport.gameObject.AddComponent<RectMask2D>();
                var content = Node("Content - uniform reward rows", viewport);
                content.anchorMin = new Vector2(0, 1); content.anchorMax = Vector2.one; content.pivot = new Vector2(.5f, 1);
                content.offsetMin = content.offsetMax = Vector2.zero;
                Setup(content.gameObject.AddComponent<VerticalLayoutGroup>(), 20);
                var fitter = content.gameObject.AddComponent<ContentSizeFitter>(); fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
                view.scroll.viewport = viewport; view.scroll.content = content;
                var barObject = Node("Rewards scrollbar - keyboard and controller", scrollRoot);
                var track = barObject.gameObject.AddComponent<Image>(); track.color = DiviniumUiPalette.Slate(combat);
                var scrollbar = barObject.gameObject.AddComponent<Scrollbar>();
                scrollbar.direction = Scrollbar.Direction.BottomToTop; scrollbar.transition = Selectable.Transition.None;
                var sliding = Node("Sliding area", barObject); Place(sliding, Vector2.zero, Vector2.one);
                sliding.offsetMin = Vector2.one * 2; sliding.offsetMax = -Vector2.one * 2;
                var handle = Node("Handle", sliding); Place(handle, Vector2.zero, Vector2.one);
                var handleImage = handle.gameObject.AddComponent<Image>(); handleImage.color = DiviniumUiPalette.Bronze(combat);
                scrollbar.handleRect = handle; scrollbar.targetGraphic = handleImage;
                var barRect = (RectTransform)scrollbar.transform;
                Place(barRect, new Vector2(1, 0), Vector2.one); barRect.offsetMin = new Vector2(-14, 0);
                view.scroll.verticalScrollbar = scrollbar;
                view.scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
                var experience = Node("Experience - party members", content); Setup(experience.gameObject.AddComponent<VerticalLayoutGroup>(), 6);
                view.experienceSection = experience.gameObject;
                view.experienceTitle = Heading("Experience heading", experience, combat);
                view.experienceContent = Node("Member rows", experience); Setup(view.experienceContent.gameObject.AddComponent<VerticalLayoutGroup>(), 8);
                var items = Node("Items - delivered and pending", content); Setup(items.gameObject.AddComponent<VerticalLayoutGroup>(), 6);
                view.itemsSection = items.gameObject;
                view.itemsTitle = Heading("Items heading", items, combat);
                view.itemsContent = Node("Item rows", items); Setup(view.itemsContent.gameObject.AddComponent<VerticalLayoutGroup>(), 8);
                view.emptyItemsText = Label("No items", items, combat.resultBodyText, 24);
                var quests = Node("Missions - separate grants", content); Setup(quests.gameObject.AddComponent<VerticalLayoutGroup>(), 6);
                view.questsSection = quests.gameObject;
                view.questsTitle = Heading("Missions heading", quests, combat);
                view.questsText = Label("Mission progress and rewards", quests, combat.resultBodyText, 24);
                view.rowTemplate = Row(panel, combat); view.rowTemplate.gameObject.SetActive(false);
                Move((RectTransform)combat.resultContinueButton.transform, panel);
                combat.resultContinueLabel.fontSize = 28;
                var buttonLayout = combat.resultContinueButton.GetComponent<LayoutElement>() ?? combat.resultContinueButton.gameObject.AddComponent<LayoutElement>();
                buttonLayout.ignoreLayout = false; buttonLayout.minHeight = buttonLayout.preferredHeight = 64; buttonLayout.flexibleHeight = 0;
                view.continueButton = combat.resultContinueButton;
                Border(panel, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 2), combat);
                Border(panel, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 2), combat);
                Border(panel, new Vector2(0, 0), new Vector2(0, 1), new Vector2(2, 0), combat);
                Border(panel, new Vector2(1, 0), new Vector2(1, 1), new Vector2(2, 0), combat);
                view.Clear(); combat.resultRoot.SetActive(false);
                PrefabUtility.SaveAsPrefabAsset(root, CombatCommandHubBuilder.PrefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        private static void AddTexts()
        {
            foreach (var entry in new[] {
                ("experience", "Esperienza dello scontro"), ("items", "Oggetti dello scontro"), ("quests", "Missioni"),
                ("bronze", "Bronzo dello scontro"), ("bronze_lost", "Bronzo perso"), ("scripted_body", "Esito dell'incontro registrato."),
                ("level_change", "Livello {0} -> {1}"), ("level", "Livello {0}"), ("experience_amount", "+{0} ESP"),
                ("received", "Ricevuti: {0}"), ("pending", "In attesa di spazio: {0}"), ("no_items", "Nessun oggetto ricevuto.") })
                ChapterOneOpeningContentBuilder.AddText("UI_Combat", "result.rewards." + entry.Item1, entry.Item2, entry.Item2);
            ChapterOneOpeningContentBuilder.AddText("UI_Combat", "result.rewards.all_grants", "Livello dopo tutte le ricompense", "Livello dopo tutte le ricompense");
        }

        private static CombatRewardRowView Row(RectTransform parent, CombatView combat)
        {
            var root = Node("Reward row template - editable", parent);
            var ignored = root.gameObject.AddComponent<LayoutElement>(); ignored.ignoreLayout = true;
            var horizontal = root.gameObject.AddComponent<HorizontalLayoutGroup>();
            horizontal.spacing = 16; horizontal.padding = new RectOffset(0, 8, 8, 8);
            horizontal.childControlWidth = horizontal.childControlHeight = true;
            horizontal.childForceExpandWidth = false; horizontal.childForceExpandHeight = false;
            horizontal.childAlignment = TextAnchor.MiddleLeft;
            var row = root.gameObject.AddComponent<CombatRewardRowView>();
            var icon = Node("Sprite or existing item icon", root); row.icon = icon.gameObject.AddComponent<Image>();
            row.icon.preserveAspect = true; row.icon.raycastTarget = false;
            var size = icon.gameObject.AddComponent<LayoutElement>(); size.minWidth = size.preferredWidth = 64; size.minHeight = size.preferredHeight = 80;
            var description = Node("Name and detail", root);
            size = description.gameObject.AddComponent<LayoutElement>(); size.flexibleWidth = 1;
            Setup(description.gameObject.AddComponent<VerticalLayoutGroup>(), 2);
            row.nameText = Label("Name", description, combat.resultContinueLabel, 30);
            row.detailText = Label("Level or delivery status", description, combat.resultBodyText, 24);
            row.detailText.color = DiviniumUiPalette.InactiveText(combat);
            row.amountText = Label("Actual amount", root, combat.resultBodyText, 30);
            row.amountText.alignment = TextAnchor.MiddleRight;
            size = row.amountText.gameObject.AddComponent<LayoutElement>(); size.minWidth = size.preferredWidth = 160;
            return row;
        }

        private static Text Heading(string name, Transform parent, CombatView combat)
        {
            var text = Label(name, parent, combat.resultContinueLabel, 28);
            text.color = DiviniumUiPalette.MutedGold(combat); return text;
        }
        private static Text Label(string name, Transform parent, Text source, int size)
        {
            var text = Node(name, parent).gameObject.AddComponent<Text>();
            text.font = source.font; text.fontSize = size; text.color = source.color;
            text.horizontalOverflow = HorizontalWrapMode.Wrap; text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false; text.supportRichText = false; return text;
        }
        private static RectTransform Node(string name, Transform parent)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false); rect.gameObject.layer = parent.gameObject.layer; return rect;
        }
        private static void Move(RectTransform rect, Transform parent)
        {
            rect.SetParent(parent, false); rect.gameObject.SetActive(true);
            rect.SetAsLastSibling();
            rect.localScale = Vector3.one; rect.anchoredPosition = Vector2.zero;
            var element = rect.GetComponent<LayoutElement>(); if (element != null) element.ignoreLayout = false;
            var fitter = rect.GetComponent<ContentSizeFitter>(); if (fitter != null) Object.DestroyImmediate(fitter);
        }
        private static void Setup(VerticalLayoutGroup group, float spacing)
        {
            group.spacing = spacing; group.childControlWidth = group.childControlHeight = true;
            group.childForceExpandWidth = true; group.childForceExpandHeight = false;
        }
        private static void Place(RectTransform rect, Vector2 min, Vector2 max)
        { rect.anchorMin = min; rect.anchorMax = max; rect.offsetMin = rect.offsetMax = Vector2.zero; }
        private static void Border(RectTransform parent, Vector2 min, Vector2 max, Vector2 size, CombatView combat)
        {
            var rect = Node("Bronze border", parent); Place(rect, min, max); rect.sizeDelta = size;
            rect.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            var image = rect.gameObject.AddComponent<Image>(); image.color = DiviniumUiPalette.Bronze(combat); image.raycastTarget = false;
        }
    }
}
