using System;
using DiviniumShardana.Audio;
using DiviniumShardana.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DiviniumShardana.Combat
{
    [DisallowMultipleComponent]
    public sealed class CombatOptionButtonView : MonoBehaviour,
        IPointerEnterHandler,
        ISelectHandler
    {
        [SerializeField] private Button button;
        [SerializeField] private Image background;
        [SerializeField] private Image accent;
        [SerializeField] private Text titleText;
        [SerializeField] private Text detailText;
        [SerializeField] private Image iconImage;
        [SerializeField] private CombatIdentityIconView identityIcons;
        [SerializeField] private Text identityTitleText;

        private Action submit;
        private Action preview;
        private bool wired;
        private bool titleLayoutCaptured;
        private Vector2 titleAnchorMin, titleAnchorMax;
        private TextAnchor titleAlignment;
        private bool iconLayoutCaptured;
        private float titleLeft, detailLeft;

        public Button Button => button;
        public string Title => titleText != null ? titleText.text : string.Empty;
        public Image IconImage => iconImage;
        public CombatIdentityIconView IdentityIcons => identityIcons;

        public void SetIdentity(CombatantState actor, Func<string, bool> hasFlag)
        {
            bool visible = actor != null && identityIcons != null && identityTitleText != null;
            if (visible) SetIcon(null);
            if (titleText != null) titleText.gameObject.SetActive(!visible);
            if (identityIcons == null) return;
            identityIcons.gameObject.SetActive(visible);
            if (!visible) return;
            identityTitleText.text = Title;
            identityIcons.Present(actor, actor.IsAnalyzed, hasFlag);
        }

        public void SetIcon(Sprite sprite)
        {
            SetIdentity(null, null);
            if (iconImage == null) return;
            if (!iconLayoutCaptured)
            {
                titleLeft = titleText.rectTransform.offsetMin.x;
                detailLeft = detailText.rectTransform.offsetMin.x;
                iconLayoutCaptured = true;
            }
            iconImage.sprite = sprite; iconImage.preserveAspect = true;
            iconImage.raycastTarget = false; iconImage.gameObject.SetActive(sprite != null);
            float space = sprite != null ? 48f : 0f;
            var offset = titleText.rectTransform.offsetMin; offset.x = titleLeft + space;
            titleText.rectTransform.offsetMin = offset;
            offset = detailText.rectTransform.offsetMin; offset.x = detailLeft + space;
            detailText.rectTransform.offsetMin = offset;
        }
        public void UseAsTargetOverlay(RectTransform card)
        {
            transform.SetParent(card, false);
            var rect = (RectTransform)transform;
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero;
            var layout = GetComponent<LayoutElement>() ?? gameObject.AddComponent<LayoutElement>();
            layout.ignoreLayout = true;
            background.color = Color.clear; accent.enabled = false;
            titleText.gameObject.SetActive(false); detailText.gameObject.SetActive(false);
            button.transition = Selectable.Transition.None;
            var selection = GetComponent<MenuSelectionVisual>();
            if (selection != null) { selection.enabled = false; selection.Accent.gameObject.SetActive(false); }
            background.color = Color.clear;
        }
        public bool HasCoreReferences =>
            button != null &&
            background != null &&
            accent != null &&
            titleText != null &&
            detailText != null;

        private void Awake()
        {
            Wire();
        }

        public void Configure(
            Button configuredButton,
            Image configuredBackground,
            Image configuredAccent,
            Text configuredTitle,
            Text configuredDetail)
        {
            button = configuredButton;
            background = configuredBackground;
            accent = configuredAccent;
            titleText = configuredTitle;
            detailText = configuredDetail;
            Wire();
        }

        public void Bind(
            string title,
            string detail,
            bool interactable,
            Action submitAction,
            Action previewAction,
            Color accentColor)
        {
            Wire();
            submit = submitAction;
            preview = previewAction;
            SetIcon(null);
            titleText.text = title ?? string.Empty;
            detailText.text = detail ?? string.Empty;
            bool hasDetail = !string.IsNullOrWhiteSpace(detail);
            detailText.gameObject.SetActive(hasDetail);
            if (!titleLayoutCaptured)
            {
                titleAnchorMin = titleText.rectTransform.anchorMin;
                titleAnchorMax = titleText.rectTransform.anchorMax;
                titleAlignment = titleText.alignment;
                titleLayoutCaptured = true;
            }
            titleText.rectTransform.anchorMin = hasDetail ? titleAnchorMin : new Vector2(titleAnchorMin.x, 0);
            titleText.rectTransform.anchorMax = hasDetail ? titleAnchorMax : new Vector2(titleAnchorMax.x, 1);
            titleText.alignment = hasDetail ? titleAlignment : TextAnchor.MiddleLeft;
            button.interactable = interactable;
            accent.color = interactable
                ? accentColor
                : DiviniumUiPalette.WithAlpha(
                    DiviniumUiPalette.InactiveText(this),
                    0.45f);
            background.color = DiviniumUiPalette.WithAlpha(
                DiviniumUiPalette.Abyss(this),
                0.96f);
            gameObject.SetActive(true);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (button != null && button.interactable)
            {
                UIAudioService.Play(UISound.Hover);
                preview?.Invoke();
            }
        }

        public void OnSelect(BaseEventData eventData)
        {
            if (button != null && button.interactable)
            {
                UIAudioService.Play(UISound.Hover);
                preview?.Invoke();
            }
        }

        private void Wire()
        {
            if (wired || button == null)
            {
                return;
            }
            wired = true;
            button.onClick.AddListener(HandleSubmit);
        }

        private void HandleSubmit()
        {
            if (button == null || !button.interactable)
            {
                return;
            }
            UIAudioService.Play(UISound.Submit);
            submit?.Invoke();
        }
    }
}
