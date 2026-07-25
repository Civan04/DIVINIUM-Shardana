using DiviniumShardana.SaveSystem;
using UnityEngine;
using UnityEngine.UI;

namespace DiviniumShardana.UI
{
    [DisallowMultipleComponent]
    public sealed class GameMenuQuestListItem : MonoBehaviour
    {
        private static readonly Color NormalBackground = new Color(0.07f, 0.085f, 0.105f, 0.98f);
        private static readonly Color SelectedBackground = new Color(0.18f, 0.22f, 0.24f, 1f);
        private static readonly Color ActiveAccent = new Color(0.12f, 0.58f, 0.58f, 1f);
        private static readonly Color CompletedAccent = new Color(0.7804f, 0.6314f, 0.3569f, 1f);
        private static readonly Color FailedAccent = new Color(0.58f, 0.22f, 0.2f, 1f);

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
            background.color = selected ? SelectedBackground : NormalBackground;
            stateAccent.color = state switch
            {
                QuestSaveState.Completed => CompletedAccent,
                QuestSaveState.Failed => FailedAccent,
                _ => ActiveAccent
            };
        }
    }
}
