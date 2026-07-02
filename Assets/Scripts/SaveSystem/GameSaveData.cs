using System;
using System.Collections.Generic;
using UnityEngine;

namespace DiviniumShardana.SaveSystem
{
    [Serializable]
    public sealed class GameSaveData
    {
        public int schemaVersion = 1;
        public int slotIndex;
        public string saveId;
        public long createdAtUtcTicks;
        public long savedAtUtcTicks;
        public string sceneName;
        public string location;
        public int progressPercent;
        public double playtimeSeconds;
        public PlayerSaveData player = new PlayerSaveData();
        public List<QuestSaveData> quests = new List<QuestSaveData>();
        public List<InventoryItemSaveData> inventory = new List<InventoryItemSaveData>();
        public List<string> unlockedFlags = new List<string>();
        public List<SaveKeyValue> customData = new List<SaveKeyValue>();

        public void EnsureDefaults()
        {
            if (schemaVersion <= 0)
            {
                schemaVersion = 1;
            }

            if (string.IsNullOrEmpty(saveId))
            {
                saveId = Guid.NewGuid().ToString("N");
            }

            if (createdAtUtcTicks <= 0)
            {
                createdAtUtcTicks = savedAtUtcTicks > 0 ? savedAtUtcTicks : DateTime.UtcNow.Ticks;
            }

            if (savedAtUtcTicks <= 0)
            {
                savedAtUtcTicks = createdAtUtcTicks;
            }

            if (player == null)
            {
                player = new PlayerSaveData();
            }

            if (quests == null)
            {
                quests = new List<QuestSaveData>();
            }

            if (inventory == null)
            {
                inventory = new List<InventoryItemSaveData>();
            }

            if (unlockedFlags == null)
            {
                unlockedFlags = new List<string>();
            }

            if (customData == null)
            {
                customData = new List<SaveKeyValue>();
            }

            progressPercent = Mathf.Clamp(progressPercent, 0, 100);
            playtimeSeconds = Math.Max(0d, playtimeSeconds);
        }

        public GameSaveMetadata ToMetadata()
        {
            EnsureDefaults();
            return new GameSaveMetadata
            {
                exists = true,
                slotIndex = slotIndex,
                saveId = saveId,
                sceneName = sceneName,
                location = location,
                progressPercent = progressPercent,
                playtimeSeconds = playtimeSeconds,
                createdAtUtcTicks = createdAtUtcTicks,
                savedAtUtcTicks = savedAtUtcTicks,
                schemaVersion = schemaVersion
            };
        }
    }

    [Serializable]
    public sealed class GameSaveMetadata
    {
        public bool exists;
        public int slotIndex;
        public string saveId;
        public string sceneName;
        public string location;
        public int progressPercent;
        public double playtimeSeconds;
        public long createdAtUtcTicks;
        public long savedAtUtcTicks;
        public int schemaVersion;
    }

    [Serializable]
    public sealed class PlayerSaveData
    {
        public string playerId = "player";
        public string displayName = "Player";
        public int level = 1;
        public int experience;
        public int currentHealth = 100;
        public int maxHealth = 100;
        public int currentMana = 50;
        public int maxMana = 50;
        public SerializableVector3 position;
        public float rotationY;
        public string checkpointId;
    }

    [Serializable]
    public struct SerializableVector3
    {
        public float x;
        public float y;
        public float z;

        public SerializableVector3(Vector3 value)
        {
            x = value.x;
            y = value.y;
            z = value.z;
        }

        public Vector3 ToVector3()
        {
            return new Vector3(x, y, z);
        }
    }

    [Serializable]
    public sealed class QuestSaveData
    {
        public string questId;
        public QuestSaveState state;
        public int currentStepIndex;
        public int progressPercent;
        public List<QuestObjectiveSaveData> objectives = new List<QuestObjectiveSaveData>();
    }

    public enum QuestSaveState
    {
        NotStarted,
        Active,
        Completed,
        Failed
    }

    [Serializable]
    public sealed class QuestObjectiveSaveData
    {
        public string objectiveId;
        public int currentAmount;
        public int requiredAmount = 1;
        public bool completed;
    }

    [Serializable]
    public sealed class InventoryItemSaveData
    {
        public string itemId;
        public int quantity = 1;
        public bool equipped;
        public float durability = 1f;
        public List<SaveKeyValue> customData = new List<SaveKeyValue>();
    }

    [Serializable]
    public sealed class SaveKeyValue
    {
        public string key;
        public string value;
    }
}
