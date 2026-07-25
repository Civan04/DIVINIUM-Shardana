using UnityEngine;
using UnityEngine.UI;

namespace DiviniumShardana.UI
{
    [DisallowMultipleComponent]
    public sealed class GameMenuPartySlotItem : MonoBehaviour
    {
        private static readonly Color SelectedColor = new Color(0.105f, 0.13f, 0.15f, 1f);
        private static readonly Color DefaultColor = new Color(0.025f, 0.03f, 0.04f, 0.98f);

        [SerializeField] private Button button;
        [SerializeField] private Image background;
        [SerializeField] private Image selectionAccent;
        [SerializeField] private GameObject memberContentRoot;
        [SerializeField] private GameObject emptyContentRoot;
        [SerializeField] private Image portraitImage;
        [SerializeField] private Text slotText;
        [SerializeField] private Text nameText;
        [SerializeField] private Text roleText;
        [SerializeField] private Text levelText;
        [SerializeField] private Text healthText;
        [SerializeField] private Slider healthSlider;
        [SerializeField] private Text emptyText;

        public Button Button => button;
        public bool HasCoreReferences =>
            button != null &&
            background != null &&
            selectionAccent != null &&
            memberContentRoot != null &&
            emptyContentRoot != null &&
            portraitImage != null &&
            slotText != null &&
            nameText != null &&
            roleText != null &&
            levelText != null &&
            healthText != null &&
            healthSlider != null &&
            emptyText != null;

        public void ApplyMember(
            int slotIndex,
            string name,
            string role,
            string level,
            string health,
            float healthNormalized,
            Sprite portrait,
            bool selected)
        {
            memberContentRoot.SetActive(true);
            emptyContentRoot.SetActive(false);
            slotText.text = (slotIndex + 1).ToString();
            nameText.text = name ?? string.Empty;
            roleText.text = role ?? string.Empty;
            levelText.text = level ?? string.Empty;
            healthText.text = health ?? string.Empty;
            healthSlider.SetValueWithoutNotify(Mathf.Clamp01(healthNormalized));
            portraitImage.sprite = portrait;
            portraitImage.preserveAspect = true;
            portraitImage.color = portrait != null
                ? Color.white
                : new Color(0.04f, 0.66f, 0.68f, 1f);
            ApplySelection(selected);
        }

        public void ApplyEmpty(int slotIndex, string emptyLabel, bool selected)
        {
            memberContentRoot.SetActive(false);
            emptyContentRoot.SetActive(true);
            slotText.text = (slotIndex + 1).ToString();
            emptyText.text = emptyLabel ?? string.Empty;
            ApplySelection(selected);
        }

        private void ApplySelection(bool selected)
        {
            background.color = selected ? SelectedColor : DefaultColor;
            selectionAccent.gameObject.SetActive(selected);
        }
    }
}
