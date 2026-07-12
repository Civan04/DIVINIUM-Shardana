using UnityEngine;
using UnityEngine.UI;

namespace DiviniumShardana.UI
{
    [DisallowMultipleComponent]
    public sealed class LoadingScreenView : MonoBehaviour
    {
        [SerializeField] private Canvas canvas;
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private Text titleText;
        [SerializeField] private Text progressText;
        [SerializeField] private Text tipText;
        [SerializeField] private RectTransform progressFill;

        public Canvas Canvas => canvas;
        public CanvasGroup CanvasGroup => canvasGroup;
        public Text TitleText => titleText;
        public Text ProgressText => progressText;
        public Text TipText => tipText;
        public RectTransform ProgressFill => progressFill;

        public bool HasCoreReferences =>
            canvas != null && canvasGroup != null && titleText != null && progressText != null &&
            tipText != null && progressFill != null;

        public void Configure(
            Canvas configuredCanvas,
            CanvasGroup configuredCanvasGroup,
            Text configuredTitleText,
            Text configuredProgressText,
            Text configuredTipText,
            RectTransform configuredProgressFill)
        {
            canvas = configuredCanvas;
            canvasGroup = configuredCanvasGroup;
            titleText = configuredTitleText;
            progressText = configuredProgressText;
            tipText = configuredTipText;
            progressFill = configuredProgressFill;
        }

        public void SetVisibleImmediate(bool visible)
        {
            if (visible)
            {
                gameObject.SetActive(true);
            }

            canvas.enabled = visible;
            canvasGroup.alpha = visible ? 1f : 0f;
            canvasGroup.interactable = false;
            canvasGroup.blocksRaycasts = visible;

            if (!visible)
            {
                gameObject.SetActive(false);
            }
        }
    }
}
