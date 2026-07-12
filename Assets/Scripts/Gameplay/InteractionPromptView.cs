using UnityEngine;
using UnityEngine.UI;

namespace DiviniumShardana.Gameplay
{
    [DisallowMultipleComponent]
    public sealed class InteractionPromptView : MonoBehaviour
    {
        [SerializeField] private GameObject promptRoot;
        [SerializeField] private Text promptText;
        [SerializeField] private GameObject messageRoot;
        [SerializeField] private Text messageText;

        private float messageHideTime;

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

        public void SetPrompt(string binding, string prompt)
        {
            if (promptRoot == null || promptText == null)
            {
                return;
            }

            promptText.text = "[" + binding + "]  " + prompt;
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
    }
}
