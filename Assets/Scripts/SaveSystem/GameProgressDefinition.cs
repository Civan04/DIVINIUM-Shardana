using System;
using System.Collections.Generic;
using DiviniumShardana.Quests;
using UnityEngine;

namespace DiviniumShardana.SaveSystem
{
    [CreateAssetMenu(menuName = "DIVINIUM/Save/Game Progress", fileName = "GameProgress")]
    public sealed class GameProgressDefinition : ScriptableObject
    {
        [SerializeField] private List<QuestDefinition> storyQuests = new List<QuestDefinition>();

        public IReadOnlyList<QuestDefinition> StoryQuests => storyQuests;

        public void Configure(IReadOnlyList<QuestDefinition> quests)
        {
            storyQuests = quests != null ? new List<QuestDefinition>(quests) : new List<QuestDefinition>();
        }

        public int Calculate(IReadOnlyList<QuestSaveData> states, int fallback = 0)
        {
            int total = 0, count = 0;
            bool found = false, completed = true;
            var known = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var definition in storyQuests)
            {
                if (definition == null || definition.Category != QuestCategory.Main ||
                    string.IsNullOrWhiteSpace(definition.QuestId) || !known.Add(definition.QuestId)) continue;
                count++;
                QuestSaveData state = null;
                if (states != null)
                    for (int i = 0; i < states.Count; i++)
                        if (states[i] != null && string.Equals(states[i].questId, definition.QuestId, StringComparison.OrdinalIgnoreCase))
                        { state = states[i]; break; }
                found |= state != null;
                completed &= state?.state == QuestSaveState.Completed;
                if (state?.state == QuestSaveState.Completed) total += 100;
                else if (state != null && state.state != QuestSaveState.NotStarted)
                    total += Mathf.Clamp(state.progressPercent, 0, 99);
            }
            if (!found || count == 0) return Mathf.Clamp(fallback, 0, 100);
            return Mathf.Clamp(Mathf.RoundToInt((float)total / count), 0, completed ? 100 : 99);
        }

        public static int Resolve(IReadOnlyList<QuestSaveData> states, int fallback)
        {
            var definition = Resources.Load<GameProgressDefinition>("GameProgress");
            return definition != null ? definition.Calculate(states, fallback) : Mathf.Clamp(fallback, 0, 100);
        }
    }
}
