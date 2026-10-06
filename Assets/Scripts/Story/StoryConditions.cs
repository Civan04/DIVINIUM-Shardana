using System;
using System.Collections.Generic;
using DiviniumShardana.Dialogue;
using DiviniumShardana.Investigation;
using DiviniumShardana.Party;
using DiviniumShardana.Puzzles;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.World;
using UnityEngine;

namespace DiviniumShardana.Story
{
    public enum StoryConditionKind
    {
        ProgressFlag,
        QuestState,
        QuestObjectiveCompleted,
        DialogueCompleted,
        StorySequenceCompleted,
        PointOfInterestDiscovered,
        ShortcutUnlocked,
        EncounterDefeated,
        PartyMemberAvailable,
        PartyMemberActive,
        PuzzleSolved,
        ClueDiscovered,
        InvestigationCompleted,
        PickupCollected,
        EnvironmentalInteractionCompleted
    }

    public enum StoryConditionMatchMode
    {
        All,
        Any
    }

    [Serializable]
    public sealed class StoryCondition
    {
        [SerializeField] private StoryConditionKind kind;
        [SerializeField] private string key;
        [SerializeField] private string secondaryKey;
        [SerializeField] private QuestSaveState questState =
            QuestSaveState.Completed;
        [SerializeField] private bool negate;

        public StoryConditionKind Kind => kind;
        public string Key => key;
        public string SecondaryKey => secondaryKey;
        public QuestSaveState QuestState => questState;
        public bool Negate => negate;

        public void Configure(
            StoryConditionKind configuredKind,
            string configuredKey,
            string configuredSecondaryKey = "",
            QuestSaveState configuredQuestState =
                QuestSaveState.Completed,
            bool configuredNegate = false)
        {
            kind = configuredKind;
            key = Normalize(configuredKey);
            secondaryKey = Normalize(configuredSecondaryKey);
            questState = configuredQuestState;
            negate = configuredNegate;
        }

        private void OnValidate()
        {
            key = Normalize(key);
            secondaryKey = Normalize(secondaryKey);
        }

        private static string Normalize(string value)
        {
            return value?.Trim().ToLowerInvariant();
        }
    }

    [Serializable]
    public sealed class StoryConditionSet
    {
        [SerializeField] private StoryConditionMatchMode matchMode =
            StoryConditionMatchMode.All;
        [SerializeField] private List<StoryCondition> conditions =
            new List<StoryCondition>();

        public StoryConditionMatchMode MatchMode => matchMode;
        public IReadOnlyList<StoryCondition> Conditions => conditions;
        public bool IsEmpty => conditions == null || conditions.Count == 0;

        public void Configure(
            StoryConditionMatchMode configuredMatchMode,
            IReadOnlyList<StoryCondition> configuredConditions)
        {
            matchMode = configuredMatchMode;
            conditions = configuredConditions != null
                ? new List<StoryCondition>(configuredConditions)
                : new List<StoryCondition>();
        }

        private void OnValidate()
        {
            conditions ??= new List<StoryCondition>();
        }
    }

    public readonly struct StoryConditionContext
    {
        public StoryConditionContext(
            GameProgressSaveComponent progress,
            QuestLogSaveComponent quests,
            DialogueSaveComponent dialogue,
            StoryFlowStateSaveComponent story,
            ExplorationStateSaveComponent exploration,
            PartyRosterComponent party,
            PuzzleStateSaveComponent puzzles,
            InvestigationStateSaveComponent investigations)
        {
            Progress = progress;
            Quests = quests;
            Dialogue = dialogue;
            Story = story;
            Exploration = exploration;
            Party = party;
            Puzzles = puzzles;
            Investigations = investigations;
        }

        public GameProgressSaveComponent Progress { get; }
        public QuestLogSaveComponent Quests { get; }
        public DialogueSaveComponent Dialogue { get; }
        public StoryFlowStateSaveComponent Story { get; }
        public ExplorationStateSaveComponent Exploration { get; }
        public PartyRosterComponent Party { get; }
        public PuzzleStateSaveComponent Puzzles { get; }
        public InvestigationStateSaveComponent Investigations { get; }

        public static StoryConditionContext ResolveScene()
        {
            return new StoryConditionContext(
                Find<GameProgressSaveComponent>(),
                Find<QuestLogSaveComponent>(),
                Find<DialogueSaveComponent>(),
                Find<StoryFlowStateSaveComponent>(),
                Find<ExplorationStateSaveComponent>(),
                Find<PartyRosterComponent>(),
                Find<PuzzleStateSaveComponent>(),
                Find<InvestigationStateSaveComponent>());
        }

        private static T Find<T>() where T : UnityEngine.Object
        {
            return UnityEngine.Object.FindFirstObjectByType<T>(
                FindObjectsInactive.Include);
        }
    }

