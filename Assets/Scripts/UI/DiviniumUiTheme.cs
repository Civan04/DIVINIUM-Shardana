using UnityEngine;

namespace DiviniumShardana.UI
{
    [CreateAssetMenu(
        fileName = "DiviniumUiTheme",
        menuName = "DIVINIUM/UI/Visual Theme")]
    public sealed class DiviniumUiTheme : ScriptableObject
    {
        [Header("Typography")]
        [SerializeField] private Font menuFont;
        [SerializeField] private Font bodyFont;

        [Header("Palette")]
        [SerializeField] private Color abyss = new Color32(17, 24, 43, 255);
        [SerializeField] private Color slate = new Color32(38, 52, 71, 255);
        [SerializeField] private Color parchment = new Color32(233, 221, 194, 255);
        [SerializeField] private Color primaryText = new Color32(243, 232, 206, 255);
        [SerializeField] private Color inactiveText = new Color32(184, 170, 140, 255);
        [SerializeField] private Color bronze = new Color32(169, 120, 60, 255);
        [SerializeField] private Color mutedGold = new Color32(199, 161, 91, 255);
        [SerializeField] private Color naturalAccent = new Color32(88, 117, 109, 255);
        [SerializeField] private Color leviathan = new Color32(37, 62, 120, 255);

        [Header("Selection")]
        [SerializeField, Min(0f)] private float selectionDuration = 0.22f;
        [SerializeField, Range(1f, 1.1f)] private float selectionScale = 1.035f;
        [SerializeField, Range(0f, 1f)] private float inactiveTextAlpha = 0.75f;
        [SerializeField, Range(0f, 1f)] private float glowAlpha = 0.24f;

        public Font MenuFont => menuFont;
        public Font BodyFont => bodyFont;
        public Color Abyss => abyss;
        public Color Slate => slate;
        public Color Parchment => parchment;
        public Color PrimaryText => primaryText;
        public Color InactiveText => inactiveText;
        public Color Bronze => bronze;
        public Color MutedGold => mutedGold;
        public Color NaturalAccent => naturalAccent;
        public Color Leviathan => leviathan;
        public float SelectionDuration => selectionDuration;
        public float SelectionScale => selectionScale;
        public float InactiveTextAlpha => inactiveTextAlpha;
        public float GlowAlpha => glowAlpha;
    }
}
