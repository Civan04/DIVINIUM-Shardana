using UnityEngine;
using UnityEngine.UI;

namespace DiviniumShardana.UI
{
    [DisallowMultipleComponent]
    public sealed class GameMenuQuestObjectiveItem : MonoBehaviour
    {
        [SerializeField] private Image stateIndicator;
        [SerializeField] private Text descriptionText;
        [SerializeField] private Text progressText;
        [SerializeField] private Image completedMark;

        public bool HasCoreReferences =>
            stateIndicator != null &&
            descriptionText != null &&
            progressText != null;

        public void Configure(
            Image configuredStateIndicator,
            Text configuredDescriptionText,
            Text configuredProgressText)
        {
            stateIndicator = configuredStateIndicator;
            descriptionText = configuredDescriptionText;
            progressText = configuredProgressText;
        }

        public void Apply(string description, string progress, bool completed, bool showProgress = true)
        {
            descriptionText.text = description ?? string.Empty;
            progressText.text = progress ?? string.Empty;
            progressText.gameObject.SetActive(showProgress);
            if (completedMark != null) completedMark.gameObject.SetActive(completed);
            stateIndicator.color = completed
                ? DiviniumUiPalette.MutedGold(this)
                : DiviniumUiPalette.NaturalAccent(this);
        }
    }
}
