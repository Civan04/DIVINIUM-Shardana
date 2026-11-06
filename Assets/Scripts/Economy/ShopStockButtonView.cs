using System;
using DiviniumShardana.Audio;
using DiviniumShardana.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DiviniumShardana.Economy
{
    [DisallowMultipleComponent]
    public sealed class ShopStockButtonView : MonoBehaviour,
        IPointerEnterHandler,
        ISelectHandler,
        IScrollHandler
    {
        [SerializeField] private Button button;
        [SerializeField] private Image background;
        [SerializeField] private Image accent;
        [SerializeField] private Image icon;
        [SerializeField] private Text titleText;
        [SerializeField] private Text availabilityText;
        [SerializeField] private Text priceText;

        private Action select;
        private bool wired;

        public Button Button => button;
        public string ItemId { get; private set; }
        public bool HasCoreReferences =>
            button != null &&
            background != null &&
            accent != null &&
            icon != null &&
            titleText != null &&
            availabilityText != null &&
            priceText != null;

        private void Awake()
        {
            Wire();
        }

        public void Configure(
            Button configuredButton,
            Image configuredBackground,
            Image configuredAccent,
            Image configuredIcon,
            Text configuredTitle,
            Text configuredAvailability,
            Text configuredPrice)
        {
            button = configuredButton;
            background = configuredBackground;
            accent = configuredAccent;
            icon = configuredIcon;
            titleText = configuredTitle;
            availabilityText = configuredAvailability;
            priceText = configuredPrice;
            Wire();
        }

        public void Bind(
            string title,
            string availability,
            string price,
            Sprite itemIcon,
            bool selected,
            bool available,
            Action selectAction)
        {
            Wire();
            select = selectAction;
            titleText.text = title ?? string.Empty;
            availabilityText.text = availability ?? string.Empty;
            priceText.text = price ?? string.Empty;
            icon.sprite = itemIcon;
            icon.preserveAspect = true;
            icon.color = itemIcon != null
                ? Color.white
                : DiviniumUiPalette.NaturalAccent(this);
            background.color = selected
                ? DiviniumUiPalette.Slate(this)
                : DiviniumUiPalette.WithAlpha(
                    DiviniumUiPalette.Abyss(this),
                    0.96f);
            accent.color = available
                ? DiviniumUiPalette.MutedGold(this)
                : DiviniumUiPalette.WithAlpha(
                    DiviniumUiPalette.InactiveText(this),
                    0.45f);
            button.interactable = true;
            gameObject.SetActive(true);
        }

        public void SetItemId(string id) => ItemId = id;

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (button != null && button.interactable)
            {
                UIAudioService.Play(UISound.Hover);
                select?.Invoke();
            }
        }

        public void OnSelect(BaseEventData eventData)
        {
            if (button != null && button.interactable)
            {
                UIAudioService.Play(UISound.Hover);
                select?.Invoke();
            }
        }

        public void OnScroll(PointerEventData eventData) => GetComponentInParent<ScrollRect>()?.OnScroll(eventData);

        private void Wire()
        {
            if (wired || button == null)
            {
                return;
            }

            wired = true;
            button.onClick.AddListener(HandleClick);
        }

        private void HandleClick()
        {
            if (button == null || !button.interactable)
            {
                return;
            }
            UIAudioService.Play(UISound.Submit);
            select?.Invoke();
        }
    }
}
