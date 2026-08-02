using System;
using System.Collections.Generic;
using DiviniumShardana.GameData;
using UnityEngine;

namespace DiviniumShardana.Puzzles
{
    public enum PuzzleSolutionMode
    {
        StateConfiguration,
        OrderedSequence
    }

    [Serializable]
    public sealed class PuzzleMechanismDefinition
    {
        [SerializeField] private string mechanismId;
        [SerializeField] private LocalizedGameText displayName =
            new LocalizedGameText();
        [SerializeField] private int minimumValue;
        [SerializeField] private int maximumValue = 1;
        [SerializeField] private int initialValue;
        [SerializeField] private int solutionValue = 1;

        public string MechanismId => mechanismId;
        public LocalizedGameText DisplayName => displayName;
        public int MinimumValue => minimumValue;
        public int MaximumValue => maximumValue;
        public int InitialValue => initialValue;
        public int SolutionValue => solutionValue;

        public void Configure(
            string configuredMechanismId,
            string englishName,
            string italianName,
            int configuredMinimumValue,
            int configuredMaximumValue,
            int configuredInitialValue,
            int configuredSolutionValue)
        {
            mechanismId = NormalizeId(configuredMechanismId);
            displayName.Configure(
                "mechanism." + mechanismId + ".name",
                englishName,
                italianName,
                "UI_Puzzle");
            minimumValue = configuredMinimumValue;
            maximumValue = Mathf.Max(
                minimumValue,
                configuredMaximumValue);
            initialValue = Mathf.Clamp(
                configuredInitialValue,
                minimumValue,
                maximumValue);
            solutionValue = Mathf.Clamp(
                configuredSolutionValue,
                minimumValue,
                maximumValue);
        }

        private void OnValidate()
        {
            mechanismId = NormalizeId(mechanismId);
            displayName ??= new LocalizedGameText();
            maximumValue = Mathf.Max(minimumValue, maximumValue);
            initialValue = Mathf.Clamp(
                initialValue,
                minimumValue,
                maximumValue);
            solutionValue = Mathf.Clamp(
                solutionValue,
                minimumValue,
                maximumValue);
        }

        private static string NormalizeId(string value)
        {
            return value?.Trim().ToLowerInvariant().Replace("|", "");
        }
    }

    [CreateAssetMenu(
        menuName = "DIVINIUM/Puzzles/Puzzle",
        fileName = "Puzzle")]
    public sealed class PuzzleDefinition : ScriptableObject
    {
        [SerializeField] private string puzzleId;
        [SerializeField] private LocalizedGameText displayName =
            new LocalizedGameText();
        [SerializeField] private LocalizedGameText description =
            new LocalizedGameText();
        [SerializeField] private PuzzleSolutionMode solutionMode;
        [SerializeField] private List<PuzzleMechanismDefinition>
            mechanisms = new List<PuzzleMechanismDefinition>();
        [SerializeField] private List<string> orderedSequence =
            new List<string>();
        [SerializeField] private bool resetSequenceOnMistake = true;
        [SerializeField] private bool persistPartialProgress = true;
        [SerializeField] private LocalizedGameText successFeedback =
            new LocalizedGameText();
        [SerializeField] private LocalizedGameText mistakeFeedback =
            new LocalizedGameText();

        [Header("Completion Effects")]
        [SerializeField] private List<string> unlockFlags =
            new List<string>();
        [SerializeField] private string startStorySequenceId;
        [SerializeField] private bool autoSaveOnComplete = true;

        public string PuzzleId => puzzleId;
        public LocalizedGameText DisplayName => displayName;
        public LocalizedGameText Description => description;
        public PuzzleSolutionMode SolutionMode => solutionMode;
        public IReadOnlyList<PuzzleMechanismDefinition> Mechanisms =>
            mechanisms;
        public IReadOnlyList<string> OrderedSequence => orderedSequence;
        public bool ResetSequenceOnMistake => resetSequenceOnMistake;
        public bool PersistPartialProgress => persistPartialProgress;
        public LocalizedGameText SuccessFeedback => successFeedback;
        public LocalizedGameText MistakeFeedback => mistakeFeedback;
        public IReadOnlyList<string> UnlockFlags => unlockFlags;
        public string StartStorySequenceId => startStorySequenceId;
        public bool AutoSaveOnComplete => autoSaveOnComplete;

