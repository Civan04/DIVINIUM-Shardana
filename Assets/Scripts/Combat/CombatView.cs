using System;
using System.Collections.Generic;
using System.Linq;
using DiviniumShardana.Gameplay;
using UnityEngine;
using UnityEngine.UI;

namespace DiviniumShardana.Combat
{
    [DisallowMultipleComponent]
    public sealed class CombatView : MonoBehaviour
    {
        [Serializable] public sealed class FighterVisual
        {
            public string characterId;
            public PlayerSpriteAnimationProfile sprites;
        }

        [Header("Command Hub Layout")]
        public RectTransform battlefieldBounds;
        public RectTransform commandPanel;
        public RectTransform stageBounds;
        public RectTransform worldFrame;
        public Text eventText;
        public CombatStageActorView[] partyStageSlots = Array.Empty<CombatStageActorView>();
        public CombatStageActorView[] enemyStageSlots = Array.Empty<CombatStageActorView>();
        public FighterVisual[] fighterVisuals = Array.Empty<FighterVisual>();
        public Sprite fallbackFighterSprite;
        [SerializeField, Range(.25f, .65f)] private float commandHeight = .36f;
        [SerializeField, Range(.25f, .65f)] private float compactCommandHeight = .38f;
        [SerializeField, Range(.25f, .7f)] private float tutorialCommandHeight = .44f;
        [SerializeField, Range(.25f, .7f)] private float compactTutorialCommandHeight = .58f;
        [SerializeField] private bool automaticStagePositions = true;
        [NonSerialized] public bool expandedTutorial;
        private bool compact;
        private CombatWorldStage worldStage;
        private Color originalBackdrop;
        private bool backdropCaptured;
        public bool UsesWorldStage => worldStage != null && worldStage.IsActive;
        public IEnumerable<CombatStageActorView> ActiveStageSlots => UsesWorldStage
            ? worldStage.PartySlots.Concat(worldStage.EnemySlots) : partyStageSlots.Concat(enemyStageSlots);
        public CombatSelectionFeedback selectionFeedback;
        public CombatPanelDeck panels;
        public bool IsBagPage => panels.Page == CombatPanelPage.List;
        public bool IsHorizontalPage => panels.Page == CombatPanelPage.Commands || panels.Page == CombatPanelPage.Actions || panels.Page == CombatPanelPage.Techniques;
        public Button ContextBackButton => panels.Page == CombatPanelPage.Targets ? panels.targetBack :
            panels.Page == CombatPanelPage.Inspection ? panels.inspectionView.closeButton : backButton;

        public void SetWorldStage(CombatWorldStage stage)
        {
            worldStage = stage;
            var backdrop = root.GetComponent<Image>();
            if (!backdropCaptured) { originalBackdrop = backdrop.color; backdropCaptured = true; }
            backdrop.color = UsesWorldStage ? new Color(0, 0, 0, 0) : originalBackdrop;
            if (UsesWorldStage)
                foreach (var slot in partyStageSlots.Concat(enemyStageSlots)) slot.gameObject.SetActive(false);
            selectionFeedback?.Refresh();
        }

        [Header("Root")]
        public GameObject root;
        public Text encounterTitleText;
        public Text fieldConditionText;
        public Text roundText;
        public Text phaseText;

        [Header("Formations")]
        public Text enemyFormationTitleText;
        public RectTransform enemyContent;
        public Text partyFormationTitleText;
        public RectTransform partyContent;
        public CombatantCardView combatantCardTemplate;

        [Header("Timeline")]
        public GameObject timelineRoot;
        public Text timelineTitleText;
        public RectTransform timelineContent;
        public CombatTimelineItemView timelineItemTemplate;

        [Header("Selection")]
        public GameObject selectionRoot;
        public Text actorText;
        public Text instructionText;
        public Text helpText;
        public Text warningText;
        public ScrollRect optionsScrollRect;
        public RectTransform optionsContent;
        public CombatOptionButtonView optionTemplate;

        [Header("Plan")]
        public Text planTitleText;
        public Text planText;
        public Button undoButton;
        public Text undoButtonLabel;
        public Button confirmButton;
        public Text confirmButtonLabel;
        public Button backButton;
        public Text backButtonLabel;

