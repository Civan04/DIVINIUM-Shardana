using System;
using System.Collections.Generic;
using DiviniumShardana.Quests;
using DiviniumShardana.Settings;
using UnityEngine;

namespace DiviniumShardana.SaveSystem
{
    [DisallowMultipleComponent]
    [GameSaveRestoreOrder(GameSaveRestorePhase.Data, 30)]
    public sealed class QuestLogSaveComponent : MonoBehaviour, IGameSaveParticipant
    {
        [SerializeField] private QuestCatalog catalog;
        [SerializeField] private List<string> startingQuestIds = new List<string>();
        [SerializeField] private string startingTrackedQuestId;
        [SerializeField] private List<QuestSaveData> quests = new List<QuestSaveData>();
        [SerializeField] private string trackedQuestId;

        public QuestCatalog Catalog => catalog;
        public IReadOnlyList<string> StartingQuestIds => startingQuestIds;
        public IReadOnlyList<QuestSaveData> Quests => quests;
        public string TrackedQuestId => trackedQuestId;
        public event Action Changed;

        private void Awake()
        {
            EnsureStartingQuests(false);
        }

        public void Configure(QuestCatalog configuredCatalog)
        {
            catalog = configuredCatalog;
            NormalizeQuests();
            EnsureStartingQuests(false);
        }

        public void ConfigureStartingQuests(
            IReadOnlyList<string> configuredQuestIds,
            string configuredTrackedQuestId = "")
        {
            startingQuestIds = configuredQuestIds != null
                ? new List<string>(configuredQuestIds)
                : new List<string>();
            startingTrackedQuestId = configuredTrackedQuestId;
            NormalizeStartingQuestIds();
            EnsureStartingQuests(true);
        }

        public void CaptureSave(GameSaveData saveData)
        {
            if (saveData == null)
            {
                return;
            }

            NormalizeQuests();
            saveData.quests = CloneQuests(quests);
            saveData.trackedQuestId = GameSettingsStore.RememberTrackedQuest
                ? trackedQuestId ?? string.Empty
                : string.Empty;
        }

        public void RestoreSave(GameSaveData saveData)
        {
            if (saveData == null)
            {
                return;
            }

            quests = CloneQuests(saveData.quests);
            RestoreDurableObjectives(saveData);
            trackedQuestId = GameSettingsStore.RememberTrackedQuest
                ? saveData.trackedQuestId
                : string.Empty;
            NormalizeQuests();
            EnsureStartingQuests(false);
            GameSaveSession.PublishAfterRestore(() => Changed?.Invoke());
        }

        public QuestSaveData GetOrCreateQuest(string questId)
        {
            if (string.IsNullOrWhiteSpace(questId))
            {
                return null;
            }

            QuestSaveData quest = FindQuest(questId);
            if (quest != null)
            {
                return quest;
            }

            QuestDefinition definition = catalog != null ? catalog.Find(questId) : null;
            if (catalog != null && definition == null)
            {
                return null;
            }

            quest = CreateQuest(questId, definition);
            quests.Add(quest);
            GameSaveSession.PublishAfterRestore(() => Changed?.Invoke());
            return quest;
        }

        public bool SetQuestState(string questId, QuestSaveState state)
        {
            if (string.IsNullOrEmpty(questId))
            {
                return false;
            }

            QuestSaveData quest = GetOrCreateQuest(questId);
            if (quest == null)
            {
                return false;
            }

            quest.state = state;
            if (state != QuestSaveState.Completed)
            {
                quest.rewardsClaimed = false;
            }
            if (state == QuestSaveState.Completed)
            {
                quest.progressPercent = 100;
                quest.objectives ??= new List<QuestObjectiveSaveData>();
                for (int i = 0; i < quest.objectives.Count; i++)
                {
                    QuestObjectiveSaveData objective = quest.objectives[i];
                    if (objective == null)
                    {
                        continue;
                    }

                    objective.requiredAmount = Mathf.Max(1, objective.requiredAmount);
                    objective.currentAmount = objective.requiredAmount;
                    objective.completed = true;
                }
            }
            if (state == QuestSaveState.Completed || state == QuestSaveState.Failed)
            {
                if (string.Equals(trackedQuestId, quest.questId, StringComparison.OrdinalIgnoreCase))
                {
                    trackedQuestId = string.Empty;
                }
            }
            GameSaveSession.PublishAfterRestore(() => Changed?.Invoke());
            return true;
        }

