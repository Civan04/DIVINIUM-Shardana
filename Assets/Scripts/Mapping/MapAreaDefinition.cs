using System;
using System.Collections.Generic;
using DiviniumShardana.GameData;
using UnityEngine;

namespace DiviniumShardana.Mapping
{
    public enum MapMarkerCategory
    {
        Landmark,
        Service,
        Quest,
        FastTravel,
        Npc
    }

    [Serializable]
    public sealed class MapMarkerDefinition
    {
        [SerializeField] private string markerId;
        [SerializeField] private LocalizedGameText displayName = new LocalizedGameText();
        [SerializeField] private LocalizedGameText description = new LocalizedGameText();
        [SerializeField] private Vector3 worldPosition;
        [SerializeField] private MapMarkerCategory category;
        [SerializeField] private Sprite icon;
        [SerializeField] private Color color = new Color(0.78f, 0.63f, 0.356f, 1f);
        [SerializeField] private bool visibleBeforeDiscovered;
        [SerializeField] private bool showOnMinimap = true;
        [SerializeField] private bool showOnFullMap = true;
        [SerializeField] private bool fastTravelPoint;
        [SerializeField] private bool useCustomFastTravelArrival;
        [SerializeField] private Vector3 fastTravelArrivalPosition;
        [SerializeField] private float fastTravelArrivalYaw;
        [NonSerialized] private Transform trackedTarget;

        public string MarkerId => markerId;
        public LocalizedGameText DisplayName => displayName;
        public LocalizedGameText Description => description;
        public Vector3 WorldPosition => trackedTarget != null ? trackedTarget.position : worldPosition;
        public void Track(Transform target) => trackedTarget = target;
        public MapMarkerCategory Category => category;
        public Sprite Icon => icon;
        public Color Color => color;
        public bool VisibleBeforeDiscovered => visibleBeforeDiscovered;
        public bool ShowOnMinimap => showOnMinimap;
        public bool ShowOnFullMap => showOnFullMap;
        public bool FastTravelPoint => fastTravelPoint;
        public Vector3 FastTravelArrivalPosition =>
            useCustomFastTravelArrival
                ? fastTravelArrivalPosition
                : worldPosition;
        public float FastTravelArrivalYaw =>
            useCustomFastTravelArrival
                ? fastTravelArrivalYaw
                : 0f;

        public void Configure(
            string configuredMarkerId,
            string nameKey,
            string englishName,
            string italianName,
            string descriptionKey,
            string englishDescription,
            string italianDescription,
            Vector3 configuredWorldPosition,
            MapMarkerCategory configuredCategory,
            Color configuredColor,
            bool configuredVisibleBeforeDiscovered,
            bool configuredShowOnMinimap = true,
            bool configuredShowOnFullMap = true,
            bool configuredFastTravelPoint = false,
            Sprite configuredIcon = null)
        {
            markerId = configuredMarkerId;
            displayName ??= new LocalizedGameText();
            description ??= new LocalizedGameText();
            displayName.Configure(nameKey, englishName, italianName, "UI_GameMenu");
            description.Configure(descriptionKey, englishDescription, italianDescription, "UI_GameMenu");
            worldPosition = configuredWorldPosition;
            category = configuredCategory;
            color = configuredColor;
            visibleBeforeDiscovered = configuredVisibleBeforeDiscovered;
            showOnMinimap = configuredShowOnMinimap;
            showOnFullMap = configuredShowOnFullMap;
            fastTravelPoint = configuredFastTravelPoint;
            icon = configuredIcon;
        }

        public void ConfigureFastTravelArrival(
            bool configuredFastTravelPoint,
            Vector3 configuredArrivalPosition,
            float configuredArrivalYaw = 0f)
        {
            fastTravelPoint = configuredFastTravelPoint;
            useCustomFastTravelArrival =
                configuredFastTravelPoint;
            fastTravelArrivalPosition =
                configuredArrivalPosition;
            fastTravelArrivalYaw =
                configuredArrivalYaw;
        }
    }

    [CreateAssetMenu(menuName = "DIVINIUM/Map/Area Definition", fileName = "MapArea")]
    public sealed class MapAreaDefinition : ScriptableObject
    {
        [SerializeField] private string areaId;
        [SerializeField] private LocalizedGameText displayName = new LocalizedGameText();
        [SerializeField] private LocalizedGameText description = new LocalizedGameText();
        [SerializeField] private Bounds worldBounds = new Bounds(Vector3.zero, new Vector3(28f, 8f, 24f));
        [SerializeField, Min(1f)] private float minimapOrthographicSize = 7f;
        [SerializeField, Min(1f)] private float mapCameraHeight = 32f;
        [SerializeField, Tooltip("Cut roofs away in the zone map only. Both map views show the player's current floor.")]
        private bool indoorCutaway;
        [SerializeField, Min(0.1f)] private float cutawayHeightAbovePlayer = 2.5f;
        [SerializeField] private bool cutawayFollowsPlayer = true;
        [SerializeField, Min(0.1f)] private float revealRadius = 5.5f;
        [SerializeField, Range(32, 256)] private int fogResolution = 128;
        [SerializeField] private Color cameraBackground = new Color(0.025f, 0.032f, 0.043f, 1f);
        [SerializeField] private List<MapMarkerDefinition> markers = new List<MapMarkerDefinition>();

