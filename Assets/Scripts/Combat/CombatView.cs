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

        [Header("Presentation")]
        public CombatPresentationPlayer presentationPlayer;

        public bool HasCoreReferences =>
            commandPanel != null && battlefieldBounds != null && stageBounds != null && eventText != null &&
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
            combatantCardTemplate != null &&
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
            presentationPlayer != null &&
            presentationPlayer.HasCoreReferences;

        public void SetVisibleImmediate(bool visible)
        {
            if (!visible)
                foreach (var slot in partyStageSlots.Concat(enemyStageSlots))
                    if (slot != null) slot.gameObject.SetActive(false);
            if (root != null)
            {
                root.SetActive(visible);
            }
        }

        public void SetCommandLayout(bool preview, bool resolving, bool result)
        {
            var viewport = GetComponent<Canvas>().pixelRect;
            compact = viewport.width < 1000 || viewport.height < 650;
            float split = expandedTutorial ? (compact ? compactTutorialCommandHeight : tutorialCommandHeight) : (compact ? compactCommandHeight : commandHeight);
            battlefieldBounds.anchorMin = new Vector2(0, split);
            battlefieldBounds.anchorMax = Vector2.one;
            commandPanel.anchorMax = new Vector2(.98f, split);
            optionsScrollRect.gameObject.SetActive(!preview && !resolving && !result);
            eventText.gameObject.SetActive(resolving);
            helpText.fontSize = compact ? 21 : 22;
            instructionText.fontSize = compact ? 21 : 22;
            actorText.fontSize = compact ? 24 : 22;
            helpText.transform.parent.parent.gameObject.SetActive(!preview && !resolving && !result);
            RefreshCommandSizing();
            var timeline = timelineContent.GetComponent<GridLayoutGroup>();
            if (timeline != null)
                timeline.cellSize = new Vector2(Mathf.Max(1, (timelineContent.rect.width - timeline.spacing.x * 3) / 4), timeline.cellSize.y);
        }

        public void LayoutCombatants(IReadOnlyList<CombatantCardView> cards, IReadOnlyList<CombatantState> actors, CombatantState current)
        {
            foreach (CombatSide side in new[] { CombatSide.Party, CombatSide.Enemy })
            {
                var sideActors = actors.Where(a => a.Side == side).ToArray();
                var slots = side == CombatSide.Party ? partyStageSlots : enemyStageSlots;
                for (int unused = sideActors.Length; unused < slots.Length; unused++) slots[unused].gameObject.SetActive(false);
                for (int i = 0; i < sideActors.Length && i < slots.Length; i++)
                {
                    var actor = sideActors[i];
                    var card = cards.First(c => c.RuntimeId == actor.RuntimeId);
                    float y = sideActors.Length == 1 ? .5f : 1 - (i + .5f) / sideActors.Length;
                    var rect = card.RectTransform;
                    rect.anchorMin = rect.anchorMax = new Vector2(.5f, y);
                    rect.pivot = new Vector2(.5f, .5f); rect.anchoredPosition = Vector2.zero;
                    rect.sizeDelta = new Vector2(((RectTransform)rect.parent).rect.width,
                        Mathf.Min(132, battlefieldBounds.rect.height / Mathf.Max(2, sideActors.Length) - 2));
                    var profile = fighterVisuals.FirstOrDefault(v => v.characterId == actor.DefinitionId)?.sprites;
                    Sprite sprite = (profile != null ? profile.Sample(PlayerSpriteDirection.Front, false, false, 0) : null) ?? fallbackFighterSprite;
                    var stage = slots[i];
                    stage.Apply(actor, sprite, actor == current);
                    var stageRect = (RectTransform)stage.transform;
                    float x = side == CombatSide.Party ? .34f : .66f;
                    if (sideActors.Length > 2) x += (i % 2 == 0 ? -.045f : .045f);
                    float stageY = sideActors.Length <= 2 ? .5f + (sideActors.Length == 2 ? (i == 0 ? .12f : -.12f) : 0) : (i < 2 ? .7f : .3f);
                    if (automaticStagePositions)
                    {
                        stageRect.anchorMin = stageRect.anchorMax = new Vector2(x, stageY);
                        stageRect.anchoredPosition = Vector2.zero;
                    }
                    card.AttachStage(stage);
                }
            }
        }

        public void HighlightTarget(string id)
        {
            foreach (var slot in partyStageSlots.Concat(enemyStageSlots))
                slot.selectionMarker.enabled = slot.gameObject.activeSelf && slot.RuntimeId == id;
        }

        public void RefreshCommandSizing()
        {
            var actorLayout = actorText.GetComponent<LayoutElement>();
            var instructionLayout = instructionText.GetComponent<LayoutElement>();
            var warningLayout = warningText.GetComponent<LayoutElement>();
            if (actorLayout != null) actorLayout.preferredHeight = Mathf.Max(36, actorText.preferredHeight + 4);
            if (instructionLayout != null) instructionLayout.preferredHeight = Mathf.Clamp(instructionText.preferredHeight + 4, 34, 104);
            if (warningLayout != null) warningLayout.preferredHeight = warningText.preferredHeight + 4;
            var helpLayout = helpText.transform.parent.parent.GetComponent<LayoutElement>();
            if (helpLayout != null) helpLayout.preferredHeight = expandedTutorial ? 72 : 44;
            LayoutRebuilder.MarkLayoutForRebuild((RectTransform)selectionRoot.transform);
        }
    }
}
