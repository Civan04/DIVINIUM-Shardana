using System;
using System.IO;
using DiviniumShardana.Story;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DiviniumShardana.SaveSystem
{
    public static class GameSaveManager
    {
        public const int SaveSlotCount = 3;
        public const string ActiveSlotPreferenceKey = "divinium.settings.active_slot";
        private static GameSaveStorage storageOverride;
        private static GameSaveStorage Storage => storageOverride ??
            new GameSaveStorage(Path.Combine(Application.persistentDataPath, "SaveSlots"));

        public static int ActiveSlotIndex
        {
            get => PlayerPrefs.GetInt(ActiveSlotPreferenceKey, -1);
            set
            {
                PlayerPrefs.SetInt(ActiveSlotPreferenceKey, value);
                PlayerPrefs.Save();
            }
        }

        public static string SaveDirectoryPath => Storage.DirectoryPath;

        public static string GetSaveSlotPath(int slotIndex)
        {
            return Storage.GetPath(slotIndex);
        }

        public static string GetCheckpointSlotPath(int slotIndex)
        {
            return Storage.GetPath(slotIndex, true);
        }

        public static bool IsValidSlot(int slotIndex)
        {
            return slotIndex >= 0 && slotIndex < SaveSlotCount;
        }

        public static bool HasSave(int slotIndex)
        {
            return IsValidSlot(slotIndex) && Storage.HasSlot(slotIndex);
        }

        public static GameSaveMetadata GetMetadata(int slotIndex)
        {
            GameSaveLoadResult result = LoadWithStatus(slotIndex);
            GameSaveMetadata metadata = result.CanLoad
                ? result.Data.ToMetadata()
                : new GameSaveMetadata
                {
                    exists = result.Status != GameSaveLoadStatus.Missing,
                    slotIndex = slotIndex
                };
            metadata.loadStatus = result.Status;
            return metadata;
        }

        public static GameSaveData Load(int slotIndex)
        {
            return LoadWithStatus(slotIndex).Data;
        }

        public static GameSaveLoadResult LoadWithStatus(int slotIndex)
        {
            return IsValidSlot(slotIndex) ? Storage.Read(slotIndex) :
                new GameSaveLoadResult(GameSaveLoadStatus.Missing);
        }

        public static GameSaveData CreateNewGame(int slotIndex, string sceneName, string location,
            string arrivalId = null)
        {
            if (!IsValidSlot(slotIndex))
            {
                return null;
            }

            GameSaveLoadResult checkpoint = Storage.Read(slotIndex, checkpoint: true);
            if (checkpoint.Status == GameSaveLoadStatus.UnsupportedVersion ||
                checkpoint.Status == GameSaveLoadStatus.ReadError)
            {
                Debug.LogWarning("Could not write save slot " + (slotIndex + 1) +
                    ": The existing checkpoint cannot safely be replaced.");
                return null;
            }

            long now = DateTime.UtcNow.Ticks;
            var data = new GameSaveData
            {
                slotIndex = slotIndex,
                saveId = Guid.NewGuid().ToString("N"),
                createdAtUtcTicks = now,
                savedAtUtcTicks = now,
                sceneName = string.IsNullOrEmpty(sceneName) ? SceneManager.GetActiveScene().name : sceneName,
                location = location,
                progressPercent = 0,
                playtimeSeconds = 0d
            };

            data.EnsureDefaults();
            SceneArrivalCoordinator.SetPendingArrival(data, arrivalId);
            if (!WriteSave(data, overwrite: true))
            {
                return null;
            }
            // Old checkpoints are harmless until this commit: their saveId no longer matches.
            DeleteCheckpointSnapshot(slotIndex);
            ActiveSlotIndex = slotIndex;
            return data;
        }

        public static bool Save(GameSaveData data)
        {
            return WriteSave(data);
        }

        private static bool WriteSave(GameSaveData data, bool checkpoint = false,
            bool overwrite = false)
        {
            if (data == null || !IsValidSlot(data.slotIndex))
            {
                return false;
            }

            if (!Storage.Write(data, out string error, checkpoint, overwrite))
            {
                Debug.LogWarning("Could not write save slot " + (data.slotIndex + 1) + ": " + error);
                return false;
            }
            return true;
        }

        public static void SetActiveSlot(int slotIndex)
        {
            if (IsValidSlot(slotIndex))
            {
                ActiveSlotIndex = slotIndex;
            }
        }

        public static GameSaveData Clone(GameSaveData data)
        {
            if (data == null)
            {
                return null;
            }
            if (data.schemaVersion > GameSaveData.CurrentSchemaVersion || data.schemaVersion < 0)
            {
                return null;
            }

            GameSaveData clone =
                JsonUtility.FromJson<GameSaveData>(JsonUtility.ToJson(data));
            clone?.EnsureDefaults();
            return clone;
        }

        public static bool SaveCheckpointSnapshot(GameSaveData data)
        {
            if (data == null ||
                !IsValidSlot(data.slotIndex) ||
                data.checkpoint == null ||
                !data.checkpoint.IsValid)
            {
                return false;
            }

            GameSaveData regularSave = Load(data.slotIndex);
            if (regularSave == null ||
                !string.Equals(
                    regularSave.saveId,
                    data.saveId,
                    StringComparison.Ordinal))
            {
                return false;
            }

            return WriteSave(data, checkpoint: true, overwrite: true);
        }

        public static GameSaveData LoadCheckpointSnapshot(int slotIndex)
        {
            if (!IsValidSlot(slotIndex))
            {
                return null;
            }

            GameSaveData snapshot = Storage.Read(slotIndex, true).Data;
            GameSaveData regularSave = Load(slotIndex);
            if (snapshot == null || regularSave == null ||
                !string.Equals(snapshot.saveId, regularSave.saveId, StringComparison.Ordinal))
            {
                return null;
            }
            return snapshot.checkpoint.IsValid ? snapshot : null;
        }

        public static bool HasCheckpointSnapshot(int slotIndex)
        {
            return LoadCheckpointSnapshot(slotIndex) != null;
        }

        public static bool DeleteCheckpointSnapshot(int slotIndex)
        {
            if (!IsValidSlot(slotIndex))
            {
                return false;
            }

            string path = GetCheckpointSlotPath(slotIndex);
            try
            {
                File.Delete(path);
                File.Delete(path + ".bak");
                return true;
            }
            catch (Exception exception)
            {
                Debug.LogWarning(
                    "Could not delete checkpoint snapshot for slot " +
                    (slotIndex + 1) + ": " + exception.Message);
                return false;
            }
        }
    }
}
