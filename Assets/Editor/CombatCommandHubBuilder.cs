using System;
using System.Linq;
using DiviniumShardana.Combat;
using DiviniumShardana.Gameplay;
using DiviniumShardana.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    public static class CombatCommandHubBuilder
    {
        public const string PrefabPath = "Assets/Prefabs/UI/CombatView.prefab";

        public static void ApplyFromCommandLine()
        {
            try { Build(); EditorApplication.Exit(0); }
            catch (Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
        }

        [MenuItem("DIVINIUM/Combat/Install Command Hub Layout")]
        public static void Build()
        {
            var root = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                var view = root.GetComponent<CombatView>();
                if (view.commandPanel != null) { Debug.Log("COMBAT HUB: existing Inspector layout preserved."); return; }
                root.GetComponent<CanvasScaler>().referenceResolution = new Vector2(1280, 720);
                root.GetComponent<CanvasScaler>().matchWidthOrHeight = 1;
                var overlay = (RectTransform)view.root.transform;
                view.root.GetComponent<Image>().color = new Color(.025f, .04f, .065f, .88f);
                view.battlefieldBounds = Rect("Battlefield - editable", overlay, new Vector2(0, .36f), Vector2.one);
                view.stageBounds = Rect("Fighter stage - replaceable visuals", view.battlefieldBounds, Vector2.zero, Vector2.one);
                view.commandPanel = Rect("Command Hub Layout", overlay, new Vector2(.02f, 0), new Vector2(.98f, .36f));
                var panel = view.commandPanel.gameObject.AddComponent<Image>(); panel.color = new Color(.065f, .09f, .15f, .97f);
                var selection = (RectTransform)view.selectionRoot.transform;
                selection.SetParent(view.commandPanel, false); RemoveLayouts(selection);
                Anchors(selection, Vector2.zero, Vector2.one);
                selection.GetComponent<Image>().enabled = false;
                PlaceText(view.actorText, selection, .02f, .86f, .98f, .99f, 26);
                PlaceText(view.instructionText, selection, .02f, .66f, .98f, .86f, 22);
                PlaceText(view.warningText, selection, .02f, .12f, .98f, .23f, 20);
                Move(view.optionsScrollRect.transform, selection, new Vector2(.02f, .37f), new Vector2(.98f, .66f));
                RemoveLayoutElements(view.optionsScrollRect.transform);
                view.optionsScrollRect.scrollSensitivity = 28;
                var optionsGrid = view.optionsContent.GetComponent<GridLayoutGroup>();
                optionsGrid.cellSize = new Vector2(260, 66); optionsGrid.spacing = new Vector2(8, 6);
                var optionData = new SerializedObject(view.optionTemplate);
                PlaceText((Text)optionData.FindProperty("titleText").objectReferenceValue, view.optionTemplate.transform, .04f, .40f, .96f, .96f, 24);
                PlaceText((Text)optionData.FindProperty("detailText").objectReferenceValue, view.optionTemplate.transform, .04f, .02f, .96f, .41f, 18);
                var optionAccent = (Image)optionData.FindProperty("accent").objectReferenceValue;
                optionAccent.enabled = false;
                HelpScroll(view, selection);
                var buttons = view.backButton.transform.parent;
                Move(buttons, view.commandPanel, new Vector2(.02f, .01f), new Vector2(.98f, .12f));
                RemoveLayoutElements(buttons);
                foreach (var button in new[] { view.backButton, view.undoButton, view.confirmButton })
                {
                    var element = button.GetComponent<LayoutElement>() ?? button.gameObject.AddComponent<LayoutElement>();
                    element.minWidth = 0; element.preferredWidth = -1; element.flexibleWidth = 1;
                    button.GetComponentInChildren<Text>(true).fontSize = 22;
                }
                view.logToggleButton.gameObject.SetActive(false);
                view.logRoot.SetActive(false);
                view.planTitleText.transform.parent.gameObject.SetActive(false);
                view.encounterTitleText.transform.parent.gameObject.SetActive(false);
                var oldFormation = view.partyContent.parent;
                oldFormation.gameObject.SetActive(false);
                Move(view.partyContent, view.battlefieldBounds, new Vector2(.02f, .01f), new Vector2(.25f, .99f));
                Move(view.enemyContent, view.battlefieldBounds, new Vector2(.75f, .01f), new Vector2(.98f, .99f));
                RemoveLayouts(view.partyContent); RemoveLayouts(view.enemyContent);
                view.partyContent.gameObject.SetActive(true); view.enemyContent.gameObject.SetActive(true);
                CompactCard(view.combatantCardTemplate);
                Move(view.timelineRoot.transform, view.commandPanel, new Vector2(.02f, .39f), new Vector2(.98f, .70f));
                RemoveLayoutElements(view.timelineRoot.transform);
                view.timelineTitleText.gameObject.SetActive(false);
                Anchors(view.timelineContent, Vector2.zero, Vector2.one);
                RemoveLayouts(view.timelineContent);
                var timelineGrid = view.timelineContent.gameObject.AddComponent<GridLayoutGroup>();
                timelineGrid.constraint = GridLayoutGroup.Constraint.FixedColumnCount; timelineGrid.constraintCount = 4;
                timelineGrid.spacing = new Vector2(6, 4); timelineGrid.cellSize = new Vector2(275, 62);
                var timeline = new SerializedObject(view.timelineItemTemplate);
                foreach (string field in new[] { "orderText", "actorText", "actionText" })
                {
                    var text = timeline.FindProperty(field)?.objectReferenceValue as Text;
                    if (text == null) continue;
                    if (field == "orderText") PlaceText(text, view.timelineItemTemplate.transform, .02f, .52f, .15f, .98f, 18);
                    else if (field == "actorText") PlaceText(text, view.timelineItemTemplate.transform, .16f, .52f, .98f, .98f, 20);
                    else PlaceText(text, view.timelineItemTemplate.transform, .02f, .02f, .98f, .52f, 18);
                }
                Move(view.resultRoot.transform, overlay, new Vector2(.15f, .1f), new Vector2(.85f, .9f));
                view.resultRoot.SetActive(false);
                PlaceText(view.fieldConditionText, view.battlefieldBounds, .27f, .91f, .73f, .99f, 20);
                view.eventText = Object.Instantiate(view.instructionText, view.battlefieldBounds);
                view.eventText.name = "Current battle event";
                PlaceText(view.eventText, view.battlefieldBounds, .27f, .02f, .73f, .20f, 22);
                view.eventText.gameObject.SetActive(false);
                view.partyStageSlots = Enumerable.Range(0, 4).Select(i => Stage(view.stageBounds, "Ally " + (i + 1))).ToArray();
                view.enemyStageSlots = Enumerable.Range(0, 4).Select(i => Stage(view.stageBounds, "Enemy " + (i + 1))).ToArray();
                view.fighterVisuals = new[] { "Kaelo", "Jonah", "Arua", "Silar", "Tiria" }.Select(name => new CombatView.FighterVisual
                {
                    characterId = name.ToLowerInvariant(),
                    sprites = AssetDatabase.LoadAssetAtPath<PlayerSpriteAnimationProfile>("Assets/GameData/Characters/" + name + "ExplorationAnimations.asset")
                }).ToArray();
                view.fallbackFighterSprite = AssetDatabase.LoadAssetAtPath<PlayerSpriteAnimationProfile>("Assets/GameData/Characters/MannequinExplorationAnimations.asset")
                    .Sample(PlayerSpriteDirection.Front, false, false, 0);
                ConfigureCommandLayout(view);
                EditorUtility.SetDirty(view);
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            AddTexts(); HideObsoleteLogSetting(); AssetDatabase.SaveAssets();
            Debug.Log("COMBAT HUB READY: serialized HUD/stage/command layout; existing combat, music and presentation references preserved.");
        }

        private static void AddTexts()
        {
            ChapterOneOpeningContentBuilder.AddText("UI_Combat", "menu.action", "Action", "Azione");
            ChapterOneOpeningContentBuilder.AddText("UI_Combat", "menu.escape", "Flee", "Fuga");
            ChapterOneOpeningContentBuilder.AddText("UI_Combat", "menu.action_help", "Attack, defend, dodge or heal.", "Attacca, difendi, schiva o cura.");
            ChapterOneOpeningContentBuilder.AddText("UI_Combat", "menu.unavailable", "Unavailable", "Non disponibile");
            ChapterOneOpeningContentBuilder.AddText("UI_Combat", "selection.choose_action", "Choose an action.", "Scegli un'azione.");
            ChapterOneOpeningContentBuilder.AddText("UI_Combat", "hub.preview_title", "Confirm actions", "Conferma azioni");
            ChapterOneOpeningContentBuilder.AddText("UI_Combat", "hub.preview_instruction", "Review the order, then confirm the turn.", "Controlla l'ordine, poi conferma il turno.");
            ChapterOneOpeningContentBuilder.AddText("UI_Combat", "hub.preview_help", "Actions will only execute after your confirmation.", "Le azioni saranno eseguite soltanto dopo la conferma.");
            ChapterOneOpeningContentBuilder.AddText("UI_Combat", "hub.confirm_turn", "Confirm turn", "Conferma turno");
            ChapterOneOpeningContentBuilder.AddText("UI_Combat", "hub.technique_help", "Spend the selected character's Energy. Maximum 100 Energy.", "Spendi l'Energia del personaggio selezionato. Massimo 100 Energia.");
            ChapterOneOpeningContentBuilder.AddText("UI_Combat", "hub.inspect_vitals", "{0} | HP {1}/{2} | Energy {3}/{4}", "{0} | PS {1}/{2} | Energia {3}/{4}");
        }

        private static void HideObsoleteLogSetting()
        {
            const string path = "Assets/Prefabs/UI/SettingsMenuView.prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var data = new SerializedObject(root.GetComponent<SettingsMenuView>());
                var button = (Button)data.FindProperty("references").FindPropertyRelative("autoOpenCombatLogButton").objectReferenceValue;
                var row = button.GetComponentInParent<SettingsRowLayout>(true);
                if (row == null) throw new MissingReferenceException("Missing combat log settings row.");
                if (row.gameObject.activeSelf)
                {
                    row.gameObject.SetActive(false);
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                }
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        public static void ApplyFinalTextAndSettingsFromCommandLine()
        {
            try { AddTexts(); HideObsoleteLogSetting(); AssetDatabase.SaveAssets(); EditorApplication.Exit(0); }
            catch (Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
        }

        private static void CompactCard(CombatantCardView card)
        {
            var data = new SerializedObject(card);
            RemoveLayoutElements(card.transform);
            foreach (string field in new[] { "roleText", "portraitImage" })
                ((Component)data.FindProperty(field).objectReferenceValue).gameObject.SetActive(false);
            foreach (string field in new[] { "nameText", "levelText", "healthText", "energyText", "statusText", "intentText" })
            {
                var text = (Text)data.FindProperty(field).objectReferenceValue;
                if (field == "nameText") PlaceText(text, card.transform, .03f, .75f, .76f, .99f, 19);
                if (field == "levelText") PlaceText(text, card.transform, .77f, .75f, .98f, .99f, 18);
                if (field == "healthText") PlaceText(text, card.transform, .03f, .51f, .54f, .75f, 19);
                if (field == "energyText") PlaceText(text, card.transform, .55f, .51f, .98f, .75f, 19);
                if (field == "statusText") PlaceText(text, card.transform, .03f, .24f, .98f, .47f, 19);
                if (field == "intentText") PlaceText(text, card.transform, .03f, .01f, .98f, .24f, 19);
                text.lineSpacing = .8f;
            }
            Move(((Slider)data.FindProperty("healthSlider").objectReferenceValue).transform, card.transform, new Vector2(.03f, .47f), new Vector2(.53f, .51f));
            Move(((Slider)data.FindProperty("energySlider").objectReferenceValue).transform, card.transform, new Vector2(.55f, .47f), new Vector2(.98f, .51f));
            if (card.GetComponent<Button>() == null) card.gameObject.AddComponent<Button>();
        }

        private static void HelpScroll(CombatView view, Transform parent)
        {
            var rect = Rect("Command description - scrollable", parent, new Vector2(.02f, .23f), new Vector2(.98f, .36f));
            var scroll = rect.gameObject.AddComponent<ScrollRect>();
            var viewport = Rect("Viewport", rect, Vector2.zero, Vector2.one);
            viewport.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, .05f);
            viewport.gameObject.AddComponent<RectMask2D>();
            var text = view.helpText;
            text.transform.SetParent(viewport, false); RemoveLayoutElements(text.transform);
            var content = text.rectTransform;
            content.anchorMin = new Vector2(0, 1); content.anchorMax = Vector2.one; content.pivot = new Vector2(.5f, 1);
            content.offsetMin = content.offsetMax = Vector2.zero;
            text.fontSize = 22; text.horizontalOverflow = HorizontalWrapMode.Wrap; text.verticalOverflow = VerticalWrapMode.Overflow;
            text.alignment = TextAnchor.UpperLeft;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.viewport = viewport; scroll.content = content; scroll.horizontal = false; scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped; scroll.scrollSensitivity = 28;
        }

        public static void ConfigureCommandLayout(CombatView view)
        {
            var selection = (RectTransform)view.selectionRoot.transform;
            Anchors(selection, new Vector2(0, .14f), Vector2.one);
            var layout = selection.GetComponent<VerticalLayoutGroup>() ?? selection.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(12, 12, 5, 5); layout.spacing = 4;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = true; layout.childForceExpandHeight = false;
            var help = view.helpText.transform.parent.parent;
            view.timelineRoot.transform.SetParent(selection, false);
            var rows = new[] { view.actorText.transform, view.instructionText.transform, view.optionsScrollRect.transform,
                view.timelineRoot.transform, help, view.warningText.transform };
            foreach (Transform child in selection)
            {
                var element = child.GetComponent<LayoutElement>() ?? child.gameObject.AddComponent<LayoutElement>();
                element.ignoreLayout = !rows.Contains(child);
            }
            for (int i = 0; i < rows.Length; i++)
            {
                rows[i].SetSiblingIndex(i);
                var element = rows[i].GetComponent<LayoutElement>();
                element.minHeight = 0; element.preferredHeight = 36; element.flexibleHeight = 0;
                if (rows[i] == view.optionsScrollRect.transform || rows[i] == view.timelineRoot.transform)
                {
                    element.minHeight = rows[i] == view.optionsScrollRect.transform ? 66 : 128;
                    element.preferredHeight = element.minHeight; element.flexibleHeight = 1;
                }
            }
            var follow = view.optionsScrollRect.GetComponent<SettingsScrollView>() ?? view.optionsScrollRect.gameObject.AddComponent<SettingsScrollView>();
            follow.Configure(view.optionsScrollRect, view.optionsScrollRect.viewport, view.optionsContent);
            var helpScroll = view.helpText.GetComponentInParent<ScrollRect>(true);
            if (helpScroll.verticalScrollbar == null)
            {
                helpScroll.viewport.anchorMax = new Vector2(.97f, 1);
                var bar = Rect("Description scrollbar", helpScroll.transform, new Vector2(.975f, 0), Vector2.one);
                bar.gameObject.AddComponent<Image>().color = new Color(.07f, .1f, .16f, .6f);
                var handle = Rect("Handle", bar, Vector2.zero, Vector2.one).gameObject.AddComponent<Image>();
                handle.color = new Color(.78f, .63f, .36f);
                var scrollbar = bar.gameObject.AddComponent<Scrollbar>();
                scrollbar.handleRect = handle.rectTransform; scrollbar.targetGraphic = handle;
                scrollbar.direction = Scrollbar.Direction.BottomToTop;
                helpScroll.verticalScrollbar = scrollbar;
                helpScroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
            }
            // Vertical input scrolls the description instead of jumping to nearby buttons.
            helpScroll.verticalScrollbar.navigation = new Navigation
            {
                mode = Navigation.Mode.Explicit,
                selectOnLeft = view.backButton,
                selectOnRight = view.backButton
            };
        }

        private static CombatStageActorView Stage(Transform parent, string name)
        {
            var root = Rect(name + " - sprite slot", parent, new Vector2(.5f, .5f), new Vector2(.5f, .5f));
            root.sizeDelta = new Vector2(145, 160);
            var stage = root.gameObject.AddComponent<CombatStageActorView>();
            stage.canvasGroup = root.gameObject.AddComponent<CanvasGroup>();
            stage.visualAnchor = Rect("Visual and feedback", root, Vector2.zero, Vector2.one);
            stage.spriteImage = Rect("Sprite", stage.visualAnchor, Vector2.zero, Vector2.one).gameObject.AddComponent<Image>();
            stage.feedbackImage = Rect("Impact tint", stage.visualAnchor, Vector2.zero, Vector2.one).gameObject.AddComponent<Image>();
            stage.spriteImage.raycastTarget = stage.feedbackImage.raycastTarget = false;
            stage.feedbackImage.color = Color.clear;
            var marker = Rect("Active fighter", root, new Vector2(.3f, .02f), new Vector2(.7f, .05f));
            stage.selectionMarker = marker.gameObject.AddComponent<Image>(); stage.selectionMarker.color = new Color(.78f, .63f, .36f);
            stage.selectionMarker.raycastTarget = false;
            root.gameObject.SetActive(false);
            return stage;
        }

        private static RectTransform Rect(string name, Transform parent, Vector2 min, Vector2 max)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false); Anchors(rect, min, max); return rect;
        }
        private static void Anchors(RectTransform rect, Vector2 min, Vector2 max)
        { rect.anchorMin = min; rect.anchorMax = max; rect.offsetMin = rect.offsetMax = Vector2.zero; }
        private static void Move(Transform node, Transform parent, Vector2 min, Vector2 max)
        { node.SetParent(parent, false); Anchors((RectTransform)node, min, max); }
        private static void PlaceText(Text text, Transform parent, float x0, float y0, float x1, float y1, int size)
        {
            Move(text.transform, parent, new Vector2(x0, y0), new Vector2(x1, y1)); RemoveLayoutElements(text.transform);
            text.fontSize = size; text.resizeTextForBestFit = false; text.alignment = TextAnchor.MiddleLeft;
            text.horizontalOverflow = HorizontalWrapMode.Wrap; text.verticalOverflow = VerticalWrapMode.Truncate;
        }
        private static void RemoveLayoutElements(Transform node)
        { foreach (var component in node.GetComponents<LayoutElement>()) Object.DestroyImmediate(component); }
        private static void RemoveLayouts(Transform node)
        {
            foreach (var component in node.GetComponents<LayoutGroup>()) Object.DestroyImmediate(component);
            foreach (var component in node.GetComponents<ContentSizeFitter>()) Object.DestroyImmediate(component);
            RemoveLayoutElements(node);
        }
    }
}
