using System;
using System.Collections.Generic;
using DiviniumShardana.Combat;
using UnityEngine;
using UnityEngine.UI;

namespace DiviniumShardana.Mapping
{
    public enum MapPresentationMode
    {
        Minimap,
        FullMap
    }

    [DisallowMultipleComponent]
    public sealed class MapView : MonoBehaviour
    {
        [SerializeField] private MapSystemController controller;
        [SerializeField] private MapPresentationMode presentationMode;
        [SerializeField] private RawImage mapImage;
        [SerializeField] private RawImage fogImage;
        [SerializeField] private RectTransform rotationRoot;
        [SerializeField] private GameObject northIndicator;
        [SerializeField] private RectTransform playerMarker;
        [SerializeField] private RectTransform markerContainer;
        [SerializeField] private MapMarkerVisual markerTemplate;
        [SerializeField] private bool showMarkerLabels;

        private readonly Dictionary<string, MapMarkerVisual> markerVisuals =
            new Dictionary<string, MapMarkerVisual>(StringComparer.OrdinalIgnoreCase);
        private string selectedMarkerId;
        private float contentRotationDegrees;
        private float contentScale = 1f;
        private Canvas explorationCanvas;
        private bool suppressedForCombat;
        private bool previousCanvasEnabled;

        public MapPresentationMode PresentationMode => presentationMode;
        public RawImage MapImage => mapImage;
        public RawImage FogImage => fogImage;
        public RectTransform RotationRoot => rotationRoot;
        public RectTransform PlayerMarker => playerMarker;
        public RectTransform MarkerContainer => markerContainer;
        public MapMarkerVisual MarkerTemplate => markerTemplate;
        public int VisibleMarkerCount { get; private set; }
        public float ContentRotationDegrees => contentRotationDegrees;
        public float ContentScale => contentScale;
        public bool HasRotationRoot => rotationRoot != null;
        public bool HasCoreReferences => mapImage != null && fogImage != null && playerMarker != null;
        public event Action<MapMarkerDefinition> MarkerSelected;

        private void OnEnable()
        {
            if (presentationMode == MapPresentationMode.Minimap) explorationCanvas = GetComponentInParent<Canvas>();
            ResolveController()?.RegisterView(this);
        }

        private void OnDisable()
        {
            RestoreExplorationCanvas();
            controller?.UnregisterView(this);
        }

        private void LateUpdate()
        {
            if (presentationMode != MapPresentationMode.Minimap) { RestoreExplorationCanvas(); return; }
            explorationCanvas ??= GetComponentInParent<Canvas>();
            if (explorationCanvas == null) return;
            if (CombatController.IsCombatActive)
            {
                if (!suppressedForCombat) previousCanvasEnabled = explorationCanvas.enabled;
                explorationCanvas.enabled = false;
                suppressedForCombat = true;
            }
            else RestoreExplorationCanvas();
        }

        private void RestoreExplorationCanvas()
        {
            if (suppressedForCombat && explorationCanvas != null) explorationCanvas.enabled = previousCanvasEnabled;
            suppressedForCombat = false;
        }

        public void Configure(
            MapSystemController configuredController,
            MapPresentationMode configuredMode,
            RawImage configuredMapImage,
            RawImage configuredFogImage,
            RectTransform configuredPlayerMarker,
            RectTransform configuredMarkerContainer = null,
            MapMarkerVisual configuredMarkerTemplate = null,
            bool configuredShowMarkerLabels = false,
            RectTransform configuredRotationRoot = null,
            GameObject configuredNorthIndicator = null)
        {
            controller = configuredController;
            presentationMode = configuredMode;
            mapImage = configuredMapImage;
            fogImage = configuredFogImage;
            rotationRoot = configuredRotationRoot;
            northIndicator = configuredNorthIndicator;
            playerMarker = configuredPlayerMarker;
            markerContainer = configuredMarkerContainer;
            markerTemplate = configuredMarkerTemplate;
            showMarkerLabels = configuredShowMarkerLabels;
        }

        public void SetPresentationMode(MapPresentationMode mode)
        {
            if (presentationMode == mode)
            {
                return;
            }

            presentationMode = mode;
            ResolveController()?.NotifyViewModeChanged();
        }

        public void BindTextures(Texture mapTexture, Texture fogTexture)
        {
            if (mapImage != null)
            {
                mapImage.texture = mapTexture;
            }
            if (fogImage != null)
            {
                fogImage.texture = fogTexture;
            }
        }

        public void SetFogUvRect(Rect uvRect)
        {
            if (fogImage != null)
            {
                fogImage.uvRect = uvRect;
            }
        }

