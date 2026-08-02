using System;
using System.Collections.Generic;
using DiviniumShardana.GameData;
using UnityEngine;

namespace DiviniumShardana.Investigation
{
    [Serializable]
    public sealed class InvestigationClueDefinition
    {
        [SerializeField] private string clueId;
        [SerializeField] private LocalizedGameText displayName =
            new LocalizedGameText();
        [SerializeField] private LocalizedGameText description =
            new LocalizedGameText();
        [SerializeField] private LocalizedGameText source =
            new LocalizedGameText();

        public string ClueId => clueId;
        public LocalizedGameText DisplayName => displayName;
        public LocalizedGameText Description => description;
        public LocalizedGameText Source => source;

        public void Configure(
            string configuredClueId,
            string englishName,
            string italianName,
            string englishDescription,
            string italianDescription,
            string englishSource,
            string italianSource)
        {
            clueId = NormalizeId(configuredClueId);
            displayName.Configure(
                "clue." + clueId + ".name",
                englishName,
                italianName,
                "UI_Investigation");
            description.Configure(
                "clue." + clueId + ".description",
                englishDescription,
                italianDescription,
                "UI_Investigation");
            source.Configure(
                "clue." + clueId + ".source",
                englishSource,
                italianSource,
                "UI_Investigation");
        }

        private void OnValidate()
        {
            clueId = NormalizeId(clueId);
            displayName ??= new LocalizedGameText();
            description ??= new LocalizedGameText();
            source ??= new LocalizedGameText();
        }

        private static string NormalizeId(string value)
        {
            return value?.Trim().ToLowerInvariant().Replace("|", "");
        }
    }

    [Serializable]
    public sealed class InvestigationHypothesisDefinition
    {
        [SerializeField] private string hypothesisId;
        [SerializeField] private LocalizedGameText displayName =
            new LocalizedGameText();
        [SerializeField] private LocalizedGameText statement =
            new LocalizedGameText();
        [SerializeField] private LocalizedGameText resultFeedback =
            new LocalizedGameText();
        [SerializeField] private List<string> requiredClueIds =
            new List<string>();
        [SerializeField] private bool correct;

        public string HypothesisId => hypothesisId;
        public LocalizedGameText DisplayName => displayName;
        public LocalizedGameText Statement => statement;
        public LocalizedGameText ResultFeedback => resultFeedback;
        public IReadOnlyList<string> RequiredClueIds =>
            requiredClueIds;
        public bool Correct => correct;

        public void Configure(
            string configuredHypothesisId,
            string englishName,
            string italianName,
            string englishStatement,
            string italianStatement,
            string englishFeedback,
            string italianFeedback,
            IReadOnlyList<string> configuredRequiredClueIds,
            bool configuredCorrect)
        {
            hypothesisId = NormalizeId(configuredHypothesisId);
            displayName.Configure(
                "hypothesis." + hypothesisId + ".name",
                englishName,
                italianName,
                "UI_Investigation");
            statement.Configure(
                "hypothesis." + hypothesisId + ".statement",
                englishStatement,
                italianStatement,
                "UI_Investigation");
            resultFeedback.Configure(
                "hypothesis." + hypothesisId + ".feedback",
                englishFeedback,
                italianFeedback,
                "UI_Investigation");
            requiredClueIds = NormalizeIds(
                configuredRequiredClueIds);
            correct = configuredCorrect;
        }

