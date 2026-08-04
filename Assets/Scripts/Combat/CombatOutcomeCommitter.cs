using System;
using System.Collections.Generic;
using DiviniumShardana.Party;
using DiviniumShardana.Quests;
using DiviniumShardana.SaveSystem;
using UnityEngine;

namespace DiviniumShardana.Combat
{
    public sealed class CombatMemberRewardResult
    {
        public string CharacterId { get; internal set; }
        public string DisplayName { get; internal set; }
        public int Experience { get; internal set; }
        public int PreviousLevel { get; internal set; }
        public int CurrentLevel { get; internal set; }
        public bool LeveledUp => CurrentLevel > PreviousLevel;
    }

    public sealed class CombatItemRewardResult
    {
        public string ItemId { get; internal set; }
        public int RequestedQuantity { get; internal set; }
        public int AcceptedQuantity { get; internal set; }
        public int OverflowQuantity { get; internal set; }
    }

    public sealed class CombatOutcomeCommitResult
    {
        public CombatOutcome Outcome { get; internal set; }
        public int BronzeGained { get; internal set; }
        public int BronzeLost { get; internal set; }
        public bool SaveAttempted { get; internal set; }
        public bool SaveSucceeded { get; internal set; }
        public List<CombatMemberRewardResult> Members { get; } =
            new List<CombatMemberRewardResult>();
        public List<CombatItemRewardResult> Items { get; } =
            new List<CombatItemRewardResult>();
        public List<QuestObjectiveProgressChange> QuestProgress { get; } =
            new List<QuestObjectiveProgressChange>();
        public List<QuestRewardGrantResult> QuestRewards { get; } =
            new List<QuestRewardGrantResult>();
    }

    public static class CombatOutcomeCommitter
    {
        private const float EscapeBronzeLossFraction = 0.10f;

        public static CombatOutcomeCommitResult Commit(
            CombatSession session,
            EncounterDefinition encounter,
            PartyRosterComponent party,
            InventorySaveComponent inventory,
            QuestLogSaveComponent questLog = null,
            QuestRewardCoordinator questRewards = null,
            GameSaveSession saveSession = null)
        {
            if (session == null)
            {
                throw new ArgumentNullException(nameof(session));
            }
            if (party == null)
            {
                throw new ArgumentNullException(nameof(party));
            }
            if (inventory == null)
            {
                throw new ArgumentNullException(nameof(inventory));
            }

            var result = new CombatOutcomeCommitResult
            {
                Outcome = session.Outcome
            };
            if (session.Outcome == CombatOutcome.Defeat ||
                session.Outcome == CombatOutcome.None)
            {
                return result;
            }

            PersistPartyState(session, party);
            if (session.Outcome == CombatOutcome.Scripted)
            {
                ApplyScriptedEncounterProgress(
                    encounter,
                    questLog,
                    result);
                ClaimPendingQuestRewards(
                    questRewards,
                    result);
                PersistSave(result, saveSession);
                return result;
            }
            if (session.Outcome == CombatOutcome.Escaped)
            {
                result.BronzeLost = ApplyEscapePenalty(inventory);
                PersistSave(result, saveSession);
                return result;
            }

            AwardCombatExperience(session, party, result);
            AwardBronze(session, inventory, result);
            AwardEncounterItems(encounter, inventory, result);
            ApplyQuestProgress(
                session,
                encounter,
                questLog,
                result);

            ClaimPendingQuestRewards(questRewards, result);

            RefreshFinalMemberLevels(result, party);
            PersistSave(result, saveSession);
            return result;
        }

        private static void PersistPartyState(
            CombatSession session,
            PartyRosterComponent party)
        {
            for (int memberIndex = 0;
                 memberIndex < session.Party.Count;
                 memberIndex++)
            {
                CombatantState combatant = session.Party[memberIndex];
                var persistentStatuses =
                    new List<PartyStatusSaveData>();
                for (int statusIndex = 0;
                     statusIndex < combatant.Statuses.Count;
                     statusIndex++)
                {
                    CombatStatusState status =
                        combatant.Statuses[statusIndex];
                    if (status?.Definition == null ||
                        status.Definition.Persistence !=
                        StatusPersistence.BetweenBattles)
                    {
                        continue;
                    }

                    persistentStatuses.Add(new PartyStatusSaveData
                    {
                        statusId = status.Definition.StatusId,
                        strength = status.Strength,
                        remainingRounds = status.ExpiresByRound
                            ? Mathf.Max(1, status.RemainingRounds)
                            : -1
                    });
                }

                party.ApplyCombatState(
                    combatant.DefinitionId,
                    combatant.IsDefeated
                        ? 1
                        : combatant.CurrentHealth,
                    persistentStatuses);
            }
        }

        private static int ApplyEscapePenalty(
            InventorySaveComponent inventory)
        {
            int bronzeLost = Mathf.CeilToInt(
                inventory.Bronze * EscapeBronzeLossFraction);
            return bronzeLost > 0 && inventory.TrySpendBronze(bronzeLost)
                ? bronzeLost
                : 0;
        }

        private static void AwardCombatExperience(
            CombatSession session,
            PartyRosterComponent party,
            CombatOutcomeCommitResult result)
        {
            for (int memberIndex = 0;
                 memberIndex < session.Party.Count;
                 memberIndex++)
            {
                CombatantState combatant = session.Party[memberIndex];
                PartyMemberSaveData member =
                    party.FindMember(combatant.DefinitionId);
                if (member == null)
                {
                    continue;
                }

                int previousLevel = member.level;
                int experience = member.level < party.MaximumLevel
                    ? session.CalculateExperienceReward(member.level)
                    : 0;
                if (experience > 0)
                {
                    party.AddExperience(member.characterId, experience);
                }
                result.Members.Add(new CombatMemberRewardResult
                {
                    CharacterId = member.characterId,
                    DisplayName = combatant.DisplayName,
                    Experience = experience,
                    PreviousLevel = previousLevel,
                    CurrentLevel = member.level
                });
            }
        }

