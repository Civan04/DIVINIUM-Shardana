using UnityEngine;
using UnityEngine.UI;
using DiviniumShardana.Settings;

namespace DiviniumShardana.Story
{
    [DisallowMultipleComponent]
    public sealed class NarrativeSlideshowView : MonoBehaviour
    {
        [Header("Root")]
        public GameObject root;
        public Canvas canvas;
        public CanvasGroup rootGroup;
        public CanvasGroup slideGroup;

        [Header("Slide")]
        public Image backgroundImage;
        public Text chapterText;
        public Text titleText;
        public Text bodyText;
        public Image subtitleBackground;
        public Text progressText;

        [Header("Actions")]
        public Button continueButton;
        public Text continueLabel;
        public Button skipButton;
        public Text skipLabel;

        public bool HasCoreReferences =>
            root != null &&
            canvas != null &&
            rootGroup != null &&
            slideGroup != null &&
            backgroundImage != null &&
            chapterText != null &&
            titleText != null &&
            bodyText != null &&
            subtitleBackground != null &&
            progressText != null &&
            continueButton != null &&
            continueLabel != null &&
            skipButton != null &&
            skipLabel != null;

        private int baseBodyFontSize;
        private int baseBodyMinimumSize;
        private int baseBodyMaximumSize;
        private Color baseBodyColor;
        private Color baseSubtitleBackgroundColor;

        private void Awake()
        {
            CaptureAccessibilityDefaults();
        }

        private void OnEnable()
        {
            GameSettingsStore.SettingsSaved += HandleSettingsSaved;
            ApplySubtitleAccessibility(GameSettingsStore.Load());
        }

        private void OnDisable()
        {
            GameSettingsStore.SettingsSaved -= HandleSettingsSaved;
        }

        public void ApplySubtitleAccessibility(GameSettingsData settings)
        {
            if (settings == null || bodyText == null ||
                subtitleBackground == null)
            {
                return;
            }

            CaptureAccessibilityDefaults();
            float scale = GameSettingsStore.GetSubtitleScale(
                settings.subtitleSizeIndex);
            bodyText.fontSize = Mathf.Max(
                1,
                Mathf.RoundToInt(baseBodyFontSize * scale));
            bodyText.resizeTextMinSize = Mathf.Max(
                1,
                Mathf.RoundToInt(baseBodyMinimumSize * scale));
            bodyText.resizeTextMaxSize = Mathf.Max(
                bodyText.resizeTextMinSize,
                Mathf.RoundToInt(baseBodyMaximumSize * scale));
            bodyText.color = settings.highContrast
                ? Color.white
                : baseBodyColor;

            Color backgroundColor = baseSubtitleBackgroundColor;
            backgroundColor.a = GameSettingsStore
                .GetSubtitleBackgroundAlpha(
                    settings.subtitleBackgroundIndex);
            subtitleBackground.color = backgroundColor;
        }

        private void HandleSettingsSaved(GameSettingsData settings)
        {
            ApplySubtitleAccessibility(settings);
        }

        private void CaptureAccessibilityDefaults()
        {
            if (baseBodyFontSize <= 0 && bodyText != null)
            {
                baseBodyFontSize = bodyText.fontSize;
                baseBodyMinimumSize = bodyText.resizeTextMinSize;
                baseBodyMaximumSize = bodyText.resizeTextMaxSize;
                baseBodyColor = bodyText.color;
            }
            if (baseSubtitleBackgroundColor.a <= 0f &&
                subtitleBackground != null)
            {
                baseSubtitleBackgroundColor = subtitleBackground.color;
            }
        }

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
