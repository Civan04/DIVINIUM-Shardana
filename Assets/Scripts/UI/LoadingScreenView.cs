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
        [SerializeField] private CanvasGroup contentGroup;
        [SerializeField] private Image spiralImage;
        [SerializeField] private CanvasGroup spiralGroup;
        private Vector2 restingTipSize;
        private int restingTipMaximum;
        private int restingTipMinimum;
        private int restingProgressFont;
        private float restingProgressHeight;

        public Canvas Canvas => canvas;
        public CanvasGroup CanvasGroup => canvasGroup;
        public Text TitleText => titleText;
        public Text ProgressText => progressText;
        public Text TipText => tipText;
        public RectTransform ProgressFill => progressFill;
        public CanvasGroup ContentGroup => contentGroup;
        public Image SpiralImage => spiralImage;
        public CanvasGroup SpiralGroup => spiralGroup;
        public RectTransform SpiralTransform => spiralImage != null
            ? spiralImage.rectTransform
            : null;

        public bool HasCoreReferences =>
            canvas != null && canvasGroup != null && titleText != null && progressText != null &&
            tipText != null && progressFill != null && contentGroup != null &&
            spiralImage != null && spiralGroup != null;

        public void Configure(
            Canvas configuredCanvas,
            CanvasGroup configuredCanvasGroup,
            Text configuredTitleText,
            Text configuredProgressText,
            Text configuredTipText,
            RectTransform configuredProgressFill,
            CanvasGroup configuredContentGroup,
            Image configuredSpiralImage,
            CanvasGroup configuredSpiralGroup)
        {
            canvas = configuredCanvas;
            canvasGroup = configuredCanvasGroup;
            titleText = configuredTitleText;
            progressText = configuredProgressText;
            tipText = configuredTipText;
            progressFill = configuredProgressFill;
            contentGroup = configuredContentGroup;
            spiralImage = configuredSpiralImage;
            spiralGroup = configuredSpiralGroup;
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
            if (visible) RefreshTipLayout();

            if (!visible)
            {
                gameObject.SetActive(false);
            }
        }

        private void LateUpdate() => RefreshTipLayout();

        public void RefreshTipLayout()
        {
            if (canvas == null || tipText == null) return;
            if (restingTipMaximum == 0)
            {
                restingTipSize = tipText.rectTransform.sizeDelta;
                restingTipMaximum = tipText.resizeTextMaxSize;
                restingTipMinimum = tipText.resizeTextMinSize;
            }
            float scale = Mathf.Max(.01f, canvas.scaleFactor);
            int minimum = Mathf.Max(restingTipMinimum, Mathf.CeilToInt(14f / scale));
            tipText.resizeTextMinSize = minimum;
            tipText.resizeTextMaxSize = Mathf.Max(restingTipMaximum, minimum);
            bool compact = canvas.pixelRect.width < 960 || canvas.pixelRect.height < 600;
            tipText.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, compact
                ? Mathf.Min(1440, Mathf.Max(restingTipSize.x, (canvas.pixelRect.width - 64) / scale)) : restingTipSize.x);
            tipText.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, compact ? 168 : restingTipSize.y);
            if (progressText != null)
            {
                if (restingProgressFont == 0)
                {
                    restingProgressFont = progressText.fontSize;
                    restingProgressHeight = progressText.rectTransform.rect.height;
                }
                progressText.fontSize = Mathf.Max(restingProgressFont, Mathf.CeilToInt(14f / scale));
                progressText.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,
                    Mathf.Max(restingProgressHeight, progressText.fontSize * 1.4f));
            }
        }
    }
}