        public bool TrackQuest(string questId)
        {
            if (string.IsNullOrWhiteSpace(questId))
            {
                if (string.IsNullOrEmpty(trackedQuestId))
                {
                    return true;
                }
                trackedQuestId = string.Empty;
                GameSaveSession.PublishAfterRestore(() => Changed?.Invoke());
                return true;
            }

            QuestSaveData quest = FindQuest(questId);
            if (quest == null || quest.state != QuestSaveState.Active)
            {
                return false;
            }

            trackedQuestId = quest.questId;
            GameSaveSession.PublishAfterRestore(() => Changed?.Invoke());
            return true;
        }

        public bool SetObjectiveProgress(string questId, string objectiveId, int currentAmount)
        {
            QuestSaveData quest = FindQuest(questId);
            QuestObjectiveSaveData objective = FindObjective(quest, objectiveId);
            if (quest == null || objective == null || quest.state != QuestSaveState.Active)
            {
                return false;
            }

            objective.currentAmount = Mathf.Clamp(currentAmount, 0, Mathf.Max(1, objective.requiredAmount));
            objective.completed = objective.currentAmount >= objective.requiredAmount;
            RefreshProgress(quest, FindDefinition(quest.questId));
            if (quest.state == QuestSaveState.Completed &&
                string.Equals(trackedQuestId, quest.questId, StringComparison.OrdinalIgnoreCase))
            {
                trackedQuestId = string.Empty;
            }
            GameSaveSession.PublishAfterRestore(() => Changed?.Invoke());
            return true;
        }

        public bool AddObjectiveProgress(string questId, string objectiveId, int amount = 1)
        {
            QuestSaveData quest = FindQuest(questId);
            QuestObjectiveSaveData objective = FindObjective(quest, objectiveId);
            return objective != null && amount > 0 &&
                SetObjectiveProgress(questId, objectiveId, objective.currentAmount + amount);
        }

        public IReadOnlyList<QuestObjectiveProgressChange> ApplyObjectiveEvent(
            QuestObjectiveKind objectiveKind,
            string targetId,
            int amount = 1)
        {
            var changes = new List<QuestObjectiveProgressChange>();
            if (amount <= 0)
            {
                return changes;
            }

            string normalizedTarget = targetId?.Trim().ToLowerInvariant() ?? string.Empty;
            for (int questIndex = 0; questIndex < quests.Count; questIndex++)
            {
                QuestSaveData quest = quests[questIndex];
                if (quest == null || quest.state != QuestSaveState.Active)
                {
                    continue;
                }

                QuestDefinition definition = FindDefinition(quest.questId);
                if (definition == null)
                {
                    continue;
                }

                int firstChangeIndex = changes.Count;
                for (int objectiveIndex = 0;
                     objectiveIndex < definition.Objectives.Count;
                     objectiveIndex++)
                {
                    QuestObjectiveDefinition objectiveDefinition =
                        definition.Objectives[objectiveIndex];
                    if (!MatchesEvent(
                            objectiveDefinition,
                            objectiveKind,
                            normalizedTarget))
                    {
                        continue;
                    }

                    QuestObjectiveSaveData objective =
                        FindObjective(quest, objectiveDefinition.ObjectiveId);
                    if (objective == null || objective.completed)
                    {
                        continue;
                    }

                    int previousAmount = objective.currentAmount;
                    objective.currentAmount = Mathf.Clamp(
                        previousAmount + amount,
                        0,
                        Mathf.Max(1, objective.requiredAmount));
                    objective.completed =
                        objective.currentAmount >= objective.requiredAmount;
                    if (objective.currentAmount == previousAmount)
                    {
                        continue;
                    }

                    changes.Add(new QuestObjectiveProgressChange(
                        quest.questId,
                        objective.objectiveId,
                        previousAmount,
                        objective.currentAmount,
                        objective.requiredAmount,
                        objective.completed));
                }

                if (changes.Count == firstChangeIndex)
                {
                    continue;
                }

                QuestSaveState previousState = quest.state;
                RefreshProgress(quest, definition);
                bool questCompleted =
                    previousState != QuestSaveState.Completed &&
                    quest.state == QuestSaveState.Completed;
                if (questCompleted &&
                    string.Equals(
                        trackedQuestId,
                        quest.questId,
                        StringComparison.OrdinalIgnoreCase))
                {
                    trackedQuestId = string.Empty;
                }

                for (int changeIndex = firstChangeIndex;
                     changeIndex < changes.Count;
                     changeIndex++)
                {
                    changes[changeIndex].QuestCompleted = questCompleted;
                }
            }

            if (changes.Count > 0)
            {
                GameSaveSession.PublishAfterRestore(() => Changed?.Invoke());
            }
            return changes;
        }