        [Header("Combat Log")]
        public GameObject logRoot;
        public Text logTitleText;
        public Text logText;
        public ScrollRect logScrollRect;
        public Button logToggleButton;
        public Text logToggleButtonLabel;

        [Header("Result")]
        public GameObject resultRoot;
        public Text resultTitleText;
        public Text resultBodyText;
        public Button resultContinueButton;
        public Text resultContinueLabel;
        public CombatRewardsView rewardsView;

        [Header("Presentation")]
        public CombatPresentationPlayer presentationPlayer;

        public bool HasCoreReferences =>
            panels != null && panels.HasCoreReferences && commandPanel != null && battlefieldBounds != null && stageBounds != null && eventText != null &&
            partyStageSlots != null && enemyStageSlots != null &&
            partyStageSlots.Length == 4 && enemyStageSlots.Length == 4 &&
            partyStageSlots.Concat(enemyStageSlots).All(slot => slot != null && slot.HasCoreReferences) &&
            root != null &&
            encounterTitleText != null &&
            fieldConditionText != null &&
            roundText != null &&
            phaseText != null &&
            enemyFormationTitleText != null &&
            enemyContent != null &&
            partyFormationTitleText != null &&
            partyContent != null &&
            combatantCardTemplate != null && combatantCardTemplate.HasStatusBadgeReferences &&
            timelineRoot != null &&
            timelineTitleText != null &&
            timelineContent != null &&
            timelineItemTemplate != null &&
            selectionRoot != null &&
            actorText != null &&
            instructionText != null &&
            helpText != null &&
            warningText != null &&
            optionsScrollRect != null &&
            optionsScrollRect.viewport != null &&
            optionsContent != null &&
            optionTemplate != null &&
            planTitleText != null &&
            planText != null &&
            undoButton != null &&
            undoButtonLabel != null &&
            confirmButton != null &&
            confirmButtonLabel != null &&
            backButton != null &&
            backButtonLabel != null &&
            logRoot != null &&
            logTitleText != null &&
            logText != null &&
            logScrollRect != null &&
            logToggleButton != null &&
            logToggleButtonLabel != null &&
            resultRoot != null &&
            resultTitleText != null &&
            resultBodyText != null &&
            resultContinueButton != null &&
            resultContinueLabel != null &&
            rewardsView != null && rewardsView.HasCoreReferences &&
            presentationPlayer != null &&
            presentationPlayer.HasCoreReferences && selectionFeedback != null && selectionFeedback.HasCoreReferences;

        public void SetVisibleImmediate(bool visible)
        {
            if (!visible) panels?.HideImmediate();
            if (!visible) selectionFeedback?.Clear();
            if (!visible)
                foreach (var slot in partyStageSlots.Concat(enemyStageSlots))
                    if (slot != null) slot.gameObject.SetActive(false);
            if (root != null)
            {
                root.SetActive(visible);
            }
        }

        public void SetCommandLayout(bool resolving, bool result)
        {
            var viewport = GetComponent<Canvas>().pixelRect;
            compact = viewport.width < 1000 || viewport.height < 650;
            float split = expandedTutorial ? (compact ? compactTutorialCommandHeight : tutorialCommandHeight) : (compact ? compactCommandHeight : commandHeight);
            battlefieldBounds.anchorMin = new Vector2(0, split);
            battlefieldBounds.anchorMax = Vector2.one;
            if (resolving || result) panels.HideImmediate();
            partyContent.gameObject.SetActive(!result);
            enemyContent.gameObject.SetActive(!result);
            if (result)
            {
                selectionFeedback?.Clear();
                logRoot.SetActive(false);
                resultRoot.transform.SetAsLastSibling();
            }
            commandPanel.anchorMin = new Vector2(compact ? .02f : .16f, 0);
            commandPanel.anchorMax = new Vector2(compact ? .98f : .84f, 0);
            commandPanel.pivot = new Vector2(.5f, 0);
            if (!panels.IsTransitioning) commandPanel.anchoredPosition = Vector2.zero;
            var footer = backButton.transform.parent.gameObject;
            footer.SetActive(!resolving && !result &&
                (backButton.gameObject.activeSelf || undoButton.gameObject.activeSelf || confirmButton.gameObject.activeSelf));
            optionsScrollRect.gameObject.SetActive(!resolving && !result);
            eventText.gameObject.SetActive(resolving);
            helpText.fontSize = compact ? 21 : 22;
            instructionText.fontSize = compact ? 21 : 22;
            actorText.fontSize = compact ? 24 : 22;
            timelineRoot.SetActive(false);
            ConfigurePanelContents();
            RefreshCommandSizing();
            panels.RefreshTargetLayout();
        }

