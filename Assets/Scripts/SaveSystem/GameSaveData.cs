using System;
using System.Collections.Generic;
using DiviniumShardana.Combat;
using UnityEngine;

namespace DiviniumShardana.SaveSystem
{
    [Serializable]
    public sealed class GameSaveData
    {
        public const int CurrentSchemaVersion = 7;
        public const string CheatRoomSceneName = "CheatRoom";

        private const string LegacyGameplaySceneName = "Gameplay";

        public int schemaVersion = CurrentSchemaVersion;
        public int slotIndex;
        public string saveId;
        public long createdAtUtcTicks;
        public long savedAtUtcTicks;
        public string sceneName;
        public string location;
        public int progressPercent;
        public double playtimeSeconds;
        public PlayerSaveData player = new PlayerSaveData();
        public CheckpointSaveData checkpoint = new CheckpointSaveData();
        public PartySaveData party = new PartySaveData();
        public List<QuestSaveData> quests = new List<QuestSaveData>();
        public string trackedQuestId;
        public List<InventoryItemSaveData> inventory = new List<InventoryItemSaveData>();
        public int bronze;
        public List<ShopPurchaseSaveData> shopPurchases =
            new List<ShopPurchaseSaveData>();
        public List<string> unlockedFlags = new List<string>();
        public List<SaveKeyValue> customData = new List<SaveKeyValue>();

        public void EnsureDefaults()
        {
            if (schemaVersion > CurrentSchemaVersion || schemaVersion < 0)
            {
                throw new InvalidOperationException("Unsupported save schema version: " + schemaVersion);
            }
            int loadedSchemaVersion = schemaVersion <= 0 ? 1 : schemaVersion;

            sceneName = ResolveSceneName(sceneName);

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

            if (party == null)
            {
                party = new PartySaveData();
            }

            if (checkpoint == null)
            {
                checkpoint = new CheckpointSaveData();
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

            if (shopPurchases == null)
            {
                shopPurchases = new List<ShopPurchaseSaveData>();
            }

            if (customData == null)
            {
                customData = new List<SaveKeyValue>();
            }

            progressPercent = Mathf.Clamp(progressPercent, 0, 100);
            playtimeSeconds = Math.Max(0d, playtimeSeconds);
            bronze = Mathf.Max(0, bronze);

            if (loadedSchemaVersion < 2)
            {
                MigrateLegacyPlayerToParty();
            }

            if (loadedSchemaVersion < 5 &&
                !string.IsNullOrWhiteSpace(player.checkpointId) &&
                string.IsNullOrWhiteSpace(checkpoint.checkpointId))
            {
                checkpoint.checkpointId = player.checkpointId;
            }

            checkpoint.EnsureDefaults();
            if (checkpoint.IsValid)
            {
                player.checkpointId = checkpoint.checkpointId;
            }
            party.EnsureDefaults();
            trackedQuestId ??= string.Empty;
            schemaVersion = CurrentSchemaVersion;
        }

        public static string ResolveSceneName(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return value;
            }

            string sceneName = value.Trim();
            return string.Equals(
                    sceneName,
                    LegacyGameplaySceneName,
                    StringComparison.OrdinalIgnoreCase)
                ? CheatRoomSceneName
                : sceneName;
        }

