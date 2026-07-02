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
    }
}
