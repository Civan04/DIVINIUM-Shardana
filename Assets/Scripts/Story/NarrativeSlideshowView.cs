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

        [Header("Optional World Overlay")]
        public Image overlayLogo;
        public Graphic[] overlayHiddenGraphics;
        [Min(1)] public int overlayActionFontSize = 40;
        private bool[] overlayDefaultEnabled;
        private Vector3Int continueFontDefaults;
        private Vector3Int skipFontDefaults;
        private Vector4 continueLabelOffsets;
        private Vector4 skipLabelOffsets;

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

        public void SetWorldOverlay(bool enabled, Sprite logo = null, bool showError = false)
        {
            SetActionFont(continueLabel, enabled, ref continueFontDefaults, ref continueLabelOffsets);
            SetActionFont(skipLabel, enabled, ref skipFontDefaults, ref skipLabelOffsets);
            if (overlayHiddenGraphics != null)
            {
                if (overlayDefaultEnabled == null)
                {
                    overlayDefaultEnabled = new bool[overlayHiddenGraphics.Length];
                    for (int i = 0; i < overlayHiddenGraphics.Length; i++)
                        overlayDefaultEnabled[i] = overlayHiddenGraphics[i] != null && overlayHiddenGraphics[i].enabled;
                }
                for (int i = 0; i < overlayHiddenGraphics.Length; i++)
                    if (overlayHiddenGraphics[i] != null)
                        overlayHiddenGraphics[i].enabled = !enabled && overlayDefaultEnabled[i];
            }
            if (overlayLogo != null)
            {
                overlayLogo.sprite = logo;
                overlayLogo.gameObject.SetActive(enabled && logo != null);
            }
            if (bodyText != null) bodyText.enabled = !enabled || showError;
            if (subtitleBackground != null) subtitleBackground.enabled = !enabled || showError;
        }

        private void SetActionFont(Text label, bool overlay, ref Vector3Int defaults, ref Vector4 offsets)
        {
            if (label == null) return;
            if (defaults.x == 0)
            {
                defaults = new Vector3Int(label.fontSize, label.resizeTextMinSize, label.resizeTextMaxSize);
                offsets = new Vector4(label.rectTransform.offsetMin.x, label.rectTransform.offsetMin.y,
                    label.rectTransform.offsetMax.x, label.rectTransform.offsetMax.y);
            }
            label.fontSize = overlay ? overlayActionFontSize : defaults.x;
            label.resizeTextMinSize = overlay ? Mathf.Min(16, overlayActionFontSize) : defaults.y;
            label.resizeTextMaxSize = overlay ? overlayActionFontSize : defaults.z;
            label.rectTransform.offsetMin = new Vector2(offsets.x + (overlay ? 12f : 0f), offsets.y);
            label.rectTransform.offsetMax = new Vector2(offsets.z - (overlay ? 12f : 0f), offsets.w);
        }
    }
}