        public bool TryMarkRewardsClaimed(string questId)
        {
            QuestSaveData quest = FindQuest(questId);
            if (quest == null ||
                quest.state != QuestSaveState.Completed ||
                quest.rewardsClaimed)
            {
                return false;
            }

            quest.rewardsClaimed = true;
            GameSaveSession.PublishAfterRestore(() => Changed?.Invoke());
            return true;
        }

        public QuestDefinition FindDefinition(string questId)
        {
            return catalog != null ? catalog.Find(questId) : null;
        }

        public QuestSaveData FindQuest(string questId)
        {
            if (string.IsNullOrWhiteSpace(questId))
            {
                return null;
            }

            for (int i = 0; i < quests.Count; i++)
            {
                if (quests[i] != null &&
                    string.Equals(quests[i].questId, questId, StringComparison.OrdinalIgnoreCase))
                {
                    return quests[i];
                }
            }

            return null;
        }

        private void NormalizeQuests()
        {
            quests ??= new List<QuestSaveData>();
            var knownIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = quests.Count - 1; i >= 0; i--)
            {
                QuestSaveData quest = quests[i];
                if (quest == null || string.IsNullOrWhiteSpace(quest.questId) ||
                    !knownIds.Add(quest.questId))
                {
                    quests.RemoveAt(i);
                    continue;
                }

                quest.questId = quest.questId.Trim().ToLowerInvariant();
                quest.currentStepIndex = Mathf.Max(0, quest.currentStepIndex);
                quest.progressPercent = Mathf.Clamp(quest.progressPercent, 0, 100);
                quest.objectives ??= new List<QuestObjectiveSaveData>();
                if (quest.state != QuestSaveState.Completed)
                {
                    quest.rewardsClaimed = false;
                }

                QuestDefinition definition = FindDefinition(quest.questId);
                MergeMissingObjectives(quest, definition);
                for (int objectiveIndex = quest.objectives.Count - 1; objectiveIndex >= 0; objectiveIndex--)
                {
                    QuestObjectiveSaveData objective = quest.objectives[objectiveIndex];
                    if (objective == null || string.IsNullOrWhiteSpace(objective.objectiveId))
                    {
                        quest.objectives.RemoveAt(objectiveIndex);
                        continue;
                    }
                    objective.objectiveId = objective.objectiveId.Trim().ToLowerInvariant();
                    objective.requiredAmount = Mathf.Max(1, objective.requiredAmount);
                    objective.currentAmount = Mathf.Clamp(objective.currentAmount, 0, objective.requiredAmount);
                    objective.completed = objective.currentAmount >= objective.requiredAmount;
                }
                RefreshProgress(quest, definition);
            }

            QuestSaveData tracked = FindQuest(trackedQuestId);
            if (tracked == null || tracked.state != QuestSaveState.Active)
            {
                trackedQuestId = string.Empty;
            }
        }

        private void EnsureStartingQuests(bool notify)
        {
            NormalizeStartingQuestIds();
            bool initializeTracking = quests == null || quests.Count == 0;
            quests ??= new List<QuestSaveData>();
            bool changed = false;
            for (int i = 0; i < startingQuestIds.Count; i++)
            {
                string questId = startingQuestIds[i];
                QuestDefinition definition = FindDefinition(questId);
                if (definition == null || FindQuest(questId) != null)
                {
                    continue;
                }

                quests.Add(CreateQuest(questId, definition));
                changed = true;
            }

            QuestSaveData startingTrackedQuest =
                initializeTracking
                    ? FindQuest(startingTrackedQuestId)
                    : null;
            if (startingTrackedQuest != null &&
                startingTrackedQuest.state == QuestSaveState.Active)
            {
                trackedQuestId = startingTrackedQuest.questId;
            }

            if (changed && notify)
            {
                GameSaveSession.PublishAfterRestore(() => Changed?.Invoke());
            }
        }

