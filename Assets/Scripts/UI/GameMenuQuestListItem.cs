using DiviniumShardana.SaveSystem;
using UnityEngine;
using UnityEngine.UI;

namespace DiviniumShardana.UI
{
    [DisallowMultipleComponent]
    public sealed class GameMenuQuestListItem : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private Image background;
        [SerializeField] private Image stateAccent;
        [SerializeField] private Text titleText;
        [SerializeField] private Text metadataText;
        [SerializeField] private GameObject trackedIndicator;
        [SerializeField] private Text trackedIndicatorText;

        public Button Button => button;
        public bool HasCoreReferences =>
            button != null &&
            background != null &&
            stateAccent != null &&
            titleText != null &&
            metadataText != null &&
            trackedIndicator != null &&
            trackedIndicatorText != null;

        public void Configure(
            Button configuredButton,
            Image configuredBackground,
            Image configuredStateAccent,
            Text configuredTitleText,
            Text configuredMetadataText,
            GameObject configuredTrackedIndicator,
            Text configuredTrackedIndicatorText)
        {
            button = configuredButton;
            background = configuredBackground;
            stateAccent = configuredStateAccent;
            titleText = configuredTitleText;
            metadataText = configuredMetadataText;
            trackedIndicator = configuredTrackedIndicator;
            trackedIndicatorText = configuredTrackedIndicatorText;
        }

        public void Apply(
            string title,
            string metadata,
            string trackedLabel,
            bool selected,
            bool tracked,
            QuestSaveState state)
        {
            titleText.text = title ?? string.Empty;
            metadataText.text = metadata ?? string.Empty;
            trackedIndicatorText.text = trackedLabel ?? string.Empty;
            trackedIndicator.SetActive(tracked);
            background.color = selected
                ? DiviniumUiPalette.Slate(this)
                : DiviniumUiPalette.WithAlpha(
                    DiviniumUiPalette.Abyss(this),
                    0.96f);
            stateAccent.color = state switch
            {
                QuestSaveState.Completed =>
                    DiviniumUiPalette.MutedGold(this),
                QuestSaveState.Failed =>
                    new Color32(148, 56, 51, 255),
                _ => DiviniumUiPalette.NaturalAccent(this)
            };
        }
    }
}