        public void SetContentRotation(
            float headingDegrees,
            float coverageScale,
            bool rotateWithPlayer)
        {
            bool canRotate = presentationMode == MapPresentationMode.Minimap &&
                rotateWithPlayer && rotationRoot != null;
            contentRotationDegrees = canRotate
                ? Mathf.Repeat(headingDegrees, 360f)
                : 0f;
            contentScale = canRotate
                ? Mathf.Max(1f, coverageScale)
                : 1f;

            if (rotationRoot != null)
            {
                rotationRoot.localEulerAngles = new Vector3(
                    0f,
                    0f,
                    contentRotationDegrees);
                rotationRoot.localScale = Vector3.one * contentScale;
            }
            if (northIndicator != null)
            {
                northIndicator.SetActive(!canRotate);
            }

            foreach (KeyValuePair<string, MapMarkerVisual> pair in markerVisuals)
            {
                pair.Value?.SetMapTransform(
                    contentRotationDegrees,
                    contentScale);
            }
        }

        public static float CalculateRotationCoverageScale(
            float aspect,
            float headingDegrees)
        {
            float safeAspect = Mathf.Max(0.1f, aspect);
            float radians = headingDegrees * Mathf.Deg2Rad;
            float cosine = Mathf.Abs(Mathf.Cos(radians));
            float sine = Mathf.Abs(Mathf.Sin(radians));
            float widthScale = cosine + sine / safeAspect;
            float heightScale = cosine + sine * safeAspect;
            return Mathf.Max(1f, widthScale, heightScale);
        }

        public void SetPlayerMarker(Vector2 viewportPosition, float headingDegrees, bool visible)
        {
            if (playerMarker == null)
            {
                return;
            }

            playerMarker.gameObject.SetActive(visible);
            if (!visible)
            {
                return;
            }

            Vector2 clampedPosition = new Vector2(
                Mathf.Clamp01(viewportPosition.x),
                Mathf.Clamp01(viewportPosition.y));
            playerMarker.anchorMin = clampedPosition;
            playerMarker.anchorMax = clampedPosition;
            playerMarker.anchoredPosition = Vector2.zero;
            playerMarker.localEulerAngles = new Vector3(
                0f,
                0f,
                -headingDegrees + contentRotationDegrees);
        }

        public void SyncMarkers(
            IReadOnlyList<MapMarkerDefinition> markers,
            Camera mapCamera,
            Func<MapMarkerDefinition, bool> isVisible)
        {
            if (markerContainer == null || markerTemplate == null || markers == null || mapCamera == null)
            {
                VisibleMarkerCount = 0;
                return;
            }

            var visibleIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            VisibleMarkerCount = 0;
            for (int i = 0; i < markers.Count; i++)
            {
                MapMarkerDefinition marker = markers[i];
                if (marker == null || string.IsNullOrWhiteSpace(marker.MarkerId) ||
                    isVisible != null && !isVisible(marker))
                {
                    continue;
                }

                Vector3 viewport = mapCamera.WorldToViewportPoint(marker.WorldPosition);
                bool insideViewport = viewport.z > 0f &&
                    viewport.x >= 0f && viewport.x <= 1f &&
                    viewport.y >= 0f && viewport.y <= 1f;
                if (!insideViewport)
                {
                    continue;
                }

                visibleIds.Add(marker.MarkerId);
                if (!markerVisuals.TryGetValue(marker.MarkerId, out MapMarkerVisual visual) || visual == null)
                {
                    visual = Instantiate(markerTemplate, markerContainer);
                    visual.gameObject.name = "Marker - " + marker.MarkerId;
                    markerVisuals[marker.MarkerId] = visual;
                }

                visual.gameObject.SetActive(true);
                visual.SetViewportPosition(new Vector2(viewport.x, viewport.y));
                visual.Present(
                    marker,
                    showMarkerLabels,
                    string.Equals(selectedMarkerId, marker.MarkerId, StringComparison.OrdinalIgnoreCase),
                    HandleMarkerSelected);
                visual.SetMapTransform(
                    contentRotationDegrees,
                    contentScale);
                VisibleMarkerCount++;
            }

            foreach (KeyValuePair<string, MapMarkerVisual> pair in markerVisuals)
            {
                if (pair.Value != null && !visibleIds.Contains(pair.Key))
                {
                    pair.Value.gameObject.SetActive(false);
                }
            }
        }

        public void SelectMarker(string markerId, bool notify = false)
        {
            selectedMarkerId = markerId ?? string.Empty;
            foreach (KeyValuePair<string, MapMarkerVisual> pair in markerVisuals)
            {
                pair.Value?.SetSelected(string.Equals(
                    pair.Key,
                    selectedMarkerId,
                    StringComparison.OrdinalIgnoreCase));
            }

            if (notify && markerVisuals.TryGetValue(selectedMarkerId, out MapMarkerVisual visual) &&
                visual?.Definition != null)
            {
                MarkerSelected?.Invoke(visual.Definition);
            }
        }

        private void HandleMarkerSelected(MapMarkerDefinition marker)
        {
            if (marker == null)
            {
                return;
            }
            SelectMarker(marker.MarkerId);
            MarkerSelected?.Invoke(marker);
        }

        private MapSystemController ResolveController()
        {
            if (controller == null)
            {
                controller = GetComponentInParent<MapSystemController>();
            }
            if (controller == null)
            {
                controller = MapSystemController.Instance;
            }
            return controller;
        }
    }
}
