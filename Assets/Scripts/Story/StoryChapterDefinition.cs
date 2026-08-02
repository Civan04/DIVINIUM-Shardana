using System;
using System.Collections.Generic;
using DiviniumShardana.GameData;
using UnityEngine;

namespace DiviniumShardana.Story
{
    [CreateAssetMenu(
        menuName = "DIVINIUM/Story/Chapter",
        fileName = "StoryChapter")]
    public sealed class StoryChapterDefinition : ScriptableObject
    {
        [SerializeField] private string chapterId;
        [SerializeField, Min(1)] private int chapterNumber = 1;
        [SerializeField] private LocalizedGameText displayName =
            new LocalizedGameText();
        [SerializeField] private LocalizedGameText description =
            new LocalizedGameText();
        [SerializeField] private List<StorySequenceDefinition> sequences =
            new List<StorySequenceDefinition>();

        public string ChapterId => chapterId;
        public int ChapterNumber => chapterNumber;
        public LocalizedGameText DisplayName => displayName;
        public LocalizedGameText Description => description;
        public IReadOnlyList<StorySequenceDefinition> Sequences =>
            sequences;

        public void Configure(
            string configuredChapterId,
            int configuredChapterNumber,
            LocalizedGameText configuredDisplayName,
            LocalizedGameText configuredDescription,
            IReadOnlyList<StorySequenceDefinition>
                configuredSequences)
        {
            chapterId = NormalizeId(configuredChapterId);
            chapterNumber = Mathf.Max(1, configuredChapterNumber);
            displayName = configuredDisplayName ??
                new LocalizedGameText();
            description = configuredDescription ??
                new LocalizedGameText();
            sequences = configuredSequences != null
                ? new List<StorySequenceDefinition>(
                    configuredSequences)
                : new List<StorySequenceDefinition>();
        }

        public StorySequenceDefinition FindSequence(string sequenceId)
        {
            if (string.IsNullOrWhiteSpace(sequenceId))
            {
                return null;
            }
            for (int i = 0; i < sequences.Count; i++)
            {
                StorySequenceDefinition sequence = sequences[i];
                if (sequence != null &&
                    string.Equals(
                        sequence.SequenceId,
                        sequenceId,
                        StringComparison.OrdinalIgnoreCase))
                {
                    return sequence;
                }
            }
            return null;
        }

        public bool IsValid(out string error)
        {
            if (string.IsNullOrWhiteSpace(chapterId))
            {
                error = "Story chapter ID is empty.";
                return false;
            }
            var known = new HashSet<string>(
                StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < sequences.Count; i++)
            {
                StorySequenceDefinition sequence = sequences[i];
                if (sequence == null)
                {
                    error = "Story chapter contains an empty sequence.";
                    return false;
                }
                if (!sequence.IsValid(out error))
                {
                    return false;
                }
                if (!known.Add(sequence.SequenceId))
                {
                    error = "Duplicate story sequence ID: " +
                        sequence.SequenceId;
                    return false;
                }
            }
            error = string.Empty;
            return true;
        }

        private static string NormalizeId(string value)
        {
            return value?.Trim().ToLowerInvariant();
        }

        private void OnValidate()
        {
            chapterId = NormalizeId(chapterId);
            chapterNumber = Mathf.Max(1, chapterNumber);
            displayName ??= new LocalizedGameText();
            description ??= new LocalizedGameText();
            sequences ??= new List<StorySequenceDefinition>();
        }
    }
}
