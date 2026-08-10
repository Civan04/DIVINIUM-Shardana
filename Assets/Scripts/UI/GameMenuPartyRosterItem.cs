using UnityEngine;
using UnityEngine.UI;

namespace DiviniumShardana.UI
{
    [DisallowMultipleComponent]
    public sealed class GameMenuPartyRosterItem : MonoBehaviour
    {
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
                ? DiviniumUiPalette.NaturalAccent(this)
                : DiviniumUiPalette.MutedGold(this);
            portraitImage.sprite = portrait;
            portraitImage.preserveAspect = true;
            portraitImage.color = portrait != null
                ? Color.white
                : DiviniumUiPalette.Slate(this);
            background.color = selected
                ? DiviniumUiPalette.Slate(this)
                : DiviniumUiPalette.WithAlpha(
                    DiviniumUiPalette.Abyss(this),
                    0.96f);
        }
    }
}
