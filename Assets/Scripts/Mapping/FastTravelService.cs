using System;
using System.Collections.Generic;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Story;
using DiviniumShardana.UI;
using DiviniumShardana.World;
using UnityEngine;

namespace DiviniumShardana.Mapping
{
    public enum FastTravelAvailability
    {
        Available,
        Locked,
        NotFastTravelPoint,
        NotVisited,
        CurrentDestination,
        Unavailable,
        StoryBlocked,
        ArrivalUnavailable
    }

    [DefaultExecutionOrder(-40)]
    [DisallowMultipleComponent]
    [GameSaveRestoreOrder(GameSaveRestorePhase.Presentation, 20)]
    public sealed class FastTravelService : MonoBehaviour, IGameSaveParticipant
    {
        [Serializable]
        private sealed class FastTravelPayload
        {
            public int version = 2;
            public List<string> visitedDestinationIds =
                new List<string>();
            public List<string> visitedInnIds = new List<string>();
        }

        private const string SaveKey =
            "map.fast_travel.visited_destinations";

        [Header("References")]
        [SerializeField] private MapSystemController mapSystem;
        [SerializeField] private GameProgressSaveComponent progress;
        [SerializeField] private GameSaveSession saveSession;
        [SerializeField] private Transform player;

        [Header("Discovery")]
        [SerializeField, Min(0.25f)] private float visitRadius = 2.5f;
        [SerializeField, Min(0.05f)]
        private float discoveryUpdateInterval = 0.2f;

        private readonly HashSet<string> visitedDestinationIds =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> visitedInnIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private float discoveryTimer;

        public bool IsUnlocked =>
            progress != null &&
            progress.HasFlag(GameProgressFlags.FastTravelUnlocked);

        public int VisitedDestinationCount =>
            visitedDestinationIds.Count;

        public event Action DestinationsChanged;

        private void Awake()
        {
            ResolveReferences();
        }

        private void OnEnable()
        {
            if (progress != null)
            {
                progress.Changed += HandleProgressChanged;
            }
        }

        private void Start()
        {
            if (!GameSaveSession.IsGameplayReady) return;
            RefreshVisitedDestinations();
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
            RefreshVisitedDestinations();
        }

        private void OnDisable()
        {
            if (progress != null)
            {
                progress.Changed -= HandleProgressChanged;
            }
        }

        public void Configure(
            MapSystemController configuredMapSystem,
            GameProgressSaveComponent configuredProgress,
            GameSaveSession configuredSaveSession,
            Transform configuredPlayer)
        {
            if (isActiveAndEnabled && progress != null)
            {
                progress.Changed -= HandleProgressChanged;
            }

            mapSystem = configuredMapSystem;
            progress = configuredProgress;
            saveSession = configuredSaveSession;
            player = configuredPlayer;

            if (isActiveAndEnabled && progress != null)
            {
                progress.Changed += HandleProgressChanged;
            }
        }

        public FastTravelAvailability GetAvailability(
            MapMarkerDefinition marker)
        {
            // Legacy marker discovery is preserved in saves, but no longer authorizes local teleports.
            return FastTravelAvailability.NotFastTravelPoint;
        }

        public bool IsInnVisited(string cityId) => !string.IsNullOrWhiteSpace(cityId) &&
            visitedInnIds.Contains(cityId.Trim());

        public bool IsKnown(WorldMapLocation location) => location != null &&
            (location.Kind == WorldMapLocationKind.Inn ? IsInnVisited(location.CityId) :
                progress != null && !string.IsNullOrWhiteSpace(location.DiscoveryFlag) && progress.HasFlag(location.DiscoveryFlag));

        public FastTravelAvailability GetAvailability(WorldMapLocation location)
        {
            if (location == null || !location.IsTravelDestination || string.IsNullOrWhiteSpace(location.Id)) return FastTravelAvailability.NotFastTravelPoint;
            if (!IsKnown(location)) return FastTravelAvailability.NotVisited;
            if (!IsUnlocked) return FastTravelAvailability.Locked;
            if (progress.HasFlag("GF05_POINT_OF_NO_RETURN") ||
                (!string.IsNullOrWhiteSpace(location.RequiredProgressFlag) && !progress.HasFlag(location.RequiredProgressFlag)))
                return FastTravelAvailability.StoryBlocked;
            if (!location.HasVerifiedRoute) return FastTravelAvailability.ArrivalUnavailable;
            if (saveSession == null || !saveSession.IsReady ||
                saveSession.IsSavingSuspended || !StorySceneTransitionService.CanTravel(location.SceneName, location.ArrivalId))
                return FastTravelAvailability.Unavailable;
            if (gameObject.scene.name == location.SceneName) return FastTravelAvailability.CurrentDestination;
            return FastTravelAvailability.Available;
        }

        public bool TryFastTravel(WorldMapLocation location) =>
            GetAvailability(location) == FastTravelAvailability.Available &&
            StorySceneTransitionService.TryTravel(location.SceneName, location.ArrivalId, saveSession,
                transitionStyle: DiviniumShardana.UI.LoadingTransitionStyle.FastTravel);

