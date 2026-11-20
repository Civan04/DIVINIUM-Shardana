using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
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
        public bool CommitSucceeded { get; internal set; }
        public string CommitError { get; internal set; }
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
        private sealed class CommitAttempt
        {
            public readonly string Id = Guid.NewGuid().ToString("N");
            public CombatOutcomeCommitResult Result;
            public bool InProgress;
        }
        private static ConditionalWeakTable<CombatSession, CommitAttempt> attempts =
            new ConditionalWeakTable<CombatSession, CommitAttempt>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetAttempts() => attempts = new ConditionalWeakTable<CombatSession, CommitAttempt>();

        public static CombatOutcomeCommitResult Commit(
            CombatSession session,
            EncounterDefinition encounter,
            PartyRosterComponent party,
            InventorySaveComponent inventory,
            QuestLogSaveComponent questLog = null,
            QuestRewardCoordinator questRewards = null,
            GameSaveSession saveSession = null,
            ICombatEncounterCommitParticipant encounterSource = null,
            UnityEngine.Object savingOwner = null,
            IGameSaveParticipant narrativeOwner = null,
            Func<bool> stageNarrative = null)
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

            CommitAttempt attempt = attempts.GetValue(session, _ => new CommitAttempt());
            if (attempt.Result != null) return attempt.Result;
            if (attempt.InProgress)
                return new CombatOutcomeCommitResult { Outcome = session.Outcome, CommitError = "This outcome is already being committed." };
            var result = new CombatOutcomeCommitResult
            {
                Outcome = session.Outcome
            };
            if (session.Outcome == CombatOutcome.Defeat ||
                session.Outcome == CombatOutcome.None)
            {
                result.CommitSucceeded = true;
                return result;
            }

            bool victory = session.Outcome == CombatOutcome.Victory || session.Outcome == CombatOutcome.Scripted;
            string commitId = victory && !string.IsNullOrEmpty(encounterSource?.OutcomeCommitId)
                ? encounterSource.OutcomeCommitId : "combat." + attempt.Id;
            attempt.InProgress = true;
            try
            {
                result.CommitSucceeded = GameSaveCommitCoordinator.TryExecute(saveSession, commitId,
                    new IGameSaveParticipant[] { party, inventory, questLog, encounterSource?.OutcomeSaveOwner, narrativeOwner,
                        (encounterSource as ICombatEncounterPlacementParticipant)?.PlacementSaveOwner },
                    () =>
                    {
                        ApplyOutcome(session, encounter, party, inventory, questLog, questRewards, result);
                        bool staged = encounterSource == null || encounterSource.StageCombatOutcome(encounter, result);
                        staged = staged && (stageNarrative == null || stageNarrative());
                        result.SaveAttempted = staged && saveSession != null && saveSession.CurrentSave != null;
                        return staged;
                    }, out string error, savingOwner);
                result.CommitError = error;
            }
            finally { attempt.InProgress = false; }
            result.SaveSucceeded = result.SaveAttempted && result.CommitSucceeded;
            if (result.CommitSucceeded) attempt.Result = result;
            else
            {
                result.BronzeGained = result.BronzeLost = 0;
                result.Members.Clear();
                result.Items.Clear();
                result.QuestRewards.Clear();
                result.QuestProgress.Clear();
            }
            return result;
        }

        private static void ApplyOutcome(CombatSession session, EncounterDefinition encounter,
            PartyRosterComponent party, InventorySaveComponent inventory, QuestLogSaveComponent questLog,
            QuestRewardCoordinator questRewards, CombatOutcomeCommitResult result)
        {
            foreach (CombatantState member in session.Participants)
                if (party.FindMember(member.DefinitionId) == null || party.FindDefinition(member.DefinitionId) == null)
                    throw new InvalidOperationException("Missing party reward recipient: " + member.DefinitionId);
            if (session.Outcome == CombatOutcome.Victory && encounter != null)
                foreach (EncounterItemReward item in encounter.ItemRewards)
                    if (item == null || !inventory.CanGrantReward(item.ItemId, item.Quantity))
                        throw new InvalidOperationException("Invalid encounter item reward: " + encounter.EncounterId);

            PersistPartyState(session, party);
            var formation = session.Party.Select(member => member.DefinitionId).ToArray();
            if (!party.ActiveCharacterIds.SequenceEqual(formation, StringComparer.OrdinalIgnoreCase) && !party.SetActiveParty(formation))
                throw new InvalidOperationException("Could not persist the battle formation.");
            if (session.Outcome == CombatOutcome.Scripted)
            {
                ApplyScriptedEncounterProgress(
                    encounter,
                    questLog,
                    result);
                ClaimPendingQuestRewards(
                    questRewards,
                    result);
                return;
            }
            if (session.Outcome == CombatOutcome.Escaped)
            {
                result.BronzeLost = ApplyEscapePenalty(inventory);
                return;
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
        }

        private static void PersistPartyState(
            CombatSession session,
            PartyRosterComponent party)
        {
            for (int memberIndex = 0;
                 memberIndex < session.Participants.Count;
                 memberIndex++)
            {
                CombatantState combatant = session.Participants[memberIndex];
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
            // Participation still owns battle HP/status; experience belongs to every available companion.
            foreach (PartyMemberSaveData member in party.Members)
            {
                if (member == null || !member.isAvailable)
                {
                    continue;
                }
                CharacterDefinition definition = party.FindDefinition(member.characterId);
                if (definition == null)
                    throw new InvalidOperationException("Missing party reward definition: " + member.characterId);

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
                    DisplayName = definition.DisplayName.Resolve(),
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

                if (!inventory.TryGrantReward(
                    reward.ItemId,
                    reward.Quantity,
                    out int accepted,
                    out int overflow)) throw new InvalidOperationException("Invalid encounter item reward: " + reward.ItemId);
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

            var granted = new List<QuestRewardGrantResult>();
            if (!questRewards.ApplyPendingRewardsForCommit(granted))
                throw new InvalidOperationException("Quest rewards could not be granted.");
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

    }
}