        private void OnValidate()
        {
            hypothesisId = NormalizeId(hypothesisId);
            displayName ??= new LocalizedGameText();
            statement ??= new LocalizedGameText();
            resultFeedback ??= new LocalizedGameText();
            requiredClueIds = NormalizeIds(requiredClueIds);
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
                    string id = NormalizeId(source[i]);
                    if (!string.IsNullOrEmpty(id) && known.Add(id))
                    {
                        result.Add(id);
                    }
                }
            }
            return result;
        }

        private static string NormalizeId(string value)
        {
            return value?.Trim().ToLowerInvariant().Replace("|", "");
        }
    }

    [CreateAssetMenu(
        menuName = "DIVINIUM/Investigation/Case",
        fileName = "InvestigationCase")]
    public sealed class InvestigationCaseDefinition : ScriptableObject
    {
        [SerializeField] private string caseId;
        [SerializeField] private LocalizedGameText displayName =
            new LocalizedGameText();
        [SerializeField] private LocalizedGameText description =
            new LocalizedGameText();
        [SerializeField] private List<InvestigationClueDefinition> clues =
            new List<InvestigationClueDefinition>();
        [SerializeField]
        private List<InvestigationHypothesisDefinition> hypotheses =
            new List<InvestigationHypothesisDefinition>();

        [Header("Completion Effects")]
        [SerializeField] private List<string> unlockFlags =
            new List<string>();
        [SerializeField] private string startStorySequenceId;
        [SerializeField] private bool autoSaveOnComplete = true;

        public string CaseId => caseId;
        public LocalizedGameText DisplayName => displayName;
        public LocalizedGameText Description => description;
        public IReadOnlyList<InvestigationClueDefinition> Clues => clues;
        public IReadOnlyList<InvestigationHypothesisDefinition>
            Hypotheses => hypotheses;
        public IReadOnlyList<string> UnlockFlags => unlockFlags;
        public string StartStorySequenceId => startStorySequenceId;
        public bool AutoSaveOnComplete => autoSaveOnComplete;

        public void Configure(
            string configuredCaseId,
            string englishName,
            string italianName,
            string englishDescription,
            string italianDescription,
            IReadOnlyList<InvestigationClueDefinition>
                configuredClues,
            IReadOnlyList<InvestigationHypothesisDefinition>
                configuredHypotheses,
            IReadOnlyList<string> configuredUnlockFlags,
            string configuredStartStorySequenceId = "",
            bool configuredAutoSaveOnComplete = true)
        {
            caseId = NormalizeId(configuredCaseId);
            displayName.Configure(
                "case." + caseId + ".name",
                englishName,
                italianName,
                "UI_Investigation");
            description.Configure(
                "case." + caseId + ".description",
                englishDescription,
                italianDescription,
                "UI_Investigation");
            clues = configuredClues != null
                ? new List<InvestigationClueDefinition>(
                    configuredClues)
                : new List<InvestigationClueDefinition>();
            hypotheses = configuredHypotheses != null
                ? new List<InvestigationHypothesisDefinition>(
                    configuredHypotheses)
                : new List<InvestigationHypothesisDefinition>();
            unlockFlags = NormalizeIds(configuredUnlockFlags);
            startStorySequenceId = NormalizeId(
                configuredStartStorySequenceId);
            autoSaveOnComplete = configuredAutoSaveOnComplete;
        }

        public InvestigationClueDefinition FindClue(string clueId)
        {
            for (int i = 0; i < clues.Count; i++)
            {
                if (clues[i] != null &&
                    string.Equals(
                        clues[i].ClueId,
                        clueId,
                        StringComparison.OrdinalIgnoreCase))
                {
                    return clues[i];
                }
            }
            return null;
        }

        public InvestigationHypothesisDefinition FindHypothesis(
            string hypothesisId)
        {
            for (int i = 0; i < hypotheses.Count; i++)
            {
                if (hypotheses[i] != null &&
                    string.Equals(
                        hypotheses[i].HypothesisId,
                        hypothesisId,
                        StringComparison.OrdinalIgnoreCase))
                {
                    return hypotheses[i];
                }
            }
            return null;
        }

        public bool IsValid(out string error)
        {
            if (string.IsNullOrWhiteSpace(caseId))
            {
                error = "Investigation case ID is empty.";
                return false;
            }
            if (clues == null || clues.Count == 0)
            {
                error = "Investigation case has no clues.";
                return false;
            }
            if (hypotheses == null || hypotheses.Count < 2)
            {
                error = "Investigation case needs at least two hypotheses.";
                return false;
            }

            var clueIds = new HashSet<string>(
                StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < clues.Count; i++)
            {
                InvestigationClueDefinition clue = clues[i];
                if (clue == null ||
                    string.IsNullOrWhiteSpace(clue.ClueId) ||
                    !clueIds.Add(clue.ClueId))
                {
                    error = "Investigation case has an invalid or duplicate clue.";
                    return false;
                }
            }

            int correctCount = 0;
            var hypothesisIds = new HashSet<string>(
                StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < hypotheses.Count; i++)
            {
                InvestigationHypothesisDefinition hypothesis =
                    hypotheses[i];
                if (hypothesis == null ||
                    string.IsNullOrWhiteSpace(hypothesis.HypothesisId) ||
                    !hypothesisIds.Add(hypothesis.HypothesisId))
                {
                    error = "Investigation case has an invalid or duplicate hypothesis.";
                    return false;
                }
                if (hypothesis.Correct)
                {
                    correctCount++;
                }
                for (int clueIndex = 0;
                     clueIndex < hypothesis.RequiredClueIds.Count;
                     clueIndex++)
                {
                    if (!clueIds.Contains(
                            hypothesis.RequiredClueIds[clueIndex]))
                    {
                        error = "Hypothesis '" +
                            hypothesis.HypothesisId +
                            "' references a missing clue.";
                        return false;
                    }
                }
            }
            if (correctCount != 1)
            {
                error = "Investigation case must have exactly one correct hypothesis.";
                return false;
            }
            error = string.Empty;
            return true;
        }

        private void OnValidate()
        {
            caseId = NormalizeId(caseId);
            displayName ??= new LocalizedGameText();
            description ??= new LocalizedGameText();
            clues ??= new List<InvestigationClueDefinition>();
            hypotheses ??=
                new List<InvestigationHypothesisDefinition>();
            unlockFlags = NormalizeIds(unlockFlags);
            startStorySequenceId = NormalizeId(startStorySequenceId);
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
                    string id = NormalizeId(source[i]);
                    if (!string.IsNullOrEmpty(id) && known.Add(id))
                    {
                        result.Add(id);
                    }
                }
            }
            result.Sort(StringComparer.Ordinal);
            return result;
        }

        private static string NormalizeId(string value)
        {
            return value?.Trim().ToLowerInvariant().Replace("|", "");
        }
    }
}
