using UnityEngine;
using UnityEngine.UI;

namespace DiviniumShardana.Dialogue
{
    [DisallowMultipleComponent]
    public sealed class DialogueView : MonoBehaviour
    {
        private static readonly Color LitPortraitColor = Color.white;
        private static readonly Color ShadowPortraitColor = new Color(0.32f, 0.34f, 0.38f, 1f);
        private static readonly Color ActiveToolColor = new Color(0.23f, 0.55f, 0.52f, 1f);
        private static readonly Color InactiveToolColor = new Color(0.12f, 0.14f, 0.16f, 0.96f);

        [Header("Root")]
        [SerializeField] private Canvas canvas;
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private GameObject visualNovelRoot;
        [SerializeField] private Image backgroundImage;
        [SerializeField] private Image leftPortrait;
        [SerializeField] private Image rightPortrait;

        [Header("Dialogue")]
        [SerializeField] private Text speakerNameText;
        [SerializeField] private Text lineText;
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
        public Button AdvanceButton => advanceButton;
        public DialogueChoiceButtonView[] Choices => choices;
        public Button AutoPlayButton => autoPlayButton;
        public Button FastForwardButton => fastForwardButton;
        public Button LogButton => logButton;
        public Button CloseLogButton => closeLogButton;
        public Image LeftPortrait => leftPortrait;
        public Image RightPortrait => rightPortrait;
        public GameObject VisualNovelRoot => visualNovelRoot;
        public GameObject LogRoot => logRoot;
        public string LogContent => logContentText != null ? logContentText.text : string.Empty;

        public bool HasCoreReferences =>
            canvas != null && canvasGroup != null && visualNovelRoot != null && backgroundImage != null &&
            leftPortrait != null && rightPortrait != null && speakerNameText != null && lineText != null && advanceButton != null &&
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

        public void SetVisibleImmediate(bool visible)
        {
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
            backgroundImage.sprite = background;
            backgroundImage.gameObject.SetActive(visualNovelRoot.activeSelf && background != null);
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
        }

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
            autoPlayBackground.color = autoPlay ? ActiveToolColor : InactiveToolColor;
            fastForwardBackground.color = fastForward ? ActiveToolColor : InactiveToolColor;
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
