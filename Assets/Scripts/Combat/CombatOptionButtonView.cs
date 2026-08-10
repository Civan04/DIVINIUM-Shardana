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

        private Action submit;
        private Action preview;
        private bool wired;

        public Button Button => button;
        public string Title => titleText != null ? titleText.text : string.Empty;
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
            titleText.text = title ?? string.Empty;
            detailText.text = detail ?? string.Empty;
            detailText.gameObject.SetActive(!string.IsNullOrWhiteSpace(detail));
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
