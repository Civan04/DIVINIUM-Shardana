using System;
using System.Collections.Generic;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Mapping;
using DiviniumShardana.SaveSystem;
using UnityEngine;

namespace DiviniumShardana.Story
{
    [DefaultExecutionOrder(-80)]
    [DisallowMultipleComponent]
    [GameSaveRestoreOrder(GameSaveRestorePhase.Data, 110)]
    public sealed class SceneArrivalCoordinator :
        MonoBehaviour,
        IGameSaveParticipant
    {
        public const string PendingArrivalSaveKey =
            "story.scene.pending_arrival";

        [SerializeField] private Transform player;
        [SerializeField] private GameProgressSaveComponent progress;
        [SerializeField] private MapSystemController mapSystem;
        [SerializeField] private GameSaveSession saveSession;
        [SerializeField] private bool saveAfterArrival = true;

        private string restoredPendingArrivalId;

        public string RestoredPendingArrivalId =>
            restoredPendingArrivalId;

        private void Start()
        {
            ResolveSceneReferences();
            if (saveSession == null) ApplyPendingArrival(false, out _);
        }

        public bool SaveAfterArrival => saveAfterArrival;

        public static string GetPendingArrival(GameSaveData saveData) =>
            NormalizeId(saveData?.customData?.Find(entry =>
                entry != null && entry.key == PendingArrivalSaveKey)?.value);

        public bool ValidateArrival(string arrivalId, out string error)
        {
            error = null;
            if (string.IsNullOrEmpty(arrivalId)) return true;
            int matches = 0;
            foreach (SceneArrivalPoint point in FindObjectsByType<SceneArrivalPoint>(
                FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (point.gameObject.scene == gameObject.scene &&
                    string.Equals(point.ArrivalId, NormalizeId(arrivalId), StringComparison.OrdinalIgnoreCase))
                    matches++;
            }
            if (matches != 1 || ResolvePlayer() == null)
            {
                error = "Invalid or ambiguous scene arrival: " + arrivalId;
                return false;
            }
            return true;
        }

        public bool ApplyPendingArrival(bool persist, out bool applied)
        {
            applied = false;
            string pending = !string.IsNullOrEmpty(restoredPendingArrivalId)
                ? restoredPendingArrivalId : StorySceneTransitionService.PendingArrivalId;
            if (string.IsNullOrEmpty(pending)) return true;
            if (!ValidateArrival(pending, out _) || !TryApplyArrival(pending, persist)) return false;
            StorySceneTransitionService.ConsumePendingArrival();
            applied = true;
            return true;
        }

        public void Configure(
            Transform configuredPlayer,
            GameProgressSaveComponent configuredProgress,
            MapSystemController configuredMapSystem,
            GameSaveSession configuredSaveSession,
            bool configuredSaveAfterArrival = true)
        {
            player = configuredPlayer;
            progress = configuredProgress;
            mapSystem = configuredMapSystem;
            saveSession = configuredSaveSession;
            saveAfterArrival = configuredSaveAfterArrival;
        }

        public void CaptureSave(GameSaveData saveData)
        {
            if (saveData?.customData == null)
            {
                return;
            }
            saveData.customData.RemoveAll(
                entry => entry != null &&
                    string.Equals(
                        entry.key,
                        PendingArrivalSaveKey,
                        StringComparison.Ordinal));
            if (!string.IsNullOrEmpty(restoredPendingArrivalId))
            {
                SetPendingArrival(
                    saveData,
                    restoredPendingArrivalId);
            }
        }

        public void RestoreSave(GameSaveData saveData)
        {
            restoredPendingArrivalId = string.Empty;
            if (saveData?.customData == null)
            {
                return;
            }
            for (int i = 0; i < saveData.customData.Count; i++)
            {
                SaveKeyValue entry = saveData.customData[i];
                if (entry != null &&
                    string.Equals(
                        entry.key,
                        PendingArrivalSaveKey,
                        StringComparison.Ordinal))
                {
                    restoredPendingArrivalId =
                        NormalizeId(entry.value);
                    break;
                }
            }
        }

        public bool TryApplyArrival(string arrivalId, bool persist = true)
        {
            string normalizedArrivalId = NormalizeId(arrivalId);
            if (!ValidateArrival(normalizedArrivalId, out _)) return false;
            SceneArrivalPoint arrival = FindArrivalPoint(
                normalizedArrivalId);
            Transform resolvedPlayer = ResolvePlayer();
            if (arrival == null || resolvedPlayer == null)
            {
                Debug.LogWarning(
                    "Could not apply scene arrival '" +
                    normalizedArrivalId + "'.",
                    this);
                return false;
            }

            CharacterController characterController =
                resolvedPlayer.GetComponent<CharacterController>();
            bool controllerWasEnabled =
                characterController != null &&
                characterController.enabled;
            if (controllerWasEnabled)
            {
                characterController.enabled = false;
            }
            resolvedPlayer.SetPositionAndRotation(
                arrival.ArrivalPosition,
                arrival.ArrivalRotation);
            if (controllerWasEnabled)
            {
                characterController.enabled = true;
            }
            Physics.SyncTransforms();

            ResolveSceneReferences();
            string locationName = arrival.LocationName?.Resolve();
            if (progress != null &&
                !string.IsNullOrWhiteSpace(locationName))
            {
                progress.LocationName = locationName;
            }
            mapSystem?.RevealAt(arrival.ArrivalPosition);
            mapSystem?.FocusFullMapOn(arrival.ArrivalPosition);
            restoredPendingArrivalId = string.Empty;
            if (saveAfterArrival && persist)
            {
                saveSession?.SaveNow();
            }
            return true;
        }

        public static void SetPendingArrival(
            GameSaveData saveData,
            string arrivalId)
        {
            if (saveData == null)
            {
                return;
            }
            saveData.customData ??= new List<SaveKeyValue>();
            saveData.customData.RemoveAll(
                entry => entry != null &&
                    string.Equals(
                        entry.key,
                        PendingArrivalSaveKey,
                        StringComparison.Ordinal));
            string normalizedArrivalId = NormalizeId(arrivalId);
            if (!string.IsNullOrEmpty(normalizedArrivalId))
            {
                saveData.customData.Add(new SaveKeyValue
                {
                    key = PendingArrivalSaveKey,
                    value = normalizedArrivalId
                });
            }
        }

        private SceneArrivalPoint FindArrivalPoint(
            string arrivalId)
        {
            SceneArrivalPoint[] arrivals =
                FindObjectsByType<SceneArrivalPoint>(
                    FindObjectsInactive.Include,
                    FindObjectsSortMode.None);
            for (int i = 0; i < arrivals.Length; i++)
            {
                if (arrivals[i].gameObject.scene == gameObject.scene && string.Equals(
                        arrivals[i].ArrivalId,
                        arrivalId,
                        StringComparison.OrdinalIgnoreCase))
                {
                    return arrivals[i];
                }
            }
            return null;
        }

        private Transform ResolvePlayer()
        {
            if (player != null)
            {
                return player;
            }
            ResolveSceneReferences();
            player = mapSystem != null ? mapSystem.Player : null;
            if (player == null)
            {
                player = FindFirstObjectByType<PlayerMotor>(
                    FindObjectsInactive.Include)?.transform;
            }
            return player;
        }

        private void ResolveSceneReferences()
        {
            progress ??= FindFirstObjectByType<
                GameProgressSaveComponent>(
                    FindObjectsInactive.Include);
            mapSystem ??= FindFirstObjectByType<MapSystemController>(
                FindObjectsInactive.Include);
            saveSession ??= FindFirstObjectByType<GameSaveSession>(
                FindObjectsInactive.Include);
        }

        private static string NormalizeId(string value)
        {
            return value?.Trim().ToLowerInvariant();
        }
    }
}
