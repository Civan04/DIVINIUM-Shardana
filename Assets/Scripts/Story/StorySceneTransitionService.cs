using System;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DiviniumShardana.Story
{
    public static class StorySceneTransitionService
    {
        private static string pendingArrivalId;

        public static string PendingArrivalId => pendingArrivalId;

        internal static bool CanTravel(string sceneName, string arrivalId) =>
            !LoadingScreen.IsLoading && !string.IsNullOrWhiteSpace(sceneName) &&
            !string.IsNullOrWhiteSpace(arrivalId) && Application.CanStreamedLevelBeLoaded(sceneName.Trim());

        internal static bool TravelWithCommittedSnapshot(GameSaveData snapshot,
            LoadingTransitionStyle style = LoadingTransitionStyle.Standard)
        {
            if (snapshot == null || !CanTravel(snapshot.sceneName,
                    SceneArrivalCoordinator.GetPendingArrival(snapshot)) ||
                !GameSaveSession.QueueRestoreForNextScene(snapshot)) return false;
            pendingArrivalId = SceneArrivalCoordinator.GetPendingArrival(snapshot);
            LoadingScreen.LoadScene(snapshot.sceneName, style);
            return true;
        }

        [RuntimeInitializeOnLoadMethod(
            RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetState()
        {
            pendingArrivalId = string.Empty;
        }

        public static bool TryTravel(
            string destinationSceneName,
            string destinationArrivalId,
            GameSaveSession saveSession,
            bool saveBeforeTransition = true,
            LoadingTransitionStyle transitionStyle = LoadingTransitionStyle.Standard)
        {
            string sceneName = destinationSceneName?.Trim();
            string arrivalId = NormalizeId(destinationArrivalId);
            if (saveSession != null && saveSession.IsSavingSuspended || LoadingScreen.IsLoading ||
                string.IsNullOrEmpty(sceneName) ||
                string.IsNullOrEmpty(arrivalId) ||
                !Application.CanStreamedLevelBeLoaded(sceneName))
            {
                Debug.LogWarning(
                    "Cannot travel to scene '" + sceneName +
                    "' at arrival '" + arrivalId + "'.");
                return false;
            }

            GameSaveData snapshot = PrepareTransitionSnapshot(
                sceneName,
                arrivalId,
                saveSession);
            if (snapshot == null)
            {
                return false;
            }

            if (saveBeforeTransition &&
                GameSaveManager.IsValidSlot(snapshot.slotIndex) &&
                !GameSaveManager.Save(snapshot))
            {
                Debug.LogWarning(
                    "Scene transition was cancelled because the save " +
                    "could not be written.");
                return false;
            }

            if (!GameSaveSession.QueueRestoreForNextScene(snapshot))
            {
                return false;
            }

            pendingArrivalId = arrivalId;
            LoadingScreen.LoadScene(sceneName, transitionStyle);
            return true;
        }

        public static GameSaveData PrepareTransitionSnapshot(
            string destinationSceneName,
            string destinationArrivalId,
            GameSaveSession saveSession)
        {
            string sceneName = destinationSceneName?.Trim();
            string arrivalId = NormalizeId(destinationArrivalId);
            if (string.IsNullOrEmpty(sceneName) ||
                string.IsNullOrEmpty(arrivalId))
            {
                return null;
            }

            GameSaveData snapshot = saveSession != null
                ? saveSession.CaptureCurrentStateSnapshot()
                : new GameSaveData
                {
                    slotIndex = -1,
                    sceneName = SceneManager.GetActiveScene().name
                };
            if (snapshot == null) return null;
            snapshot.sceneName = sceneName;
            SceneArrivalCoordinator.SetPendingArrival(
                snapshot,
                arrivalId);
            snapshot.EnsureDefaults();
            return snapshot;
        }

        internal static string ConsumePendingArrival()
        {
            string result = pendingArrivalId;
            pendingArrivalId = string.Empty;
            return result;
        }

        private static string NormalizeId(string value)
        {
            return value?.Trim().ToLowerInvariant();
        }
    }
}
