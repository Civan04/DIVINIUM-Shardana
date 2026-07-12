using UnityEngine;

namespace DiviniumShardana.Gameplay
{
    [DisallowMultipleComponent]
    public sealed class PrototypeInteractable : MonoBehaviour, IInteractable
    {
        private const string LanguagePreferenceKey = "divinium.language";

        [SerializeField] private Transform interactionPoint;
        [SerializeField] private Renderer targetRenderer;
        [SerializeField] private string promptEnglish = "Interact";
        [SerializeField] private string promptItalian = "Interagisci";
        [SerializeField] private string messageEnglish = "Prototype interaction completed.";
        [SerializeField] private string messageItalian = "Interazione prototipo completata.";
        [SerializeField] private Color idleColor = new Color(0.13f, 0.55f, 0.55f);
        [SerializeField] private Color activeColor = new Color(0.95f, 0.72f, 0.24f);

        private MaterialPropertyBlock propertyBlock;
        private bool active;

        public Transform InteractionTransform => interactionPoint != null ? interactionPoint : transform;
        private bool IsItalian => PlayerPrefs.GetString(LanguagePreferenceKey, "en").StartsWith("it");

        private void Awake()
        {
            if (targetRenderer == null)
            {
                targetRenderer = GetComponentInChildren<Renderer>();
            }
            propertyBlock = new MaterialPropertyBlock();
            ApplyColor();
        }

        public void Configure(Renderer renderer, string englishPrompt, string italianPrompt, string englishMessage, string italianMessage, Color baseColor, Color selectedColor)
        {
            targetRenderer = renderer;
            promptEnglish = englishPrompt;
            promptItalian = italianPrompt;
            messageEnglish = englishMessage;
            messageItalian = italianMessage;
            idleColor = baseColor;
            activeColor = selectedColor;
            ApplyColor();
        }

        public bool CanInteract(GameObject interactor)
        {
            return enabled && gameObject.activeInHierarchy;
        }

        public string GetPrompt()
        {
            return IsItalian ? promptItalian : promptEnglish;
        }

        public string Interact(GameObject interactor)
        {
            active = !active;
            ApplyColor();
            return IsItalian ? messageItalian : messageEnglish;
        }

        private void ApplyColor()
        {
            if (targetRenderer == null)
            {
                return;
            }

            propertyBlock ??= new MaterialPropertyBlock();
            Color color = active ? activeColor : idleColor;
            targetRenderer.GetPropertyBlock(propertyBlock);
            propertyBlock.SetColor("_BaseColor", color);
            propertyBlock.SetColor("_Color", color);
            targetRenderer.SetPropertyBlock(propertyBlock);
        }
    }
}
