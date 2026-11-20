using System;
using System.Collections.Generic;
using DiviniumShardana.Settings;
using DiviniumShardana.SaveSystem;
using UnityEngine;

namespace DiviniumShardana.Mapping
{
    [DefaultExecutionOrder(-50)]
    [DisallowMultipleComponent]
    public sealed class MapSystemController : MonoBehaviour
    {
        private static MapSystemController instance;

        [Header("Area")]
        [SerializeField] private MapAreaDefinition areaDefinition;
        [SerializeField] private Transform player;

        [Header("Rendering")]
        [SerializeField] private Camera mapCamera;
        [SerializeField] private MapView minimapView;
        [SerializeField, Min(128)] private int renderTextureWidth = 512;
        [SerializeField, Min(128)] private int renderTextureHeight = 320;

        [Header("Discovery Fog")]
        [SerializeField, Min(0.02f)] private float discoveryUpdateInterval = 0.12f;
        [SerializeField, Range(0f, 1f)] private float exploredFogAlpha = 0.48f;
        [SerializeField, Min(0f)] private float currentAreaFeather = 1.25f;
        [SerializeField] private bool respectSightObstacles = true;
        [SerializeField, Min(.1f)] private float sightHeight = 1.1f;
        [SerializeField, Range(128, 2048)] private int sightSamples = 720;
        [SerializeField] private LayerMask sightLayers = ~0;
        private readonly MapVisibilityField visibility = new MapVisibilityField();
        private Vector3 visibilityPosition;
        private float visibilityRadius;
        private bool hasVisibility;

        private readonly HashSet<MapView> views = new HashSet<MapView>();
        private readonly List<MapMarkerDefinition> presentedMarkers = new List<MapMarkerDefinition>();
        private RenderTexture mapTexture;
        private Texture2D fogTexture;
        private Color32[] fogPixels;
        private byte[] discoveredBits;
        private int fogResolution;
        private float discoveryTimer;
        private bool fullMapModeRequested;
        private bool fogDirty;
        private Rect currentFogUvRect = new Rect(0f, 0f, 1f, 1f);
        private float fullMapZoom;
        private Vector3 fullMapFocus;
        private bool hasFullMapFocus;

        public static MapSystemController Instance => instance;
        public MapAreaDefinition AreaDefinition => areaDefinition;
        public Transform Player => player;
        public Camera MapCamera => mapCamera;
        public RenderTexture MapTexture => mapTexture;
        public Texture2D FogTexture => fogTexture;
        public Rect CurrentFogUvRect => currentFogUvRect;
        public bool IsFullMapMode => ResolveFullMapMode();
        public float FullMapZoom => fullMapZoom;
        public float ExploredFraction => CalculateExploredFraction();
        public event Action ExplorationChanged;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetState()
        {
            instance = null;
        }

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Debug.LogError("Gameplay contains more than one MapSystemController.", this);
                enabled = false;
                return;
            }

            instance = this;
            ResolveReferences();
            if (areaDefinition == null || mapCamera == null)
            {
                Debug.LogError("MapSystemController requires an area definition and map camera.", this);
                enabled = false;
                return;
            }

