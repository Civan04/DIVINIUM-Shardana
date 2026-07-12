using UnityEngine;
using UnityEngine.UI;

namespace DiviniumShardana.UI
{
    [DisallowMultipleComponent]
    public sealed class CheatConsoleView : MonoBehaviour
    {
        [SerializeField] private Canvas canvas;
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private Text logText;
        [SerializeField] private Text promptText;
        [SerializeField] private InputField inputField;

        public Canvas Canvas => canvas;
        public CanvasGroup CanvasGroup => canvasGroup;
        public Text LogText => logText;
        public Text PromptText => promptText;
        public InputField InputField => inputField;

        public bool HasCoreReferences =>
            canvas != null && canvasGroup != null && logText != null && promptText != null && inputField != null &&
            inputField.textComponent != null && inputField.placeholder != null;

        public void Configure(
            Canvas configuredCanvas,
            CanvasGroup configuredCanvasGroup,
            Text configuredLogText,
            Text configuredPromptText,
            InputField configuredInputField)
        {
            canvas = configuredCanvas;
            canvasGroup = configuredCanvasGroup;
            logText = configuredLogText;
            promptText = configuredPromptText;
            inputField = configuredInputField;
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
    }
}
