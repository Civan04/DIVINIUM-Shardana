using System;
using DiviniumShardana.Audio;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DiviniumShardana.Economy
{
    [DisallowMultipleComponent]
    public sealed class ShopStockButtonView : MonoBehaviour,
        IPointerEnterHandler,
        ISelectHandler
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
                : new Color(0.04f, 0.66f, 0.68f, 1f);
            background.color = selected
                ? new Color(0.105f, 0.13f, 0.15f, 1f)
                : new Color(0.035f, 0.04f, 0.055f, 0.98f);
            accent.color = available
                ? new Color(0.76f, 0.53f, 0.16f, 1f)
                : new Color(0.32f, 0.34f, 0.35f, 1f);
            button.interactable = true;
            gameObject.SetActive(true);
        }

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
                select?.Invoke();
            }
        }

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
