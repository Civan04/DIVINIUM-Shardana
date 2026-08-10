using System;
using DiviniumShardana.UI;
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
                ? DiviniumUiPalette.WithAlpha(
                    DiviniumUiPalette.Abyss(this),
                    0.58f)
                : selected
                    ? DiviniumUiPalette.Slate(this)
                    : DiviniumUiPalette.WithAlpha(
                        DiviniumUiPalette.Abyss(this),
                        0.96f);
            accent.color = selected
                ? DiviniumUiPalette.NaturalAccent(this)
                : DiviniumUiPalette.WithAlpha(
                    DiviniumUiPalette.Bronze(this),
                    0.55f);
        }
    }
}
