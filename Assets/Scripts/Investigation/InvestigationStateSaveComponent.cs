using System;
using System.Collections.Generic;
using DiviniumShardana.SaveSystem;
using UnityEngine;

namespace DiviniumShardana.Investigation
{
    [DefaultExecutionOrder(-25)]
    [DisallowMultipleComponent]
    [GameSaveRestoreOrder(GameSaveRestorePhase.Data, 100)]
    public sealed class InvestigationStateSaveComponent :
        MonoBehaviour,
        IGameSaveParticipant
    {
        private const string Prefix = "world.investigation.";
        private const string ClueKey = Prefix + "clue";
        private const string RejectedKey = Prefix + "rejected";
        private const string CompletedCasePrefix = Prefix + "completed.";

        [SerializeField] private List<string> discoveredClues =
            new List<string>();
        [SerializeField] private List<string> rejectedHypotheses =
            new List<string>();
        [SerializeField] private List<string> completedCaseIds =
            new List<string>();

        public IReadOnlyList<string> DiscoveredClues => discoveredClues;
        public IReadOnlyList<string> RejectedHypotheses =>
            rejectedHypotheses;
        public IReadOnlyList<string> CompletedCaseIds =>
            completedCaseIds;
        public event Action Changed;

        private void Awake()
        {
            NormalizeState();
        }

        public bool DiscoverClue(string caseId, string clueId)
        {
            string pair = Pair(caseId, clueId);
            if (string.IsNullOrEmpty(pair) ||
                Contains(discoveredClues, pair))
            {
                return false;
            }
            discoveredClues.Add(pair);
            discoveredClues.Sort(StringComparer.Ordinal);
            Changed?.Invoke();
            return true;
        }

        public bool IsClueDiscovered(string caseId, string clueId)
        {
            return Contains(discoveredClues, Pair(caseId, clueId));
        }

        public bool RejectHypothesis(
            string caseId,
            string hypothesisId)
        {
            string pair = Pair(caseId, hypothesisId);
            if (string.IsNullOrEmpty(pair) ||
                Contains(rejectedHypotheses, pair))
            {
                return false;
            }
            rejectedHypotheses.Add(pair);
            rejectedHypotheses.Sort(StringComparer.Ordinal);
            Changed?.Invoke();
            return true;
        }

        public bool IsHypothesisRejected(
            string caseId,
            string hypothesisId)
        {
            return Contains(
                rejectedHypotheses,
                Pair(caseId, hypothesisId));
        }

        public bool CompleteCase(string caseId)
        {
            string normalized = NormalizeId(caseId);
            if (string.IsNullOrEmpty(normalized) ||
                Contains(completedCaseIds, normalized))
            {
                return false;
            }
            completedCaseIds.Add(normalized);
            completedCaseIds.Sort(StringComparer.Ordinal);
            Changed?.Invoke();
            return true;
        }

        public bool IsCaseCompleted(string caseId)
        {
            return Contains(completedCaseIds, NormalizeId(caseId));
        }

        public void ResetCase(string caseId)
        {
            string normalized = NormalizeId(caseId);
            string prefix = normalized + "|";
            bool changed = discoveredClues.RemoveAll(
                    value => value.StartsWith(
                        prefix,
                        StringComparison.OrdinalIgnoreCase)) > 0;
            changed |= rejectedHypotheses.RemoveAll(
                    value => value.StartsWith(
                        prefix,
                        StringComparison.OrdinalIgnoreCase)) > 0;
            changed |= completedCaseIds.RemoveAll(
                    value => string.Equals(
                        value,
                        normalized,
                        StringComparison.OrdinalIgnoreCase)) > 0;
            if (changed)
            {
                Changed?.Invoke();
            }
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
            AddRepeatedValues(
                saveData.customData,
                ClueKey,
                discoveredClues);
            AddRepeatedValues(
                saveData.customData,
                RejectedKey,
                rejectedHypotheses);
            for (int i = 0; i < completedCaseIds.Count; i++)
            {
                saveData.customData.Add(new SaveKeyValue
                {
                    key = CompletedCasePrefix + completedCaseIds[i],
                    value = "1"
                });
            }
        }

        public void RestoreSave(GameSaveData saveData)
        {
            discoveredClues = new List<string>();
            rejectedHypotheses = new List<string>();
            completedCaseIds = new List<string>();
            if (saveData?.customData != null)
            {
                for (int i = 0; i < saveData.customData.Count; i++)
                {
                    SaveKeyValue entry = saveData.customData[i];
                    if (entry == null)
                    {
                        continue;
                    }
                    if (entry.key == ClueKey)
                    {
                        discoveredClues.Add(NormalizePair(entry.value));
                    }
                    else if (entry.key == RejectedKey)
                    {
                        rejectedHypotheses.Add(
                            NormalizePair(entry.value));
                    }
                    else if (entry.value == "1" &&
                        entry.key != null &&
                        entry.key.StartsWith(
                            CompletedCasePrefix,
                            StringComparison.Ordinal))
                    {
                        completedCaseIds.Add(
                            entry.key.Substring(
                                CompletedCasePrefix.Length));
                    }
                }
            }
            NormalizeState();
            GameSaveSession.PublishAfterRestore(() => Changed?.Invoke());
        }

        private void NormalizeState()
        {
            discoveredClues = NormalizePairs(discoveredClues);
            rejectedHypotheses = NormalizePairs(
                rejectedHypotheses);
            completedCaseIds = NormalizeIds(completedCaseIds);
        }

        private static void AddRepeatedValues(
            List<SaveKeyValue> target,
            string key,
            IReadOnlyList<string> values)
        {
            for (int i = 0; i < values.Count; i++)
            {
                target.Add(new SaveKeyValue
                {
                    key = key,
                    value = values[i]
                });
            }
        }

        private static string Pair(string first, string second)
        {
            string normalizedFirst = NormalizeId(first);
            string normalizedSecond = NormalizeId(second);
            return string.IsNullOrEmpty(normalizedFirst) ||
                string.IsNullOrEmpty(normalizedSecond)
                    ? string.Empty
                    : normalizedFirst + "|" + normalizedSecond;
        }

        private static string NormalizePair(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return string.Empty;
            }
            string[] parts = value.Split('|');
            return parts.Length == 2
                ? Pair(parts[0], parts[1])
                : string.Empty;
        }