        private static void AwardBronze(
            CombatSession session,
            InventorySaveComponent inventory,
            CombatOutcomeCommitResult result)
        {
            int bronzeBefore = inventory.Bronze;
            inventory.AddBronze(session.BronzeReward);
            result.BronzeGained = inventory.Bronze - bronzeBefore;
        }

        private static void AwardEncounterItems(
            EncounterDefinition encounter,
            InventorySaveComponent inventory,
            CombatOutcomeCommitResult result)
        {
            if (encounter == null)
            {
                return;
            }

            for (int rewardIndex = 0;
                 rewardIndex < encounter.ItemRewards.Count;
                 rewardIndex++)
            {
                EncounterItemReward reward =
                    encounter.ItemRewards[rewardIndex];
                if (reward == null)
                {
                    continue;
                }

                inventory.TryAddItem(
                    reward.ItemId,
                    reward.Quantity,
                    out int accepted,
                    out int overflow);
                result.Items.Add(new CombatItemRewardResult
                {
                    ItemId = reward.ItemId,
                    RequestedQuantity = reward.Quantity,
                    AcceptedQuantity = accepted,
                    OverflowQuantity = overflow
                });
            }
        }

        private static void ApplyQuestProgress(
            CombatSession session,
            EncounterDefinition encounter,
            QuestLogSaveComponent questLog,
            CombatOutcomeCommitResult result)
        {
            if (questLog == null)
            {
                return;
            }

            var defeatedEnemies = new Dictionary<string, int>(
                StringComparer.OrdinalIgnoreCase);
            for (int enemyIndex = 0;
                 enemyIndex < session.Enemies.Count;
                 enemyIndex++)
            {
                string enemyId = session.Enemies[enemyIndex].DefinitionId;
                if (string.IsNullOrWhiteSpace(enemyId))
                {
                    continue;
                }
                defeatedEnemies.TryGetValue(enemyId, out int count);
                defeatedEnemies[enemyId] = count + 1;
            }

            foreach (KeyValuePair<string, int> defeated in defeatedEnemies)
            {
                AddQuestChanges(
                    questLog.ApplyObjectiveEvent(
                        QuestObjectiveKind.DefeatEnemy,
                        defeated.Key,
                        defeated.Value),
                    result);
            }

            for (int itemIndex = 0;
                 itemIndex < result.Items.Count;
                 itemIndex++)
            {
                CombatItemRewardResult item = result.Items[itemIndex];
                if (item.AcceptedQuantity <= 0)
                {
                    continue;
                }
                AddQuestChanges(
                    questLog.ApplyObjectiveEvent(
                        QuestObjectiveKind.ObtainItem,
                        item.ItemId,
                        item.AcceptedQuantity),
                    result);
            }

            if (encounter != null &&
                !string.IsNullOrWhiteSpace(encounter.EncounterId))
            {
                AddQuestChanges(
                    questLog.ApplyObjectiveEvent(
                        QuestObjectiveKind.CompleteEncounter,
                        encounter.EncounterId),
                    result);
            }
        }

        private static void ApplyScriptedEncounterProgress(
            EncounterDefinition encounter,
            QuestLogSaveComponent questLog,
            CombatOutcomeCommitResult result)
        {
            if (encounter == null ||
                questLog == null ||
                string.IsNullOrWhiteSpace(encounter.EncounterId))
            {
                return;
            }

            AddQuestChanges(
                questLog.ApplyObjectiveEvent(
                    QuestObjectiveKind.CompleteEncounter,
                    encounter.EncounterId),
                result);
        }

        private static void ClaimPendingQuestRewards(
            QuestRewardCoordinator questRewards,
            CombatOutcomeCommitResult result)
        {
            if (questRewards == null)
            {
                return;
            }

            IReadOnlyList<QuestRewardGrantResult> granted =
                questRewards.ClaimPendingRewards(false);
            for (int rewardIndex = 0;
                 rewardIndex < granted.Count;
                 rewardIndex++)
            {
                result.QuestRewards.Add(granted[rewardIndex]);
            }
        }

        private static void AddQuestChanges(
            IReadOnlyList<QuestObjectiveProgressChange> changes,
            CombatOutcomeCommitResult result)
        {
            for (int changeIndex = 0;
                 changeIndex < changes.Count;
                 changeIndex++)
            {
                result.QuestProgress.Add(changes[changeIndex]);
            }
        }

        private static void RefreshFinalMemberLevels(
            CombatOutcomeCommitResult result,
            PartyRosterComponent party)
        {
            for (int memberIndex = 0;
                 memberIndex < result.Members.Count;
                 memberIndex++)
            {
                CombatMemberRewardResult reward =
                    result.Members[memberIndex];
                PartyMemberSaveData member =
                    party.FindMember(reward.CharacterId);
                if (member != null)
                {
                    reward.CurrentLevel = member.level;
                }
            }
        }

        private static void PersistSave(
            CombatOutcomeCommitResult result,
            GameSaveSession saveSession)
        {
            result.SaveAttempted =
                saveSession != null && saveSession.CurrentSave != null;
            result.SaveSucceeded =
                result.SaveAttempted && saveSession.SaveNow();
        }
    }
}
