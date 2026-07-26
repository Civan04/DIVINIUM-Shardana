using UnityEngine;
using UnityEngine.UI;

namespace DiviniumShardana.Combat
{
    [DisallowMultipleComponent]
    public sealed class CombatFloatingTextView : MonoBehaviour
    {
        [SerializeField] private RectTransform rectTransform;
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private Text label;

        public RectTransform RectTransform =>
            rectTransform != null
                ? rectTransform
                : transform as RectTransform;

        public bool HasCoreReferences =>
            RectTransform != null &&
            canvasGroup != null &&
            label != null;

        public void Configure(
            RectTransform configuredRectTransform,
            CanvasGroup configuredCanvasGroup,
            Text configuredLabel)
        {
            rectTransform = configuredRectTransform;
            canvasGroup = configuredCanvasGroup;
            label = configuredLabel;
        }

        public void Prepare(string value, Color color, Vector2 position)
        {
            label.text = value ?? string.Empty;
            label.color = color;
            RectTransform.anchoredPosition = position;
            RectTransform.localScale = Vector3.one;
            canvasGroup.alpha = 1f;
            gameObject.SetActive(true);
        }

        public void ApplyFrame(
            Vector2 position,
            float alpha,
            float scale)
        {
            RectTransform.anchoredPosition = position;
            RectTransform.localScale =
                Vector3.one * Mathf.Max(0.01f, scale);
            canvasGroup.alpha = Mathf.Clamp01(alpha);
        }
    }
}
