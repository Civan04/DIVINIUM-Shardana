using System;
using System.Collections.Generic;
using DiviniumShardana.Combat;
using DiviniumShardana.Inventory;
using DiviniumShardana.SaveSystem;
using UnityEngine;

namespace DiviniumShardana.Party
{
    [DisallowMultipleComponent]
    [GameSaveRestoreOrder(GameSaveRestorePhase.Data, 20)]
    public sealed class PartyRosterComponent : MonoBehaviour, IGameSaveParticipant
    {
        [SerializeField] private CharacterCatalog characterCatalog;
        [SerializeField] private ItemCatalog itemCatalog;
        [SerializeField] private CombatBalanceProfile balanceProfile;
        [SerializeField] private CombatContentCatalog combatContentCatalog;
        [SerializeField] private List<string> startingParty = new List<string> { "kaelo", "jonah" };
        [SerializeField] private List<PartyMemberSaveData> members = new List<PartyMemberSaveData>();
        [SerializeField] private List<string> activeCharacterIds = new List<string>();

        public CharacterCatalog CharacterCatalog => characterCatalog;
        public ItemCatalog ItemCatalog => itemCatalog;
        public CombatContentCatalog CombatContentCatalog =>
            combatContentCatalog;
        public IReadOnlyList<PartyMemberSaveData> Members => members;
        public IReadOnlyList<string> ActiveCharacterIds => activeCharacterIds;
        public int MaximumLevel => balanceProfile != null ? balanceProfile.MaximumLevel : CombatBalanceProfile.SupportedMaximumLevel;
        public int MaximumActiveMembers =>
            balanceProfile != null ? balanceProfile.MaximumCombatantsPerSide : 4;
        public event Action Changed;

        private void Awake()
        {
            if (combatContentCatalog == null)
            {
                CombatController combatController =
                    FindFirstObjectByType<CombatController>(
                        FindObjectsInactive.Include);
                combatContentCatalog =
                    combatController != null
                        ? combatController.ContentCatalog
                        : null;
            }

            if (members == null || members.Count == 0)
            {
                InitializeStartingParty();
            }
            else
            {
                NormalizeState();
            }
        }

        public void Configure(
            CharacterCatalog configuredCharacterCatalog,
            ItemCatalog configuredItemCatalog,
            CombatBalanceProfile configuredBalanceProfile,
            IReadOnlyList<string> configuredStartingParty)
        {
            characterCatalog = configuredCharacterCatalog;
            itemCatalog = configuredItemCatalog;
            balanceProfile = configuredBalanceProfile;
            startingParty = configuredStartingParty != null
                ? new List<string>(configuredStartingParty)
                : new List<string>();
        }

        public void ConfigureCombatContentCatalog(
            CombatContentCatalog configuredCombatContentCatalog)
        {
            combatContentCatalog = configuredCombatContentCatalog;
            if (members == null)
            {
                return;
            }
            for (int i = 0; i < members.Count; i++)
            {
                NormalizePersistentStatuses(members[i]);
            }
        }

        public void CaptureSave(GameSaveData saveData)
        {
            if (saveData == null)
            {
                return;
            }

            NormalizeState();
            saveData.party = new PartySaveData
            {
                members = CloneMembers(members),
                activeCharacterIds = new List<string>(activeCharacterIds)
            };
            saveData.party.EnsureDefaults();
        }

        public void RestoreSave(GameSaveData saveData)
        {
            if (saveData?.party == null || saveData.party.members == null || saveData.party.members.Count == 0)
            {
                InitializeStartingParty();
                GameSaveSession.PublishAfterRestore(() => Changed?.Invoke());
                return;
            }

            members = CloneMembers(saveData.party.members);
            activeCharacterIds = saveData.party.activeCharacterIds != null
                ? new List<string>(saveData.party.activeCharacterIds)
                : new List<string>();
            NormalizeState();
            GameSaveSession.PublishAfterRestore(() => Changed?.Invoke());
        }

