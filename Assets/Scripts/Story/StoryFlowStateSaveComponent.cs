using System;
using System.Collections.Generic;
using DiviniumShardana.SaveSystem;
using UnityEngine;

namespace DiviniumShardana.Story
{
    [DefaultExecutionOrder(-26)]
    [DisallowMultipleComponent]
    [GameSaveRestoreOrder(GameSaveRestorePhase.Data, 70)]
    public sealed class StoryFlowStateSaveComponent :
        MonoBehaviour,
        IGameSaveParticipant
    {
        private const string Prefix = "story.flow.";
        private const string CurrentChapterKey =
            Prefix + "current_chapter";
        private const string ActiveSequenceKey =
            Prefix + "active_sequence";
        private const string CompletedSequencePrefix =
            Prefix + "completed.";

        [SerializeField] private string currentChapterId;
        [SerializeField] private string activeSequenceId;
        [SerializeField] private List<string> completedSequenceIds =
            new List<string>();

        public string CurrentChapterId => currentChapterId;
        public string ActiveSequenceId => activeSequenceId;
        public IReadOnlyList<string> CompletedSequenceIds =>
            completedSequenceIds;
        public bool HasActiveSequence =>
            !string.IsNullOrEmpty(activeSequenceId);
        public event Action Changed;

        private void Awake()
        {
            NormalizeState();
        }

        public bool BeginSequence(
            string chapterId,
            string sequenceId)
        {
            string normalizedChapter = NormalizeId(chapterId);
            string normalizedSequence = NormalizeId(sequenceId);
            if (string.IsNullOrEmpty(normalizedChapter) ||
                string.IsNullOrEmpty(normalizedSequence) ||
                HasActiveSequence)
            {
                return false;
            }

            currentChapterId = normalizedChapter;
            activeSequenceId = normalizedSequence;
            GameSaveSession.PublishAfterRestore(() => Changed?.Invoke());
            return true;
        }

        public bool CompleteSequence(string sequenceId)
        {
            string normalizedSequence = NormalizeId(sequenceId);
            if (string.IsNullOrEmpty(normalizedSequence) ||
                !string.Equals(
                    activeSequenceId,
                    normalizedSequence,
                    StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            if (!Contains(completedSequenceIds, normalizedSequence))
            {
                completedSequenceIds.Add(normalizedSequence);
                completedSequenceIds.Sort(StringComparer.Ordinal);
            }
            activeSequenceId = string.Empty;
            GameSaveSession.PublishAfterRestore(() => Changed?.Invoke());
            return true;
        }

        public bool CancelActiveSequence(string sequenceId)
        {
            string normalizedSequence = NormalizeId(sequenceId);
            if (!string.Equals(
                    activeSequenceId,
                    normalizedSequence,
                    StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
            activeSequenceId = string.Empty;
            GameSaveSession.PublishAfterRestore(() => Changed?.Invoke());
            return true;
        }

        public bool IsSequenceCompleted(string sequenceId)
        {
            return Contains(completedSequenceIds, sequenceId);
        }

        public void CaptureSave(GameSaveData saveData)
        {
            if (saveData == null)
            {
                return;
            }
            NormalizeState();
            saveData.customData ??= new List<SaveKeyValue>();
            saveData.customData.RemoveAll(
                entry => entry?.key != null &&
                    entry.key.StartsWith(
                        Prefix,
                        StringComparison.Ordinal));
            AddValue(
                saveData.customData,
                CurrentChapterKey,
                currentChapterId);
            AddValue(
                saveData.customData,
                ActiveSequenceKey,
                activeSequenceId);
            for (int i = 0; i < completedSequenceIds.Count; i++)
            {
                saveData.customData.Add(new SaveKeyValue
                {
                    key = CompletedSequencePrefix +
                        completedSequenceIds[i],
                    value = "1"
                });
            }
        }

        public void RestoreSave(GameSaveData saveData)
        {
            currentChapterId = string.Empty;
            activeSequenceId = string.Empty;
            completedSequenceIds = new List<string>();
            if (saveData?.customData != null)
            {
                for (int i = 0; i < saveData.customData.Count; i++)
                {
                    SaveKeyValue entry = saveData.customData[i];
                    if (entry == null ||
                        string.IsNullOrWhiteSpace(entry.key))
                    {
                        continue;
                    }
                    if (entry.key == CurrentChapterKey)
                    {
                        currentChapterId = entry.value;
                    }
                    else if (entry.key == ActiveSequenceKey)
                    {
                        activeSequenceId = entry.value;
                    }
                    else if (entry.value == "1" &&
                        entry.key.StartsWith(
                            CompletedSequencePrefix,
                            StringComparison.Ordinal))
                    {
                        completedSequenceIds.Add(
                            entry.key.Substring(
                                CompletedSequencePrefix.Length));
                    }
                }
            }
            NormalizeState();
            GameSaveSession.PublishAfterRestore(() => Changed?.Invoke());
        }

        private void NormalizeState()
        {
            currentChapterId = NormalizeId(currentChapterId);
            activeSequenceId = NormalizeId(activeSequenceId);
            completedSequenceIds = NormalizeIds(
                completedSequenceIds);
        }

        private static void AddValue(
            List<SaveKeyValue> target,
            string key,
            string value)
        {
            if (!string.IsNullOrEmpty(value))
            {
                target.Add(new SaveKeyValue
                {
                    key = key,
                    value = value
                });
            }
        }

        private static bool Contains(
            IReadOnlyList<string> source,
            string value)
        {
            string normalized = NormalizeId(value);
            if (source == null || string.IsNullOrEmpty(normalized))
            {
                return false;
            }
            for (int i = 0; i < source.Count; i++)
            {
                if (string.Equals(
                        source[i],
                        normalized,
                        StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }

        private static List<string> NormalizeIds(
            IReadOnlyList<string> source)
        {
            var result = new List<string>();
            var known = new HashSet<string>(
                StringComparer.OrdinalIgnoreCase);
            if (source != null)
            {
                for (int i = 0; i < source.Count; i++)
                {
                    string value = NormalizeId(source[i]);
                    if (!string.IsNullOrEmpty(value) &&
                        known.Add(value))
                    {
                        result.Add(value);
                    }
                }
            }
            result.Sort(StringComparer.Ordinal);
            return result;
        }

        private static string NormalizeId(string value)
        {
            return value?.Trim().ToLowerInvariant();
        }

        private void OnValidate()
        {
            NormalizeState();
        }
    }
}
