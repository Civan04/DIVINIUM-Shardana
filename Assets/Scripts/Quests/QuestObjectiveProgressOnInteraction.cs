using System;
using System.Collections.Generic;
using DiviniumShardana.Gameplay;
using DiviniumShardana.SaveSystem;
using UnityEngine;

namespace DiviniumShardana.Quests
{
    [Serializable]
    public sealed class QuestInteractionProgressBinding
    {
        [SerializeField] private string questId;
        [SerializeField] private string objectiveId;
        [SerializeField, Min(1)] private int amount = 1;

        public string QuestId => questId;
        public string ObjectiveId => objectiveId;
        public int Amount => amount;

        public void Configure(string configuredQuestId, string configuredObjectiveId, int configuredAmount = 1)
        {
            questId = configuredQuestId;
            objectiveId = configuredObjectiveId;
            amount = Mathf.Max(1, configuredAmount);
        }
    }

    [DisallowMultipleComponent]
    public sealed class QuestObjectiveProgressOnInteraction : MonoBehaviour, IInteractionCompletionHandler
    {
        [SerializeField] private QuestLogSaveComponent questLog;
        [SerializeField] private List<QuestInteractionProgressBinding> progress =
            new List<QuestInteractionProgressBinding>();

        public IReadOnlyList<QuestInteractionProgressBinding> Progress => progress;

        public void Configure(
            QuestLogSaveComponent configuredQuestLog,
            IReadOnlyList<QuestInteractionProgressBinding> configuredProgress)
        {
            questLog = configuredQuestLog;
            progress = configuredProgress != null
                ? new List<QuestInteractionProgressBinding>(configuredProgress)
                : new List<QuestInteractionProgressBinding>();
        }

        public void OnInteractionCompleted(GameObject interactor)
        {
            QuestLogSaveComponent activeQuestLog = ResolveQuestLog();
            if (activeQuestLog == null)
            {
                return;
            }

            for (int i = 0; i < progress.Count; i++)
            {
                QuestInteractionProgressBinding binding = progress[i];
                if (binding == null)
                {
                    continue;
                }
                activeQuestLog.AddObjectiveProgress(
                    binding.QuestId,
                    binding.ObjectiveId,
                    binding.Amount);
            }
        }

        private QuestLogSaveComponent ResolveQuestLog()
        {
            questLog ??= FindFirstObjectByType<QuestLogSaveComponent>(FindObjectsInactive.Include);
            return questLog;
        }

        private void OnValidate()
        {
            progress ??= new List<QuestInteractionProgressBinding>();
        }
    }
}