        private void NormalizeStartingQuestIds()
        {
            startingQuestIds ??= new List<string>();
            var knownIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = startingQuestIds.Count - 1; i >= 0; i--)
            {
                string questId = startingQuestIds[i]?.Trim().ToLowerInvariant();
                if (string.IsNullOrEmpty(questId) || !knownIds.Add(questId))
                {
                    startingQuestIds.RemoveAt(i);
                    continue;
                }
                startingQuestIds[i] = questId;
            }
            startingTrackedQuestId = startingTrackedQuestId?.Trim().ToLowerInvariant() ?? string.Empty;
        }

        private static QuestSaveData CreateQuest(string questId, QuestDefinition definition)
        {
            return new QuestSaveData
            {
                questId = questId.Trim().ToLowerInvariant(),
                state = QuestSaveState.Active,
                currentStepIndex = 0,
                progressPercent = 0,
                rewardsClaimed = false,
                objectives = CreateObjectiveStates(definition)
            };
        }

        private static List<QuestObjectiveSaveData> CreateObjectiveStates(QuestDefinition definition)
        {
            var states = new List<QuestObjectiveSaveData>();
            if (definition == null)
            {
                return states;
            }

            for (int i = 0; i < definition.Objectives.Count; i++)
            {
                QuestObjectiveDefinition objective = definition.Objectives[i];
                if (objective == null || string.IsNullOrWhiteSpace(objective.ObjectiveId))
                {
                    continue;
                }
                states.Add(new QuestObjectiveSaveData
                {
                    objectiveId = objective.ObjectiveId,
                    currentAmount = 0,
                    requiredAmount = objective.RequiredAmount,
                    completed = false
                });
            }
            return states;
        }

        private static void MergeMissingObjectives(QuestSaveData quest, QuestDefinition definition)
        {
            if (definition == null)
            {
                return;
            }

            for (int i = 0; i < definition.Objectives.Count; i++)
            {
                QuestObjectiveDefinition objective = definition.Objectives[i];
                if (objective == null || FindObjective(quest, objective.ObjectiveId) != null)
                {
                    continue;
                }
                quest.objectives.Add(new QuestObjectiveSaveData
                {
                    objectiveId = objective.ObjectiveId,
                    requiredAmount = objective.RequiredAmount
                });
            }
        }

        private static QuestObjectiveSaveData FindObjective(QuestSaveData quest, string objectiveId)
        {
            if (quest?.objectives == null || string.IsNullOrWhiteSpace(objectiveId))
            {
                return null;
            }

            for (int i = 0; i < quest.objectives.Count; i++)
            {
                QuestObjectiveSaveData objective = quest.objectives[i];
                if (objective != null &&
                    string.Equals(objective.objectiveId, objectiveId, StringComparison.OrdinalIgnoreCase))
                {
                    return objective;
                }
            }
            return null;
        }

        private static bool MatchesEvent(
            QuestObjectiveDefinition objective,
            QuestObjectiveKind objectiveKind,
            string targetId)
        {
            if (objective == null || objective.ObjectiveKind != objectiveKind)
            {
                return false;
            }

            string expectedTarget =
                objective.TargetId?.Trim().ToLowerInvariant() ?? string.Empty;
            return string.IsNullOrEmpty(expectedTarget) ||
                string.Equals(
                    expectedTarget,
                    targetId,
                    StringComparison.OrdinalIgnoreCase);
        }

        private static void RefreshProgress(QuestSaveData quest, QuestDefinition definition)
        {
            if (quest == null)
            {
                return;
            }
            if (quest.objectives == null || quest.objectives.Count == 0)
            {
                quest.progressPercent = quest.state == QuestSaveState.Completed ? 100 : 0;
                return;
            }

            float progress = 0f;
            int count = definition != null ? definition.Objectives.Count : quest.objectives.Count;
            bool complete = count > 0;
            for (int i = 0; i < count; i++)
            {
                // Retired objectives stay in the save, but no longer gate the current definition.
                QuestObjectiveSaveData objective = definition != null
                    ? FindObjective(quest, definition.Objectives[i]?.ObjectiveId)
                    : quest.objectives[i];
                if (objective == null)
                {
                    complete = false;
                    continue;
                }
                complete &= objective.currentAmount >= Mathf.Max(1, objective.requiredAmount);
                progress += Mathf.Clamp01((float)objective.currentAmount / Mathf.Max(1, objective.requiredAmount));
            }
            quest.progressPercent = count > 0
                ? Mathf.Min(complete ? 100 : 99, Mathf.RoundToInt(progress / count * 100f))
                : 0;
            if (quest.state == QuestSaveState.Completed)
            {
                quest.progressPercent = 100;
                return;
            }
            if (quest.state == QuestSaveState.Active &&
                complete &&
                definition != null &&
                definition.AutoCompleteWhenObjectivesComplete)
            {
                quest.state = QuestSaveState.Completed;
            }
        }

        private void RestoreDurableObjectives(GameSaveData saveData)
        {
            // Reconcile sequence and one-shot interaction goals from durable receipts, not live scene owners
            // (which restore later). No events or rewards are replayed here.
            var completed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var interactions = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            const string prefix = "story.flow.completed.";
            const string interactionPrefix = "world.exploration.interaction.";
            if (saveData.customData != null)
                foreach (SaveKeyValue entry in saveData.customData)
                    if (entry?.value == "1" && entry.key != null)
                    {
                        if (entry.key.StartsWith(prefix, StringComparison.Ordinal)) completed.Add(entry.key.Substring(prefix.Length));
                        else if (entry.key.StartsWith(interactionPrefix, StringComparison.Ordinal)) interactions.Add(entry.key.Substring(interactionPrefix.Length));
                    }
            foreach (QuestSaveData quest in quests)
            {
                QuestDefinition definition = FindDefinition(quest.questId);
                if (definition == null || quest.state != QuestSaveState.Active) continue;
                MergeMissingObjectives(quest, definition);
                foreach (QuestObjectiveDefinition goal in definition.Objectives)
                {
                    if (goal == null || goal.RequiredAmount != 1) continue;
                    bool done = goal.ObjectiveKind == QuestObjectiveKind.CompleteStorySequence && completed.Contains(goal.TargetId) ||
                        goal.ObjectiveKind == QuestObjectiveKind.Interaction && interactions.Contains(goal.TargetId);
                    if (!done) continue;
                    QuestObjectiveSaveData objective = FindObjective(quest, goal.ObjectiveId);
                    objective.currentAmount = Mathf.Max(1, objective.requiredAmount);
                    objective.completed = true;
                }
            }
        }

        private void OnValidate()
        {
            NormalizeStartingQuestIds();
            NormalizeQuests();
        }

        private static List<QuestSaveData> CloneQuests(List<QuestSaveData> source)
        {
            var clone = new List<QuestSaveData>();
            if (source == null)
            {
                return clone;
            }

            for (int i = 0; i < source.Count; i++)
            {
                QuestSaveData quest = source[i];
                if (quest == null || string.IsNullOrEmpty(quest.questId))
                {
                    continue;
                }

                clone.Add(new QuestSaveData
                {
                    questId = quest.questId,
                    state = quest.state,
                    currentStepIndex = Mathf.Max(0, quest.currentStepIndex),
                    progressPercent = Mathf.Clamp(quest.progressPercent, 0, 100),
                    rewardsClaimed = quest.rewardsClaimed,
                    objectives = CloneObjectives(quest.objectives)
                });
            }

            return clone;
        }

        private static List<QuestObjectiveSaveData> CloneObjectives(List<QuestObjectiveSaveData> source)
        {
            var clone = new List<QuestObjectiveSaveData>();
            if (source == null)
            {
                return clone;
            }

            for (int i = 0; i < source.Count; i++)
            {
                QuestObjectiveSaveData objective = source[i];
                if (objective == null || string.IsNullOrEmpty(objective.objectiveId))
                {
                    continue;
                }

                clone.Add(new QuestObjectiveSaveData
                {
                    objectiveId = objective.objectiveId,
                    currentAmount = Mathf.Max(0, objective.currentAmount),
                    requiredAmount = Mathf.Max(1, objective.requiredAmount),
                    completed = objective.completed
                });
            }

            return clone;
        }
    }
}
