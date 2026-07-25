using UnityEngine;
using UnityEngine.UI;

namespace DiviniumShardana.UI
{
    [DisallowMultipleComponent]
    public sealed class GameMenuPartyRosterItem : MonoBehaviour
    {
        private static readonly Color SelectedColor = new Color(0.105f, 0.13f, 0.15f, 1f);
        private static readonly Color DefaultColor = new Color(0.025f, 0.03f, 0.04f, 0.98f);

        [SerializeField] private Button button;
        [SerializeField] private Image background;
        [SerializeField] private Image portraitImage;
        [SerializeField] private Text nameText;
        [SerializeField] private Text roleText;
        [SerializeField] private Text levelText;
        [SerializeField] private Text statusText;

        public Button Button => button;
        public bool HasCoreReferences =>
            button != null &&
            background != null &&
            portraitImage != null &&
            nameText != null &&
            roleText != null &&
            levelText != null &&
            statusText != null;

        public void Apply(
            string name,
            string role,
            string level,
            string status,
            Sprite portrait,
            bool selected,
            bool active)
        {
            nameText.text = name ?? string.Empty;
            roleText.text = role ?? string.Empty;
            levelText.text = level ?? string.Empty;
            statusText.text = status ?? string.Empty;
            statusText.color = active
                ? new Color(0.04f, 0.66f, 0.68f, 1f)
                : new Color(0.76f, 0.53f, 0.16f, 1f);
            portraitImage.sprite = portrait;
            portraitImage.preserveAspect = true;
            portraitImage.color = portrait != null
                ? Color.white
                : new Color(0.13f, 0.17f, 0.18f, 1f);
            background.color = selected ? SelectedColor : DefaultColor;
        }
    }
}
