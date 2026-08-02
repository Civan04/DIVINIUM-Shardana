using UnityEngine;
using UnityEngine.UI;

namespace DiviniumShardana.Investigation
{
    [DisallowMultipleComponent]
    public sealed class InvestigationView : MonoBehaviour
    {
        [Header("Root")]
        public GameObject root;
        public Canvas canvas;
        public CanvasGroup rootGroup;
        public Text screenTitleText;
        public Text caseTitleText;
        public Text caseDescriptionText;
        public Text caseStatusText;
        public Button closeButton;
        public Text closeButtonLabel;

        [Header("Clues")]
        public Text cluesTitleText;
        public ScrollRect clueScrollRect;
        public RectTransform clueContent;
        public InvestigationListButtonView clueTemplate;

        [Header("Clue Detail")]
        public Text clueDetailTitleText;
        public Text clueNameText;
        public Text clueSourceText;
        public Text clueDescriptionText;

        [Header("Hypotheses")]
        public Text hypothesesTitleText;
        public Text hypothesesHelpText;
        public ScrollRect hypothesisScrollRect;
        public RectTransform hypothesisContent;
        public InvestigationListButtonView hypothesisTemplate;
        public Text feedbackText;

        public bool HasCoreReferences =>
            root != null &&
            canvas != null &&
            rootGroup != null &&
            screenTitleText != null &&
            caseTitleText != null &&
            caseDescriptionText != null &&
            caseStatusText != null &&
            closeButton != null &&
            closeButtonLabel != null &&
            cluesTitleText != null &&
            clueScrollRect != null &&
            clueContent != null &&
            clueTemplate != null &&
            clueTemplate.HasCoreReferences &&
            clueDetailTitleText != null &&
            clueNameText != null &&
            clueSourceText != null &&
            clueDescriptionText != null &&
            hypothesesTitleText != null &&
            hypothesesHelpText != null &&
            hypothesisScrollRect != null &&
            hypothesisContent != null &&
            hypothesisTemplate != null &&
            hypothesisTemplate.HasCoreReferences &&
            feedbackText != null;

        public void SetVisibleImmediate(bool visible)
        {
            if (root != null)
            {
                root.SetActive(visible);
            }
            if (rootGroup != null)
            {
                rootGroup.alpha = visible ? 1f : 0f;
                rootGroup.interactable = visible;
                rootGroup.blocksRaycasts = visible;
            }
        }
    }
}