        public PartyMemberSaveData FindMember(string characterId)
        {
            if (string.IsNullOrWhiteSpace(characterId))
            {
                return null;
            }

            for (int i = 0; i < members.Count; i++)
            {
                PartyMemberSaveData member = members[i];
                if (member != null &&
                    string.Equals(member.characterId, characterId, StringComparison.OrdinalIgnoreCase))
                {
                    return member;
                }
            }
            return null;
        }

        public CharacterDefinition FindDefinition(string characterId)
        {
            return characterCatalog != null ? characterCatalog.Find(characterId) : null;
        }

        public TalismanDefinition FindTalismanDefinition(string talismanId)
        {
            return itemCatalog != null
                ? itemCatalog.Find<TalismanDefinition>(talismanId)
                : null;
        }

        public StatusDefinition FindStatusDefinition(string statusId)
        {
            return combatContentCatalog != null
                ? combatContentCatalog.FindStatus(statusId)
                : null;
        }

        public IReadOnlyList<PartyStatusSaveData> GetPersistentStatuses(
            string characterId)
        {
            PartyMemberSaveData member = FindMember(characterId);
            return member?.statuses != null
                ? member.statuses
                : Array.Empty<PartyStatusSaveData>();
        }

        public int CountPersistentStatuses(
            string characterId,
            StatusDispelGroup group,
            bool negativeOnly = false)
        {
            PartyMemberSaveData member = FindMember(characterId);
            if (member?.statuses == null)
            {
                return 0;
            }

            int count = 0;
            for (int i = 0; i < member.statuses.Count; i++)
            {
                StatusDefinition definition =
                    FindStatusDefinition(member.statuses[i]?.statusId);
                if (definition != null &&
                    definition.DispelGroup == group &&
                    (!negativeOnly || definition.Category == StatusCategory.Negative))
                {
                    count++;
                }
            }
            return count;
        }

        public bool ReplacePersistentStatuses(
            string characterId,
            IReadOnlyList<PartyStatusSaveData> statuses)
        {
            PartyMemberSaveData member = FindMember(characterId);
            if (member == null)
            {
                return false;
            }

            member.statuses = CloneStatuses(statuses);
            NormalizePersistentStatuses(member);
            GameSaveSession.PublishAfterRestore(() => Changed?.Invoke());
            return true;
        }

        public int RemovePersistentStatuses(
            string characterId,
            StatusDispelGroup group,
            bool removeAll,
            bool negativeOnly = false)
        {
            PartyMemberSaveData member = FindMember(characterId);
            if (member?.statuses == null)
            {
                return 0;
            }

            int removed = 0;
            for (int i = member.statuses.Count - 1; i >= 0; i--)
            {
                StatusDefinition definition =
                    FindStatusDefinition(member.statuses[i]?.statusId);
                if (definition == null ||
                    definition.DispelGroup != group ||
                    negativeOnly && definition.Category != StatusCategory.Negative)
                {
                    continue;
                }

                member.statuses.RemoveAt(i);
                removed++;
                if (!removeAll)
                {
                    break;
                }
            }

            if (removed > 0)
            {
                GameSaveSession.PublishAfterRestore(() => Changed?.Invoke());
            }
            return removed;
        }

        public int ClearPersistentStatuses(string characterId)
        {
            PartyMemberSaveData member = FindMember(characterId);
            int removed = member?.statuses?.Count ?? 0;
            if (removed <= 0)
            {
                return 0;
            }

            member.statuses.Clear();
            GameSaveSession.PublishAfterRestore(() => Changed?.Invoke());
            return removed;
        }

        public bool ApplyCombatState(
            string characterId,
            int health,
            IReadOnlyList<PartyStatusSaveData> statuses)
        {
            PartyMemberSaveData member = FindMember(characterId);
            if (member == null)
            {
                return false;
            }

            member.currentHealth =
                Mathf.Clamp(health, 0, GetMaximumHealth(member));
            member.statuses = CloneStatuses(statuses);
            NormalizePersistentStatuses(member);
            GameSaveSession.PublishAfterRestore(() => Changed?.Invoke());
            return true;
        }

