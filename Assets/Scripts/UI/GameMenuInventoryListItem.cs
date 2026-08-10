using DiviniumShardana.Inventory;
using UnityEngine;
using UnityEngine.UI;

namespace DiviniumShardana.UI
{
    [DisallowMultipleComponent]
    public sealed class GameMenuInventoryListItem : MonoBehaviour
    {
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
            background.color = selected
                ? DiviniumUiPalette.Slate(this)
                : DiviniumUiPalette.WithAlpha(
                    DiviniumUiPalette.Abyss(this),
                    0.96f);
            categoryAccent.color = CategoryColor(category);
            iconImage.sprite = icon;
            iconImage.color = icon != null ? Color.white : CategoryColor(category);
            iconImage.preserveAspect = true;
        }

        private Color CategoryColor(ItemCategory category)
        {
            switch (category)
            {
                case ItemCategory.Talisman:
                    return DiviniumUiPalette.MutedGold(this);
                case ItemCategory.KeyItem:
                    return DiviniumUiPalette.Parchment(this);
                default:
                    return DiviniumUiPalette.NaturalAccent(this);
            }
        }
    }
}