        private void MigrateLegacyPlayerToParty()
        {
            party.members ??= new List<PartyMemberSaveData>();
            party.activeCharacterIds ??= new List<string>();
            if (party.members.Count > 0 || player == null)
            {
                return;
            }

            string characterId = string.IsNullOrWhiteSpace(player.playerId) ||
                string.Equals(player.playerId, "player", StringComparison.OrdinalIgnoreCase)
                ? "kaelo"
                : player.playerId.Trim().ToLowerInvariant();
            party.members.Add(new PartyMemberSaveData
            {
                characterId = characterId,
                level = Mathf.Max(1, player.level),
                experience = Mathf.Max(0, player.experience),
                currentHealth = Mathf.Clamp(player.currentHealth, 0, Mathf.Max(1, player.maxHealth)),
                isAvailable = true,
                activeSlotIndex = 0,
                equippedTalismanId = string.Empty
            });
            party.activeCharacterIds.Add(characterId);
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
                progressPercent = GameProgressDefinition.Resolve(quests, progressPercent),
                playtimeSeconds = playtimeSeconds,
                createdAtUtcTicks = createdAtUtcTicks,
                savedAtUtcTicks = savedAtUtcTicks,
                schemaVersion = schemaVersion
            };
        }
    }

    [Serializable]
    public sealed class PartySaveData
    {
        public List<PartyMemberSaveData> members = new List<PartyMemberSaveData>();
        public List<string> activeCharacterIds = new List<string>();

        public void EnsureDefaults()
        {
            members ??= new List<PartyMemberSaveData>();
            activeCharacterIds ??= new List<string>();

            var knownMembers = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = members.Count - 1; i >= 0; i--)
            {
                PartyMemberSaveData member = members[i];
                if (member == null || string.IsNullOrWhiteSpace(member.characterId) ||
                    !knownMembers.Add(member.characterId))
                {
                    members.RemoveAt(i);
                    continue;
                }

                member.characterId = member.characterId.Trim().ToLowerInvariant();
                member.level = Mathf.Clamp(member.level, 1, CombatBalanceProfile.SupportedMaximumLevel);
                member.experience = Mathf.Max(0, member.experience);
                if (member.level == CombatBalanceProfile.SupportedMaximumLevel) member.experience = 0;
                member.currentHealth = Mathf.Max(0, member.currentHealth);
                member.activeSlotIndex = Mathf.Clamp(member.activeSlotIndex, -1, 3);
                member.equippedTalismanId ??= string.Empty;
                member.statuses ??= new List<PartyStatusSaveData>();
                var knownStatuses =
                    new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                for (int statusIndex = member.statuses.Count - 1;
                     statusIndex >= 0;
                     statusIndex--)
                {
                    PartyStatusSaveData status =
                        member.statuses[statusIndex];
                    if (status == null ||
                        string.IsNullOrWhiteSpace(status.statusId))
                    {
                        member.statuses.RemoveAt(statusIndex);
                        continue;
                    }

                    status.statusId =
                        status.statusId.Trim().ToLowerInvariant();
                    if (!knownStatuses.Add(status.statusId))
                    {
                        member.statuses.RemoveAt(statusIndex);
                        continue;
                    }
                    if (Mathf.Approximately(status.strength, 0f))
                    {
                        status.strength = 1f;
                    }
                    status.remainingRounds =
                        status.remainingRounds == 0
                            ? 1
                            : Mathf.Max(-1, status.remainingRounds);
                }
            }

            var activeIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = activeCharacterIds.Count - 1; i >= 0; i--)
            {
                string characterId = activeCharacterIds[i]?.Trim().ToLowerInvariant();
                if (string.IsNullOrEmpty(characterId) || !knownMembers.Contains(characterId) ||
                    !activeIds.Add(characterId))
                {
                    activeCharacterIds.RemoveAt(i);
                    continue;
                }
                activeCharacterIds[i] = characterId;
            }

            if (activeCharacterIds.Count > 4)
            {
                activeCharacterIds.RemoveRange(4, activeCharacterIds.Count - 4);
            }

            for (int i = 0; i < members.Count; i++)
            {
                PartyMemberSaveData member = members[i];
                member.activeSlotIndex = activeCharacterIds.FindIndex(id =>
                    string.Equals(id, member.characterId, StringComparison.OrdinalIgnoreCase));
            }
        }
    }

    [Serializable]
    public sealed class PartyMemberSaveData
    {
        public string characterId;
        public int level = 1;
        public int experience;
        public int currentHealth = 1;
        public bool isAvailable = true;
        public int activeSlotIndex = -1;
        public string equippedTalismanId;
        public List<PartyStatusSaveData> statuses =
            new List<PartyStatusSaveData>();
    }

    [Serializable]
    public sealed class PartyStatusSaveData
    {
        public string statusId;
        public float strength = 1f;
        public int remainingRounds = 1;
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
        public GameSaveLoadStatus loadStatus;
        public bool CanLoad => exists &&
            (loadStatus == GameSaveLoadStatus.Loaded ||
             loadStatus == GameSaveLoadStatus.RecoveredBackup);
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
    public sealed class CheckpointSaveData
    {
        public bool valid;
        public string checkpointId;
        public string sceneName;
        public SerializableVector3 position;
        public float rotationY;
        public string displayNameTable;
        public string displayNameKey;
        public string displayNameEnglish;
        public string displayNameItalian;
        public long activatedAtUtcTicks;

        public bool IsValid =>
            valid &&
            !string.IsNullOrWhiteSpace(checkpointId) &&
            !string.IsNullOrWhiteSpace(sceneName);

        public void EnsureDefaults()
        {
            checkpointId ??= string.Empty;
            sceneName = GameSaveData.ResolveSceneName(sceneName) ??
                string.Empty;
            displayNameTable ??= string.Empty;
            displayNameKey ??= string.Empty;
            displayNameEnglish ??= string.Empty;
            displayNameItalian ??= string.Empty;
            if (!IsValid)
            {
                valid = false;
            }
        }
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
        public bool rewardsClaimed;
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
    public sealed class ShopPurchaseSaveData
    {
        public string shopId;
        public string itemId;
        public int purchasedQuantity;
    }

    [Serializable]
    public sealed class SaveKeyValue
    {
        public string key;
        public string value;
    }
}