            InitializeDiscovery();
            CreateRuntimeTextures();
            ConfigureMapCamera();
            if (minimapView != null)
            {
                RegisterView(minimapView);
            }
            if (GameSaveSession.IsGameplayReady) RevealPlayerArea(true);
            UpdateMapPresentation();
        }

        private void Update()
        {
            if (!GameSaveSession.IsGameplayReady) return;
            discoveryTimer += Time.unscaledDeltaTime;
            if (discoveryTimer < discoveryUpdateInterval)
            {
                return;
            }

            discoveryTimer = 0f;
            RevealPlayerArea(false);
            RefreshFogTexture(true);
        }

        private void LateUpdate()
        {
            if (!GameSaveSession.IsGameplayReady) return;
            ResolvePlayer();
            UpdateMapPresentation();
        }

        public void RefreshAfterRestore()
        {
            RevealPlayerArea(true);
            RefreshFogTexture(true);
            UpdateMapPresentation();
        }

        private void OnDestroy()
        {
            if (instance == this)
            {
                instance = null;
            }
            if (mapCamera != null)
            {
                mapCamera.targetTexture = null;
            }
            if (mapTexture != null)
            {
                mapTexture.Release();
                Destroy(mapTexture);
            }
            if (fogTexture != null)
            {
                Destroy(fogTexture);
            }
        }

        public void Configure(
            MapAreaDefinition configuredArea,
            Transform configuredPlayer,
            Camera configuredMapCamera,
            MapView configuredMinimapView,
            int configuredTextureWidth = 512,
            int configuredTextureHeight = 320)
        {
            areaDefinition = configuredArea;
            player = configuredPlayer;
            mapCamera = configuredMapCamera;
            minimapView = configuredMinimapView;
            renderTextureWidth = Mathf.Max(128, configuredTextureWidth);
            renderTextureHeight = Mathf.Max(128, configuredTextureHeight);
        }

        public void RegisterView(MapView view)
        {
            if (view == null)
            {
                return;
            }
            views.Add(view);
            view.BindTextures(mapTexture, fogTexture);
            view.SetFogUvRect(currentFogUvRect);
            UpdateViewPlayerMarker(view);
            UpdateViewMarkers(view);
        }

        public void UnregisterView(MapView view)
        {
            if (view != null)
            {
                views.Remove(view);
            }
        }

        public void NotifyViewModeChanged()
        {
            UpdateMapPresentation();
        }

        public void SetFullMapMode(bool active)
        {
            fullMapModeRequested = active;
            UpdateMapPresentation();
        }

        public void SetFullMapZoom(float normalizedZoom)
        {
            fullMapZoom = Mathf.Clamp01(normalizedZoom);
            UpdateMapPresentation();
        }

        public void FocusFullMapOn(Vector3 worldPosition)
        {
            fullMapFocus = worldPosition;
            hasFullMapFocus = true;
            UpdateMapPresentation();
        }

        public void ResetFullMapView()
        {
            fullMapZoom = 0f;
            hasFullMapFocus = false;
            if (areaDefinition != null)
            {
                fullMapFocus = areaDefinition.WorldBounds.center;
            }
            UpdateMapPresentation();
        }

        public bool IsMarkerVisible(MapMarkerDefinition marker, MapPresentationMode mode)
        {
            if (marker == null)
            {
                return false;
            }
            if (marker.Category == MapMarkerCategory.Npc)
            {
                if (player == null || areaDefinition == null) return false;
                float radius = areaDefinition.RevealRadius;
                Vector3 position = marker.WorldPosition;
                if (Vector2.Distance(new Vector2(position.x, position.z), new Vector2(player.position.x, player.position.z)) > radius) return false;
                // Share the fog's bounded discovery cadence instead of raycasting per NPC view/frame.
                if (!hasVisibility)
                    UpdateVisibility(player.position, radius + currentAreaFeather);
                if (!IsInSight(position)) return false;
            }
            if (marker.Category == MapMarkerCategory.Quest &&
                !GameSettingsStore.ShowQuestIndicators)
            {
                return false;
            }

            bool enabledForMode = mode == MapPresentationMode.FullMap
                ? marker.ShowOnFullMap
                : marker.ShowOnMinimap;
            return enabledForMode &&
                (marker.VisibleBeforeDiscovered || IsWorldPositionDiscovered(marker.WorldPosition));
        }

        public bool RevealAt(Vector3 worldPosition, float radius = -1f)
        {
            if (areaDefinition == null || discoveredBits == null)
            {
                return false;
            }

            float revealRadius = radius > 0f ? radius : areaDefinition.RevealRadius;
            Vector2 normalized = areaDefinition.WorldToNormalized(worldPosition);
            Bounds bounds = areaDefinition.WorldBounds;
            int centerX = Mathf.RoundToInt(normalized.x * (fogResolution - 1));
            int centerY = Mathf.RoundToInt(normalized.y * (fogResolution - 1));
            int radiusX = Mathf.CeilToInt(revealRadius / bounds.size.x * fogResolution);
            int radiusY = Mathf.CeilToInt(revealRadius / bounds.size.z * fogResolution);
            UpdateVisibility(worldPosition, revealRadius + currentAreaFeather);
            bool changed = false;

            for (int y = Mathf.Max(0, centerY - radiusY); y <= Mathf.Min(fogResolution - 1, centerY + radiusY); y++)
            {
                for (int x = Mathf.Max(0, centerX - radiusX); x <= Mathf.Min(fogResolution - 1, centerX + radiusX); x++)
                {
                    Vector2 cellNormalized = new Vector2(
                        (x + 0.5f) / fogResolution,
                        (y + 0.5f) / fogResolution);
                    Vector3 cellWorld = areaDefinition.NormalizedToWorld(cellNormalized, worldPosition.y);
                    Vector2 delta = new Vector2(cellWorld.x - worldPosition.x, cellWorld.z - worldPosition.z);
                    if (delta.sqrMagnitude > revealRadius * revealRadius || !IsInSight(cellWorld))
                    {
                        continue;
                    }

                    int index = y * fogResolution + x;
                    if (!GetDiscovered(index))
                    {
                        SetDiscovered(index, true);
                        changed = true;
                    }
                }
            }

            if (changed)
            {
                fogDirty = true;
                GameSaveSession.PublishAfterRestore(() => ExplorationChanged?.Invoke());
            }
            return changed;
        }

        public bool IsWorldPositionDiscovered(Vector3 worldPosition)
        {
            if (areaDefinition == null || discoveredBits == null)
            {
                return false;
            }

            Vector2 normalized = areaDefinition.WorldToNormalized(worldPosition);
            if (normalized.x < 0f || normalized.x > 1f || normalized.y < 0f || normalized.y > 1f)
            {
                return false;
            }
            int x = Mathf.Clamp(Mathf.FloorToInt(normalized.x * fogResolution), 0, fogResolution - 1);
            int y = Mathf.Clamp(Mathf.FloorToInt(normalized.y * fogResolution), 0, fogResolution - 1);
            return GetDiscovered(y * fogResolution + x);
        }

        public void ClearDiscovery(bool revealCurrentArea = true)
        {
            if (discoveredBits == null)
            {
                return;
            }
            Array.Clear(discoveredBits, 0, discoveredBits.Length);
            fogDirty = true;
            if (revealCurrentArea)
            {
                RevealPlayerArea(true);
            }
            else
            {
                RefreshFogTexture(true);
                GameSaveSession.PublishAfterRestore(() => ExplorationChanged?.Invoke());
            }
        }

        public string ExportDiscovery()
        {
            return discoveredBits != null ? Convert.ToBase64String(discoveredBits) : string.Empty;
        }

        public bool ImportDiscovery(string encodedBits, int sourceResolution)
        {
            if (string.IsNullOrEmpty(encodedBits) || sourceResolution <= 0 || discoveredBits == null)
            {
                return false;
            }

            byte[] sourceBits;
            try
            {
                sourceBits = Convert.FromBase64String(encodedBits);
            }
            catch (FormatException)
            {
                return false;
            }

            int sourceCellCount = sourceResolution * sourceResolution;
            if (sourceBits.Length * 8 < sourceCellCount)
            {
                return false;
            }

            Array.Clear(discoveredBits, 0, discoveredBits.Length);
            for (int y = 0; y < fogResolution; y++)
            {
                int sourceY = Mathf.Clamp(Mathf.FloorToInt((y + 0.5f) / fogResolution * sourceResolution), 0, sourceResolution - 1);
                for (int x = 0; x < fogResolution; x++)
                {
                    int sourceX = Mathf.Clamp(Mathf.FloorToInt((x + 0.5f) / fogResolution * sourceResolution), 0, sourceResolution - 1);
                    int sourceIndex = sourceY * sourceResolution + sourceX;
                    bool discovered = (sourceBits[sourceIndex >> 3] & (1 << (sourceIndex & 7))) != 0;
                    if (discovered)
                    {
                        SetDiscovered(y * fogResolution + x, true);
                    }
                }
            }

            fogDirty = true;
            RefreshFogTexture(true);
            GameSaveSession.PublishAfterRestore(() => ExplorationChanged?.Invoke());
            return true;
        }

        public void RefreshFogNow()
        {
            if (player != null && areaDefinition != null) UpdateVisibility(player.position, areaDefinition.RevealRadius + currentAreaFeather);
            RefreshFogTexture(true);
            UpdateMapPresentation();
        }

        private void ResolveReferences()
        {
            if (mapCamera == null)
            {
                Camera[] cameras = GetComponentsInChildren<Camera>(true);
                for (int i = 0; i < cameras.Length; i++)
                {
                    if (cameras[i] != Camera.main)
                    {
                        mapCamera = cameras[i];
                        break;
                    }
                }
            }
            if (minimapView == null)
            {
                minimapView = GetComponentInChildren<MapView>(true);
            }
            ResolvePlayer();
        }

        private void ResolvePlayer()
        {
            if (player != null)
            {
                return;
            }
            GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
            player = playerObject != null ? playerObject.transform : null;
        }

        private void InitializeDiscovery()
        {
            fogResolution = Mathf.Clamp(areaDefinition.FogResolution, 32, 256);
            int cellCount = fogResolution * fogResolution;
            discoveredBits = new byte[(cellCount + 7) / 8];
            fogPixels = new Color32[cellCount];
            fogDirty = true;
        }

        private void CreateRuntimeTextures()
        {
            mapTexture = new RenderTexture(renderTextureWidth, renderTextureHeight, 16, RenderTextureFormat.ARGB32)
            {
                name = areaDefinition.AreaId + " Minimap",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                useMipMap = false,
                autoGenerateMips = false,
                hideFlags = HideFlags.DontSave
            };
            mapTexture.Create();

            fogTexture = new Texture2D(fogResolution, fogResolution, TextureFormat.RGBA32, false, false)
            {
                name = areaDefinition.AreaId + " Discovery Fog",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.DontSave
            };

            mapCamera.targetTexture = mapTexture;
            foreach (MapView view in views)
            {
                view?.BindTextures(mapTexture, fogTexture);
            }
            RefreshFogTexture(true);
        }

        private void ConfigureMapCamera()
        {
            mapCamera.orthographic = true;
            mapCamera.clearFlags = CameraClearFlags.SolidColor;
            mapCamera.backgroundColor = areaDefinition.CameraBackground;
            mapCamera.allowHDR = false;
            mapCamera.allowMSAA = false;
            mapCamera.useOcclusionCulling = false;
            mapCamera.nearClipPlane = 0.1f;
            mapCamera.farClipPlane = areaDefinition.MapCameraHeight + areaDefinition.WorldBounds.size.y + 16f;
            mapCamera.enabled = true;
        }

        private void RevealPlayerArea(bool refreshImmediately)
        {
            ResolvePlayer();
            if (player == null)
            {
                return;
            }
            bool changed = RevealAt(player.position, areaDefinition.RevealRadius);
            if (changed || refreshImmediately)
            {
                RefreshFogTexture(refreshImmediately);
            }
        }

        private void RefreshFogTexture(bool force = false)
        {
            if ((!fogDirty && !force) || fogTexture == null || fogPixels == null || areaDefinition == null)
            {
                return;
            }

            Vector3 playerPosition = player != null ? player.position : areaDefinition.WorldBounds.center;
            float revealRadius = areaDefinition.RevealRadius;
            float featherEnd = revealRadius + currentAreaFeather;
            if (!hasVisibility || visibilityPosition != playerPosition || !Mathf.Approximately(visibilityRadius, featherEnd))
                UpdateVisibility(playerPosition, featherEnd);
            byte exploredAlpha = (byte)Mathf.RoundToInt(exploredFogAlpha * 255f);
            var fogColor = new Color32(4, 8, 12, 255);

            for (int y = 0; y < fogResolution; y++)
            {
                for (int x = 0; x < fogResolution; x++)
                {
                    int index = y * fogResolution + x;
                    // Unvisited rooms must not show through the fog, even faintly.
                    byte baseAlpha = GetDiscovered(index) ? exploredAlpha : (byte)255;
                    Vector2 normalized = new Vector2((x + 0.5f) / fogResolution, (y + 0.5f) / fogResolution);
                    Vector3 world = areaDefinition.NormalizedToWorld(normalized, playerPosition.y);
                    float distance = Vector2.Distance(
                        new Vector2(world.x, world.z),
                        new Vector2(playerPosition.x, playerPosition.z));
                    byte alpha;
                    bool visible = IsInSight(world);
                    if (visible && distance <= revealRadius)
                    {
                        alpha = 0;
                    }
                    else if (visible && currentAreaFeather > 0f && distance < featherEnd)
                    {
                        alpha = (byte)Mathf.RoundToInt(baseAlpha * Mathf.InverseLerp(revealRadius, featherEnd, distance));
                    }
                    else
                    {
                        alpha = baseAlpha;
                    }

                    fogColor.a = alpha;
                    fogPixels[index] = fogColor;
                }
            }

            fogTexture.SetPixels32(fogPixels);
            fogTexture.Apply(false, false);
            fogDirty = false;
        }

        private void UpdateVisibility(Vector3 position, float radius)
        {
            visibilityPosition = position; visibilityRadius = radius; hasVisibility = true;
            if (respectSightObstacles)
                visibility.Rebuild(position + Vector3.up * sightHeight, radius, sightSamples, sightLayers);
        }

        private bool IsInSight(Vector3 position) => !respectSightObstacles || visibility.IsVisible(position);

        private void UpdateMapPresentation()
        {
            if (mapCamera == null || areaDefinition == null)
            {
                return;
            }

            bool fullMap = ResolveFullMapMode();
            float aspect = mapTexture != null && mapTexture.height > 0
                ? (float)mapTexture.width / mapTexture.height
                : 1.6f;
            Bounds bounds = areaDefinition.WorldBounds;
            float fittedFullMapSize =
                Mathf.Max(bounds.extents.z, bounds.extents.x / Mathf.Max(0.1f, aspect)) * 1.05f;
            float closestFullMapSize = Mathf.Min(
                fittedFullMapSize,
                Mathf.Max(2.5f, areaDefinition.MinimapOrthographicSize * 0.72f));
            bool rotateMinimap = !fullMap && player != null &&
                minimapView != null && minimapView.HasRotationRoot &&
                GameSettingsStore.RotateMinimapWithPlayer;
            float playerHeading = player != null
                ? player.eulerAngles.y
                : 0f;
            float rotationCoverageScale = rotateMinimap
                ? MapView.CalculateRotationCoverageScale(
                    aspect,
                    playerHeading)
                : 1f;
            float orthographicSize = fullMap
                ? Mathf.Lerp(fittedFullMapSize, closestFullMapSize, fullMapZoom)
                : areaDefinition.MinimapOrthographicSize *
                    rotationCoverageScale;
            Vector3 center = fullMap
                ? hasFullMapFocus ? fullMapFocus : bounds.center
                : player != null ? player.position : bounds.center;
            if (!fullMap || fullMapZoom > 0f)
            {
                center = ClampCameraCenter(center, orthographicSize, aspect, bounds);
            }

            mapCamera.orthographicSize = orthographicSize;
            mapCamera.transform.SetPositionAndRotation(
                new Vector3(center.x, bounds.max.y + areaDefinition.MapCameraHeight, center.z),
                Quaternion.Euler(90f, 0f, 0f));
            mapCamera.nearClipPlane = Mathf.Min(
                mapCamera.farClipPlane - 0.1f,
                areaDefinition.MapNearClipPlane(
                    mapCamera.transform.position.y,
                    player != null ? player.position.y : bounds.center.y));

            float worldHeight = orthographicSize * 2f;
            float worldWidth = worldHeight * aspect;
            currentFogUvRect = new Rect(
                (center.x - worldWidth * 0.5f - bounds.min.x) / bounds.size.x,
                (center.z - worldHeight * 0.5f - bounds.min.z) / bounds.size.z,
                worldWidth / bounds.size.x,
                worldHeight / bounds.size.z);

            views.RemoveWhere(view => view == null);
            foreach (MapView view in views)
            {
                if (view == null)
                {
                    continue;
                }
                view.BindTextures(mapTexture, fogTexture);
                view.SetFogUvRect(currentFogUvRect);
                bool rotateView = rotateMinimap &&
                    view.PresentationMode == MapPresentationMode.Minimap;
                view.SetContentRotation(
                    rotateView ? playerHeading : 0f,
                    rotateView ? rotationCoverageScale : 1f,
                    rotateView);
                UpdateViewPlayerMarker(view);
                UpdateViewMarkers(view);
            }
        }

        private void UpdateViewPlayerMarker(MapView view)
        {
            if (view == null || mapCamera == null || player == null)
            {
                view?.SetPlayerMarker(Vector2.zero, 0f, false);
                return;
            }

            Vector3 viewport = mapCamera.WorldToViewportPoint(player.position);
            bool visible = viewport.z > 0f && viewport.x >= 0f && viewport.x <= 1f && viewport.y >= 0f && viewport.y <= 1f;
            view.SetPlayerMarker(new Vector2(viewport.x, viewport.y), player.eulerAngles.y, visible);
        }

        private void UpdateViewMarkers(MapView view)
        {
            if (view == null || areaDefinition == null || mapCamera == null)
            {
                return;
            }

            presentedMarkers.Clear();
            presentedMarkers.AddRange(areaDefinition.Markers);
            foreach (var npc in NpcMapMarker.Active)
                if (npc != null && npc.gameObject.scene == gameObject.scene && npc.IsAvailable && npc.Definition != null)
                    presentedMarkers.Add(npc.Definition);
            view.SyncMarkers(
                presentedMarkers,
                mapCamera,
                marker => IsMarkerVisible(marker, view.PresentationMode));
        }

        private bool ResolveFullMapMode()
        {
            if (fullMapModeRequested)
            {
                return true;
            }
            foreach (MapView view in views)
            {
                if (view != null && view.isActiveAndEnabled && view.PresentationMode == MapPresentationMode.FullMap)
                {
                    return true;
                }
            }
            return false;
        }

        private static Vector3 ClampCameraCenter(Vector3 center, float orthographicSize, float aspect, Bounds bounds)
        {
            float halfHeight = orthographicSize;
            float halfWidth = orthographicSize * aspect;
            center.x = bounds.size.x <= halfWidth * 2f
                ? bounds.center.x
                : Mathf.Clamp(center.x, bounds.min.x + halfWidth, bounds.max.x - halfWidth);
            center.z = bounds.size.z <= halfHeight * 2f
                ? bounds.center.z
                : Mathf.Clamp(center.z, bounds.min.z + halfHeight, bounds.max.z - halfHeight);
            return center;
        }

        private bool GetDiscovered(int index)
        {
            return (discoveredBits[index >> 3] & (1 << (index & 7))) != 0;
        }

        private void SetDiscovered(int index, bool value)
        {
            int byteIndex = index >> 3;
            int bit = 1 << (index & 7);
            if (value)
            {
                discoveredBits[byteIndex] |= (byte)bit;
            }
            else
            {
                discoveredBits[byteIndex] &= (byte)~bit;
            }
        }

        private float CalculateExploredFraction()
        {
            if (discoveredBits == null || fogResolution <= 0)
            {
                return 0f;
            }
            int discovered = 0;
            int cellCount = fogResolution * fogResolution;
            for (int i = 0; i < cellCount; i++)
            {
                if (GetDiscovered(i))
                {
                    discovered++;
                }
            }
            return cellCount > 0 ? (float)discovered / cellCount : 0f;
        }
    }
}
