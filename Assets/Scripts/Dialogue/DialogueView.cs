using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using System;
using DiviniumShardana.Settings;
using DiviniumShardana.UI;

namespace DiviniumShardana.Dialogue
{
    [DisallowMultipleComponent]
    public sealed class DialogueView : MonoBehaviour
    {
        private static readonly Color LitPortraitColor = Color.white;
        private static readonly Color ShadowPortraitColor = new Color(0.32f, 0.34f, 0.38f, 1f);

        [Header("Root")]
        [SerializeField] private Canvas canvas;
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private GameObject visualNovelRoot;
        [SerializeField] private Image backgroundImage;
        [SerializeField] private Image leftPortrait;
        [SerializeField] private Image rightPortrait;
        [SerializeField] private GameObject presentationContent;
        [SerializeField] private GameObject sceneShade;
        [SerializeField] private Image transitionCurtain;
        private bool blackBackdrop;

        [Header("Dialogue")]
        [SerializeField] private Text speakerNameText;
        [SerializeField] private Text lineText;
        [SerializeField] private Image subtitleBackground;
        [SerializeField] private Button advanceButton;
        [SerializeField] private GameObject choicesRoot;
        [SerializeField] private DialogueChoiceButtonView[] choices;

        [Header("Tools")]
        [SerializeField] private Button autoPlayButton;
        [SerializeField] private Text autoPlayLabel;
        [SerializeField] private Image autoPlayBackground;
        [SerializeField] private Button fastForwardButton;
        [SerializeField] private Text fastForwardLabel;
        [SerializeField] private Image fastForwardBackground;
        [SerializeField] private Button logButton;
        [SerializeField] private Text logButtonLabel;
        [SerializeField] private Text advanceIndicator;
        [SerializeField] private InputGlyphDisplay[] toolGlyphs;
        [SerializeField, Min(.15f)] private float blinkPeriod = .6f;
        private bool advanceReady;
        private bool reduceMotion;
        private FontStyle normalLineStyle;
        private bool capturedLineStyle;
        private float subtitleScale = 1f;
        private int[] baseChoiceFontSizes;
        private float[] baseChoiceHeights;
        [Serializable]
        public sealed class LayoutElement
        {
            public RectTransform target;
            public Vector2 minimum;
            public Vector2 maximum;
        }
        [SerializeField] private LayoutElement[] wideLayout;
        [SerializeField] private LayoutElement[] compactLayout;
        [SerializeField] private GridLayoutGroup toolsLayout;

        [Header("Log")]
        [SerializeField] private GameObject logRoot;
        [SerializeField] private Text logTitleText;
        [SerializeField] private Text logContentText;
        [SerializeField] private ScrollRect logScrollRect;
        [SerializeField] private Button closeLogButton;
        [SerializeField] private Text closeLogLabel;

        public Canvas Canvas => canvas;
        public CanvasGroup CanvasGroup => canvasGroup;
        public Text SpeakerNameText => speakerNameText;
        public Text LineText => lineText;
        public Image SubtitleBackground => subtitleBackground;
        public Button AdvanceButton => advanceButton;
        public DialogueChoiceButtonView[] Choices => choices;
        public Button AutoPlayButton => autoPlayButton;
        public Button FastForwardButton => fastForwardButton;
        public Button LogButton => logButton;
        public Button CloseLogButton => closeLogButton;
        public Image LeftPortrait => leftPortrait;
        public Image RightPortrait => rightPortrait;
        public GameObject VisualNovelRoot => visualNovelRoot;
        public Image BackgroundImage => backgroundImage;
        public bool IsPresentationContentVisible => presentationContent == null || presentationContent.activeSelf;
        public GameObject LogRoot => logRoot;
        public Image TransitionCurtain => transitionCurtain;
        public float TransitionOpacity => transitionCurtain != null && transitionCurtain.gameObject.activeSelf ? transitionCurtain.color.a : 0;
        public string LogContent => logContentText != null ? logContentText.text : string.Empty;

        public bool HasCoreReferences =>
            canvas != null && canvasGroup != null && visualNovelRoot != null && backgroundImage != null &&
            leftPortrait != null && rightPortrait != null && speakerNameText != null && lineText != null && advanceButton != null &&
            subtitleBackground != null &&
            choicesRoot != null && choices != null && choices.Length == 3 && HasValidChoices() &&
            autoPlayButton != null && autoPlayLabel != null && autoPlayBackground != null &&
            fastForwardButton != null && fastForwardLabel != null && fastForwardBackground != null &&
            logButton != null && logButtonLabel != null && logRoot != null && logTitleText != null && logContentText != null &&
            logScrollRect != null && closeLogButton != null && closeLogLabel != null;

