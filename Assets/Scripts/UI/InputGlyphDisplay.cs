using UnityEngine;
using UnityEngine.UI;

namespace DiviniumShardana.UI
{
    [DisallowMultipleComponent]
    public sealed class InputGlyphDisplay : MonoBehaviour
    {
        private const string DefaultCatalogResourcePath =
            "UI/InputGlyphCatalog";

        [SerializeField] private InputGlyphCatalog catalog;
        [SerializeField] private Image iconImage;
        [SerializeField] private Text fallbackText;
        [SerializeField, Min(1f)] private float iconHeight = 36f;
        [SerializeField, Min(1f)] private float maximumIconWidth = 86f;

        public InputGlyphCatalog Catalog => catalog;
        public Image IconImage => iconImage;
        public Text FallbackText => fallbackText;
        public bool IsShowingGlyph =>
            iconImage != null && iconImage.gameObject.activeSelf &&
            iconImage.sprite != null;

        public void Configure(
            InputGlyphCatalog configuredCatalog,
            Image configuredIcon,
            Text configuredFallbackText)
        {
            catalog = configuredCatalog;
            iconImage = configuredIcon;
            fallbackText = configuredFallbackText;
        }

        public bool SetControlPath(string controlPath, string fallback)
        {
            InputGlyphCatalog resolvedCatalog = ResolveCatalog();
            if (resolvedCatalog != null && iconImage != null &&
                resolvedCatalog.TryGetSpriteForControlPath(
                    controlPath,
                    out Sprite sprite))
            {
                iconImage.sprite = sprite;
                iconImage.preserveAspect = true;
                FitIconToSprite(sprite);
                iconImage.gameObject.SetActive(true);
                if (fallbackText != null)
                {
                    fallbackText.enabled = false;
                }
                return true;
            }

            ShowFallback(fallback);
            return false;
        }

        public void ShowFallback(string fallback)
        {
            if (iconImage != null)
            {
                iconImage.gameObject.SetActive(false);
            }

            if (fallbackText != null)
            {
                fallbackText.text = fallback ?? string.Empty;
                fallbackText.enabled = true;
            }
        }

        private InputGlyphCatalog ResolveCatalog()
        {
            if (catalog == null)
            {
                catalog = Resources.Load<InputGlyphCatalog>(
                    DefaultCatalogResourcePath);
            }
            return catalog;
        }

        private void FitIconToSprite(Sprite sprite)
        {
            if (iconImage == null || sprite == null ||
                sprite.rect.height <= 0f)
            {
                return;
            }

            float height = Mathf.Max(1f, iconHeight);
            float width = height * sprite.rect.width / sprite.rect.height;
            iconImage.rectTransform.sizeDelta = new Vector2(
                Mathf.Min(width, Mathf.Max(height, maximumIconWidth)),
                height);
        }
    }
}