        public bool Recruit(string characterId, int requestedLevel = 1, bool addToActiveParty = true)
        {
            CharacterDefinition definition = FindDefinition(characterId);
            if (definition == null)
            {
                return false;
            }

            PartyMemberSaveData member = FindMember(characterId);
            if (member == null)
            {
                int level = Mathf.Clamp(
                    Mathf.Max(requestedLevel, definition.MinimumJoinLevel),
                    1,
                    MaximumLevel);
                member = new PartyMemberSaveData
                {
                    characterId = definition.CharacterId,
                    level = level,
                    experience = 0,
                    currentHealth = definition.CalculateStats(level).maxHealth,
                    isAvailable = true,
                    activeSlotIndex = -1,
                    equippedTalismanId = string.Empty
                };
                members.Add(member);
            }
            else
            {
                member.isAvailable = true;
            }

            if (addToActiveParty && activeCharacterIds.Count < MaximumActiveMembers &&
                !ContainsId(activeCharacterIds, definition.CharacterId))
            {
                activeCharacterIds.Add(definition.CharacterId);
            }
            NormalizeState();
            GameSaveSession.PublishAfterRestore(() => Changed?.Invoke());
            return true;
        }

        public bool SetMemberAvailability(string characterId, bool available)
        {
            PartyMemberSaveData member = FindMember(characterId);
            if (member == null)
            {
                return false;
            }

            member.isAvailable = available;
            if (!available)
            {
                RemoveId(activeCharacterIds, characterId);
            }
            NormalizeState();
            GameSaveSession.PublishAfterRestore(() => Changed?.Invoke());
            return true;
        }

        public bool SetActiveParty(IReadOnlyList<string> characterIds)
        {
            if (characterIds == null ||
                characterIds.Count == 0 ||
                characterIds.Count > MaximumActiveMembers)
            {
                return false;
            }

            var unique = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var nextActiveParty = new List<string>();
            for (int i = 0; i < characterIds.Count; i++)
            {
                PartyMemberSaveData member = FindMember(characterIds[i]);
                if (member == null || !member.isAvailable || !unique.Add(member.characterId))
                {
                    return false;
                }
                nextActiveParty.Add(member.characterId);
            }

            activeCharacterIds = nextActiveParty;
            NormalizeState();
            GameSaveSession.PublishAfterRestore(() => Changed?.Invoke());
            return true;
        }

        public bool TryAddToActiveParty(string characterId)
        {
            PartyMemberSaveData member = FindMember(characterId);
            if (member == null ||
                !member.isAvailable ||
                activeCharacterIds.Count >= MaximumActiveMembers ||
                ContainsId(activeCharacterIds, member.characterId))
            {
                return false;
            }

            activeCharacterIds.Add(member.characterId);
            NormalizeState();
            GameSaveSession.PublishAfterRestore(() => Changed?.Invoke());
            return true;
        }

        public bool TryAssignActiveSlot(string characterId, int slotIndex)
        {
            PartyMemberSaveData member = FindMember(characterId);
            if (member == null ||
                !member.isAvailable ||
                slotIndex < 0 ||
                slotIndex >= MaximumActiveMembers)
            {
                return false;
            }

            int currentIndex = activeCharacterIds.FindIndex(id =>
                string.Equals(id, member.characterId, StringComparison.OrdinalIgnoreCase));
            if (currentIndex == slotIndex)
            {
                return true;
            }

            if (currentIndex >= 0)
            {
                if (slotIndex < activeCharacterIds.Count)
                {
                    string displaced = activeCharacterIds[slotIndex];
                    activeCharacterIds[slotIndex] = member.characterId;
                    activeCharacterIds[currentIndex] = displaced;
                }
                else
                {
                    activeCharacterIds.RemoveAt(currentIndex);
                    activeCharacterIds.Add(member.characterId);
                }
            }
            else if (slotIndex < activeCharacterIds.Count)
            {
                activeCharacterIds[slotIndex] = member.characterId;
            }
            else if (activeCharacterIds.Count < MaximumActiveMembers)
            {
                activeCharacterIds.Add(member.characterId);
            }
            else
            {
                return false;
            }

            NormalizeState();
            GameSaveSession.PublishAfterRestore(() => Changed?.Invoke());
            return true;
        }

