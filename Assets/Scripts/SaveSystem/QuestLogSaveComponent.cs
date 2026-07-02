using System.Collections.Generic;
using UnityEngine;

namespace DiviniumShardana.SaveSystem
{
    public sealed class QuestLogSaveComponent : MonoBehaviour, IGameSaveParticipant
    {
        [SerializeField] private List<QuestSaveData> quests = new List<QuestSaveData>();

        public IReadOnlyList<QuestSaveData> Quests => quests;

        public void CaptureSave(GameSaveData saveData)
        {
            saveData.quests = CloneQuests(quests);
        }

        public void RestoreSave(GameSaveData saveData)
        {
            quests = CloneQuests(saveData.quests);
        }

        public QuestSaveData GetOrCreateQuest(string questId)
        {
            QuestSaveData quest = FindQuest(questId);
            if (quest != null)
            {
                return quest;
            }

            quest = new QuestSaveData
            {
                questId = questId,
                state = QuestSaveState.Active,
                currentStepIndex = 0,
                progressPercent = 0,
                objectives = new List<QuestObjectiveSaveData>()
            };
            quests.Add(quest);
            return quest;
        }

        public void SetQuestState(string questId, QuestSaveState state)
        {
            if (string.IsNullOrEmpty(questId))
            {
                return;
            }

            QuestSaveData quest = GetOrCreateQuest(questId);
            quest.state = state;
            if (state == QuestSaveState.Completed)
            {
                quest.progressPercent = 100;
            }
        }

        private QuestSaveData FindQuest(string questId)
        {
            for (int i = 0; i < quests.Count; i++)
            {
                if (quests[i] != null && quests[i].questId == questId)
                {
                    return quests[i];
                }
            }

            return null;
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
