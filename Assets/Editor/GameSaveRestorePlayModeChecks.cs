using System;
using System.IO;
using System.Linq;
using System.Reflection;
using DiviniumShardana.Gameplay;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Story;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using Object = UnityEngine.Object;

namespace DiviniumShardana.Editor
{
    // Reuses the isolated new-game runner rather than creating another test bootstrap.
    public static class GameSaveRestorePlayModeChecks
    {
        private static string expectedError;
        private static int acceptedErrors;
        private static string saveId;

        public static void ValidateSceneServices()
        {
            string[] paths =
            {
                "Assets/Scenes/CheatRoom.unity",
                "Assets/Scenes/Story/Chapter01/Chapter01_Cells.unity",
                "Assets/Scenes/Story/Chapter01/Chapter01_Arena.unity",
                "Assets/Scenes/Story/Chapter01/Chapter01_Veins.unity",
                "Assets/Scenes/Story/Chapter01/Chapter01_SaDomu.unity"
            };
            foreach (string path in paths)
            {
                var scene = EditorSceneManager.OpenScene(path);
                var behaviours = scene.GetRootGameObjects()
                    .SelectMany(root => root.GetComponentsInChildren<MonoBehaviour>(true));
                Require(GameSaveRestorePlan.TryBuild(behaviours, true, out _, out string error),
                    path + ": " + error);
            }
            Debug.Log("Save service validation passed for CheatRoom and all four Chapter 1 scenes.");
        }

        public static bool AcceptExpectedError(string message, LogType type)
        {
            if (type != LogType.Error || expectedError == null ||
                message != "Game save initialization failed: " + expectedError) return false;
            acceptedErrors++;
            return true;
        }

        public static void VerifyFailuresAndTravel(GameSaveSession session)
        {
            Require(session.IsReady, "Cells never became ready.");
            GameSaveData good = session.CaptureCurrentStateSnapshot();
            Require(GameSaveManager.Save(good), "Could not prepare the isolated restore fixture.");
            string path = GameSaveManager.GetSaveSlotPath(good.slotIndex);
            PlayerMotor player = Object.FindFirstObjectByType<PlayerMotor>();
            InventorySaveComponent inventory = Object.FindFirstObjectByType<InventorySaveComponent>();
            SceneArrivalPoint arrival = Object.FindObjectsByType<SceneArrivalPoint>(FindObjectsSortMode.None)
                .Single(point => point.ArrivalId == "cells_start");
            Vector3 expectedPosition = good.player.position.ToVector3();
            int coherentNotifications = 0;
            Action observer = () =>
            {
                if (!GameSaveSession.IsRestoring) return;
                Require(session.InitializationState == GameSaveInitializationState.Publishing,
                    "An observer saw partially restored owners.");
                Require(!session.IsReady && session.IsSavingSuspended && !PlayerInputReader.CanReadGameplayInput,
                    "Input or saving was enabled during restore.");
                Require(!session.SaveNow() && session.CaptureCurrentStateSnapshot() == null,
                    "An observer captured partial state.");
                Require(Vector3.Distance(player.transform.position, expectedPosition) < 0.01f,
                    "Observers were notified before final placement.");
                coherentNotifications++;
            };
            inventory.Changed += observer;
            try
            {
                string before = File.ReadAllText(path);
                Require(session.LoadActiveSlot() && coherentNotifications == 1,
                    "Normal restore did not publish coherent notifications exactly once.");
                Require(File.ReadAllText(path) == before, "A normal load unexpectedly rewrote the save.");

                GameSaveData invalidArrival = GameSaveManager.Clone(good);
                SceneArrivalCoordinator.SetPendingArrival(invalidArrival, "missing_arrival");
                Require(GameSaveManager.Save(invalidArrival), "Could not prepare the invalid-arrival fixture.");
                ExpectFailure(session, "Invalid or ambiguous scene arrival: missing_arrival", path);
                Require(GameSaveManager.Save(good) && session.LoadActiveSlot(), "Could not retry a failed arrival.");

                GameObject duplicate = new GameObject("Restore test duplicate owner");
                duplicate.AddComponent<GameProgressSaveComponent>();
                try
                {
                    ExpectFailure(session, "Duplicate save/service owner: GameProgressSaveComponent", path);
                }
                finally { Object.DestroyImmediate(duplicate); }
                Require(session.LoadActiveSlot(), "Could not retry after removing the duplicate.");

                GameObject duplicateSession = new GameObject("Restore test duplicate session");
                duplicateSession.AddComponent<GameSaveSession>();
                try
                {
                    ExpectFailure(session, "Duplicate save/service owner: GameSaveSession", path);
                }
                finally { Object.DestroyImmediate(duplicateSession); }
                Require(session.LoadActiveSlot(), "Could not retry after removing the duplicate session.");

                GameSaveData pending = GameSaveManager.Clone(good);
                pending.player.position = new SerializableVector3(new Vector3(10000f, -200f, 10000f));
                SceneArrivalCoordinator.SetPendingArrival(pending, "cells_start");
                Require(GameSaveManager.Save(pending), "Could not prepare the interrupted-transition fixture.");
                expectedPosition = arrival.ArrivalPosition;
                string temporary = path + ".tmp";
                Directory.CreateDirectory(temporary);
                try
                {
                    ExpectFailure(session, "The scene arrival could not be persisted.", path);
                    Require(SceneArrivalCoordinator.GetPendingArrival(GameSaveManager.Load(good.slotIndex)) == "cells_start",
                        "A failed arrival commit lost its pending destination.");
                }
                finally { Directory.Delete(temporary); }
                Require(session.LoadActiveSlot() && session.IsReady, "Could not retry the arrival commit.");
                Require(SceneArrivalCoordinator.GetPendingArrival(GameSaveManager.Load(good.slotIndex)) == null,
                    "A committed arrival was not removed from disk.");
                Require(Vector3.Distance(player.transform.position, arrival.ArrivalPosition) < 0.01f,
                    "Old-scene coordinates overrode the arrival.");
                saveId = session.CurrentSave.saveId;
            }
            finally
            {
                inventory.Changed -= observer;
                expectedError = null;
            }
            Require(StorySceneTransitionService.TryTravel("Chapter01_Arena", "arena_entry", session),
                "The Cells-to-Arena transition failed.");
            Debug.Log("Restore negative cases passed; travelling from Cells to Arena.");
        }

