using DiviniumShardana.Settings;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DiviniumShardana.UI
{
    [DisallowMultipleComponent]
    public sealed class MenuSelectionVisual : MonoBehaviour,
        ISelectHandler,
        IDeselectHandler,
        IPointerEnterHandler,
        IPointerExitHandler
    {
        [SerializeField] private DiviniumUiTheme theme;
        [SerializeField] private Selectable selectable;
        [SerializeField] private Text label;
        [SerializeField] private Image accent;
        [SerializeField] private Shadow glow;

        private Vector3 baseLabelScale = Vector3.one;
        private float highlightProgress;
        private bool pointerInside;
        private bool selected;
        private bool reduceMotion;
        private bool highContrast;

        public DiviniumUiTheme Theme => theme;
        public Selectable Selectable => selectable;
        public Text Label => label;
        public Image Accent => accent;
        public Shadow Glow => glow;
        public float HighlightProgress => highlightProgress;

        public bool HasCoreReferences => theme != null && selectable != null &&
            label != null && accent != null;

        public void Configure(
            DiviniumUiTheme visualTheme,
            Selectable targetSelectable,
            Text targetLabel,
            Image selectionAccent,
            Shadow selectionGlow)
        {
            theme = visualTheme;
            selectable = targetSelectable;
            label = targetLabel;
            accent = selectionAccent;
            glow = selectionGlow;
            CaptureBaseScale();
            RefreshImmediate();
        }

        public void RefreshImmediate()
        {
            selected = EventSystem.current != null &&
                EventSystem.current.currentSelectedGameObject == gameObject;
            highlightProgress = IsHighlighted() ? 1f : 0f;
            ApplyVisuals(highlightProgress);
        }

        private void Awake()
        {
            ResolveReferences();
            CaptureBaseScale();
        }

        private void OnEnable()
        {
            GameSettingsStore.SettingsSaved -= HandleSettingsSaved;
            GameSettingsStore.SettingsSaved += HandleSettingsSaved;
            reduceMotion = GameSettingsStore.ReduceMotion;
            highContrast = GameSettingsStore.HighContrast;
            pointerInside = false;
            RefreshImmediate();
        }

        private void OnDisable()
        {
            GameSettingsStore.SettingsSaved -= HandleSettingsSaved;
            pointerInside = false;
            selected = false;
            highlightProgress = 0f;
            ApplyVisuals(0f);
        }

        private void Update()
        {
            selected = EventSystem.current != null &&
                EventSystem.current.currentSelectedGameObject == gameObject;
            float target = IsHighlighted() ? 1f : 0f;
            if (reduceMotion || theme == null ||
                theme.SelectionDuration <= 0f)
            {
                highlightProgress = target;
            }
            else
            {
                highlightProgress = Mathf.MoveTowards(
                    highlightProgress,
                    target,
                    Time.unscaledDeltaTime / theme.SelectionDuration);
            }

            ApplyVisuals(SmoothStep(highlightProgress));
        }

        public void OnSelect(BaseEventData eventData)
        {
            selected = true;
        }

        public void OnDeselect(BaseEventData eventData)
        {
            selected = false;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            pointerInside = true;
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            pointerInside = false;
        }

        private void HandleSettingsSaved(GameSettingsData settings)
        {
            if (settings == null)
            {
                return;
            }
            reduceMotion = settings.reduceMotion;
            highContrast = settings.highContrast;
            ApplyVisuals(SmoothStep(highlightProgress));
        }

        private void ResolveReferences()
        {
            if (selectable == null)
            {
                selectable = GetComponent<Selectable>();
            }
            if (label == null)
            {
                label = GetComponentInChildren<Text>(true);
            }
        }

        private void CaptureBaseScale()
        {
            if (label != null)
            {
                baseLabelScale = label.rectTransform.localScale;
            }
        }

        private bool IsHighlighted()
        {
            return selectable != null && selectable.IsInteractable() &&
                (selected || pointerInside);
        }

        private void ApplyVisuals(float progress)
        {
            if (theme == null)
            {
                return;
            }

            bool interactable = selectable == null || selectable.IsInteractable();
            Color normal = highContrast ? Color.white : theme.InactiveText;
            normal.a = interactable
                ? theme.InactiveTextAlpha
                : theme.InactiveTextAlpha * 0.45f;
            Color highlighted = highContrast ? Color.yellow : theme.PrimaryText;
            highlighted.a = interactable ? 1f : 0.45f;

            if (label != null)
            {
                label.color = Color.Lerp(normal, highlighted, progress);
                float scale = Mathf.Lerp(1f, theme.SelectionScale, progress);
                label.rectTransform.localScale = baseLabelScale * scale;
            }

            if (accent != null)
            {
                Color accentColor = highContrast ? Color.yellow : theme.Bronze;
                accentColor.a = progress;
                accent.color = accentColor;
                accent.enabled = progress > 0.001f;
            }

            if (glow != null)
            {
                Color glowColor = highContrast ? Color.yellow : theme.MutedGold;
                glowColor.a = theme.GlowAlpha * progress;
                glow.effectColor = glowColor;
            }
        }

        private static float SmoothStep(float value)
        {
            value = Mathf.Clamp01(value);
            return value * value * (3f - 2f * value);
        }
    }
}
