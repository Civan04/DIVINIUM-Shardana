using System;
using System.Collections.Generic;
using UnityEngine;

namespace DiviniumShardana.Quests
{
    [CreateAssetMenu(menuName = "DIVINIUM/Quests/Quest Catalog", fileName = "QuestCatalog")]
    public sealed class QuestCatalog : ScriptableObject
    {
        [SerializeField] private List<QuestDefinition> quests = new List<QuestDefinition>();

        public IReadOnlyList<QuestDefinition> Quests => quests;

        public QuestDefinition Find(string questId)
        {
            if (string.IsNullOrWhiteSpace(questId))
            {
                return null;
            }

            for (int i = 0; i < quests.Count; i++)
            {
                QuestDefinition quest = quests[i];
                if (quest != null && string.Equals(quest.QuestId, questId, StringComparison.OrdinalIgnoreCase))
                {
                    return quest;
                }
            }
            return null;
        }

        public void Configure(IReadOnlyList<QuestDefinition> configuredQuests)
        {
            quests = configuredQuests != null
                ? new List<QuestDefinition>(configuredQuests)
                : new List<QuestDefinition>();
        }

        public bool IsValid(out string error)
        {
            var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < quests.Count; i++)
            {
                QuestDefinition quest = quests[i];
                if (quest == null || string.IsNullOrWhiteSpace(quest.QuestId))
                {
                    error = "Quest catalog contains an empty definition.";
                    return false;
                }
                if (!ids.Add(quest.QuestId))
                {
                    error = "Duplicate quest ID: " + quest.QuestId;
                    return false;
                }
            }

            error = string.Empty;
            return true;
        }
    }
}
