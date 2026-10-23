using UnityEngine;
using UnityEngine.UI;
using DiviniumShardana.Settings;
using UnityEngine.Serialization;
using DiviniumShardana.Gameplay;
using DiviniumShardana.UI;
using UnityEngine.InputSystem;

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
        [FormerlySerializedAs("titleText")] public Text speakerNameText;
        public Text bodyText;
        public Image subtitleBackground;
        public Graphic illustrationVeil;

        [Header("Optional World Overlay")]
        public Image overlayLogo;
        public Graphic[] overlayHiddenGraphics;
        [Min(1)] public int overlayActionFontSize = 40;
        private bool[] overlayDefaultEnabled;
        private Vector3Int continueFontDefaults;
        private Vector3Int skipFontDefaults;
        private Vector4 continueLabelOffsets;
        private Vector4 skipLabelOffsets;
        private Image closingBackdrop;
        private Color previousBackdropColor;
        private bool dialogueOverWorld;
        private Color authoredBackdropColor;
        private FontStyle? authoredBodyStyle;
        private bool thoughtPresentation;

        public void SetWorldDialogue(bool enabled)
        {
            var backdrop = root != null ? root.GetComponent<Image>() : null;
            if (backdrop != null && dialogueOverWorld != enabled)
            {
                if (enabled) authoredBackdropColor = backdrop.color;
                backdrop.color = enabled ? Color.clear : authoredBackdropColor;
            }
            dialogueOverWorld = enabled;
            RefreshDialogueFrame();
            previousCanvasScale = -1f;
            if (illustrationVeil != null) illustrationVeil.gameObject.SetActive(!enabled);
        }

        public void SetContent(string speaker, string body, bool innerThought = false)
        {
            authoredBodyStyle ??= bodyText.fontStyle;
            if (thoughtPresentation != innerThought) previousCanvasScale = -1f;
            thoughtPresentation = innerThought;
            bodyText.fontStyle = innerThought ? FontStyle.Italic : authoredBodyStyle.Value;
            speakerNameText.text = speaker ?? string.Empty;
            speakerNameText.gameObject.SetActive(!string.IsNullOrWhiteSpace(speaker));
            bodyText.text = body ?? string.Empty;
            RefreshDialogueFrame();
            previousCanvasScale = -1f;
        }

        private bool UsesDialogueBox => dialogueOverWorld || (speakerNameText != null && !string.IsNullOrWhiteSpace(speakerNameText.text));
        public GameObject dialogueFrame;

        private void RefreshDialogueFrame()
        {
            bool boxed = (UsesDialogueBox || frameNarration) && !worldOverlayEnabled;
            if (dialogueFrame != null) dialogueFrame.SetActive(boxed);
            if (subtitleBackground == null || baseSubtitleBackgroundColor.a <= 0f) return;
            Color color = boxed ? DiviniumShardana.UI.DiviniumUiPalette.Abyss(this) : baseSubtitleBackgroundColor;
            color.a = subtitleBackground.color.a;
            subtitleBackground.color = color;
        }

        public bool HasBlackBackdrop => root != null && root.GetComponent<Image>() != null;

        public void SetClosingBlack(bool enabled)
        {
            if (enabled)
            {
                if (closingBackdrop != null || !HasBlackBackdrop) return;
                closingBackdrop = root.GetComponent<Image>();
                previousBackdropColor = closingBackdrop.color;
                closingBackdrop.color = Color.black;
            }
            else if (closingBackdrop != null)
            {
                closingBackdrop.color = previousBackdropColor;
                closingBackdrop = null;
            }
        }

        [Header("Actions")]
        public Button continueButton;
        public Text continueLabel;
        public Button skipButton;
        public Text skipLabel;
        public InputGlyphDisplay skipGlyph;
        public bool frameNarration;
        public CompactLayoutElement[] narrationLayout = new CompactLayoutElement[0];
        public CompactLayoutElement[] compactNarrationLayout = new CompactLayoutElement[0];
        [Min(.15f)] public float advanceBlinkPeriod = .6f;

        [Header("Small Screen Readability")]
        public bool responsiveLayout = true;
        [Min(1f)] public float compactBelowWidth = 960f;
        [Min(1f)] public float compactBelowHeight = 600f;
        [Min(1f)] public float minimumBodyPixels = 14f;
        [Min(1f)] public float minimumLabelPixels = 12f;
        public CompactLayoutElement[] compactLayout = new CompactLayoutElement[0];
        public CompactLayoutElement[] thoughtLayout = new CompactLayoutElement[0];
        public CompactLayoutElement[] compactThoughtLayout = new CompactLayoutElement[0];
        public CompactLayoutElement[] worldDialogueLayout = new CompactLayoutElement[0];
        public CompactLayoutElement[] compactWorldDialogueLayout = new CompactLayoutElement[0];

        [System.Serializable]
        public sealed class CompactLayoutElement
        {
            public RectTransform target;
            public Vector2 anchorMin;
            public Vector2 anchorMax;
            private bool captured;
            private Vector2 originalAnchorMin;
            private Vector2 originalAnchorMax;
            private Vector2 originalOffsetMin;
            private Vector2 originalOffsetMax;

            public void Apply(bool compact)
            {
                if (target == null) return;
                if (!captured)
                {
                    originalAnchorMin = target.anchorMin;
                    originalAnchorMax = target.anchorMax;
                    originalOffsetMin = target.offsetMin;
                    originalOffsetMax = target.offsetMax;
                    captured = true;
                }
                target.anchorMin = compact ? anchorMin : originalAnchorMin;
                target.anchorMax = compact ? anchorMax : originalAnchorMax;
                target.offsetMin = compact ? Vector2.zero : originalOffsetMin;
                target.offsetMax = compact ? Vector2.zero : originalOffsetMax;
            }
        }

        public bool HasCoreReferences =>
            root != null &&
            canvas != null &&
            rootGroup != null &&
            slideGroup != null &&
            backgroundImage != null &&
            speakerNameText != null &&
            bodyText != null &&
            subtitleBackground != null &&
            continueButton != null &&
            continueLabel != null &&
            skipButton != null &&
            skipLabel != null;

        private int baseBodyFontSize;
        private int baseBodyMinimumSize;
        private int baseBodyMaximumSize;
        private Color baseBodyColor;
        private Color baseSubtitleBackgroundColor;
        private Text[] responsiveTexts;
        private Vector3Int[] originalFonts;
        private float subtitleScale = 1f;
        private float previousCanvasScale = -1f;
        private Vector2 previousViewport;
        private bool worldOverlayEnabled;
        private bool previousCompact;
        private bool previousResponsive;

        private void Awake()
        {
            CaptureAccessibilityDefaults();
            CaptureResponsiveDefaults();
        }

        private void OnEnable()
        {
            GameSettingsStore.SettingsSaved += HandleSettingsSaved;
            Canvas.willRenderCanvases += RefreshResponsiveLayout;
            ApplySubtitleAccessibility(GameSettingsStore.Load());
        }

        private void OnDisable()
        {
            GameSettingsStore.SettingsSaved -= HandleSettingsSaved;
            Canvas.willRenderCanvases -= RefreshResponsiveLayout;
        }

        private void LateUpdate()
        {
            if (continueLabel != null && frameNarration)
                continueLabel.enabled = continueButton != null && continueButton.gameObject.activeInHierarchy &&
                    continueButton.interactable && (GameSettingsStore.ReduceMotion ||
                    Time.unscaledTime % (advanceBlinkPeriod * 2) < advanceBlinkPeriod);
            if (skipGlyph == null) return;
            bool gamepad = PlayerInputReader.LastInputWasGamepadGlobally;
            var cancel = InputSystem.actions?.FindAction("UI/Cancel", false);
            string path = gamepad ? "<Gamepad>/buttonEast" : "<Keyboard>/escape";
            if (cancel != null)
                foreach (var control in cancel.controls)
                    if (gamepad ? control.device is Gamepad : control.device is Keyboard)
                    { path = control.path; break; }
            skipGlyph.SetControlPath(path, gamepad ? "B" : "Esc");
        }

        private void OnValidate()
        {
            previousCanvasScale = -1f;
        }

        public void ApplySubtitleAccessibility(GameSettingsData settings)
        {
            if (settings == null || bodyText == null ||
                subtitleBackground == null)
            {
                return;
            }

            CaptureAccessibilityDefaults();
            CaptureResponsiveDefaults();
            float scale = GameSettingsStore.GetSubtitleScale(
                settings.subtitleSizeIndex);
            subtitleScale = scale;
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

            Color backgroundColor = (UsesDialogueBox || frameNarration) && !worldOverlayEnabled
                ? DiviniumShardana.UI.DiviniumUiPalette.Abyss(this) : baseSubtitleBackgroundColor;
            backgroundColor.a = GameSettingsStore
                .GetSubtitleBackgroundAlpha(
                    settings.subtitleBackgroundIndex);
            subtitleBackground.color = backgroundColor;
            previousCanvasScale = -1f;
            RefreshResponsiveLayout();
        }

        private void CaptureResponsiveDefaults()
        {
            if (responsiveTexts != null || !HasCoreReferences) return;
            SetActionFont(continueLabel, false, ref continueFontDefaults, ref continueLabelOffsets);
            SetActionFont(skipLabel, false, ref skipFontDefaults, ref skipLabelOffsets);
            responsiveTexts = new[] { bodyText, speakerNameText, continueLabel, skipLabel };
            originalFonts = new Vector3Int[responsiveTexts.Length];
            for (int i = 0; i < responsiveTexts.Length; i++)
            {
                Text text = responsiveTexts[i];
                originalFonts[i] = new Vector3Int(text.fontSize, text.resizeTextMinSize, text.resizeTextMaxSize);
            }
        }

        public void RefreshResponsiveLayout()
        {
            if (!HasCoreReferences || !root.activeInHierarchy) return;
            CaptureResponsiveDefaults();
            float canvasScale = Mathf.Max(.01f, canvas.scaleFactor);
            Vector2 viewport = canvas.pixelRect.size;
            bool compact = responsiveLayout && (viewport.x < compactBelowWidth || viewport.y < compactBelowHeight);
            if (Mathf.Approximately(previousCanvasScale, canvasScale) && previousViewport == viewport &&
                previousCompact == compact && previousResponsive == responsiveLayout) return;
            previousCanvasScale = canvasScale;
            previousViewport = viewport;
            previousCompact = compact;
            previousResponsive = responsiveLayout;
            if (compactLayout != null)
                foreach (var element in compactLayout) element?.Apply(compact && !worldOverlayEnabled);
            if (frameNarration && responsiveLayout && !UsesDialogueBox && !worldOverlayEnabled)
                foreach (var element in compact ? compactNarrationLayout : narrationLayout)
                {
                    if (element?.target == null) continue;
                    element.target.anchorMin = element.anchorMin; element.target.anchorMax = element.anchorMax;
                    element.target.offsetMin = element.target.offsetMax = Vector2.zero;
                }
            if (UsesDialogueBox && !worldOverlayEnabled)
                foreach (var element in thoughtPresentation
                    ? (compact ? compactThoughtLayout : thoughtLayout)
                    : (compact ? compactWorldDialogueLayout : worldDialogueLayout))
                {
                    if (element?.target == null) continue;
                    element.target.anchorMin = element.anchorMin;
                    element.target.anchorMax = element.anchorMax;
                    element.target.offsetMin = element.target.offsetMax = Vector2.zero;
                }
            for (int i = 0; i < responsiveTexts.Length; i++)
            {
                Text text = responsiveTexts[i];
                Vector3Int fonts = originalFonts[i];
                bool body = text == bodyText;
                if (worldOverlayEnabled && (text == continueLabel || text == skipLabel))
                    fonts = new Vector3Int(overlayActionFontSize, Mathf.Min(16, overlayActionFontSize), overlayActionFontSize);
                float multiplier = body ? subtitleScale : 1f;
                // Font sizes are canvas units; enforce the minimum in actual viewport pixels, not reference-resolution units.
                int minimum = responsiveLayout ? Mathf.CeilToInt((body ? minimumBodyPixels * subtitleScale : minimumLabelPixels) / canvasScale) : 1;
                text.fontSize = Mathf.Max(minimum, Mathf.RoundToInt(fonts.x * multiplier));
                text.resizeTextMinSize = Mathf.Max(minimum, Mathf.RoundToInt(fonts.y * multiplier));
                text.resizeTextMaxSize = Mathf.Max(text.resizeTextMinSize, Mathf.RoundToInt(fonts.z * multiplier));
            }
            if (UsesDialogueBox && !worldOverlayEnabled) FitDialogueBox(canvasScale, viewport);
            else if (frameNarration && responsiveLayout && !worldOverlayEnabled) FitNarrationBox(canvasScale, viewport, compact);
        }

        private void FitNarrationBox(float canvasScale, Vector2 viewport, bool compact)
        {
            float height = viewport.y / canvasScale;
            var body = bodyText.rectTransform;
            float width = viewport.x / canvasScale * (body.anchorMax.x - body.anchorMin.x);
            var settings = bodyText.GetGenerationSettings(new Vector2(width, 0f)); settings.resizeTextForBestFit = false;
            float preferred = bodyText.cachedTextGeneratorForLayout.GetPreferredHeight(bodyText.text, settings) /
                bodyText.pixelsPerUnit / height;
            float top = Mathf.Clamp(body.anchorMin.y + Mathf.Max(preferred, bodyText.fontSize * 1.4f / height) + .055f, .28f, .75f);
            subtitleBackground.rectTransform.anchorMax = new Vector2(subtitleBackground.rectTransform.anchorMax.x, top);
            body.anchorMax = new Vector2(body.anchorMax.x, top - .025f);
            if (compact) backgroundImage.rectTransform.anchorMin = new Vector2(0, top + .02f);
        }

        private void FitDialogueBox(float canvasScale, Vector2 viewport)
        {
            float height = viewport.y / canvasScale;
            var body = bodyText.rectTransform;
            float width = viewport.x / canvasScale * (body.anchorMax.x - body.anchorMin.x);
            var settings = bodyText.GetGenerationSettings(new Vector2(width, 0f));
            settings.resizeTextForBestFit = false;
            float textHeight = bodyText.cachedTextGeneratorForLayout.GetPreferredHeight(bodyText.text, settings) / bodyText.pixelsPerUnit / height;
            float nameHeight = Mathf.Max(.04f, speakerNameText.fontSize * 1.3f / height);
            float bodyHeight = Mathf.Max(textHeight, bodyText.fontSize * 1.3f / height) + .01f;
            float top = Mathf.Clamp(body.anchorMin.y + bodyHeight + nameHeight + .055f, thoughtPresentation ? .25f : .28f, .75f);
            var background = subtitleBackground.rectTransform;
            background.anchorMax = new Vector2(background.anchorMax.x, top);
            var name = speakerNameText.rectTransform;
            name.anchorMax = new Vector2(name.anchorMax.x, top - .02f);
            name.anchorMin = new Vector2(name.anchorMin.x, top - .02f - nameHeight);
            body.anchorMax = new Vector2(body.anchorMax.x, name.anchorMin.y - .015f);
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
            if (!visible) { SetClosingBlack(false); SetWorldDialogue(false); }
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
            if (visible) RefreshResponsiveLayout();
        }

        public void SetWorldOverlay(bool enabled, Sprite logo = null, bool showError = false)
        {
            CaptureResponsiveDefaults();
            worldOverlayEnabled = enabled;
            RefreshDialogueFrame();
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
            previousCanvasScale = -1f;
            RefreshResponsiveLayout();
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
