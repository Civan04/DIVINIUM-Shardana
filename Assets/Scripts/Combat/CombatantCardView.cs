using UnityEngine;
using UnityEngine.UI;

namespace DiviniumShardana.Combat
{
    [DisallowMultipleComponent]
    public sealed class CombatantCardView : MonoBehaviour
    {
        [SerializeField] private Image background;
        [SerializeField] private Image sideAccent;
        [SerializeField] private Image portraitImage;
        [SerializeField] private Text nameText;
        [SerializeField] private Text roleText;
        [SerializeField] private Text levelText;
        [SerializeField] private Text healthText;
        [SerializeField] private Slider healthSlider;
        [SerializeField] private Text energyText;
        [SerializeField] private Slider energySlider;
        [SerializeField] private Text statusText;
        [SerializeField] private Text intentText;
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private Image feedbackOverlay;
        [SerializeField] private RectTransform feedbackAnchor;

        private Color restingOverlayColor = Color.clear;
        private bool presentationFocused;
        private bool defeated;
        private float focusScale = 1f;

        public bool HasCoreReferences =>
            background != null &&
            sideAccent != null &&
            portraitImage != null &&
            nameText != null &&
            roleText != null &&
            levelText != null &&
            healthText != null &&
            healthSlider != null &&
            energyText != null &&
            energySlider != null &&
            statusText != null &&
            intentText != null &&
            canvasGroup != null &&
            feedbackOverlay != null &&
            feedbackAnchor != null;

        public string RuntimeId { get; private set; } = string.Empty;
        public CombatSide Side { get; private set; }
        public Color SideColor { get; private set; } = Color.white;
        public RectTransform RectTransform => transform as RectTransform;
        public float RestingAlpha => defeated ? 0.58f : 1f;
        public Vector3 FeedbackWorldPosition =>
            feedbackAnchor.TransformPoint(feedbackAnchor.rect.center);

        public void Configure(
            Image configuredBackground,
            Image configuredSideAccent,
            Image configuredPortrait,
            Text configuredName,
            Text configuredRole,
            Text configuredLevel,
            Text configuredHealth,
            Slider configuredHealthSlider,
            Text configuredEnergy,
            Slider configuredEnergySlider,
            Text configuredStatus,
            Text configuredIntent,
            CanvasGroup configuredCanvasGroup = null,
            Image configuredFeedbackOverlay = null,
            RectTransform configuredFeedbackAnchor = null)
        {
            background = configuredBackground;
            sideAccent = configuredSideAccent;
            portraitImage = configuredPortrait;
            nameText = configuredName;
            roleText = configuredRole;
            levelText = configuredLevel;
            healthText = configuredHealth;
            healthSlider = configuredHealthSlider;
            energyText = configuredEnergy;
            energySlider = configuredEnergySlider;
            statusText = configuredStatus;
            intentText = configuredIntent;
            canvasGroup = configuredCanvasGroup;
            feedbackOverlay = configuredFeedbackOverlay;
            feedbackAnchor = configuredFeedbackAnchor;
        }

        public void Apply(
            CombatantState combatant,
            string levelLabel,
            string healthLabel,
            string energyLabel,
            string status,
            string intent,
            bool currentActor)
        {
            if (combatant == null)
            {
                return;
            }

            RuntimeId = combatant.RuntimeId;
            Side = combatant.Side;
            SideColor = combatant.Side == CombatSide.Party
                ? new Color(0.04f, 0.66f, 0.68f, 1f)
                : new Color(0.76f, 0.53f, 0.16f, 1f);
            background.color = currentActor
                ? new Color(0.13f, 0.17f, 0.18f, 0.99f)
                : new Color(0.025f, 0.03f, 0.04f, 0.98f);
            sideAccent.color = SideColor;
            portraitImage.sprite = combatant.Portrait;
            portraitImage.preserveAspect = true;
            portraitImage.color = combatant.Portrait != null
                ? Color.white
                : new Color(
                    SideColor.r,
                    SideColor.g,
                    SideColor.b,
                    0.82f);
            nameText.text = combatant.DisplayName;
            roleText.text = combatant.RoleName;
            levelText.text = levelLabel + " " + combatant.Level;
            healthText.text = healthLabel + " " +
                combatant.CurrentHealth + " / " + combatant.MaximumHealth;
            healthSlider.SetValueWithoutNotify(
                combatant.CurrentHealth / (float)combatant.MaximumHealth);
            energyText.text = energyLabel + " " +
                combatant.Energy + " / " + combatant.MaximumEnergy;
            energySlider.SetValueWithoutNotify(
                combatant.Energy / (float)combatant.MaximumEnergy);
            statusText.text = status ?? string.Empty;
            statusText.gameObject.SetActive(!string.IsNullOrWhiteSpace(status));
            intentText.text = intent ?? string.Empty;
            intentText.gameObject.SetActive(!string.IsNullOrWhiteSpace(intent));
            defeated = combatant.IsDefeated;
            presentationFocused = false;
            restingOverlayColor = new Color(
                SideColor.r,
                SideColor.g,
                SideColor.b,
                0f);
            ResetPresentationState();
        }

        public void SetPresentationFocus(
            bool focused,
            Color color,
            float configuredFocusScale)
        {
            presentationFocused = focused;
            focusScale = focused
                ? Mathf.Max(1f, configuredFocusScale)
                : 1f;
            restingOverlayColor = new Color(
                color.r,
                color.g,
                color.b,
                focused ? 0.12f : 0f);
            ResetPresentationState();
        }

        public void ApplyPresentationFrame(
            Color overlayColor,
            float overlayAlpha,
            float scale,
            float rotation,
            float alpha)
        {
            float baseScale = presentationFocused ? focusScale : 1f;
            feedbackAnchor.localScale =
                Vector3.one * baseScale * Mathf.Max(0.01f, scale);
            feedbackAnchor.localRotation =
                Quaternion.Euler(0f, 0f, rotation);
            canvasGroup.alpha = Mathf.Clamp01(alpha);

            if (overlayAlpha > 0f)
            {
                feedbackOverlay.color = new Color(
                    overlayColor.r,
                    overlayColor.g,
                    overlayColor.b,
                    Mathf.Clamp01(overlayAlpha));
            }
            else
            {
                feedbackOverlay.color = restingOverlayColor;
            }
        }

        public void ResetPresentationState()
        {
            if (feedbackAnchor != null)
            {
                feedbackAnchor.localScale =
                    Vector3.one *
                    (presentationFocused ? focusScale : 1f);
                feedbackAnchor.localRotation = Quaternion.identity;
            }
            if (canvasGroup != null)
            {
                canvasGroup.alpha = RestingAlpha;
            }
            if (feedbackOverlay != null)
            {
                feedbackOverlay.color = restingOverlayColor;
            }
        }
    }
}
