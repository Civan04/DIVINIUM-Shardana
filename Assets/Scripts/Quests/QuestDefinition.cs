using System;
using System.Collections.Generic;
using DiviniumShardana.Combat;
using DiviniumShardana.GameData;
using UnityEngine;

namespace DiviniumShardana.Quests
{
    public enum QuestCategory
    {
        Main,
        Secondary
    }

    public enum QuestObjectiveKind
    {
        Interaction,
        DefeatEnemy,
        ObtainItem,
        CompleteEncounter,
        CompleteDialogue,
        CompleteStorySequence,
        SolvePuzzle,
        DiscoverClue,
        CompleteInvestigation
    }

    [Serializable]
    public sealed class QuestObjectiveDefinition
    {
        [SerializeField] private string objectiveId;
        [SerializeField] private LocalizedGameText description = new LocalizedGameText();
        [SerializeField, Min(1)] private int requiredAmount = 1;
        [SerializeField] private string mapMarkerId;
        [SerializeField] private QuestObjectiveKind objectiveKind;
        [SerializeField] private string targetId;

        public string ObjectiveId => objectiveId;
        public LocalizedGameText Description => description;
        public int RequiredAmount => requiredAmount;
        public string MapMarkerId => mapMarkerId;
        public QuestObjectiveKind ObjectiveKind => objectiveKind;
        public string TargetId => targetId;

        public void Configure(
            string configuredId,
            string englishDescription,
            string italianDescription,
            int configuredRequiredAmount,
            string configuredMapMarkerId = "",
            QuestObjectiveKind configuredKind = QuestObjectiveKind.Interaction,
            string configuredTargetId = "")
        {
            objectiveId = configuredId;
            description.Configure(
                "quest.objective." + configuredId + ".description",
                englishDescription,
                italianDescription);
            requiredAmount = Mathf.Max(1, configuredRequiredAmount);
            mapMarkerId = configuredMapMarkerId;
            objectiveKind = configuredKind;
            targetId = configuredTargetId?.Trim().ToLowerInvariant();
        }
    }

    [Serializable]
    public sealed class QuestItemReward
    {
        [SerializeField] private string itemId;
        [SerializeField, Min(1)] private int quantity = 1;

        public string ItemId => itemId;
        public int Quantity => quantity;

        public void Configure(string configuredItemId, int configuredQuantity)
        {
            itemId = configuredItemId;
            quantity = Mathf.Max(1, configuredQuantity);
        }
    }

    [Serializable]
    public sealed class QuestRewardDefinition
    {
        [SerializeField, Min(0)] private int fixedExperience;
        [SerializeField, Range(0f, 1f)] private float expectedLevelExperienceFraction;
        [SerializeField, Min(0)] private int bronze;
        [SerializeField] private List<QuestItemReward> items = new List<QuestItemReward>();

        public int FixedExperience => fixedExperience;
        public float ExpectedLevelExperienceFraction => expectedLevelExperienceFraction;
        public int Bronze => bronze;
        public IReadOnlyList<QuestItemReward> Items => items;

        public void Configure(
            int configuredFixedExperience,
            float configuredExperienceFraction,
            int configuredBronze,
            IReadOnlyList<QuestItemReward> configuredItems)
        {
            fixedExperience = Mathf.Max(0, configuredFixedExperience);
            expectedLevelExperienceFraction = Mathf.Clamp01(configuredExperienceFraction);
            bronze = Mathf.Max(0, configuredBronze);
            items = configuredItems != null
                ? new List<QuestItemReward>(configuredItems)
                : new List<QuestItemReward>();
        }
    }

    [CreateAssetMenu(menuName = "DIVINIUM/Quests/Quest Definition", fileName = "Quest")]
    public sealed class QuestDefinition : ScriptableObject
    {
        [SerializeField] private string questId;
        [SerializeField] private QuestCategory category;
        [SerializeField] private LocalizedGameText displayName = new LocalizedGameText();
        [SerializeField] private LocalizedGameText description = new LocalizedGameText();
        [SerializeField] private LocalizedGameText locationName = new LocalizedGameText();
        [SerializeField, Min(1)] private int expectedLevel = 1;
        [SerializeField] private bool autoCompleteWhenObjectivesComplete = true;
        [SerializeField] private bool sequentialObjectives;
        [SerializeField] private List<QuestObjectiveDefinition> objectives = new List<QuestObjectiveDefinition>();
        [SerializeField] private QuestRewardDefinition rewards = new QuestRewardDefinition();

        public string QuestId => questId;
        public QuestCategory Category => category;
        public LocalizedGameText DisplayName => displayName;
        public LocalizedGameText Description => description;
        public LocalizedGameText LocationName => locationName;
        public int ExpectedLevel => expectedLevel;
        public bool AutoCompleteWhenObjectivesComplete => autoCompleteWhenObjectivesComplete;
        public bool SequentialObjectives => sequentialObjectives;
        public void ConfigureSequentialObjectives(bool sequential) => sequentialObjectives = sequential;
        public IReadOnlyList<QuestObjectiveDefinition> Objectives => objectives;
        public QuestRewardDefinition Rewards => rewards;

        public QuestObjectiveDefinition FindObjective(string objectiveId)
        {
            if (string.IsNullOrWhiteSpace(objectiveId))
            {
                return null;
            }

            for (int i = 0; i < objectives.Count; i++)
            {
                QuestObjectiveDefinition objective = objectives[i];
                if (objective != null &&
                    string.Equals(objective.ObjectiveId, objectiveId, StringComparison.OrdinalIgnoreCase))
                {
                    return objective;
                }
            }
            return null;
        }

        public void Configure(
            string configuredId,
            QuestCategory configuredCategory,
            string englishName,
            string italianName,
            string englishDescription,
            string italianDescription,
            string englishLocation,
            string italianLocation,
            int configuredExpectedLevel,
            IReadOnlyList<QuestObjectiveDefinition> configuredObjectives,
            QuestRewardDefinition configuredRewards,
            bool configuredAutoComplete = true)
        {
            questId = configuredId;
            category = configuredCategory;
            displayName.Configure("quest." + configuredId + ".name", englishName, italianName);
            description.Configure("quest." + configuredId + ".description", englishDescription, italianDescription);
            locationName.Configure("quest." + configuredId + ".location", englishLocation, italianLocation);
            expectedLevel = Mathf.Clamp(configuredExpectedLevel, 1, CombatBalanceProfile.SupportedMaximumLevel);
            autoCompleteWhenObjectivesComplete = configuredAutoComplete;
            objectives = configuredObjectives != null
                ? new List<QuestObjectiveDefinition>(configuredObjectives)
                : new List<QuestObjectiveDefinition>();
            rewards = configuredRewards ?? new QuestRewardDefinition();
        }

        private void OnValidate()
        {
            questId = questId?.Trim();
            expectedLevel = Mathf.Clamp(expectedLevel, 1, CombatBalanceProfile.SupportedMaximumLevel);
            objectives ??= new List<QuestObjectiveDefinition>();
            rewards ??= new QuestRewardDefinition();
        }
    }
}
