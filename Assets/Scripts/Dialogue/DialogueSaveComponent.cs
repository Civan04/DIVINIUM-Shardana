using System;
using System.Collections.Generic;
using DiviniumShardana.SaveSystem;
using UnityEngine;

namespace DiviniumShardana.Dialogue
{
    [Serializable]
    public sealed class DialogueChoiceRecord
    {
        public string conversationId;
        public string nodeId;
        public int choiceIndex;
    }

    [DisallowMultipleComponent]
    [GameSaveRestoreOrder(GameSaveRestorePhase.Data, 60)]
    public sealed class DialogueSaveComponent : MonoBehaviour, IGameSaveParticipant
    {
        private const string CompletedPrefix = "dialogue.completed.";
        private const string EventPrefix = "dialogue.event.";
        private const string ChoicePrefix = "dialogue.choice.";
        private const string ReadLinePrefix = "dialogue.read.";
        private const string VariablePrefix = "dialogue.variable.";

        [SerializeField] private List<string> completedConversationIds = new List<string>();
        [SerializeField] private List<string> executedEventIds = new List<string>();
        [SerializeField] private List<DialogueChoiceRecord> choices = new List<DialogueChoiceRecord>();
        [SerializeField] private List<string> readLineIds = new List<string>();
        [SerializeField] private List<SaveKeyValue> variables = new List<SaveKeyValue>();

        public bool HasCompleted(string conversationId) => completedConversationIds.Contains(conversationId);
        public bool HasExecutedEvent(string eventId) => executedEventIds.Contains(eventId);
        public bool HasReadLine(string conversationId, string nodeId) =>
            readLineIds.Contains(BuildReadLineId(conversationId, nodeId));

        public void MarkCompleted(string conversationId)
        {
            AddUnique(completedConversationIds, conversationId);
        }

        public void MarkEventExecuted(string eventId)
        {
            AddUnique(executedEventIds, eventId);
        }

        public void MarkLineRead(string conversationId, string nodeId)
        {
            AddUnique(
                readLineIds,
                BuildReadLineId(conversationId, nodeId));
        }

        public void RecordChoice(string conversationId, string nodeId, int choiceIndex)
        {
            DialogueChoiceRecord record = choices.Find(item => item != null && item.conversationId == conversationId && item.nodeId == nodeId);
            if (record == null)
            {
                choices.Add(new DialogueChoiceRecord { conversationId = conversationId, nodeId = nodeId, choiceIndex = choiceIndex });
            }
            else
            {
                record.choiceIndex = choiceIndex;
            }
        }

        public void SetVariable(string key, string value)
        {
            if (string.IsNullOrEmpty(key))
            {
                return;
            }

            SaveKeyValue variable = variables.Find(item => item != null && item.key == key);
            if (variable == null)
            {
                variables.Add(new SaveKeyValue { key = key, value = value });
            }
            else
            {
                variable.value = value;
            }
        }

        public string GetVariable(string key, string fallback = "")
        {
            SaveKeyValue variable = variables.Find(item => item != null && item.key == key);
            return variable != null ? variable.value : fallback;
        }

        public void CaptureSave(GameSaveData saveData)
        {
            saveData.customData ??= new List<SaveKeyValue>();
            saveData.customData.RemoveAll(IsDialogueData);

            AddList(saveData.customData, CompletedPrefix, completedConversationIds);
            AddList(saveData.customData, EventPrefix, executedEventIds);
            AddList(saveData.customData, ReadLinePrefix, readLineIds);
            for (int i = 0; i < choices.Count; i++)
            {
                DialogueChoiceRecord choice = choices[i];
                if (choice != null && !string.IsNullOrEmpty(choice.conversationId) && !string.IsNullOrEmpty(choice.nodeId))
                {
                    saveData.customData.Add(new SaveKeyValue
                    {
                        key = ChoicePrefix + Uri.EscapeDataString(choice.conversationId) + "|" + Uri.EscapeDataString(choice.nodeId),
                        value = choice.choiceIndex.ToString()
                    });
                }
            }
            for (int i = 0; i < variables.Count; i++)
            {
                SaveKeyValue variable = variables[i];
                if (variable != null && !string.IsNullOrEmpty(variable.key))
                {
                    saveData.customData.Add(new SaveKeyValue { key = VariablePrefix + variable.key, value = variable.value });
                }
            }
        }

