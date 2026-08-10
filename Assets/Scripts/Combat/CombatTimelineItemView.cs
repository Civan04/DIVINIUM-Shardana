using DiviniumShardana.UI;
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
                ? DiviniumUiPalette.NaturalAccent(this)
                : DiviniumUiPalette.Bronze(this);
            accent.color = resolved
                ? new Color(sideColor.r, sideColor.g, sideColor.b, 0.28f)
                : sideColor;
            actorText.color = resolved
                ? DiviniumUiPalette.WithAlpha(
                    DiviniumUiPalette.InactiveText(this),
                    0.62f)
                : DiviniumUiPalette.PrimaryText(this);
            actionText.color = resolved
                ? DiviniumUiPalette.WithAlpha(
                    DiviniumUiPalette.InactiveText(this),
                    0.5f)
                : DiviniumUiPalette.InactiveText(this);
        }
    }
}
