using System;
using System.Collections.Generic;
using DiviniumShardana.Quests;
using UnityEngine;

namespace DiviniumShardana.SaveSystem
{
    [DisallowMultipleComponent]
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
            InitializeStartingQuestsIfEmpty(false);
        }

        public void Configure(QuestCatalog configuredCatalog)
        {
            catalog = configuredCatalog;
            NormalizeQuests();
            InitializeStartingQuestsIfEmpty(false);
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
            InitializeStartingQuestsIfEmpty(true);
        }

        public void CaptureSave(GameSaveData saveData)
        {
            if (saveData == null)
            {
                return;
            }

            NormalizeQuests();
            saveData.quests = CloneQuests(quests);
            saveData.trackedQuestId = trackedQuestId ?? string.Empty;
        }

        public void RestoreSave(GameSaveData saveData)
        {
            if (saveData == null)
            {
                return;
            }

            quests = CloneQuests(saveData.quests);
            trackedQuestId = saveData.trackedQuestId;
            NormalizeQuests();
            InitializeStartingQuestsIfEmpty(false);
            Changed?.Invoke();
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
            Changed?.Invoke();
            return quest;
        }

        public void SetQuestState(string questId, QuestSaveState state)
        {
            if (string.IsNullOrEmpty(questId))
            {
                return;
            }

            QuestSaveData quest = GetOrCreateQuest(questId);
            if (quest == null)
            {
                return;
            }

            quest.state = state;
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
            Changed?.Invoke();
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
                Changed?.Invoke();
                return true;
            }

            QuestSaveData quest = FindQuest(questId);
            if (quest == null || quest.state != QuestSaveState.Active)
            {
                return false;
            }

            trackedQuestId = quest.questId;
            Changed?.Invoke();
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
            Changed?.Invoke();
            return true;
        }

        public bool AddObjectiveProgress(string questId, string objectiveId, int amount = 1)
        {
            QuestSaveData quest = FindQuest(questId);
            QuestObjectiveSaveData objective = FindObjective(quest, objectiveId);
            return objective != null && amount > 0 &&
                SetObjectiveProgress(questId, objectiveId, objective.currentAmount + amount);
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

        private void InitializeStartingQuestsIfEmpty(bool notify)
        {
            if (quests != null && quests.Count > 0)
            {
                return;
            }

            NormalizeStartingQuestIds();
            bool changed = false;
            for (int i = 0; i < startingQuestIds.Count; i++)
            {
                string questId = startingQuestIds[i];
                QuestDefinition definition = FindDefinition(questId);
                if (definition == null)
                {
                    continue;
                }

                quests.Add(CreateQuest(questId, definition));
                changed = true;
            }

            QuestSaveData startingTrackedQuest = FindQuest(startingTrackedQuestId);
            if (startingTrackedQuest != null && startingTrackedQuest.state == QuestSaveState.Active)
            {
                trackedQuestId = startingTrackedQuest.questId;
            }

            if (changed && notify)
            {
                Changed?.Invoke();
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
            for (int i = 0; i < quest.objectives.Count; i++)
            {
                QuestObjectiveSaveData objective = quest.objectives[i];
                if (objective == null)
                {
                    continue;
                }
                progress += Mathf.Clamp01((float)objective.currentAmount / Mathf.Max(1, objective.requiredAmount));
            }
            quest.progressPercent = Mathf.RoundToInt(progress / quest.objectives.Count * 100f);
            if (quest.state == QuestSaveState.Completed)
            {
                quest.progressPercent = 100;
                return;
            }
            if (quest.state == QuestSaveState.Active &&
                quest.progressPercent >= 100 &&
                definition != null &&
                definition.AutoCompleteWhenObjectivesComplete)
            {
                quest.state = QuestSaveState.Completed;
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