        private static void ExpectFailure(GameSaveSession session, string error, string path)
        {
            string before = File.ReadAllText(path);
            expectedError = error;
            acceptedErrors = 0;
            bool loaded;
            try { loaded = session.LoadActiveSlot(); }
            finally { expectedError = null; }
            Require(!loaded && acceptedErrors == 1 && !session.IsReady &&
                session.InitializationState == GameSaveInitializationState.Failed, "Expected restore failure was not reported: " + error);
            Require(session.IsSavingSuspended && !PlayerInputReader.CanReadGameplayInput && !session.SaveNow(),
                "Failed initialization allowed gameplay or saving.");
            // Exercise the autosave path even though the session remains blocked.
            typeof(GameSaveSession).GetField("autoSaveTimer", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(session, 1000f);
            typeof(GameSaveSession).GetMethod("Update", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(session, null);
            Require(File.ReadAllText(path) == before, "Failed restore overwrote the valid input snapshot.");
            // Console Error Pause can stop player-loop frames even for an expected test error.
            if (EditorApplication.isPaused)
            {
                Debug.Log("Resuming the Editor after the expected restore error.");
                EditorApplication.isPaused = false;
            }
        }

        public static void VerifyArrival()
        {
            GameSaveSession session = Object.FindFirstObjectByType<GameSaveSession>();
            SceneArrivalPoint arrival = Object.FindObjectsByType<SceneArrivalPoint>(FindObjectsSortMode.None)
                .Single(point => point.ArrivalId == "arena_entry");
            PlayerMotor player = Object.FindFirstObjectByType<PlayerMotor>();
            Require(session != null && session.IsReady && session.CurrentSave.saveId == saveId,
                "Arena did not restore the same session.");
            Require(Vector3.Distance(player.transform.position, arrival.ArrivalPosition) < 0.15f,
                "Arena did not use its configured arrival point.");
            GameSaveData saved = GameSaveManager.Load(session.ActiveSlotIndex);
            Require(saved.sceneName == "Chapter01_Arena" && SceneArrivalCoordinator.GetPendingArrival(saved) == null,
                "Arena was not committed with its pending arrival cleared.");
            Require(Vector3.Distance(saved.player.position.ToVector3(), arrival.ArrivalPosition) < 0.01f,
                "Arena saved the Cells coordinates.");
            Debug.Log("Ordered restore and Cells-to-Arena Play Mode checks passed.");
        }

        private static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }
    }
}
