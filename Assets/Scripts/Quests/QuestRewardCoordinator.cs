using System;
using System.Collections.Generic;
using DiviniumShardana.Combat;
using DiviniumShardana.Party;
using DiviniumShardana.SaveSystem;
using UnityEngine;

namespace DiviniumShardana.Quests
{
    public sealed class QuestMemberExperienceResult
    {
        public string CharacterId { get; internal set; }
        public int Experience { get; internal set; }
        public int PreviousLevel { get; internal set; }
        public int CurrentLevel { get; internal set; }
        public bool LeveledUp => CurrentLevel > PreviousLevel;
    }

    public sealed class QuestItemRewardResult
    {
        public string ItemId { get; internal set; }
        public int RequestedQuantity { get; internal set; }
        public int AcceptedQuantity { get; internal set; }
        public int OverflowQuantity { get; internal set; }
    }

    public sealed class QuestRewardGrantResult
    {
        public string QuestId { get; internal set; }
        public QuestDefinition Definition { get; internal set; }
        public int ExperiencePerMember { get; internal set; }
        public int Bronze { get; internal set; }
        public List<QuestMemberExperienceResult> Members { get; } =
            new List<QuestMemberExperienceResult>();
        public List<QuestItemRewardResult> Items { get; } =
            new List<QuestItemRewardResult>();
    }

    [DefaultExecutionOrder(-6)]
    [DisallowMultipleComponent]
    public sealed class QuestRewardCoordinator : MonoBehaviour
    {
        [SerializeField] private QuestLogSaveComponent questLog;
        [SerializeField] private PartyRosterComponent party;
        [SerializeField] private InventorySaveComponent inventory;
        [SerializeField] private CombatBalanceProfile balanceProfile;
        [SerializeField] private GameSaveSession saveSession;

        private bool rewardsDirty = true;
        private bool claimingRewards;
        private float nextRetryAt;
        public string LastCommitError { get; private set; }

        public event Action<IReadOnlyList<QuestRewardGrantResult>> RewardsGranted;

        public void Configure(
            QuestLogSaveComponent configuredQuestLog,
            PartyRosterComponent configuredParty,
            InventorySaveComponent configuredInventory,
            CombatBalanceProfile configuredBalance,
            GameSaveSession configuredSaveSession = null)
        {
            questLog = configuredQuestLog;
            party = configuredParty;
            inventory = configuredInventory;
            balanceProfile = configuredBalance;
            saveSession = configuredSaveSession;
            rewardsDirty = true;
        }

        private void Awake()
        {
            questLog ??= FindFirstObjectByType<QuestLogSaveComponent>(
                FindObjectsInactive.Include);
            party ??= FindFirstObjectByType<PartyRosterComponent>(
                FindObjectsInactive.Include);
            inventory ??= FindFirstObjectByType<InventorySaveComponent>(
                FindObjectsInactive.Include);
            saveSession ??= FindFirstObjectByType<GameSaveSession>(
                FindObjectsInactive.Include);
        }

        private void OnEnable()
        {
            if (questLog != null)
            {
                questLog.Changed += HandleQuestLogChanged;
            }
            rewardsDirty = true;
        }

        private void Start()
        {
            ClaimPendingRewards();
        }

        private void LateUpdate()
        {
            if (rewardsDirty && Time.unscaledTime >= nextRetryAt)
            {
                ClaimPendingRewards();
            }
        }

        private void OnDisable()
        {
            if (questLog != null)
            {
                questLog.Changed -= HandleQuestLogChanged;
            }
        }

        public IReadOnlyList<QuestRewardGrantResult> ClaimPendingRewards(
            bool saveAfterClaim = true)
        {
            // Retained for callers without an active slot; live grants always persist together.
            var granted = new List<QuestRewardGrantResult>();
            if (saveSession != null && saveSession.IsSavingSuspended || claimingRewards ||
                questLog == null ||
                party == null ||
                inventory == null || FindPendingQuest() == null)
            {
                return granted;
            }
            string id = "quest_rewards." + FindPendingQuest().questId;
            bool committed = GameSaveCommitCoordinator.TryExecute(saveSession, id,
                new IGameSaveParticipant[] { questLog, party, inventory },
                () => ApplyPendingRewardsForCommit(granted), out string error);
            if (!committed && error != LastCommitError)
                Debug.LogWarning("Quest reward commit '" + id + "' failed: " + error, this);
            LastCommitError = error;
            rewardsDirty = FindPendingQuest() != null;
            nextRetryAt = Time.unscaledTime + 1f;
            if (!committed) granted.Clear();
            return granted;
        }