        public bool TryEquipTalisman(
            string characterId,
            string talismanId,
            InventorySaveComponent inventory = null)
        {
            PartyMemberSaveData member = FindMember(characterId);
            if (member == null || !member.isAvailable)
            {
                return false;
            }

            if (string.IsNullOrWhiteSpace(talismanId))
            {
                member.equippedTalismanId = string.Empty;
                member.currentHealth = Mathf.Min(member.currentHealth, GetMaximumHealth(member));
                GameSaveSession.PublishAfterRestore(() => Changed?.Invoke());
                return true;
            }

            TalismanDefinition talisman = itemCatalog != null
                ? itemCatalog.Find<TalismanDefinition>(talismanId)
                : null;
            if (talisman == null || inventory != null && !inventory.HasItem(talisman.ItemId))
            {
                return false;
            }

            for (int i = 0; i < members.Count; i++)
            {
                PartyMemberSaveData other = members[i];
                if (other != null && other != member &&
                    string.Equals(other.equippedTalismanId, talisman.ItemId, StringComparison.OrdinalIgnoreCase))
                {
                    return false;
                }
            }

            member.equippedTalismanId = talisman.ItemId;
            member.currentHealth = Mathf.Min(member.currentHealth, GetMaximumHealth(member));
            GameSaveSession.PublishAfterRestore(() => Changed?.Invoke());
            return true;
        }

        public int Heal(string characterId, int requestedHealth)
        {
            PartyMemberSaveData member = FindMember(characterId);
            if (member == null || requestedHealth <= 0)
            {
                return 0;
            }

            int maximumHealth = GetMaximumHealth(member);
            int previous = member.currentHealth;
            member.currentHealth = Mathf.Clamp(member.currentHealth + requestedHealth, 0, maximumHealth);
            int restored = member.currentHealth - previous;
            if (restored > 0)
            {
                GameSaveSession.PublishAfterRestore(() => Changed?.Invoke());
            }
            return restored;
        }

        public bool SetCurrentHealth(string characterId, int health)
        {
            PartyMemberSaveData member = FindMember(characterId);
            if (member == null)
            {
                return false;
            }

            member.currentHealth = Mathf.Clamp(health, 0, GetMaximumHealth(member));
            GameSaveSession.PublishAfterRestore(() => Changed?.Invoke());
            return true;
        }

        public bool AddExperience(string characterId, int amount)
        {
            PartyMemberSaveData member = FindMember(characterId);
            if (member == null || amount <= 0)
            {
                return false;
            }

            int maximumLevel = MaximumLevel;
            long experience = Math.Max(0L, member.experience) + amount;
            while (member.level < maximumLevel)
            {
                int required = balanceProfile != null
                    ? balanceProfile.ExperienceToNextLevel(member.level)
                    : CombatBalanceProfile.DefaultExperienceToNextLevel(member.level);
                if (experience < required)
                {
                    break;
                }
                experience -= required;
                member.level++;
            }

            member.experience = member.level >= maximumLevel ? 0 : (int)Math.Min(int.MaxValue, experience);
            GameSaveSession.PublishAfterRestore(() => Changed?.Invoke());
            return true;
        }

        public bool TryGainLevels(string characterId, int levels)
        {
            PartyMemberSaveData member = FindMember(characterId);
            if (member == null || levels <= 0 || member.level >= MaximumLevel)
            {
                return false;
            }

            member.level = (int)Math.Min(MaximumLevel, (long)member.level + levels);
            if (member.level >= MaximumLevel) member.experience = 0;
            GameSaveSession.PublishAfterRestore(() => Changed?.Invoke());
            return true;
        }

