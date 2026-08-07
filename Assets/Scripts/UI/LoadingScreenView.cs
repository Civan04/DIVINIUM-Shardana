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

            if (!visible)
            {
                gameObject.SetActive(false);
            }
        }
    }
}
