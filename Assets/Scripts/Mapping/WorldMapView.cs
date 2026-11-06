using System;
using System.Collections.Generic;
using DiviniumShardana.UI;
using DiviniumShardana.SaveSystem;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DiviniumShardana.Mapping
{
    [DisallowMultipleComponent]
    public sealed class WorldMapView : MonoBehaviour, IScrollHandler
    {
        public WorldMapDefinition definition;
        public ScrollRect scroll;
        public Image artwork;
        public MapMarkerVisual markerTemplate;
        public RectTransform playerMarker;
        private readonly List<MapMarkerVisual> markers = new List<MapMarkerVisual>();
        private float zoom;
        private Vector2 viewportSize;
        private GameObject lastFocusedMarker;
        public event Action<WorldMapLocation> LocationSelected;
        public event Action<float> ZoomChanged;
        public float Zoom => zoom;
        public bool HasPlayerPosition { get; private set; }
        public Vector2 PlayerMapPosition { get; private set; }
        public Button FirstMarkerButton => markers.Count > 0 ? markers[0].Button : null;

        public bool IsKnown(WorldMapLocation location, FastTravelService travel) => location != null &&
            (travel?.IsKnown(location) == true || (MapSystemController.Instance?.AreaDefinition != null &&
                definition?.LocationRevealedIn(MapSystemController.Instance.AreaDefinition) == location.Id));

        public void Refresh(FastTravelService travel, string selectedId)
        {
            foreach (var marker in markers) if (marker != null) { marker.gameObject.SetActive(false); Destroy(marker.gameObject); }
            markers.Clear();
            if (definition == null || artwork == null || markerTemplate == null) return;
            artwork.sprite = definition.Artwork;
            var icons = Resources.Load<GameIconCatalog>("UI/GameIconCatalog");
            foreach (var location in definition.Locations)
            {
                if (location == null) continue;
                bool known = IsKnown(location, travel);
                // Undiscovered settlements do not reveal names or future story destinations.
                if (!known) continue;
                var marker = Instantiate(markerTemplate, artwork.transform);
                var data = new MapMarkerDefinition();
                string name = location.Name;
                data.Configure(location.Id, "", name, name, "", "", "", Vector3.zero,
                    MapMarkerCategory.Service, Color.white, true, false, true, false, location.MarkerIcon != null ? location.MarkerIcon : icons?.Find(location.IconId));
                var captured = location;
                marker.Present(data, false, location.Id == selectedId, _ => LocationSelected?.Invoke(captured));
                if (location.MarkerIcon != null) marker.IconImage.rectTransform.sizeDelta = Vector2.one * location.MarkerIconSize;
                marker.SetViewportPosition(location.Position);
                marker.SetMapTransform(0, Mathf.Lerp(1, 2, zoom));
                marker.gameObject.SetActive(true); markers.Add(marker);
            }
            Fit();
            RefreshPlayerPosition();
        }

        public void SetZoom(float value)
        {
            zoom = Mathf.Clamp01(value);
            if (scroll == null || scroll.content == null) return;
            scroll.content.localScale = Vector3.one * Mathf.Lerp(1, 2, zoom);
            foreach (var marker in markers) marker.SetMapTransform(0, Mathf.Lerp(1, 2, zoom));
            scroll.StopMovement();
            if (zoom <= 0) scroll.content.anchoredPosition = Vector2.zero;
            RefreshPlayerPosition();
        }

        public void Select(string cityId)
        {
            foreach (var marker in markers) marker.SetSelected(marker.Definition.MarkerId == cityId);
            var location = definition?.Find(cityId);
            if (location == null || scroll == null) return;
            Vector2 size = scroll.content.rect.size * Mathf.Lerp(1, 2, zoom);
            Vector2 desired = (Vector2.one * .5f - location.Position) * size;
            Vector2 limit = Vector2.Max(Vector2.zero, (size - scroll.viewport.rect.size) * .5f);
            scroll.StopMovement();
            scroll.content.anchoredPosition = new Vector2(Mathf.Clamp(desired.x, -limit.x, limit.x), Mathf.Clamp(desired.y, -limit.y, limit.y));
        }

        public void OnScroll(PointerEventData data)
        { SetZoom(zoom + Mathf.Clamp(data.scrollDelta.y, -1, 1) * .1f); ZoomChanged?.Invoke(zoom); }

        private void LateUpdate()
        {
            if (scroll != null && scroll.viewport.rect.size != viewportSize) Fit();
            FocusSelectedMarker();
            RefreshPlayerPosition();
        }

        private void FocusSelectedMarker()
        {
            var focused = EventSystem.current?.currentSelectedGameObject;
            if (focused == lastFocusedMarker) return;
            lastFocusedMarker = focused;
            foreach (var marker in markers)
                if (marker.Button != null && marker.Button.gameObject == focused)
                { Select(marker.Definition.MarkerId); break; }
        }

        public void RefreshPlayerPosition()
        {
            var map = MapSystemController.Instance;
            Vector2 projected = default;
            HasPlayerPosition = GameSaveSession.IsGameplayReady && map?.Player != null && definition != null &&
                definition.TryProjectPlayer(map.AreaDefinition, map.Player.position, out projected);
            PlayerMapPosition = projected;
            if (playerMarker == null) return;
            playerMarker.gameObject.SetActive(HasPlayerPosition);
            if (!HasPlayerPosition) return;
            playerMarker.anchorMin = playerMarker.anchorMax = projected;
            playerMarker.anchoredPosition = Vector2.zero;
            playerMarker.localScale = Vector3.one / Mathf.Lerp(1, 2, zoom);
            playerMarker.SetAsLastSibling();
        }

        private void Fit()
        {
            if (scroll == null || artwork?.sprite == null) return;
            viewportSize = scroll.viewport.rect.size;
            Vector2 size = artwork.sprite.rect.size;
            float scale = Mathf.Max(viewportSize.x / size.x, viewportSize.y / size.y);
            scroll.content.sizeDelta = size * scale;
            lastFocusedMarker = null;
            SetZoom(zoom);
        }
    }
}
