using DiviniumShardana.UI;
using DiviniumShardana.Settings;
using DiviniumShardana.Mapping;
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
        [SerializeField] private RectTransform messageAvoidanceArea;

        private float messageHideTime;
        private RectTransform messageRect;
        private Vector2 messagePosition;
        private Vector2 messageSize;
        private MapView minimap;
        private bool resolvedMinimap;
        private readonly Vector3[] corners = new Vector3[4];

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

        private void LateUpdate()
        {
            if (HasVisibleMessage) RefreshMessageLayout();
        }

        public void Configure(GameObject promptContainer, Text promptLabel, GameObject messageContainer, Text messageLabel)
        {
            promptRoot = promptContainer;
            promptText = promptLabel;
            messageRoot = messageContainer;
            messageText = messageLabel;
            messageRect = null;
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
            resolvedMinimap = false;
            Canvas.ForceUpdateCanvases();
            RefreshMessageLayout();
        }

        private void RefreshMessageLayout()
        {
            if (messageRoot == null || messageText == null ||
                !(messageRoot.transform.parent is RectTransform parent)) return;
            if (messageRect == null)
            {
                messageRect = messageRoot.transform as RectTransform;
                if (messageRect == null) return;
                messagePosition = messageRect.anchoredPosition;
                messageSize = messageRect.sizeDelta;
            }
            // Start from the authored layout, so resizing or hiding the map cannot retain an old offset.
            messageRect.anchoredPosition = messagePosition;
            messageRect.sizeDelta = messageSize;
            const float spacing = 16f;
            var available = parent.rect;
            available = Rect.MinMaxRect(available.xMin + spacing, available.yMin + spacing,
                available.xMax - spacing, available.yMax - spacing);
            messageRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,
                Mathf.Min(messageRect.rect.width, Mathf.Max(1, available.width)));
            float inset = Mathf.Max(0, messageText.rectTransform.offsetMin.y - messageText.rectTransform.offsetMax.y);
            messageRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,
                Mathf.Min(Mathf.Max(messageRect.rect.height, messageText.preferredHeight + inset), available.height));
            RectTransform avoidance = ResolveMessageAvoidance();
            Rect? occupied = avoidance != null && avoidance.gameObject.activeInHierarchy &&
                avoidance.GetComponentInParent<Canvas>() is Canvas canvas && canvas.isActiveAndEnabled
                    ? InParentSpace(avoidance, parent) : (Rect?)null;
            messageRect.anchoredPosition += CalculateMessageOffset(
                InParentSpace(messageRect, parent), available, occupied, spacing);
        }

        private RectTransform ResolveMessageAvoidance()
        {
            if (messageAvoidanceArea != null) return messageAvoidanceArea;
            if (!resolvedMinimap)
            {
                resolvedMinimap = true;
                foreach (var view in FindObjectsByType<MapView>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                    if (view.PresentationMode == MapPresentationMode.Minimap) { minimap = view; break; }
            }
            if (minimap == null) return null;
            var stack = minimap.GetComponentInParent<VerticalLayoutGroup>();
            return stack != null ? stack.transform as RectTransform : minimap.transform as RectTransform;
        }

        private Rect InParentSpace(RectTransform source, RectTransform parent)
        {
            var sourceCanvas = source.GetComponentInParent<Canvas>();
            var parentCanvas = parent.GetComponentInParent<Canvas>();
            Camera sourceCamera = sourceCanvas != null && sourceCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? sourceCanvas.worldCamera : null;
            Camera parentCamera = parentCanvas != null && parentCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? parentCanvas.worldCamera : null;
            source.GetWorldCorners(corners);
            var min = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
            var max = new Vector2(float.NegativeInfinity, float.NegativeInfinity);
            foreach (var corner in corners)
            {
                var screen = RectTransformUtility.WorldToScreenPoint(sourceCamera, corner);
                RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, screen, parentCamera, out var local);
                min = Vector2.Min(min, local); max = Vector2.Max(max, local);
            }
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        public static Vector2 CalculateMessageOffset(Rect message, Rect available, Rect? occupied, float spacing)
        {
            var offset = new Vector2(
                Mathf.Clamp(message.xMin, available.xMin, Mathf.Max(available.xMin, available.xMax - message.width)) - message.xMin,
                Mathf.Clamp(message.yMin, available.yMin, Mathf.Max(available.yMin, available.yMax - message.height)) - message.yMin);
            message.position += offset;
            if (occupied.HasValue)
            {
                var padded = occupied.Value;
                padded = Rect.MinMaxRect(padded.xMin - spacing, padded.yMin - spacing, padded.xMax + spacing, padded.yMax + spacing);
                if (message.Overlaps(padded)) offset.y += padded.yMin - message.yMax;
            }
            return offset;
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