        public void RestoreSave(GameSaveData saveData)
        {
            completedConversationIds.Clear();
            executedEventIds.Clear();
            choices.Clear();
            readLineIds.Clear();
            variables.Clear();

            if (saveData.customData == null)
            {
                return;
            }

            for (int i = 0; i < saveData.customData.Count; i++)
            {
                SaveKeyValue entry = saveData.customData[i];
                if (entry == null || string.IsNullOrEmpty(entry.key))
                {
                    continue;
                }

                if (entry.key.StartsWith(CompletedPrefix, StringComparison.Ordinal))
                {
                    AddUnique(completedConversationIds, entry.key.Substring(CompletedPrefix.Length));
                }
                else if (entry.key.StartsWith(EventPrefix, StringComparison.Ordinal))
                {
                    AddUnique(executedEventIds, entry.key.Substring(EventPrefix.Length));
                }
                else if (entry.key.StartsWith(ChoicePrefix, StringComparison.Ordinal))
                {
                    RestoreChoice(entry);
                }
                else if (entry.key.StartsWith(ReadLinePrefix, StringComparison.Ordinal))
                {
                    AddUnique(
                        readLineIds,
                        entry.key.Substring(ReadLinePrefix.Length));
                }
                else if (entry.key.StartsWith(VariablePrefix, StringComparison.Ordinal))
                {
                    variables.Add(new SaveKeyValue { key = entry.key.Substring(VariablePrefix.Length), value = entry.value });
                }
            }
        }

        private void RestoreChoice(SaveKeyValue entry)
        {
            string value = entry.key.Substring(ChoicePrefix.Length);
            int separator = value.IndexOf('|');
            bool escapedFormat = separator > 0;
            if (!escapedFormat)
            {
                separator = value.IndexOf('.');
            }
            if (separator <= 0 || separator >= value.Length - 1 || !int.TryParse(entry.value, out int choiceIndex))
            {
                return;
            }
            choices.Add(new DialogueChoiceRecord
            {
                conversationId = escapedFormat ? Uri.UnescapeDataString(value.Substring(0, separator)) : value.Substring(0, separator),
                nodeId = escapedFormat ? Uri.UnescapeDataString(value.Substring(separator + 1)) : value.Substring(separator + 1),
                choiceIndex = choiceIndex
            });
        }

        private static void AddList(List<SaveKeyValue> destination, string prefix, List<string> values)
        {
            for (int i = 0; i < values.Count; i++)
            {
                if (!string.IsNullOrEmpty(values[i]))
                {
                    destination.Add(new SaveKeyValue { key = prefix + values[i], value = "1" });
                }
            }
        }

        private static void AddUnique(List<string> list, string value)
        {
            if (!string.IsNullOrEmpty(value) && !list.Contains(value))
            {
                list.Add(value);
            }
        }

        private static string BuildReadLineId(
            string conversationId,
            string nodeId)
        {
            if (string.IsNullOrEmpty(conversationId) ||
                string.IsNullOrEmpty(nodeId))
            {
                return string.Empty;
            }

            return Uri.EscapeDataString(conversationId) + "|" +
                Uri.EscapeDataString(nodeId);
        }

        private static bool IsDialogueData(SaveKeyValue entry)
        {
            return entry != null && !string.IsNullOrEmpty(entry.key) &&
                (entry.key.StartsWith(CompletedPrefix, StringComparison.Ordinal) ||
                 entry.key.StartsWith(EventPrefix, StringComparison.Ordinal) ||
                 entry.key.StartsWith(ChoicePrefix, StringComparison.Ordinal) ||
                 entry.key.StartsWith(ReadLinePrefix, StringComparison.Ordinal) ||
                 entry.key.StartsWith(VariablePrefix, StringComparison.Ordinal));
        }
    }
}