        private static List<string> NormalizePairs(
            IReadOnlyList<string> source)
        {
            var normalized = new List<string>();
            var known = new HashSet<string>(
                StringComparer.OrdinalIgnoreCase);
            if (source != null)
            {
                for (int i = 0; i < source.Count; i++)
                {
                    string value = NormalizePair(source[i]);
                    if (!string.IsNullOrEmpty(value) && known.Add(value))
                    {
                        normalized.Add(value);
                    }
                }
            }
            normalized.Sort(StringComparer.Ordinal);
            return normalized;
        }

        private static List<string> NormalizeIds(
            IReadOnlyList<string> source)
        {
            var normalized = new List<string>();
            var known = new HashSet<string>(
                StringComparer.OrdinalIgnoreCase);
            if (source != null)
            {
                for (int i = 0; i < source.Count; i++)
                {
                    string value = NormalizeId(source[i]);
                    if (!string.IsNullOrEmpty(value) && known.Add(value))
                    {
                        normalized.Add(value);
                    }
                }
            }
            normalized.Sort(StringComparer.Ordinal);
            return normalized;
        }

        private static bool Contains(
            IReadOnlyList<string> source,
            string value)
        {
            if (source == null || string.IsNullOrEmpty(value))
            {
                return false;
            }
            for (int i = 0; i < source.Count; i++)
            {
                if (string.Equals(
                        source[i],
                        value,
                        StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }

        private static string NormalizeId(string value)
        {
            return value?.Trim().ToLowerInvariant().Replace("|", "");
        }

        private void OnValidate()
        {
            NormalizeState();
        }
    }
}
