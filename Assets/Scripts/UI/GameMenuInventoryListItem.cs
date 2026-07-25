using DiviniumShardana.Inventory;
using UnityEngine;
using UnityEngine.UI;

namespace DiviniumShardana.UI
{
    [DisallowMultipleComponent]
    public sealed class GameMenuInventoryListItem : MonoBehaviour
    {
        private static readonly Color SelectedColor = new Color(0.105f, 0.13f, 0.15f, 1f);
        private static readonly Color DefaultColor = new Color(0.035f, 0.04f, 0.055f, 0.98f);

        [SerializeField] private Button button;
        [SerializeField] private Image background;
        [SerializeField] private Image categoryAccent;
        [SerializeField] private Image iconImage;
        [SerializeField] private Text titleText;
        [SerializeField] private Text metadataText;
        [SerializeField] private Text quantityText;
        [SerializeField] private Text equippedText;

        public Button Button => button;
        public bool HasCoreReferences =>
            button != null &&
            background != null &&
            categoryAccent != null &&
            iconImage != null &&
            titleText != null &&
            metadataText != null &&
            quantityText != null &&
            equippedText != null;

        public void Apply(
            string title,
            string metadata,
            int quantity,
            string equipped,
            Sprite icon,
            ItemCategory category,
            bool selected)
        {
            titleText.text = title ?? string.Empty;
            metadataText.text = metadata ?? string.Empty;
            quantityText.text = "x" + Mathf.Max(0, quantity);
            equippedText.text = equipped ?? string.Empty;
            equippedText.gameObject.SetActive(!string.IsNullOrWhiteSpace(equipped));
            background.color = selected ? SelectedColor : DefaultColor;
            categoryAccent.color = CategoryColor(category);
            iconImage.sprite = icon;
            iconImage.color = icon != null ? Color.white : CategoryColor(category);
            iconImage.preserveAspect = true;
        }

        private static Color CategoryColor(ItemCategory category)
        {
            switch (category)
            {
                case ItemCategory.Talisman:
                    return new Color(0.76f, 0.53f, 0.16f, 1f);
                case ItemCategory.KeyItem:
                    return new Color(0.72f, 0.72f, 0.68f, 1f);
                default:
                    return new Color(0.04f, 0.66f, 0.68f, 1f);
            }
        }
    }
}
