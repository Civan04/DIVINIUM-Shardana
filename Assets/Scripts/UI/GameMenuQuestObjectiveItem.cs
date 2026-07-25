using UnityEngine;
using UnityEngine.UI;

namespace DiviniumShardana.UI
{
    [DisallowMultipleComponent]
    public sealed class GameMenuQuestObjectiveItem : MonoBehaviour
    {
        private static readonly Color ActiveColor = new Color(0.12f, 0.58f, 0.58f, 1f);
        private static readonly Color CompletedColor = new Color(0.7804f, 0.6314f, 0.3569f, 1f);

        [SerializeField] private Image stateIndicator;
        [SerializeField] private Text descriptionText;
        [SerializeField] private Text progressText;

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

        public void Apply(string description, string progress, bool completed)
        {
            descriptionText.text = description ?? string.Empty;
            progressText.text = progress ?? string.Empty;
            stateIndicator.color = completed ? CompletedColor : ActiveColor;
        }
    }
}
