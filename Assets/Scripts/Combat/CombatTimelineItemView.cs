using UnityEngine;
using UnityEngine.UI;

namespace DiviniumShardana.Combat
{
    [DisallowMultipleComponent]
    public sealed class CombatTimelineItemView : MonoBehaviour
    {
        [SerializeField] private Image accent;
        [SerializeField] private Text orderText;
        [SerializeField] private Text actorText;
        [SerializeField] private Text actionText;

        public bool HasCoreReferences =>
            accent != null &&
            orderText != null &&
            actorText != null &&
            actionText != null;

        public void Configure(
            Image configuredAccent,
            Text configuredOrder,
            Text configuredActor,
            Text configuredAction)
        {
            accent = configuredAccent;
            orderText = configuredOrder;
            actorText = configuredActor;
            actionText = configuredAction;
        }

        public void Apply(
            int order,
            string actor,
            string action,
            CombatSide side,
            bool resolved)
        {
            orderText.text = order.ToString("00");
            actorText.text = actor ?? string.Empty;
            actionText.text = action ?? string.Empty;
            Color sideColor = side == CombatSide.Party
                ? new Color(0.04f, 0.66f, 0.68f, 1f)
                : new Color(0.76f, 0.53f, 0.16f, 1f);
            accent.color = resolved
                ? new Color(sideColor.r, sideColor.g, sideColor.b, 0.28f)
                : sideColor;
            actorText.color = resolved
                ? new Color(0.52f, 0.52f, 0.5f, 1f)
                : new Color(0.9137f, 0.8667f, 0.7608f, 1f);
            actionText.color = resolved
                ? new Color(0.46f, 0.47f, 0.46f, 1f)
                : new Color(0.72f, 0.72f, 0.68f, 1f);
        }
    }
}