        public void Configure(
            Canvas configuredCanvas,
            CanvasGroup configuredCanvasGroup,
            GameObject configuredVisualNovelRoot,
            Image configuredBackgroundImage,
            Image configuredLeftPortrait,
            Image configuredRightPortrait,
            Text configuredSpeakerNameText,
            Text configuredLineText,
            Button configuredAdvanceButton,
            GameObject configuredChoicesRoot,
            DialogueChoiceButtonView[] configuredChoices,
            Button configuredAutoPlayButton,
            Text configuredAutoPlayLabel,
            Image configuredAutoPlayBackground,
            Button configuredFastForwardButton,
            Text configuredFastForwardLabel,
            Image configuredFastForwardBackground,
            Button configuredLogButton,
            Text configuredLogButtonLabel,
            GameObject configuredLogRoot,
            Text configuredLogTitleText,
            Text configuredLogContentText,
            ScrollRect configuredLogScrollRect,
            Button configuredCloseLogButton,
            Text configuredCloseLogLabel)
        {
            canvas = configuredCanvas;
            canvasGroup = configuredCanvasGroup;
            visualNovelRoot = configuredVisualNovelRoot;
            backgroundImage = configuredBackgroundImage;
            leftPortrait = configuredLeftPortrait;
            rightPortrait = configuredRightPortrait;
            speakerNameText = configuredSpeakerNameText;
            lineText = configuredLineText;
            advanceButton = configuredAdvanceButton;
            choicesRoot = configuredChoicesRoot;
            choices = configuredChoices;
            autoPlayButton = configuredAutoPlayButton;
            autoPlayLabel = configuredAutoPlayLabel;
            autoPlayBackground = configuredAutoPlayBackground;
            fastForwardButton = configuredFastForwardButton;
            fastForwardLabel = configuredFastForwardLabel;
            fastForwardBackground = configuredFastForwardBackground;
            logButton = configuredLogButton;
            logButtonLabel = configuredLogButtonLabel;
            logRoot = configuredLogRoot;
            logTitleText = configuredLogTitleText;
            logContentText = configuredLogContentText;
            logScrollRect = configuredLogScrollRect;
            closeLogButton = configuredCloseLogButton;
            closeLogLabel = configuredCloseLogLabel;
        }

        private int baseLineFontSize;
        private Color baseLineColor;
        private Color baseSubtitleBackgroundColor;

        private void Awake()
        {
            CaptureAccessibilityDefaults();
        }

        private void OnEnable()
        {
            GameSettingsStore.SettingsSaved +=
                HandleSettingsSaved;
            ApplySubtitleAccessibility(GameSettingsStore.Load());
        }

        private void OnDisable()
        {
            GameSettingsStore.SettingsSaved -=
                HandleSettingsSaved;
        }

        public void ApplySubtitleAccessibility(GameSettingsData settings)
        {
            if (settings == null || lineText == null ||
                subtitleBackground == null)
            {
                return;
            }

            CaptureAccessibilityDefaults();
            subtitleScale = GameSettingsStore.GetSubtitleScale(settings.subtitleSizeIndex);
            lineText.fontSize = Mathf.Max(
                1,
                Mathf.RoundToInt(
                    baseLineFontSize *
                    GameSettingsStore.GetSubtitleScale(
                        settings.subtitleSizeIndex)));
            lineText.color = settings.highContrast
                ? Color.white
                : baseLineColor;

            Color backgroundColor = baseSubtitleBackgroundColor;
            backgroundColor.a = GameSettingsStore
                .GetSubtitleBackgroundAlpha(
                    settings.subtitleBackgroundIndex);
            subtitleBackground.color = backgroundColor;
            ApplyResponsiveLayout();
        }

        private void HandleSettingsSaved(GameSettingsData settings)
        {
            ApplySubtitleAccessibility(settings);
        }

        private void CaptureAccessibilityDefaults()
        {
            if (baseLineFontSize <= 0 && lineText != null)
            {
                baseLineFontSize = lineText.fontSize;
                baseLineColor = lineText.color;
            }
            if (baseSubtitleBackgroundColor.a <= 0f &&
                subtitleBackground != null)
            {
                baseSubtitleBackgroundColor =
                    subtitleBackground.color;
            }
        }

        public void SetVisibleImmediate(bool visible)
        {
            if (!visible) SetTransitionOpacity(0);
            if (visible)
            {
                gameObject.SetActive(true);
            }

            canvas.enabled = visible;
            canvasGroup.alpha = visible ? 1f : 0f;
            canvasGroup.interactable = visible;
            canvasGroup.blocksRaycasts = visible;

            if (!visible)
            {
                gameObject.SetActive(false);
            }
        }

