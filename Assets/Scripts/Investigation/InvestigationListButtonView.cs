using System;
using UnityEngine;
using UnityEngine.UI;

namespace DiviniumShardana.Investigation
{
    [DisallowMultipleComponent]
    public sealed class InvestigationListButtonView : MonoBehaviour
    {
        public Button button;
        public Image background;
        public Image accent;
        public Text titleText;
        public Text subtitleText;
        public Text statusText;

        [SerializeField] private Color normalColor =
            new Color(0.035f, 0.045f, 0.052f, 0.96f);
        [SerializeField] private Color selectedColor =
            new Color(0.075f, 0.12f, 0.13f, 0.98f);
        [SerializeField] private Color lockedColor =
            new Color(0.025f, 0.029f, 0.033f, 0.74f);
        [SerializeField] private Color activeAccent =
            new Color(0.04f, 0.66f, 0.68f, 1f);
        [SerializeField] private Color inactiveAccent =
            new Color(0.34f, 0.31f, 0.24f, 0.7f);

        public string BoundId { get; private set; }
        public bool HasCoreReferences =>
            button != null &&
            background != null &&
            accent != null &&
            titleText != null &&
            subtitleText != null &&
            statusText != null;

        public void Bind(
            string id,
            string title,
            string subtitle,
            string status,
            bool interactable,
            bool selected,
            Action onSelected)
        {
            BoundId = id;
            titleText.text = title ?? string.Empty;
            subtitleText.text = subtitle ?? string.Empty;
            statusText.text = status ?? string.Empty;
            button.interactable = interactable;
            button.onClick.RemoveAllListeners();
            if (onSelected != null)
            {
                button.onClick.AddListener(() => onSelected());
            }
            background.color = !interactable
                ? lockedColor
                : selected ? selectedColor : normalColor;
            accent.color = selected ? activeAccent : inactiveAccent;
        }
    }
}
