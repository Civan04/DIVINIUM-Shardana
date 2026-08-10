using UnityEngine;
using UnityEngine.UI;

namespace DiviniumShardana.Combat
{
    [DisallowMultipleComponent]
    public sealed class CombatView : MonoBehaviour
    {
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
            if (root != null)
            {
                root.SetActive(visible);
            }
        }
    }
}
