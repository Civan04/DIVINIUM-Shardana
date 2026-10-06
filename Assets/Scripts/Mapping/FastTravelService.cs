using System;
using System.Collections.Generic;
using DiviniumShardana.SaveSystem;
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
        Unavailable
    }

    [DefaultExecutionOrder(-40)]
    [DisallowMultipleComponent]
    [GameSaveRestoreOrder(GameSaveRestorePhase.Presentation, 20)]
    public sealed class FastTravelService : MonoBehaviour, IGameSaveParticipant
    {
        [Serializable]
        private sealed class FastTravelPayload
        {
            public int version = 1;
            public List<string> visitedDestinationIds =
                new List<string>();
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
            if (marker == null || !marker.FastTravelPoint)
            {
                return FastTravelAvailability.NotFastTravelPoint;
            }
            if (!IsUnlocked)
            {
                return FastTravelAvailability.Locked;
            }
            if (!IsDestinationVisited(marker))
            {
                return FastTravelAvailability.NotVisited;
            }
            if (mapSystem?.AreaDefinition == null || player == null)
            {
                return FastTravelAvailability.Unavailable;
            }
            if (IsPlayerAt(marker))
            {
                return FastTravelAvailability.CurrentDestination;
            }
            return FastTravelAvailability.Available;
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
            if (mapSystem?.AreaDefinition == null || player == null)
            {
                return 0;
            }

            int registered = 0;
            IReadOnlyList<MapMarkerDefinition> markers =
                mapSystem.AreaDefinition.Markers;
            for (int i = 0; i < markers.Count; i++)
            {
                MapMarkerDefinition marker = markers[i];
                if (marker != null &&
                    marker.FastTravelPoint &&
                    IsPlayerAt(marker) &&
                    RegisterDestinationVisited(marker))
                {
                    registered++;
                }
            }
            return registered;
        }

        public bool TryFastTravel(MapMarkerDefinition marker)
        {
            if (GetAvailability(marker) !=
                FastTravelAvailability.Available)
            {
                return false;
            }

            CharacterController characterController =
                player.GetComponent<CharacterController>();
            bool controllerWasEnabled =
                characterController != null &&
                characterController.enabled;
            if (controllerWasEnabled)
            {
                characterController.enabled = false;
            }

            player.SetPositionAndRotation(
                marker.FastTravelArrivalPosition,
                Quaternion.Euler(
                    0f,
                    marker.FastTravelArrivalYaw,
                    0f));

            if (controllerWasEnabled)
            {
                characterController.enabled = true;
            }

            mapSystem.RevealAt(marker.FastTravelArrivalPosition);
            mapSystem.FocusFullMapOn(marker.FastTravelArrivalPosition);
            RegisterDestinationVisited(marker);
            saveSession?.SaveNow();
            DestinationsChanged?.Invoke();
            return true;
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
                    new List<string>(visitedDestinationIds)
            };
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
                RefreshVisitedDestinations();
                DestinationsChanged?.Invoke();
            });
        }

        private void RestorePayload(string json)
        {
            try
            {
                FastTravelPayload payload =
                    JsonUtility.FromJson<FastTravelPayload>(json);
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

        private bool IsPlayerAt(MapMarkerDefinition marker)
        {
            if (marker == null || player == null)
            {
                return false;
            }

            Vector3 playerPosition = player.position;
            Vector3 arrivalPosition =
                marker.FastTravelArrivalPosition;
            float deltaX = playerPosition.x - arrivalPosition.x;
            float deltaZ = playerPosition.z - arrivalPosition.z;
            return deltaX * deltaX + deltaZ * deltaZ <=
                visitRadius * visitRadius;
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