        public int GetMaximumHealth(PartyMemberSaveData member)
        {
            return member != null
                ? Mathf.Max(1, CalculateEffectiveStats(member).maxHealth)
                : 1;
        }

        public CombatStatBlock CalculateEffectiveStats(PartyMemberSaveData member)
        {
            CharacterDefinition definition = member != null
                ? FindDefinition(member.characterId)
                : null;
            if (definition == null)
            {
                return new CombatStatBlock
                {
                    maxHealth = Mathf.Max(1, member?.currentHealth ?? 1)
                };
            }

            CombatStatBlock stats = definition.CalculateStats(member.level);
            TalismanDefinition talisman = itemCatalog != null &&
                !string.IsNullOrWhiteSpace(member.equippedTalismanId)
                ? itemCatalog.Find<TalismanDefinition>(member.equippedTalismanId)
                : null;
            if (talisman == null)
            {
                return stats;
            }

            switch (talisman.EffectKind)
            {
                case TalismanEffectKind.MaximumHealthPercent:
                    stats.maxHealth = ApplyPercentage(stats.maxHealth, talisman.PrimaryValue);
                    break;
                case TalismanEffectKind.DefensePercent:
                    stats.defense = ApplyPercentage(stats.defense, talisman.PrimaryValue);
                    break;
                case TalismanEffectKind.AttackPercent:
                    stats.attack = ApplyPercentage(stats.attack, talisman.PrimaryValue);
                    break;
                case TalismanEffectKind.TechniquePercent:
                    stats.technique = ApplyPercentage(stats.technique, talisman.PrimaryValue);
                    break;
                case TalismanEffectKind.EvasionFlat:
                    stats.evasion = Mathf.Max(
                        0,
                        stats.evasion + Mathf.RoundToInt(talisman.PrimaryValue));
                    break;
                case TalismanEffectKind.AccuracyAndCritical:
                    stats.accuracy = Mathf.Max(
                        0,
                        stats.accuracy + Mathf.RoundToInt(talisman.PrimaryValue));
                    break;
            }
            return stats;
        }

        public int GetExperienceToNextLevel(PartyMemberSaveData member)
        {
            if (member == null || member.level >= MaximumLevel)
            {
                return 0;
            }
            return balanceProfile != null
                ? balanceProfile.ExperienceToNextLevel(member.level)
                : CombatBalanceProfile.DefaultExperienceToNextLevel(member.level);
        }

        private void InitializeStartingParty()
        {
            members = new List<PartyMemberSaveData>();
            activeCharacterIds = new List<string>();
            if (startingParty == null)
            {
                return;
            }

            for (int i = 0;
                 i < startingParty.Count && activeCharacterIds.Count < MaximumActiveMembers;
                 i++)
            {
                Recruit(startingParty[i], 1, true);
            }
            NormalizeState();
        }

        private void NormalizeState()
        {
            members ??= new List<PartyMemberSaveData>();
            activeCharacterIds ??= new List<string>();

            var memberIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var equippedTalismans = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = members.Count - 1; i >= 0; i--)
            {
                PartyMemberSaveData member = members[i];
                CharacterDefinition definition = member != null ? FindDefinition(member.characterId) : null;
                if (member == null || definition == null || !memberIds.Add(definition.CharacterId))
                {
                    members.RemoveAt(i);
                    continue;
                }

                member.characterId = definition.CharacterId;
                int maximumLevel = MaximumLevel;
                member.level = Mathf.Clamp(member.level, 1, maximumLevel);
                member.experience = Mathf.Max(0, member.experience);
                if (member.level >= maximumLevel) member.experience = 0;
                member.equippedTalismanId ??= string.Empty;
                if (!string.IsNullOrEmpty(member.equippedTalismanId) &&
                    (itemCatalog == null ||
                     itemCatalog.Find<TalismanDefinition>(member.equippedTalismanId) == null ||
                     !equippedTalismans.Add(member.equippedTalismanId)))
                {
                    member.equippedTalismanId = string.Empty;
                }
                member.currentHealth = Mathf.Clamp(member.currentHealth, 0, GetMaximumHealth(member));
                NormalizePersistentStatuses(member);
            }

