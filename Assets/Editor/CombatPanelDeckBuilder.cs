using System;
using DiviniumShardana.Combat;
using DiviniumShardana.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    public static class CombatPanelDeckBuilder
    {
        public static void ApplyCompactFromCommandLine()
        {
            try
            {
                if (!Application.isBatchMode || Application.companyName != "Divinium Save Verification" ||
                    Application.productName != "Isolated C1 Save Tests") throw new InvalidOperationException("Use the isolated verification project.");
                Compact(); AssetDatabase.SaveAssets(); EditorApplication.Exit(0);
            }
            catch (Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
        }

        [MenuItem("DIVINIUM/Combat/Install Horizontal Bars and Central Information")]
        public static void Compact()
        {
            ChapterOneOpeningContentBuilder.AddText("UI_Combat", "button.confirm_target", "Confirm", "Conferma");
            ChapterOneOpeningContentBuilder.AddText("UI_Combat", "technique.locked", "???", "???");
            var root = PrefabUtility.LoadPrefabContents(CombatCommandHubBuilder.PrefabPath);
            try
            {
                var view = root.GetComponent<CombatView>(); var deck = view.panels;
                if (deck == null) throw new MissingReferenceException("Install the sliding deck first.");
                if (deck.information != null && root.GetComponent<CombatBindingHints>() != null)
                {
                    var confirmSize = deck.targetConfirmLabel.transform.parent.GetComponent<LayoutElement>();
                    if (confirmSize.minWidth <= 0)
                    {
                        confirmSize.minWidth = confirmSize.preferredWidth = 180;
                        PrefabUtility.SaveAsPrefabAsset(root, CombatCommandHubBuilder.PrefabPath);
                    }
                    return;
                }
                var info = Box("Central command information - between HUD columns", (RectTransform)view.root.transform, view);
                deck.information = info; info.anchorMin = new Vector2(.262f, .24f); info.anchorMax = new Vector2(.738f, .9f); info.pivot = new Vector2(.5f, 0);
                var vertical = info.gameObject.AddComponent<VerticalLayoutGroup>(); Setup(vertical);
                vertical.padding = new RectOffset(16, 16, 12, 12); vertical.spacing = 8;
                view.actorText.transform.SetParent(info, false); view.instructionText.transform.SetParent(info, false);
                view.helpText.transform.parent.parent.SetParent(info, false);
                var optionData = new SerializedObject(view.optionTemplate);
                var title = (Text)optionData.FindProperty("titleText").objectReferenceValue;
                var detail = (Text)optionData.FindProperty("detailText").objectReferenceValue;
                Place(title.rectTransform, new Vector2(.04f, .34f), new Vector2(.96f, .96f));
                Place(detail.rectTransform, new Vector2(.04f, .01f), new Vector2(.96f, .33f));
                title.fontSize = 24; title.horizontalOverflow = HorizontalWrapMode.Wrap;
                view.optionsContent.GetComponent<GridLayoutGroup>().cellSize = new Vector2(240, 96);
                deck.inspection.anchorMin = new Vector2(.262f, .24f); deck.inspection.anchorMax = new Vector2(.738f, .9f); deck.inspection.pivot = new Vector2(.5f, 0);
                var row = deck.inspectionView.rowTemplate;
                row.amountText.transform.SetParent(row.detailText.transform.parent, false);
                var amount = row.amountText.GetComponent<LayoutElement>(); amount.minWidth = 0; amount.preferredWidth = -1; amount.flexibleWidth = 1;
                row.amountText.alignment = TextAnchor.MiddleLeft;
                var icon = row.icon.GetComponent<LayoutElement>(); icon.minWidth = icon.preferredWidth = 48; icon.minHeight = icon.preferredHeight = 48;
                view.commandPanel.GetComponent<Image>().color = DiviniumUiPalette.Abyss(view);
                info.GetComponent<Image>().color = DiviniumUiPalette.Abyss(view);
                var hints = root.AddComponent<CombatBindingHints>();
                hints.backGlyphs = new[] { ButtonGlyph(view.backButton), ButtonGlyph(deck.targetBack), ButtonGlyph(deck.inspectionView.closeButton) };
                var confirm = Node("Confirm target binding", deck.targets); confirm.SetSiblingIndex(deck.targetBack.transform.GetSiblingIndex());
                var horizontal = confirm.gameObject.AddComponent<HorizontalLayoutGroup>(); horizontal.spacing = 8;
                horizontal.childControlWidth = horizontal.childControlHeight = true;
                horizontal.childForceExpandWidth = horizontal.childForceExpandHeight = false;
                horizontal.childAlignment = TextAnchor.MiddleCenter;
                var size = confirm.gameObject.AddComponent<LayoutElement>(); size.minWidth = size.preferredWidth = 180; size.preferredHeight = 48;
                var glyph = Glyph(confirm, view.backButtonLabel); var glyphSize = glyph.gameObject.AddComponent<LayoutElement>();
                glyphSize.preferredWidth = glyphSize.preferredHeight = 44;
                deck.targetConfirmLabel = Label("Confirm label", confirm, view.backButtonLabel, 22); deck.targetConfirmLabel.text = "Conferma";
                hints.confirmGlyphs = new[] { glyph, ButtonGlyph(view.resultContinueButton) };
                deck.HideImmediate();
                PrefabUtility.SaveAsPrefabAsset(root, CombatCommandHubBuilder.PrefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        private static InputGlyphDisplay ButtonGlyph(Button button)
        {
            var label = button.GetComponentInChildren<Text>(true);
            Place(label.rectTransform, new Vector2(.24f, .05f), new Vector2(.98f, .95f));
            var glyph = Glyph(button.transform, label); Place((RectTransform)glyph.transform, new Vector2(.03f, .12f), new Vector2(.22f, .88f));
            return glyph;
        }
        private static InputGlyphDisplay Glyph(Transform parent, Text source)
        {
            var rect = Node("Effective binding glyph", parent);
            var text = Label("Fallback", rect, source, 22);
            Place(text.rectTransform, Vector2.zero, Vector2.one); text.alignment = TextAnchor.MiddleCenter;
            var imageRect = Node("Icon", rect); imageRect.anchorMin = imageRect.anchorMax = new Vector2(.5f, .5f);
            var image = imageRect.gameObject.AddComponent<Image>(); image.raycastTarget = false; image.gameObject.SetActive(false);
            var display = rect.gameObject.AddComponent<InputGlyphDisplay>();
            display.Configure(AssetDatabase.LoadAssetAtPath<InputGlyphCatalog>("Assets/Resources/UI/InputGlyphCatalog.asset"), image, text);
            return display;
        }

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

        [MenuItem("DIVINIUM/Combat/Install Sliding Panel Deck")]
        public static void Build()
        {
            foreach (var entry in new[] {
                ("inspect.no_effects", "Nessun effetto attivo", "No active effects"),
                ("inspect.unknown", "Affinita non analizzate", "Affinity not analyzed"),
                ("inspect.nature.Biological", "Biologico", "Biological"), ("inspect.nature.Construct", "Costrutto", "Construct"),
                ("inspect.nature.Divine", "Divino", "Divine"), ("inspect.nature.Manifestation", "Manifestazione", "Manifestation"),
                ("inspect.affinity.Neutral", "Neutro", "Neutral"), ("inspect.affinity.Physical", "Fisico", "Physical"),
                ("inspect.affinity.Angelic", "Angelico", "Angelic"), ("inspect.affinity.Demonic", "Demoniaco", "Demonic"),
                ("inspect.vitals", "PS {0}/{1}  |  Energia {2}/{3}", "HP {0}/{1}  |  Energy {2}/{3}") })
                ChapterOneOpeningContentBuilder.AddText("UI_Combat", entry.Item1, entry.Item3, entry.Item2);
            var root = PrefabUtility.LoadPrefabContents(CombatCommandHubBuilder.PrefabPath);
            try
            {
                var view = root.GetComponent<CombatView>();
                if (view.panels != null && view.panels.HasCoreReferences) return;
                var parent = (RectTransform)view.root.transform;
                var deck = root.AddComponent<CombatPanelDeck>(); view.panels = deck; deck.commands = view.commandPanel;
                var details = Box("Combatant inspection - sliding panel", parent, view);
                deck.inspection = details; details.anchorMin = new Vector2(.12f, 0); details.anchorMax = new Vector2(.88f, .86f);
                var vertical = details.gameObject.AddComponent<VerticalLayoutGroup>(); Setup(vertical);
                vertical.padding = new RectOffset(24, 24, 18, 18); vertical.spacing = 12;
                var info = details.gameObject.AddComponent<CombatInspectionView>(); deck.inspectionView = info;
                info.title = Label("Name and level", details, view.actorText, 32);
                info.vitals = Label("Health and Energy", details, view.helpText, 26);
                info.identity = Label("Current nature and affinity", details, view.helpText, 24);
                info.analysis = Label("Discovered affinities only", details, view.helpText, 24);
                info.emptyEffects = Label("No effects", details, view.helpText, 24);
                var area = Node("Effects - scroll area", details);
                var flex = area.gameObject.AddComponent<LayoutElement>(); flex.minHeight = 60; flex.flexibleHeight = 1;
                // Reuse the existing native rewards scroll and row presentation, not its reward logic.
                var scroll = Object.Instantiate(view.rewardsView.scroll, area, false); info.scroll = scroll;
                scroll.gameObject.SetActive(true);
                Place((RectTransform)scroll.transform, Vector2.zero, Vector2.one);
                while (scroll.content.childCount > 0) Object.DestroyImmediate(scroll.content.GetChild(0).gameObject);
                info.rowTemplate = Object.Instantiate(view.rewardsView.rowTemplate, details, false);
                info.rowTemplate.name = "Status row template - editable";
                info.rowTemplate.nameText.fontSize = 26; info.rowTemplate.detailText.fontSize = 23;
                var amount = info.rowTemplate.amountText.GetComponent<LayoutElement>();
                amount.minWidth = amount.preferredWidth = 220; info.rowTemplate.amountText.fontSize = 22;
                info.rowTemplate.gameObject.SetActive(false);
                info.closeButton = Object.Instantiate(view.backButton, details, false); info.closeButton.name = "Close inspection";
                var closeLayout = info.closeButton.GetComponent<LayoutElement>();
                closeLayout.minHeight = closeLayout.preferredHeight = 48; closeLayout.flexibleHeight = 0;
                info.closeButton.gameObject.SetActive(true);
                info.closeButton.navigation = new Navigation { mode = Navigation.Mode.Explicit,
                    selectOnUp = scroll.verticalScrollbar, selectOnRight = scroll.verticalScrollbar };
                scroll.verticalScrollbar.navigation = new Navigation { mode = Navigation.Mode.Explicit,
                    selectOnLeft = info.closeButton, selectOnRight = info.closeButton };
                var target = Box("Target selection - minimal prompt", parent, view); deck.targets = target;
                target.anchorMin = new Vector2(.16f, 0); target.anchorMax = new Vector2(.84f, 0);
                target.pivot = new Vector2(.5f, 0); target.sizeDelta = new Vector2(0, 76);
                var horizontal = target.gameObject.AddComponent<HorizontalLayoutGroup>();
                horizontal.padding = new RectOffset(16, 16, 8, 8); horizontal.spacing = 12;
                horizontal.childControlHeight = horizontal.childControlWidth = true;
                horizontal.childForceExpandWidth = true; horizontal.childForceExpandHeight = false;
                horizontal.childAlignment = TextAnchor.MiddleLeft;
                deck.targetText = Label("Selected action and target prompt", target, view.helpText, 24);
                deck.targetText.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                deck.targetBack = Object.Instantiate(view.backButton, target, false); deck.targetBack.name = "Cancel target selection";
                var backLayout = deck.targetBack.GetComponent<LayoutElement>();
                backLayout.minWidth = backLayout.preferredWidth = 160; backLayout.flexibleWidth = 0;
                backLayout.minHeight = backLayout.preferredHeight = 48; deck.targetBack.gameObject.SetActive(true);
                var shield = Node("Input shield - only during panel exchange", parent); Place(shield, Vector2.zero, Vector2.one);
                var blocker = shield.gameObject.AddComponent<Image>(); blocker.color = Color.clear; blocker.raycastTarget = true;
                deck.inputShield = shield.gameObject;
                deck.HideImmediate();
                PrefabUtility.SaveAsPrefabAsset(root, CombatCommandHubBuilder.PrefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        private static RectTransform Node(string name, Transform parent)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false); rect.gameObject.layer = parent.gameObject.layer; return rect;
        }
        private static void Place(RectTransform rect, Vector2 min, Vector2 max)
        { rect.anchorMin = min; rect.anchorMax = max; rect.offsetMin = rect.offsetMax = Vector2.zero; }
        private static RectTransform Box(string name, RectTransform parent, CombatView view)
        {
            var rect = Node(name, parent); Place(rect, Vector2.zero, Vector2.one);
            rect.gameObject.AddComponent<Image>().color = DiviniumUiPalette.WithAlpha(DiviniumUiPalette.Abyss(view), .98f);
            foreach (bool horizontal in new[] { true, false }) foreach (bool end in new[] { true, false })
            {
                var edge = Node("Bronze border", rect); edge.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
                Place(edge, horizontal ? new Vector2(0, end ? 1 : 0) : new Vector2(end ? 1 : 0, 0),
                    horizontal ? new Vector2(1, end ? 1 : 0) : new Vector2(end ? 1 : 0, 1));
                edge.sizeDelta = horizontal ? new Vector2(0, 2) : new Vector2(2, 0);
                var image = edge.gameObject.AddComponent<Image>(); image.color = DiviniumUiPalette.Bronze(view); image.raycastTarget = false;
            }
            return rect;
        }
        private static void Setup(VerticalLayoutGroup group)
        { group.childControlWidth = group.childControlHeight = true; group.childForceExpandWidth = true; group.childForceExpandHeight = false; }
        private static Text Label(string name, Transform parent, Text source, int size)
        {
            var text = Node(name, parent).gameObject.AddComponent<Text>(); text.font = source.font; text.color = source.color; text.fontSize = size;
            text.horizontalOverflow = HorizontalWrapMode.Wrap; text.verticalOverflow = VerticalWrapMode.Overflow; text.raycastTarget = false; return text;
        }
    }
}