        public string AreaId => areaId;
        public LocalizedGameText DisplayName => displayName;
        public LocalizedGameText Description => description;
        public Bounds WorldBounds => worldBounds;
        public float MinimapOrthographicSize => minimapOrthographicSize;
        public float MapCameraHeight => mapCameraHeight;
        public float RevealRadius => revealRadius;
        public int FogResolution => fogResolution;
        public Color CameraBackground => cameraBackground;
        public IReadOnlyList<MapMarkerDefinition> Markers => markers;

        public float MapNearClipPlane(float cameraWorldY, float playerWorldY)
        {
            return indoorCutaway
                ? Mathf.Max(0.1f, cameraWorldY - (cutawayFollowsPlayer ? playerWorldY : worldBounds.center.y) - cutawayHeightAbovePlayer)
                : 0.1f;
        }

        public void ConfigureIndoorCutaway(bool enabled, float heightAbovePlayer = 2.5f, bool followPlayer = true)
        {
            indoorCutaway = enabled;
            cutawayHeightAbovePlayer = Mathf.Max(0.1f, heightAbovePlayer);
            cutawayFollowsPlayer = followPlayer;
        }

        public Vector2 WorldToNormalized(Vector3 worldPosition)
        {
            Vector3 minimum = worldBounds.min;
            Vector3 maximum = worldBounds.max;
            return new Vector2(
                Mathf.InverseLerp(minimum.x, maximum.x, worldPosition.x),
                Mathf.InverseLerp(minimum.z, maximum.z, worldPosition.z));
        }

        public Vector3 NormalizedToWorld(Vector2 normalizedPosition, float worldY = 0f)
        {
            Vector3 minimum = worldBounds.min;
            Vector3 maximum = worldBounds.max;
            return new Vector3(
                Mathf.Lerp(minimum.x, maximum.x, Mathf.Clamp01(normalizedPosition.x)),
                worldY,
                Mathf.Lerp(minimum.z, maximum.z, Mathf.Clamp01(normalizedPosition.y)));
        }

        public void Configure(
            string configuredAreaId,
            Bounds configuredWorldBounds,
            float configuredMinimapSize,
            float configuredCameraHeight,
            float configuredRevealRadius,
            int configuredFogResolution,
            Color configuredBackground)
        {
            areaId = configuredAreaId;
            worldBounds = configuredWorldBounds;
            minimapOrthographicSize = Mathf.Max(1f, configuredMinimapSize);
            mapCameraHeight = Mathf.Max(1f, configuredCameraHeight);
            revealRadius = Mathf.Max(0.1f, configuredRevealRadius);
            fogResolution = Mathf.Clamp(configuredFogResolution, 32, 256);
            cameraBackground = configuredBackground;
        }

        public void ConfigurePresentation(
            string nameKey,
            string englishName,
            string italianName,
            string descriptionKey,
            string englishDescription,
            string italianDescription)
        {
            displayName ??= new LocalizedGameText();
            description ??= new LocalizedGameText();
            displayName.Configure(nameKey, englishName, italianName, "UI_GameMenu");
            description.Configure(descriptionKey, englishDescription, italianDescription, "UI_GameMenu");
        }

        public void SetMarkers(IReadOnlyList<MapMarkerDefinition> configuredMarkers)
        {
            markers = configuredMarkers != null
                ? new List<MapMarkerDefinition>(configuredMarkers)
                : new List<MapMarkerDefinition>();
        }

        private void OnValidate()
        {
            Vector3 size = worldBounds.size;
            size.x = Mathf.Max(1f, size.x);
            size.y = Mathf.Max(1f, size.y);
            size.z = Mathf.Max(1f, size.z);
            worldBounds.size = size;
            minimapOrthographicSize = Mathf.Max(1f, minimapOrthographicSize);
            mapCameraHeight = Mathf.Max(1f, mapCameraHeight);
            cutawayHeightAbovePlayer = Mathf.Max(0.1f, cutawayHeightAbovePlayer);
            revealRadius = Mathf.Max(0.1f, revealRadius);
            fogResolution = Mathf.Clamp(fogResolution, 32, 256);
            markers ??= new List<MapMarkerDefinition>();
        }
    }
}
