using System;
using UnityEngine;
using UnityEngine.UI;

namespace DiviniumShardana.Mapping
{
    [DisallowMultipleComponent]
    public sealed class MapMarkerVisual : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private Image markerImage;
        [SerializeField] private Image selectionImage;
        [SerializeField] private Text label;

        private MapMarkerDefinition definition;
        private Action<MapMarkerDefinition> selected;

        public MapMarkerDefinition Definition => definition;
        public Button Button => button;
        public Text Label => label;
        public Image IconImage => markerImage;

        public void ConfigureReferences(
            Button configuredButton,
            Image configuredMarkerImage,
            Image configuredSelectionImage,
            Text configuredLabel)
        {
            button = configuredButton;
            markerImage = configuredMarkerImage;
            selectionImage = configuredSelectionImage;
            label = configuredLabel;
        }

        public void Present(
            MapMarkerDefinition marker,
            bool showLabel,
            bool isSelected,
            Action<MapMarkerDefinition> onSelected)
        {
            definition = marker;
            selected = onSelected;
            if (markerImage != null)
            {
                markerImage.sprite = marker?.Icon;
                markerImage.color = marker != null ? marker.Color : Color.white;
                markerImage.preserveAspect = marker?.Icon != null;
            }
            if (label != null)
            {
                label.gameObject.SetActive(showLabel);
                label.text = marker?.DisplayName?.Resolve() ?? string.Empty;
            }
            if (button != null)
            {
                button.interactable = marker != null;
                button.enabled = marker != null && marker.Category != MapMarkerCategory.Npc;
                button.onClick.RemoveListener(HandleSelected);
                button.onClick.AddListener(HandleSelected);
            }
            SetSelected(isSelected);
        }

        public void SetViewportPosition(Vector2 viewportPosition)
        {
            RectTransform rectTransform = transform as RectTransform;
            if (rectTransform == null)
            {
                return;
            }

            rectTransform.anchorMin = viewportPosition;
            rectTransform.anchorMax = viewportPosition;
            rectTransform.anchoredPosition = Vector2.zero;
        }

        public void SetMapTransform(
            float mapRotationDegrees,
            float parentScale)
        {
            transform.localEulerAngles = new Vector3(
                0f,
                0f,
                -mapRotationDegrees);
            float inverseScale = 1f / Mathf.Max(0.01f, parentScale);
            transform.localScale = Vector3.one * inverseScale;
        }

        public void SetSelected(bool value)
        {
            if (selectionImage != null)
            {
                Color color = selectionImage.color;
                color.a = value ? 0.95f : 0f;
                selectionImage.color = color;
            }
        }

        private void HandleSelected()
        {
            if (definition != null && definition.Category != MapMarkerCategory.Npc)
            {
                selected?.Invoke(definition);
            }
        }
    }
}