    public static class StoryConditionEvaluator
    {
        public static bool Evaluate(
            StoryConditionSet conditionSet,
            StoryConditionContext context)
        {
            if (conditionSet == null || conditionSet.IsEmpty)
            {
                return true;
            }

            bool all = conditionSet.MatchMode ==
                StoryConditionMatchMode.All;
            IReadOnlyList<StoryCondition> conditions =
                conditionSet.Conditions;
            for (int i = 0; i < conditions.Count; i++)
            {
                bool result = Evaluate(conditions[i], context);
                if (all && !result)
                {
                    return false;
                }
                if (!all && result)
                {
                    return true;
                }
            }
            return all;
        }

        public static bool Evaluate(
            StoryCondition condition,
            StoryConditionContext context)
        {
            if (condition == null ||
                string.IsNullOrWhiteSpace(condition.Key))
            {
                return false;
            }

            bool value = condition.Kind switch
            {
                StoryConditionKind.ProgressFlag =>
                    context.Progress?.HasFlag(condition.Key) == true,
                StoryConditionKind.QuestState =>
                    context.Quests?.FindQuest(condition.Key)?.state ==
                    condition.QuestState,
                StoryConditionKind.QuestObjectiveCompleted =>
                    IsQuestObjectiveCompleted(
                        context.Quests,
                        condition.Key,
                        condition.SecondaryKey),
                StoryConditionKind.DialogueCompleted =>
                    context.Dialogue?.HasCompleted(condition.Key) == true,
                StoryConditionKind.StorySequenceCompleted =>
                    context.Story?.IsSequenceCompleted(condition.Key) ==
                    true,
                StoryConditionKind.PointOfInterestDiscovered =>
                    context.Exploration?.IsPointOfInterestDiscovered(
                        condition.Key) == true,
                StoryConditionKind.ShortcutUnlocked =>
                    context.Exploration?.IsShortcutUnlocked(
                        condition.Key) == true,
                StoryConditionKind.EncounterDefeated =>
                    context.Exploration?.IsEncounterDefeated(
                        condition.Key) == true,
                StoryConditionKind.PartyMemberAvailable =>
                    context.Party?.FindMember(condition.Key)
                        ?.isAvailable == true,
                StoryConditionKind.PartyMemberActive =>
                    IsPartyMemberActive(context.Party, condition.Key),
                StoryConditionKind.PuzzleSolved =>
                    context.Puzzles?.IsPuzzleSolved(condition.Key) == true,
                StoryConditionKind.ClueDiscovered =>
                    context.Investigations?.IsClueDiscovered(
                        condition.Key,
                        condition.SecondaryKey) == true,
                StoryConditionKind.InvestigationCompleted =>
                    context.Investigations?.IsCaseCompleted(
                        condition.Key) == true,
                StoryConditionKind.PickupCollected =>
                    context.Exploration?.IsPickupCollected(
                        condition.Key) == true,
                StoryConditionKind.EnvironmentalInteractionCompleted =>
                    context.Exploration?.IsInteractionCompleted(condition.Key) == true,
                _ => false
            };
            return condition.Negate ? !value : value;
        }

        private static bool IsQuestObjectiveCompleted(
            QuestLogSaveComponent quests,
            string questId,
            string objectiveId)
        {
            QuestSaveData quest = quests?.FindQuest(questId);
            if (quest?.objectives == null ||
                string.IsNullOrWhiteSpace(objectiveId))
            {
                return false;
            }
            for (int i = 0; i < quest.objectives.Count; i++)
            {
                QuestObjectiveSaveData objective = quest.objectives[i];
                if (objective != null &&
                    string.Equals(
                        objective.objectiveId,
                        objectiveId,
                        StringComparison.OrdinalIgnoreCase))
                {
                    return objective.completed;
                }
            }
            return false;
        }

        private static bool IsPartyMemberActive(
            PartyRosterComponent party,
            string characterId)
        {
            if (party == null || string.IsNullOrWhiteSpace(characterId))
            {
                return false;
            }
            for (int i = 0; i < party.ActiveCharacterIds.Count; i++)
            {
                if (string.Equals(
                        party.ActiveCharacterIds[i],
                        characterId,
                        StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }
    }
}