        public void SetPresentation(DialoguePresentationMode mode, Sprite background)
        {
            blackBackdrop = false;
            if (sceneShade != null) sceneShade.SetActive(true);
            backgroundImage.color = Color.white;
            SetPresentationContentVisible(true);
            bool visualNovel = mode == DialoguePresentationMode.VisualNovel;
            visualNovelRoot.SetActive(visualNovel);
            SetBackground(background);
            if (!visualNovel)
            {
                leftPortrait.gameObject.SetActive(false);
                rightPortrait.gameObject.SetActive(false);
            }
        }

        public void SetBackground(Sprite background)
        {
            if (blackBackdrop) return;
            backgroundImage.sprite = background;
            backgroundImage.gameObject.SetActive(visualNovelRoot.activeSelf && background != null);
        }

        public void SetTransitionOpacity(float opacity)
        {
            if (transitionCurtain == null) return;
            opacity = Mathf.Clamp01(opacity);
            transitionCurtain.color = new Color(0, 0, 0, opacity);
            transitionCurtain.gameObject.SetActive(opacity > 0);
        }

        public void HideContentForBattleReturn()
        {
            SetBackground(null);
            SetPortraits(null, null, false, false);
            SetPresentationContentVisible(false);
            if (sceneShade != null) sceneShade.SetActive(false);
        }

        public void SetBlackBackdrop(float opacity)
        {
            blackBackdrop = true;
            if (sceneShade != null) sceneShade.SetActive(false);
            visualNovelRoot.SetActive(true);
            backgroundImage.sprite = null;
            backgroundImage.color = new Color(0f, 0f, 0f, Mathf.Clamp01(opacity));
            backgroundImage.gameObject.SetActive(true);
        }

        public void SetPresentationContentVisible(bool visible)
        {
            if (presentationContent != null) presentationContent.SetActive(visible);
        }

        public void SetPortraits(Sprite left, Sprite right, bool leftActive, bool rightActive)
        {
            SetPortrait(leftPortrait, left, leftActive);
            SetPortrait(rightPortrait, right, rightActive);
        }

        public void SetLeftPortrait(Sprite sprite, bool active)
        {
            SetPortrait(leftPortrait, sprite, active);
        }

        public void SetRightPortrait(Sprite sprite, bool active)
        {
            SetPortrait(rightPortrait, sprite, active);
        }

        public void SetDialogueText(string speakerName, string line)
        {
            speakerNameText.text = speakerName ?? string.Empty;
            lineText.text = line ?? string.Empty;
            ApplyResponsiveLayout();
        }

        public void SetInnerThought(bool thought)
        {
            if (!capturedLineStyle) { normalLineStyle = lineText.fontStyle; capturedLineStyle = true; }
            lineText.fontStyle = thought ? FontStyle.Italic : normalLineStyle;
        }

        public void SetAdvanceReady(bool ready, bool reducedMotion)
        {
            advanceReady = ready; reduceMotion = reducedMotion;
        }

        private void LateUpdate()
        {
            ApplyResponsiveLayout();
            if (advanceIndicator != null)
                advanceIndicator.enabled = advanceReady &&
                    (reduceMotion || Time.unscaledTime % (blinkPeriod * 2) < blinkPeriod);
        }

