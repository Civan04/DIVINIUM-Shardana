using DiviniumShardana.UI;
using DiviniumShardana.Settings;
using UnityEngine;
using UnityEngine.UI;

namespace DiviniumShardana.Gameplay
{
    [DisallowMultipleComponent]
    public sealed class InteractionPromptView : MonoBehaviour
    {
        [SerializeField] private GameObject promptRoot;
        [SerializeField] private Text promptText;
        [SerializeField] private Image bindingIcon;
        [SerializeField] private InputGlyphCatalog inputGlyphCatalog;
        [SerializeField, Min(0f)] private float textInsetWithIcon = 74f;
        [SerializeField, Min(0f)] private float textInsetWithoutIcon = 18f;
        [SerializeField] private GameObject messageRoot;
        [SerializeField] private Text messageText;

        private float messageHideTime;

        public Image BindingIcon => bindingIcon;
        public InputGlyphCatalog InputGlyphCatalog => inputGlyphCatalog;
        public bool HasVisibleMessage => messageRoot != null && messageRoot.activeInHierarchy;
        public void HideMessage() { if (messageRoot != null) messageRoot.SetActive(false); }

        private void Awake()
        {
            HidePrompt();
            if (messageRoot != null)
            {
                messageRoot.SetActive(false);
            }
        }

        private void Update()
        {
            if (messageRoot != null && messageRoot.activeSelf && Time.unscaledTime >= messageHideTime)
            {
                messageRoot.SetActive(false);
            }
        }

        public void Configure(GameObject promptContainer, Text promptLabel, GameObject messageContainer, Text messageLabel)
        {
            promptRoot = promptContainer;
            promptText = promptLabel;
            messageRoot = messageContainer;
            messageText = messageLabel;
        }

        public void ConfigureGlyphs(
            Image configuredBindingIcon,
            InputGlyphCatalog configuredCatalog,
            float configuredTextInsetWithIcon = 74f,
            float configuredTextInsetWithoutIcon = 18f)
        {
            bindingIcon = configuredBindingIcon;
            inputGlyphCatalog = configuredCatalog;
            textInsetWithIcon = Mathf.Max(0f, configuredTextInsetWithIcon);
            textInsetWithoutIcon = Mathf.Max(
                0f,
                configuredTextInsetWithoutIcon);
        }

        public void SetPrompt(string binding, string prompt)
        {
            SetPrompt(string.Empty, binding, prompt);
        }

        public void SetPrompt(
            string bindingPath,
            string bindingFallback,
            string prompt)
        {
            if (!GameSettingsStore.ShowInteractionPrompts)
            {
                HidePrompt();
                return;
            }

            if (promptRoot == null || promptText == null)
            {
                return;
            }

            bool hasGlyph = TrySetBindingGlyph(bindingPath);
            promptText.text = hasGlyph
                ? prompt
                : "[" + bindingFallback + "]  " + prompt;
            SetPromptTextInset(hasGlyph
                ? textInsetWithIcon
                : textInsetWithoutIcon);
            promptRoot.SetActive(true);
        }

        public void HidePrompt()
        {
            if (promptRoot != null)
            {
                promptRoot.SetActive(false);
            }
        }

        public void ShowMessage(string message, float duration = 3f)
        {
            if (messageRoot == null || messageText == null || string.IsNullOrEmpty(message))
            {
                return;
            }

            messageText.text = message;
            messageRoot.SetActive(true);
            messageHideTime = Time.unscaledTime + Mathf.Max(0.1f, duration);
        }

        private bool TrySetBindingGlyph(string bindingPath)
        {
            if (bindingIcon == null)
            {
                return false;
            }

            if (inputGlyphCatalog == null)
            {
                inputGlyphCatalog = Resources.Load<InputGlyphCatalog>(
                    "UI/InputGlyphCatalog");
            }

            if (inputGlyphCatalog != null &&
                inputGlyphCatalog.TryGetSpriteForControlPath(
                    bindingPath,
                    out Sprite sprite))
            {
                bindingIcon.sprite = sprite;
                bindingIcon.preserveAspect = true;
                bindingIcon.gameObject.SetActive(true);
                return true;
            }

            bindingIcon.gameObject.SetActive(false);
            return false;
        }

        private void SetPromptTextInset(float leftInset)
        {
            if (!(promptText.transform is RectTransform rectTransform))
            {
                return;
            }

            Vector2 offsetMin = rectTransform.offsetMin;
            offsetMin.x = leftInset;
            rectTransform.offsetMin = offsetMin;
        }
    }
}