        public void FitOptionColumns(int columns)
        {
            var grid = optionsContent.GetComponent<GridLayoutGroup>();
            if (grid == null || columns <= 0 || optionsScrollRect.viewport == null) return;
            // Read the viewport only after its parent layout has settled, including footer changes.
            LayoutRebuilder.ForceRebuildLayoutImmediate(commandPanel);
            grid.constraintCount = columns;
            float available = optionsScrollRect.viewport.rect.width - grid.padding.horizontal - grid.spacing.x * (columns - 1);
            grid.cellSize = new Vector2(Mathf.Max(1, available / columns), grid.cellSize.y);
            LayoutRebuilder.ForceRebuildLayoutImmediate(optionsContent);
        }

        public void LayoutCombatants(IReadOnlyList<CombatantCardView> cards, IReadOnlyList<CombatantState> actors, CombatantState current)
        {
            foreach (CombatSide side in new[] { CombatSide.Party, CombatSide.Enemy })
            {
                var sideActors = actors.Where(a => a.Side == side).ToArray();
                var slots = UsesWorldStage
                    ? (side == CombatSide.Party ? worldStage.PartySlots : worldStage.EnemySlots)
                    : (side == CombatSide.Party ? partyStageSlots : enemyStageSlots);
                for (int unused = sideActors.Length; unused < slots.Count; unused++) slots[unused].gameObject.SetActive(false);
                for (int i = 0; i < sideActors.Length && i < slots.Count; i++)
                {
                    var actor = sideActors[i];
                    var card = cards.First(c => c.RuntimeId == actor.RuntimeId);
                    float y = sideActors.Length == 1 ? .5f : 1 - (i + .5f) / sideActors.Length;
                    var rect = card.RectTransform;
                    rect.anchorMin = rect.anchorMax = new Vector2(.5f, y);
                    rect.pivot = new Vector2(.5f, .5f); rect.anchoredPosition = Vector2.zero;
                    rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, ((RectTransform)rect.parent).rect.width);
                    LayoutRebuilder.ForceRebuildLayoutImmediate(rect);
                    float preferredHeight = LayoutUtility.GetPreferredHeight(rect);
                    rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,
                        Mathf.Min(preferredHeight, battlefieldBounds.rect.height / Mathf.Max(2, sideActors.Length) - 6));
                    LayoutRebuilder.ForceRebuildLayoutImmediate(rect);
                    var profile = fighterVisuals.FirstOrDefault(v => v.characterId == actor.DefinitionId)?.sprites;
                    Sprite sprite = (profile != null ? profile.Sample(PlayerSpriteDirection.Front, false, false, 0) : null) ?? fallbackFighterSprite;
                    var stage = slots[i];
                    stage.Apply(actor, sprite, actor == current);
                    card.AttachStage(stage);
                    if (UsesWorldStage) continue;
                    var stageRect = (RectTransform)stage.transform;
                    float x = side == CombatSide.Party ? .34f : .66f;
                    if (sideActors.Length > 2) x += (i % 2 == 0 ? -.045f : .045f);
                    float stageY = sideActors.Length <= 2 ? .5f + (sideActors.Length == 2 ? (i == 0 ? .12f : -.12f) : 0) : (i < 2 ? .7f : .3f);
                    if (automaticStagePositions)
                    {
                        stageRect.anchorMin = stageRect.anchorMax = new Vector2(x, stageY);
                        stageRect.anchoredPosition = Vector2.zero;
                    }
                }
            }
            selectionFeedback?.Refresh();
        }

        public void HighlightTarget(string id)
        {
            var slots = UsesWorldStage ? worldStage.PartySlots.Concat(worldStage.EnemySlots) : partyStageSlots.Concat(enemyStageSlots);
            foreach (var slot in slots)
                slot.SetSelected(slot.gameObject.activeSelf && slot.RuntimeId == id);
        }

        public void RefreshCommandSizing()
        {
            helpText.transform.parent.parent.gameObject.SetActive((IsHorizontalPage || IsBagPage) && optionsScrollRect.gameObject.activeSelf &&
                helpText.gameObject.activeSelf && !string.IsNullOrWhiteSpace(helpText.text));
            UpdatePreferredRowHeights();
            if (!commandPanel.gameObject.activeInHierarchy) return;
            float maximumHeight = ((RectTransform)root.transform).rect.height * .36f;
            commandPanel.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, maximumHeight);
            LayoutRebuilder.ForceRebuildLayoutImmediate(commandPanel);
            UpdatePreferredRowHeights();
            LayoutRebuilder.ForceRebuildLayoutImmediate(commandPanel);
            commandPanel.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,
                Mathf.Min(maximumHeight, LayoutUtility.GetPreferredHeight(commandPanel)));
            LayoutRebuilder.ForceRebuildLayoutImmediate(commandPanel);
            SizeCentralPanels();
        }

        private void ConfigurePanelContents()
        {
            if (!IsHorizontalPage && !IsBagPage) return;
            Transform info = panels.information;
            var help = helpText.transform.parent.parent;
            PlaceInLayout(actorText.transform, info, 4);
            PlaceInLayout(instructionText.transform, info, 5);
            PlaceInLayout(optionsScrollRect.transform, IsBagPage ? info : selectionRoot.transform, 6);
            PlaceInLayout(help, IsBagPage ? selectionRoot.transform : info, 7);
            var optionsLayout = optionsScrollRect.GetComponent<LayoutElement>();
            optionsLayout.minHeight = 0; optionsLayout.preferredHeight = IsBagPage ? 280 : 96;
            optionsLayout.flexibleHeight = IsBagPage ? 1 : 0;
            var helpLayout = help.GetComponent<LayoutElement>(); helpLayout.flexibleHeight = 0;
        }

        private static void PlaceInLayout(Transform item, Transform parent, int index)
        {
            if (item.parent != parent) { item.SetParent(parent, false); ((RectTransform)item).anchoredPosition = Vector2.zero; }
            item.SetSiblingIndex(Mathf.Min(index, parent.childCount - 1));
            var element = item.GetComponent<LayoutElement>(); if (element != null) element.ignoreLayout = false;
        }

        private void SizeCentralPanels()
        {
            var bounds = ((RectTransform)root.transform).rect;
            float low = commandPanel.rect.height / Mathf.Max(1, bounds.height) + .018f;
            foreach (var rect in new[] { panels.information, panels.inspection })
            {
                rect.anchorMin = new Vector2(partyContent.anchorMax.x + .012f, low);
                rect.anchorMax = new Vector2(enemyContent.anchorMin.x - .012f, .9f);
                rect.pivot = new Vector2(.5f, 0);
                rect.offsetMin = rect.offsetMax = Vector2.zero;
            }
            LayoutRebuilder.ForceRebuildLayoutImmediate(panels.information);
            if (!IsBagPage)
            {
                float available = panels.information.rect.height;
                float preferred = LayoutUtility.GetPreferredHeight(panels.information);
                panels.information.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, Mathf.Min(available, preferred));
            }
        }

        private void UpdatePreferredRowHeights()
        {
            actorText.gameObject.SetActive(!string.IsNullOrWhiteSpace(actorText.text));
            instructionText.gameObject.SetActive(!string.IsNullOrWhiteSpace(instructionText.text));
            var actorLayout = actorText.GetComponent<LayoutElement>();
            var instructionLayout = instructionText.GetComponent<LayoutElement>();
            var warningLayout = warningText.GetComponent<LayoutElement>();
            if (actorLayout != null) actorLayout.preferredHeight = Mathf.Max(36, actorText.preferredHeight + 4);
            if (instructionLayout != null) instructionLayout.preferredHeight = Mathf.Clamp(instructionText.preferredHeight + 4, 34, 104);
            if (warningLayout != null) warningLayout.preferredHeight = warningText.preferredHeight + 4;
            var helpLayout = helpText.transform.parent.parent.GetComponent<LayoutElement>();
            if (helpLayout != null) helpLayout.preferredHeight = Mathf.Clamp(helpText.preferredHeight, 24, IsBagPage ? 120 : 260);
            LayoutRebuilder.MarkLayoutForRebuild((RectTransform)selectionRoot.transform);
        }
    }
}
