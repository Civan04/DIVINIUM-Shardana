using DiviniumShardana.UI;
using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DiviniumShardana.Combat
{
    [DisallowMultipleComponent]
    public sealed class CombatantCardView : MonoBehaviour, IPointerClickHandler, ISubmitHandler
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
        [Header("Single Status Badge")]
        [SerializeField] private Image statusIcon;
        [SerializeField] private Text additionalStatusText;
        [SerializeField] private Sprite defendingIcon, dodgingIcon, barrierIcon, chargingIcon, modifierIcon;
        public Image StatusIcon => statusIcon;
        public Text AdditionalStatusText => additionalStatusText;
        public string DisplayedStatusId { get; private set; }
        public int AdditionalStatusCount { get; private set; }
        public bool HasStatusBadgeReferences => statusIcon != null && additionalStatusText != null &&
            defendingIcon != null && dodgingIcon != null && barrierIcon != null && chargingIcon != null && modifierIcon != null;

        private Color restingOverlayColor = Color.clear;
        private bool presentationFocused;
        private bool defeated;
        private float focusScale = 1f;
        private CombatStageActorView stageActor;
        private Action inspect;
        private string fullName, fullStatus, fullIntent;
        private Vector2 lastSize;
        private bool labelsDirty;

        public void AttachStage(CombatStageActorView stage) { stageActor = stage; }
        public CombatStageActorView StageActor => stageActor;
        public void ResetApproach() { stageActor?.ResetApproach(); }
        public void SetInspection(Action action) { inspect = action; }
        public Button InspectionButton => GetComponent<Button>();
        public void OnPointerClick(PointerEventData data) { if (data.button == PointerEventData.InputButton.Left) inspect?.Invoke(); }
        public void OnSubmit(BaseEventData data) { inspect?.Invoke(); }
        public Sprite ConditionIcon(string id) => id == "defending" ? defendingIcon : id == "dodging" ? dodgingIcon :
            id == "barrier" ? barrierIcon : id == "charging" ? chargingIcon : modifierIcon;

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
        public Camera FeedbackCamera => stageActor != null ? stageActor.WorldCamera : null;
        public Vector3 FeedbackWorldPosition =>
            stageActor != null ? stageActor.FeedbackPosition : feedbackAnchor.TransformPoint(feedbackAnchor.rect.center);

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
                ? DiviniumUiPalette.NaturalAccent(this)
                : DiviniumUiPalette.Bronze(this);
            background.color = currentActor
                ? DiviniumUiPalette.Slate(this)
                : DiviniumUiPalette.WithAlpha(
                    DiviniumUiPalette.Abyss(this),
                    0.96f);
            sideAccent.color = SideColor;
            portraitImage.sprite = combatant.Portrait;
            portraitImage.preserveAspect = true;
            portraitImage.color = combatant.Portrait != null
                ? Color.white
                : DiviniumUiPalette.WithAlpha(SideColor, 0.82f);
            fullName = combatant.DisplayName; nameText.text = fullName;
            labelsDirty = true;
            roleText.text = combatant.RoleName;
            levelText.text = levelLabel + " " + combatant.Level;
            healthText.text = healthLabel + " " +
                combatant.CurrentHealth + "/" + combatant.MaximumHealth;
            healthSlider.SetValueWithoutNotify(
                combatant.CurrentHealth / (float)combatant.MaximumHealth);
            energyText.text = energyLabel + " " +
                combatant.Energy + "/" + combatant.MaximumEnergy;
            energySlider.SetValueWithoutNotify(
                combatant.Energy / (float)combatant.MaximumEnergy);
            fullStatus = status ?? string.Empty; statusText.text = fullStatus;
            statusText.gameObject.SetActive(!string.IsNullOrWhiteSpace(status));
            LayoutRebuilder.MarkLayoutForRebuild(RectTransform);
            fullIntent = intent ?? string.Empty; intentText.text = fullIntent;
            // Analysis details remain available in inspection, not a second tiny HUD row.
            intentText.gameObject.SetActive(false);
            defeated = combatant.IsDefeated;
            presentationFocused = false;
            restingOverlayColor = new Color(
                SideColor.r,
                SideColor.g,
                SideColor.b,
                0f);
            ResetPresentationState();
        }

        public void ApplyStatusBadge(CombatantState actor, bool charging)
        {
            if (!HasStatusBadgeReferences) return;
            Sprite sprite = null; int count = 0;
            DisplayedStatusId = null;
            if (!actor.IsDefeated)
            {
                foreach (var status in actor.Statuses)
                {
                    if (status?.Definition == null) continue;
                    if (count == 0) { sprite = status.Definition.Icon; DisplayedStatusId = status.Definition.StatusId; }
                    count++;
                }
                void AddCondition(bool active, Sprite icon, string id)
                {
                    if (!active) return;
                    if (count == 0) { sprite = icon; DisplayedStatusId = id; }
                    count++;
                }
                AddCondition(actor.IsGuarding, defendingIcon, "defending");
                AddCondition(actor.IsDodging, dodgingIcon, "dodging");
                AddCondition(actor.BarrierHealth > 0, barrierIcon, "barrier");
                AddCondition(charging, chargingIcon, "charging");
                foreach (var modifier in actor.Modifiers) AddCondition(true, modifierIcon, modifier.Kind.ToString());
            }
            AdditionalStatusCount = Mathf.Max(0, count - 1);
            statusIcon.sprite = sprite;
            statusIcon.gameObject.SetActive(sprite != null);
            additionalStatusText.text = AdditionalStatusCount > 0 ? "+" + AdditionalStatusCount : string.Empty;
            additionalStatusText.gameObject.SetActive(sprite != null && AdditionalStatusCount > 0);
            // An unconfigured custom status keeps the textual fallback instead of disappearing.
            statusText.gameObject.SetActive(actor.IsDefeated || sprite == null && count > 0);
            LayoutRebuilder.MarkLayoutForRebuild(RectTransform);
        }

        private void LateUpdate()
        {
            if (!labelsDirty && lastSize == RectTransform.rect.size) return;
            labelsDirty = false; lastSize = RectTransform.rect.size;
            FitLine(nameText, fullName); FitLine(statusText, fullStatus); FitLine(intentText, fullIntent);
        }

        private static void FitLine(Text text, string value)
        {
            if (string.IsNullOrEmpty(value) || !text.gameObject.activeInHierarchy) return;
            string visible = value.Replace('\n', ' ');
            var settings = text.GetGenerationSettings(text.rectTransform.rect.size);
            float width = text.rectTransform.rect.width * text.pixelsPerUnit;
            while (visible.Length > 4 && text.cachedTextGeneratorForLayout.GetPreferredWidth(visible, settings) > width)
                visible = visible.Substring(0, visible.EndsWith("...") ? visible.Length - 4 : visible.Length - 1).TrimEnd() + "...";
            text.text = visible;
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
            if (stageActor != null)
            {
                stageActor.SetFrame(overlayColor, overlayAlpha, baseScale * Mathf.Max(.01f, scale), rotation, alpha);
                return;
            }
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
            if (stageActor != null)
                stageActor.SetFrame(restingOverlayColor, restingOverlayColor.a, presentationFocused ? focusScale : 1, 0, RestingAlpha);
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