        public void Configure(
            string configuredPuzzleId,
            string englishName,
            string italianName,
            string englishDescription,
            string italianDescription,
            PuzzleSolutionMode configuredSolutionMode,
            IReadOnlyList<PuzzleMechanismDefinition>
                configuredMechanisms,
            IReadOnlyList<string> configuredOrderedSequence,
            bool configuredResetSequenceOnMistake,
            bool configuredPersistPartialProgress,
            string englishSuccessFeedback,
            string italianSuccessFeedback,
            string englishMistakeFeedback,
            string italianMistakeFeedback,
            IReadOnlyList<string> configuredUnlockFlags,
            string configuredStartStorySequenceId = "",
            bool configuredAutoSaveOnComplete = true)
        {
            puzzleId = NormalizeId(configuredPuzzleId);
            displayName.Configure(
                "puzzle." + puzzleId + ".name",
                englishName,
                italianName,
                "UI_Puzzle");
            description.Configure(
                "puzzle." + puzzleId + ".description",
                englishDescription,
                italianDescription,
                "UI_Puzzle");
            solutionMode = configuredSolutionMode;
            mechanisms = configuredMechanisms != null
                ? new List<PuzzleMechanismDefinition>(
                    configuredMechanisms)
                : new List<PuzzleMechanismDefinition>();
            orderedSequence = NormalizeIds(
                configuredOrderedSequence,
                false);
            resetSequenceOnMistake =
                configuredResetSequenceOnMistake;
            persistPartialProgress =
                configuredPersistPartialProgress;
            successFeedback.Configure(
                "puzzle." + puzzleId + ".success",
                englishSuccessFeedback,
                italianSuccessFeedback,
                "UI_Puzzle");
            mistakeFeedback.Configure(
                "puzzle." + puzzleId + ".mistake",
                englishMistakeFeedback,
                italianMistakeFeedback,
                "UI_Puzzle");
            unlockFlags = NormalizeIds(configuredUnlockFlags, true);
            startStorySequenceId = NormalizeId(
                configuredStartStorySequenceId);
            autoSaveOnComplete = configuredAutoSaveOnComplete;
        }

        public PuzzleMechanismDefinition FindMechanism(
            string mechanismId)
        {
            for (int i = 0; i < mechanisms.Count; i++)
            {
                PuzzleMechanismDefinition mechanism = mechanisms[i];
                if (mechanism != null &&
                    string.Equals(
                        mechanism.MechanismId,
                        mechanismId,
                        StringComparison.OrdinalIgnoreCase))
                {
                    return mechanism;
                }
            }
            return null;
        }

        public bool IsValid(out string error)
        {
            if (string.IsNullOrWhiteSpace(puzzleId))
            {
                error = "Puzzle ID is empty.";
                return false;
            }
            if (mechanisms == null || mechanisms.Count == 0)
            {
                error = "Puzzle has no mechanisms.";
                return false;
            }
            var ids = new HashSet<string>(
                StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < mechanisms.Count; i++)
            {
                PuzzleMechanismDefinition mechanism = mechanisms[i];
                if (mechanism == null ||
                    string.IsNullOrWhiteSpace(mechanism.MechanismId) ||
                    !ids.Add(mechanism.MechanismId))
                {
                    error = "Puzzle has an invalid or duplicate mechanism.";
                    return false;
                }
            }
            if (solutionMode == PuzzleSolutionMode.OrderedSequence)
            {
                if (orderedSequence == null ||
                    orderedSequence.Count == 0)
                {
                    error = "Ordered puzzle has no input sequence.";
                    return false;
                }
                for (int i = 0; i < orderedSequence.Count; i++)
                {
                    if (!ids.Contains(orderedSequence[i]))
                    {
                        error = "Ordered puzzle references a missing mechanism.";
                        return false;
                    }
                }
            }
            error = string.Empty;
            return true;
        }

        private void OnValidate()
        {
            puzzleId = NormalizeId(puzzleId);
            displayName ??= new LocalizedGameText();
            description ??= new LocalizedGameText();
            mechanisms ??= new List<PuzzleMechanismDefinition>();
            orderedSequence = NormalizeIds(orderedSequence, false);
            successFeedback ??= new LocalizedGameText();
            mistakeFeedback ??= new LocalizedGameText();
            unlockFlags = NormalizeIds(unlockFlags, true);
            startStorySequenceId = NormalizeId(startStorySequenceId);
        }

        private static List<string> NormalizeIds(
            IReadOnlyList<string> source,
            bool unique)
        {
            var result = new List<string>();
            var known = new HashSet<string>(
                StringComparer.OrdinalIgnoreCase);
            if (source != null)
            {
                for (int i = 0; i < source.Count; i++)
                {
                    string id = NormalizeId(source[i]);
                    if (!string.IsNullOrEmpty(id) &&
                        (!unique || known.Add(id)))
                    {
                        result.Add(id);
                    }
                }
            }
            if (unique)
            {
                result.Sort(StringComparer.Ordinal);
            }
            return result;
        }

        private static string NormalizeId(string value)
        {
            return value?.Trim().ToLowerInvariant().Replace("|", "");
        }
    }
}