        private void ApplyResponsiveLayout()
        {
            if (canvas == null) return;
            bool compact = canvas.pixelRect.width < 960 || canvas.pixelRect.height < 600;
            var layout = compact ? compactLayout : wideLayout;
            if (layout != null)
                foreach (var item in layout)
                    if (item?.target != null)
                    {
                        item.target.anchorMin = item.minimum; item.target.anchorMax = item.maximum;
                        item.target.offsetMin = item.target.offsetMax = Vector2.zero;
                    }
            if (toolsLayout != null)
            {
                float width = toolsLayout.GetComponent<RectTransform>().rect.width;
                toolsLayout.constraintCount = compact ? 1 : 3;
                toolsLayout.spacing = new Vector2(18, compact ? 4 : 0);
                int font = Mathf.Max(26, Mathf.CeilToInt(14f / Mathf.Max(.01f, canvas.scaleFactor)));
                toolsLayout.cellSize = new Vector2(compact ? Mathf.Min(650, width) : (width - 36) / 3, Mathf.Max(44, font * 1.5f + 4));
            }
            int minimum = Mathf.CeilToInt(14f / Mathf.Max(.01f, canvas.scaleFactor));
            if (baseLineFontSize > 0) lineText.fontSize = Mathf.Max(Mathf.RoundToInt(baseLineFontSize * subtitleScale), minimum);
            speakerNameText.fontSize = Mathf.Max(40, minimum);
            if (choices != null)
            {
                if (baseChoiceFontSizes == null || baseChoiceFontSizes.Length != choices.Length)
                {
                    baseChoiceFontSizes = new int[choices.Length];
                    baseChoiceHeights = new float[choices.Length];
                    for (int i = 0; i < choices.Length; i++)
                    {
                        baseChoiceFontSizes[i] = choices[i]?.Label != null ? choices[i].Label.fontSize : 27;
                        baseChoiceHeights[i] = choices[i] != null ? choices[i].GetComponent<RectTransform>().rect.height : 100;
                    }
                }
                int visibleChoices = 0;
                foreach (var choice in choices)
                    if (choice != null && choice.gameObject.activeSelf) visibleChoices++;
                float choiceHeight = float.PositiveInfinity;
                var choiceLayout = choicesRoot != null ? choicesRoot.GetComponent<VerticalLayoutGroup>() : null;
                if (visibleChoices > 0 && choiceLayout != null)
                    choiceHeight = Mathf.Max(1, (choicesRoot.GetComponent<RectTransform>().rect.height - choiceLayout.padding.vertical -
                        choiceLayout.spacing * (visibleChoices - 1)) / visibleChoices);
                for (int i = 0; i < choices.Length; i++)
                {
                    if (choices[i]?.Label != null)
                        choices[i].Label.fontSize = Mathf.Max(baseChoiceFontSizes[i], minimum);
                    if (choices[i] != null)
                        choices[i].GetComponent<RectTransform>().SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,
                            Mathf.Min(baseChoiceHeights[i], choiceHeight));
                }
            }
            foreach (var label in new[] { autoPlayLabel, fastForwardLabel, logButtonLabel })
                if (label != null) label.fontSize = Mathf.Max(26, minimum);
        }

        public void SetToolBindings(InputAction autoAction, InputAction fastAction, InputAction logAction, bool gamepad)
        {
            if (toolGlyphs == null || toolGlyphs.Length != 3) return;
            SetToolBinding(toolGlyphs[0], autoAction, gamepad);
            SetToolBinding(toolGlyphs[1], fastAction, gamepad);
            SetToolBinding(toolGlyphs[2], logAction, gamepad);
        }

        private static void SetToolBinding(InputGlyphDisplay glyph, InputAction action, bool gamepad)
        {
            if (glyph == null || action == null) return;
            string group = gamepad ? "Gamepad" : "Keyboard&Mouse";
            for (int i = 0; i < action.bindings.Count; i++)
            {
                var binding = action.bindings[i];
                if (binding.isComposite || string.IsNullOrEmpty(binding.groups) || !binding.groups.Contains(group)) continue;
                string label = PlayerBindingLabel(binding.effectivePath);
                glyph.SetControlPath(binding.effectivePath, label);
                return;
            }
            glyph.ShowFallback("?");
        }

        private static string PlayerBindingLabel(string path) => InputControlPath.ToHumanReadableString(path,
            InputControlPath.HumanReadableStringOptions.OmitDevice | InputControlPath.HumanReadableStringOptions.UseShortNames);

        public void ShowChoices(int count)
        {
            choicesRoot.SetActive(count > 0);
            for (int i = 0; i < choices.Length; i++)
            {
                if (i >= count)
                {
                    choices[i].Hide();
                }
            }
        }

        public void HideChoices()
        {
            ShowChoices(0);
        }

        public void SetToolLabels(string autoPlay, string fastForward, string log)
        {
            autoPlayLabel.text = autoPlay;
            fastForwardLabel.text = fastForward;
            logButtonLabel.text = log;
        }

        public void SetToolStates(bool autoPlay, bool fastForward)
        {
            autoPlayLabel.color = ToolColor(autoPlay);
            fastForwardLabel.color = ToolColor(fastForward);
        }

        private Color ToolColor(bool active)
        {
            return active
                ? DiviniumUiPalette.MutedGold(this)
                : DiviniumUiPalette.PrimaryText(this);
        }

        public void SetLogVisible(bool visible, string title, string closeLabel, string content)
        {
            logTitleText.text = title;
            closeLogLabel.text = closeLabel;
            logContentText.text = content ?? string.Empty;
            logRoot.SetActive(visible);
            if (visible)
            {
                Canvas.ForceUpdateCanvases();
                logScrollRect.verticalNormalizedPosition = 0f;
            }
        }

        private bool HasValidChoices()
        {
            for (int i = 0; i < choices.Length; i++)
            {
                if (choices[i] == null || !choices[i].HasCoreReferences)
                {
                    return false;
                }
            }
            return true;
        }

        private static void SetPortrait(Image image, Sprite sprite, bool active)
        {
            image.sprite = sprite;
            image.preserveAspect = true;
            image.color = active ? LitPortraitColor : ShadowPortraitColor;
            image.gameObject.SetActive(sprite != null);
        }
    }
}
