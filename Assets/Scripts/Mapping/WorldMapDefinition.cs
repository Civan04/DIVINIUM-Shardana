using System;
using System.Collections.Generic;
using DiviniumShardana.World;
using DiviniumShardana.GameData;
using UnityEngine;

namespace DiviniumShardana.Mapping
{
    public enum WorldMapLocationKind { Inn, Home, Camp, Landmark }

    [Serializable]
    public sealed class WorldMapLocation
    {
        [SerializeField] private CityDefinition city;
        [SerializeField] private WorldMapLocationKind kind;
        [SerializeField] private string destinationId;
        [SerializeField] private LocalizedGameText displayName = new LocalizedGameText();
        [SerializeField] private string discoveryFlag;
        [SerializeField] private Vector2 position;
        [SerializeField] private Sprite markerIcon;
        [SerializeField, Range(24, 64)] private float markerIconSize = 40;
        [SerializeField] private string requiredProgressFlag;
        [SerializeField] private string sceneName;
        [SerializeField] private string arrivalId;
        [SerializeField, HideInInspector] private string verifiedRoute;

        public CityDefinition City => city;
        public string CityId => city != null ? city.CityId : string.Empty;
        public string Id => kind == WorldMapLocationKind.Inn ? CityId : destinationId;
        public WorldMapLocationKind Kind => kind;
        public bool IsTravelDestination => kind != WorldMapLocationKind.Landmark;
        public string DiscoveryFlag => discoveryFlag;
        public string Name => kind == WorldMapLocationKind.Inn ? city?.DisplayName.Resolve() : displayName.Resolve();
        public string IconId => kind == WorldMapLocationKind.Home ? "map_home" : kind == WorldMapLocationKind.Camp ? "map_camp" : "map_inn";
        public Vector2 Position => position;
        public Sprite MarkerIcon => markerIcon;
        public float MarkerIconSize => markerIconSize;
        public string RequiredProgressFlag => requiredProgressFlag;
        public string SceneName => sceneName;
        public string ArrivalId => arrivalId;
        public bool HasVerifiedRoute => !string.IsNullOrWhiteSpace(sceneName) &&
            !string.IsNullOrWhiteSpace(arrivalId) && verifiedRoute == RouteIdentity;
        private string RouteIdentity => kind + "/" + Id + "/" + sceneName + "/" + arrivalId;

        public WorldMapLocation(CityDefinition definition, Vector2 normalizedPosition)
        { city = definition; position = normalizedPosition; }

        public WorldMapLocation(string id, WorldMapLocationKind type, string english, string italian,
            string discoveredFlag, string requiredFlag, Vector2 normalizedPosition, string targetScene = "", string targetArrival = "")
        {
            destinationId = id; kind = type; position = normalizedPosition; discoveryFlag = discoveredFlag;
            requiredProgressFlag = requiredFlag; sceneName = targetScene; arrivalId = targetArrival;
            displayName.Configure("map.destination." + id, english, italian, "UI_GameMenu");
        }

#if UNITY_EDITOR
        public void SetRouteVerification(bool valid) => verifiedRoute = valid ? RouteIdentity : string.Empty;
        public void ConfigureMapPresentation(Vector2 normalizedPosition, Sprite icon, float iconSize = 40)
        { position = normalizedPosition; markerIcon = icon; markerIconSize = Mathf.Clamp(iconSize, 24, 64); }
#endif
    }

    [CreateAssetMenu(menuName = "DIVINIUM/Map/World Map", fileName = "WorldMap")]
    public sealed class WorldMapDefinition : ScriptableObject
    {
        [SerializeField] private Sprite artwork;
        [SerializeField] private List<WorldMapLocation> locations = new List<WorldMapLocation>();
        [SerializeField] private List<WorldMapAreaPlacement> areaPlacements = new List<WorldMapAreaPlacement>();
        public Sprite Artwork => artwork;
        public IReadOnlyList<WorldMapLocation> Locations => locations;
        public IReadOnlyList<WorldMapAreaPlacement> AreaPlacements => areaPlacements;
        public WorldMapLocation Find(string cityId) => locations.Find(location => location != null &&
            string.Equals(location.Id, cityId, StringComparison.OrdinalIgnoreCase));

        public bool TryProjectPlayer(MapAreaDefinition area, Vector3 worldPosition, out Vector2 position)
        {
            var placement = areaPlacements.Find(entry => entry != null && entry.Area == area);
            position = default;
            return placement != null && placement.TryProject(worldPosition, out position);
        }

        public string LocationRevealedIn(MapAreaDefinition area) =>
            areaPlacements.Find(entry => entry != null && entry.Area == area)?.RevealedLocationId;

#if UNITY_EDITOR
        public void Configure(Sprite image, IEnumerable<WorldMapLocation> entries)
        { artwork = image; locations = new List<WorldMapLocation>(entries); }
        public void AddIfMissing(WorldMapLocation entry) { if (Find(entry.Id) == null) locations.Add(entry); }
        public void ConfigureAreaPlacements(IEnumerable<WorldMapAreaPlacement> entries)
        { areaPlacements = new List<WorldMapAreaPlacement>(entries); }
#endif
    }
}
