using UnityEngine;
using UnityEngine.UI;

namespace DiviniumShardana.UI
{
    [DisallowMultipleComponent]
    public sealed class GameMenuPartyTechniqueItem : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private Image background;
        [SerializeField] private Image selectionAccent;
        [SerializeField] private Text nameText;
        [SerializeField] private Text statusText;

        public Button Button => button;
        public Text NameText => nameText;
        public Text StatusText => statusText;
        public string TechniqueId { get; private set; } = string.Empty;
        public bool IsUnlocked { get; private set; }

        public bool HasCoreReferences =>
            button != null &&
            background != null &&
            selectionAccent != null &&
            nameText != null &&
            statusText != null;

        public void Configure(
            Button configuredButton,
            Image configuredBackground,
            Image configuredSelectionAccent,
            Text configuredNameText,
            Text configuredStatusText)
        {
            button = configuredButton;
            background = configuredBackground;
            selectionAccent = configuredSelectionAccent;
            nameText = configuredNameText;
            statusText = configuredStatusText;
        }

        public void Apply(
            string techniqueId,
            string techniqueName,
            string status,
            bool unlocked)
        {
            TechniqueId = techniqueId ?? string.Empty;
            IsUnlocked = unlocked;
            nameText.text = techniqueName ?? string.Empty;
            statusText.text = status ?? string.Empty;

            background.color = DiviniumUiPalette.WithAlpha(
                DiviniumUiPalette.Abyss(this),
                unlocked ? 0.96f : 0.78f);
            nameText.color = unlocked
                ? DiviniumUiPalette.PrimaryText(this)
                : DiviniumUiPalette.InactiveText(this);
            statusText.color = unlocked
                ? DiviniumUiPalette.MutedGold(this)
                : DiviniumUiPalette.InactiveText(this);
            selectionAccent.color = DiviniumUiPalette.Bronze(this);

            // Locked entries stay selectable so every input method can explain the state.
            button.interactable = true;
        }
    }
}