        public bool RegisterInnVisited(InnInteractable inn)
        {
            if (LoadingScreen.IsLoading || GameSaveSession.IsRestoring ||
                inn == null || !inn.RegistersFastTravelVisit || !inn.isActiveAndEnabled || inn.gameObject.scene != gameObject.scene ||
                inn.City == null || player == null || IsInnVisited(inn.City.CityId) ||
                (player.position - inn.InteractionTransform.position).sqrMagnitude > visitRadius * visitRadius)
                return false;
            string id = inn.City.CityId;
            return GameSaveCommitCoordinator.TryExecute(saveSession, "map.inn." + id,
                new IGameSaveParticipant[] { this }, () => {
                    visitedInnIds.Add(id);
                    GameSaveCommitCoordinator.Publish(() => DestinationsChanged?.Invoke());
                    return true;
                }, out _, recordReceipt: false);
        }

        public bool IsDestinationVisited(MapMarkerDefinition marker)
        {
            string destinationId = BuildDestinationId(marker);
            return !string.IsNullOrEmpty(destinationId) &&
                visitedDestinationIds.Contains(destinationId);
        }

        public bool RegisterDestinationVisited(
            MapMarkerDefinition marker)
        {
            string destinationId = BuildDestinationId(marker);
            if (string.IsNullOrEmpty(destinationId) ||
                marker == null ||
                !marker.FastTravelPoint ||
                !visitedDestinationIds.Add(destinationId))
            {
                return false;
            }

            DestinationsChanged?.Invoke();
            return true;
        }

        public int RefreshVisitedDestinations()
        {
            ResolveReferences();
            if (player == null || GameSaveSession.IsRestoring)
            {
                return 0;
            }

            int registered = 0;
            foreach (var inn in FindObjectsByType<InnInteractable>(FindObjectsSortMode.None))
            {
                if (RegisterInnVisited(inn)) registered++;
            }
            return registered;
        }

        public bool TryFastTravel(MapMarkerDefinition marker)
        {
            return false;
        }

        public void CaptureSave(GameSaveData saveData)
        {
            if (saveData == null)
            {
                return;
            }

            saveData.customData ??= new List<SaveKeyValue>();
            saveData.customData.RemoveAll(
                entry => entry != null && entry.key == SaveKey);
            var payload = new FastTravelPayload
            {
                visitedDestinationIds =
                    new List<string>(visitedDestinationIds),
                visitedInnIds = new List<string>(visitedInnIds)
            };
            payload.visitedInnIds.Sort(StringComparer.OrdinalIgnoreCase);
            payload.visitedDestinationIds.Sort(
                StringComparer.OrdinalIgnoreCase);
            saveData.customData.Add(new SaveKeyValue
            {
                key = SaveKey,
                value = JsonUtility.ToJson(payload)
            });
        }

        public void RestoreSave(GameSaveData saveData)
        {
            visitedDestinationIds.Clear();
            visitedInnIds.Clear();
            if (saveData?.customData != null)
            {
                SaveKeyValue entry = saveData.customData.Find(
                    item => item != null && item.key == SaveKey);
                if (entry != null &&
                    !string.IsNullOrWhiteSpace(entry.value))
                {
                    RestorePayload(entry.value);
                }
            }

            GameSaveSession.PublishAfterRestore(() =>
            {
                GameSaveCommitCoordinator.Publish(() => DestinationsChanged?.Invoke());
            });
        }

        private void RestorePayload(string json)
        {
            try
            {
                FastTravelPayload payload =
                    JsonUtility.FromJson<FastTravelPayload>(json);
                if (payload?.version >= 2 && payload.visitedInnIds != null)
                    foreach (string id in payload.visitedInnIds)
                        if (!string.IsNullOrWhiteSpace(id)) visitedInnIds.Add(id.Trim().ToLowerInvariant());
                if (payload?.visitedDestinationIds == null)
                {
                    return;
                }

                for (int i = 0;
                     i < payload.visitedDestinationIds.Count;
                     i++)
                {
                    string destinationId =
                        payload.visitedDestinationIds[i]?.Trim();
                    if (!string.IsNullOrEmpty(destinationId))
                    {
                        visitedDestinationIds.Add(destinationId);
                    }
                }
            }
            catch (ArgumentException exception)
            {
                Debug.LogWarning(
                    "Could not restore fast travel data: " +
                    exception.Message,
                    this);
            }
        }

        private string BuildDestinationId(
            MapMarkerDefinition marker)
        {
            string areaId = mapSystem?.AreaDefinition?.AreaId;
            if (marker == null ||
                string.IsNullOrWhiteSpace(areaId) ||
                string.IsNullOrWhiteSpace(marker.MarkerId))
            {
                return string.Empty;
            }

            return areaId.Trim().ToLowerInvariant() + "/" +
                marker.MarkerId.Trim().ToLowerInvariant();
        }

        private void ResolveReferences()
        {
            mapSystem ??=
                GetComponent<MapSystemController>() ??
                FindFirstObjectByType<MapSystemController>(
                    FindObjectsInactive.Include);
            progress ??=
                FindFirstObjectByType<GameProgressSaveComponent>(
                    FindObjectsInactive.Include);
            saveSession ??=
                FindFirstObjectByType<GameSaveSession>(
                    FindObjectsInactive.Include);
            player ??= mapSystem != null
                ? mapSystem.Player
                : GameObject.FindGameObjectWithTag("Player")?.transform;
        }

        private void HandleProgressChanged()
        {
            DestinationsChanged?.Invoke();
        }
    }
}
