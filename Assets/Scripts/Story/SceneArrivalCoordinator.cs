using System;
using System.Collections;
using System.Collections.Generic;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Mapping;
using DiviniumShardana.SaveSystem;
using UnityEngine;

namespace DiviniumShardana.Story
{
    [DefaultExecutionOrder(-80)]
    [DisallowMultipleComponent]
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

        private IEnumerator Start()
        {
            yield return null;
            string pending =
                StorySceneTransitionService.ConsumePendingArrival();
            if (string.IsNullOrEmpty(pending))
            {
                pending = restoredPendingArrivalId;
            }
            if (!string.IsNullOrEmpty(pending))
            {
                TryApplyArrival(pending);
            }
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
            saveData.customData.RemoveAll(
                entry => entry != null &&
                    string.Equals(
                        entry.key,
                        PendingArrivalSaveKey,
                        StringComparison.Ordinal));
        }

        public bool TryApplyArrival(string arrivalId)
        {
            string normalizedArrivalId = NormalizeId(arrivalId);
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
            if (saveAfterArrival)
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

        private static SceneArrivalPoint FindArrivalPoint(
            string arrivalId)
        {
            SceneArrivalPoint[] arrivals =
                FindObjectsByType<SceneArrivalPoint>(
                    FindObjectsInactive.Include,
                    FindObjectsSortMode.None);
            for (int i = 0; i < arrivals.Length; i++)
            {
                if (string.Equals(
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