            var activeIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = activeCharacterIds.Count - 1; i >= 0; i--)
            {
                PartyMemberSaveData member = FindMember(activeCharacterIds[i]);
                if (member == null || !member.isAvailable || !activeIds.Add(member.characterId))
                {
                    activeCharacterIds.RemoveAt(i);
                    continue;
                }
                activeCharacterIds[i] = member.characterId;
            }

            if (activeCharacterIds.Count > MaximumActiveMembers)
            {
                activeCharacterIds.RemoveRange(
                    MaximumActiveMembers,
                    activeCharacterIds.Count - MaximumActiveMembers);
            }
            for (int i = 0; i < members.Count; i++)
            {
                members[i].activeSlotIndex = activeCharacterIds.FindIndex(id =>
                    string.Equals(id, members[i].characterId, StringComparison.OrdinalIgnoreCase));
            }
        }

        private static List<PartyMemberSaveData> CloneMembers(List<PartyMemberSaveData> source)
        {
            var clone = new List<PartyMemberSaveData>();
            if (source == null)
            {
                return clone;
            }

            for (int i = 0; i < source.Count; i++)
            {
                PartyMemberSaveData member = source[i];
                if (member == null)
                {
                    continue;
                }
                clone.Add(new PartyMemberSaveData
                {
                    characterId = member.characterId,
                    level = member.level,
                    experience = member.experience,
                    currentHealth = member.currentHealth,
                    isAvailable = member.isAvailable,
                    activeSlotIndex = member.activeSlotIndex,
                    equippedTalismanId = member.equippedTalismanId,
                    statuses = CloneStatuses(member.statuses)
                });
            }
            return clone;
        }

        private static List<PartyStatusSaveData> CloneStatuses(
            IReadOnlyList<PartyStatusSaveData> source)
        {
            var clone = new List<PartyStatusSaveData>();
            if (source == null)
            {
                return clone;
            }

            for (int i = 0; i < source.Count; i++)
            {
                PartyStatusSaveData status = source[i];
                if (status == null)
                {
                    continue;
                }
                clone.Add(new PartyStatusSaveData
                {
                    statusId = status.statusId,
                    strength = status.strength,
                    remainingRounds = status.remainingRounds
                });
            }
            return clone;
        }

        private void NormalizePersistentStatuses(
            PartyMemberSaveData member)
        {
            if (member == null)
            {
                return;
            }

            member.statuses ??= new List<PartyStatusSaveData>();
            var knownStatuses =
                new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < member.statuses.Count; i++)
            {
                PartyStatusSaveData status = member.statuses[i];
                string statusId =
                    status?.statusId?.Trim().ToLowerInvariant();
                StatusDefinition definition =
                    FindStatusDefinition(statusId);
                if (status == null ||
                    string.IsNullOrEmpty(statusId) ||
                    !knownStatuses.Add(statusId) ||
                    (combatContentCatalog != null &&
                     (definition == null ||
                      definition.Persistence !=
                      StatusPersistence.BetweenBattles)))
                {
                    member.statuses.RemoveAt(i--);
                    continue;
                }

                status.statusId = statusId;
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

        private static bool ContainsId(List<string> ids, string value)
        {
            return ids.Exists(id => string.Equals(id, value, StringComparison.OrdinalIgnoreCase));
        }

        private static void RemoveId(List<string> ids, string value)
        {
            ids.RemoveAll(id => string.Equals(id, value, StringComparison.OrdinalIgnoreCase));
        }

        private static int ApplyPercentage(int value, float percentage)
        {
            return Mathf.Max(0, Mathf.RoundToInt(value * (1f + percentage)));
        }
    }
}
