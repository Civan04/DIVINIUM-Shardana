using System;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DiviniumShardana.SaveSystem
{
    public static class GameSaveManager
    {
        public const int SaveSlotCount = 3;
        public const string ActiveSlotPreferenceKey = "divinium.settings.active_slot";

        public static int ActiveSlotIndex
        {
            get => PlayerPrefs.GetInt(ActiveSlotPreferenceKey, -1);
            set
            {
                PlayerPrefs.SetInt(ActiveSlotPreferenceKey, value);
                PlayerPrefs.Save();
            }
        }

        public static string SaveDirectoryPath => Path.Combine(Application.persistentDataPath, "SaveSlots");

        public static string GetSaveSlotPath(int slotIndex)
        {
            return Path.Combine(SaveDirectoryPath, "slot_" + (slotIndex + 1) + ".json");
        }

        public static string GetCheckpointSlotPath(int slotIndex)
        {
            return Path.Combine(
                SaveDirectoryPath,
                "checkpoint_slot_" + (slotIndex + 1) + ".json");
        }

        public static bool IsValidSlot(int slotIndex)
        {
            return slotIndex >= 0 && slotIndex < SaveSlotCount;
        }

        public static bool HasSave(int slotIndex)
        {
            return IsValidSlot(slotIndex) && File.Exists(GetSaveSlotPath(slotIndex));
        }

        public static GameSaveMetadata GetMetadata(int slotIndex)
        {
            GameSaveData data = Load(slotIndex);
            return data != null ? data.ToMetadata() : new GameSaveMetadata { exists = false, slotIndex = slotIndex };
        }

        public static GameSaveData Load(int slotIndex)
        {
            if (!IsValidSlot(slotIndex))
            {
                return null;
            }

            string path = GetSaveSlotPath(slotIndex);
            if (!File.Exists(path))
            {
                return null;
            }

            try
            {
                GameSaveData data = JsonUtility.FromJson<GameSaveData>(File.ReadAllText(path));
                if (data == null)
                {
                    return null;
                }

                data.slotIndex = slotIndex;
                data.EnsureDefaults();
                return data;
            }
            catch (Exception exception)
            {
                Debug.LogWarning("Could not load save slot " + (slotIndex + 1) + ": " + exception.Message);
                return null;
            }
        }

        public static GameSaveData CreateNewGame(int slotIndex, string sceneName, string location)
        {
            if (!IsValidSlot(slotIndex))
            {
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
            DeleteCheckpointSnapshot(slotIndex);
            Save(data);
            ActiveSlotIndex = slotIndex;
            return data;
        }

        public static bool Save(GameSaveData data)
        {
            if (data == null || !IsValidSlot(data.slotIndex))
            {
                return false;
            }

            try
            {
                Directory.CreateDirectory(SaveDirectoryPath);
                data.EnsureDefaults();
                data.savedAtUtcTicks = DateTime.UtcNow.Ticks;
                File.WriteAllText(GetSaveSlotPath(data.slotIndex), JsonUtility.ToJson(data, true));
                return true;
            }
            catch (Exception exception)
            {
                Debug.LogWarning("Could not write save slot " + (data.slotIndex + 1) + ": " + exception.Message);
                return false;
            }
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

            try
            {
                Directory.CreateDirectory(SaveDirectoryPath);
                GameSaveData snapshot = Clone(data);
                snapshot.savedAtUtcTicks = DateTime.UtcNow.Ticks;
                File.WriteAllText(
                    GetCheckpointSlotPath(snapshot.slotIndex),
                    JsonUtility.ToJson(snapshot, true));
                return true;
            }
            catch (Exception exception)
            {
                Debug.LogWarning(
                    "Could not write checkpoint snapshot for slot " +
                    (data.slotIndex + 1) + ": " + exception.Message);
                return false;
            }
        }

        public static GameSaveData LoadCheckpointSnapshot(int slotIndex)
        {
            if (!IsValidSlot(slotIndex))
            {
                return null;
            }

            string path = GetCheckpointSlotPath(slotIndex);
            if (!File.Exists(path))
            {
                return null;
            }

            try
            {
                GameSaveData snapshot =
                    JsonUtility.FromJson<GameSaveData>(
                        File.ReadAllText(path));
                GameSaveData regularSave = Load(slotIndex);
                if (snapshot == null ||
                    regularSave == null ||
                    !string.Equals(
                        snapshot.saveId,
                        regularSave.saveId,
                        StringComparison.Ordinal))
                {
                    return null;
                }

                snapshot.slotIndex = slotIndex;
                snapshot.EnsureDefaults();
                return snapshot.checkpoint.IsValid ? snapshot : null;
            }
            catch (Exception exception)
            {
                Debug.LogWarning(
                    "Could not load checkpoint snapshot for slot " +
                    (slotIndex + 1) + ": " + exception.Message);
                return null;
            }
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
            if (!File.Exists(path))
            {
                return true;
            }

            try
            {
                File.Delete(path);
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