        internal bool ApplyPendingRewardsForCommit(List<QuestRewardGrantResult> granted)
        {
            if (claimingRewards || questLog == null || party == null || inventory == null) return false;
            claimingRewards = true;
            try
            {
                for (int index = 0; index < 64; index++)
                {
                    QuestSaveData quest = FindPendingQuest();
                    if (quest == null) break;
                    QuestDefinition definition = questLog.FindDefinition(quest.questId);
                    if (definition == null) throw new InvalidOperationException("Missing quest reward definition: " + quest.questId);
                    if (definition.Rewards.ExpectedLevelExperienceFraction > 0f && balanceProfile == null)
                        throw new InvalidOperationException("Missing balance profile for quest rewards: " + quest.questId);
                    foreach (string characterId in party.ActiveCharacterIds)
                        if (party.FindMember(characterId) == null || party.FindDefinition(characterId) == null)
                            throw new InvalidOperationException("Missing quest reward recipient: " + characterId);
                    foreach (QuestItemReward item in definition.Rewards.Items)
                        if (item == null || !inventory.CanGrantReward(item.ItemId, item.Quantity))
                            throw new InvalidOperationException("Invalid quest item reward: " + quest.questId);
                    QuestRewardGrantResult result = GrantRewards(quest);
                    if (!questLog.TryMarkRewardsClaimed(quest.questId)) return false;
                    granted.Add(result);
                }
                if (granted.Count > 0)
                {
                    var published = granted.ToArray();
                    GameSaveSession.PublishAfterRestore(() => RewardsGranted?.Invoke(published));
                }
                return true;
            }
            finally
            {
                claimingRewards = false;
                rewardsDirty = FindPendingQuest() != null;
            }
        }

        private QuestRewardGrantResult GrantRewards(QuestSaveData quest)
        {
            QuestDefinition definition =
                questLog.FindDefinition(quest.questId);
            var result = new QuestRewardGrantResult
            {
                QuestId = quest.questId,
                Definition = definition
            };
            if (definition == null) throw new InvalidOperationException("Missing quest reward definition: " + quest.questId);

            QuestRewardDefinition rewards = definition.Rewards;
            result.ExperiencePerMember = CalculateExperienceReward(
                definition,
                rewards);
            AwardExperience(result);

            int bronzeBefore = inventory.Bronze;
            inventory.AddBronze(rewards.Bronze);
            result.Bronze = inventory.Bronze - bronzeBefore;

            for (int itemIndex = 0;
                 itemIndex < rewards.Items.Count;
                 itemIndex++)
            {
                QuestItemReward reward = rewards.Items[itemIndex];
                if (reward == null)
                {
                    continue;
                }

                if (!inventory.TryGrantReward(
                    reward.ItemId,
                    reward.Quantity,
                    out int accepted,
                    out int overflow)) throw new InvalidOperationException("Invalid quest item reward: " + reward.ItemId);
                result.Items.Add(new QuestItemRewardResult
                {
                    ItemId = reward.ItemId,
                    RequestedQuantity = reward.Quantity,
                    AcceptedQuantity = accepted,
                    OverflowQuantity = overflow
                });
                if (accepted > 0)
                {
                    questLog.ApplyObjectiveEvent(
                        QuestObjectiveKind.ObtainItem,
                        reward.ItemId,
                        accepted);
                }
            }
            return result;
        }

        private void AwardExperience(QuestRewardGrantResult result)
        {
            if (result.ExperiencePerMember <= 0)
            {
                return;
            }

            IReadOnlyList<string> activeParty = party.ActiveCharacterIds;
            for (int memberIndex = 0;
                 memberIndex < activeParty.Count;
                 memberIndex++)
            {
                PartyMemberSaveData member =
                    party.FindMember(activeParty[memberIndex]);
                if (member == null || !member.isAvailable)
                {
                    continue;
                }

                int previousLevel = member.level;
                if (!party.AddExperience(
                        member.characterId,
                        result.ExperiencePerMember))
                {
                    continue;
                }
                result.Members.Add(new QuestMemberExperienceResult
                {
                    CharacterId = member.characterId,
                    Experience = result.ExperiencePerMember,
                    PreviousLevel = previousLevel,
                    CurrentLevel = member.level
                });
            }
        }

        private int CalculateExperienceReward(
            QuestDefinition definition,
            QuestRewardDefinition rewards)
        {
            if (rewards == null)
            {
                return 0;
            }

            int relativeExperience = balanceProfile != null
                ? Mathf.RoundToInt(
                    balanceProfile.ExperienceToNextLevel(
                        definition.ExpectedLevel) *
                    rewards.ExpectedLevelExperienceFraction)
                : 0;
            long total =
                (long)rewards.FixedExperience + relativeExperience;
            return total > int.MaxValue ? int.MaxValue : (int)total;
        }

        private QuestSaveData FindPendingQuest()
        {
            if (questLog == null)
            {
                return null;
            }

            IReadOnlyList<QuestSaveData> quests = questLog.Quests;
            for (int questIndex = 0; questIndex < quests.Count; questIndex++)
            {
                QuestSaveData quest = quests[questIndex];
                if (quest != null &&
                    quest.state == QuestSaveState.Completed &&
                    !quest.rewardsClaimed)
                {
                    return quest;
                }
            }
            return null;
        }

        private void HandleQuestLogChanged()
        {
            rewardsDirty = true;
        }
    }
}
