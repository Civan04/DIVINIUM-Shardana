using System;
using System.Collections.Generic;
using DiviniumShardana.SaveSystem;
using UnityEngine;

namespace DiviniumShardana.Puzzles
{
    [Serializable]
    public sealed class PuzzleMechanismStateRecord
    {
        public string puzzleId;
        public string mechanismId;
        public int value;
    }

    [Serializable]
    public sealed class PuzzleCounterStateRecord
    {
        public string puzzleId;
        public int value;
    }

    [DefaultExecutionOrder(-25)]
    [DisallowMultipleComponent]
    [GameSaveRestoreOrder(GameSaveRestorePhase.Data, 90)]
    public sealed class PuzzleStateSaveComponent :
        MonoBehaviour,
        IGameSaveParticipant
    {
        private const string Prefix = "world.puzzle.";
        private const string SolvedPrefix = Prefix + "solved.";
        private const string MechanismKey = Prefix + "mechanism";
        private const string AttemptsPrefix = Prefix + "attempts.";
        private const string SequencePrefix = Prefix + "sequence.";

        [SerializeField] private List<string> solvedPuzzleIds =
            new List<string>();
        [SerializeField] private List<PuzzleMechanismStateRecord>
            mechanismStates = new List<PuzzleMechanismStateRecord>();
        [SerializeField] private List<PuzzleCounterStateRecord>
            attemptCounts = new List<PuzzleCounterStateRecord>();
        [SerializeField] private List<PuzzleCounterStateRecord>
            sequenceProgress = new List<PuzzleCounterStateRecord>();

        public IReadOnlyList<string> SolvedPuzzleIds => solvedPuzzleIds;
        public IReadOnlyList<PuzzleMechanismStateRecord>
            MechanismStates => mechanismStates;
        public event Action Changed;

        private void Awake()
        {
            NormalizeState();
        }

        public bool IsPuzzleSolved(string puzzleId)
        {
            return Contains(solvedPuzzleIds, NormalizeId(puzzleId));
        }

        public bool MarkPuzzleSolved(string puzzleId)
        {
            string normalized = NormalizeId(puzzleId);
            if (string.IsNullOrEmpty(normalized) ||
                Contains(solvedPuzzleIds, normalized))
            {
                return false;
            }
            solvedPuzzleIds.Add(normalized);
            solvedPuzzleIds.Sort(StringComparer.Ordinal);
            GameSaveSession.PublishAfterRestore(() => Changed?.Invoke());
            return true;
        }

        public int GetMechanismState(
            string puzzleId,
            string mechanismId,
            int fallback)
        {
            PuzzleMechanismStateRecord record = FindMechanism(
                puzzleId,
                mechanismId);
            return record != null ? record.value : fallback;
        }

        public void SetMechanismState(
            string puzzleId,
            string mechanismId,
            int value)
        {
            string normalizedPuzzle = NormalizeId(puzzleId);
            string normalizedMechanism = NormalizeId(mechanismId);
            if (string.IsNullOrEmpty(normalizedPuzzle) ||
                string.IsNullOrEmpty(normalizedMechanism))
            {
                return;
            }
            PuzzleMechanismStateRecord record = FindMechanism(
                normalizedPuzzle,
                normalizedMechanism);
            if (record != null && record.value == value)
            {
                return;
            }
            if (record == null)
            {
                record = new PuzzleMechanismStateRecord
                {
                    puzzleId = normalizedPuzzle,
                    mechanismId = normalizedMechanism
                };
                mechanismStates.Add(record);
            }
            record.value = value;
            SortMechanisms();
            GameSaveSession.PublishAfterRestore(() => Changed?.Invoke());
        }

        public int GetAttemptCount(string puzzleId)
        {
            return FindCounter(attemptCounts, puzzleId)?.value ?? 0;
        }

        public int RecordAttempt(string puzzleId)
        {
            PuzzleCounterStateRecord record = GetOrCreateCounter(
                attemptCounts,
                puzzleId);
            if (record == null)
            {
                return 0;
            }
            record.value++;
            GameSaveSession.PublishAfterRestore(() => Changed?.Invoke());
            return record.value;
        }

        public int GetSequenceProgress(string puzzleId)
        {
            return FindCounter(sequenceProgress, puzzleId)?.value ?? 0;
        }

        public void SetSequenceProgress(string puzzleId, int value)
        {
            PuzzleCounterStateRecord record = GetOrCreateCounter(
                sequenceProgress,
                puzzleId);
            if (record == null || record.value == Mathf.Max(0, value))
            {
                return;
            }
            record.value = Mathf.Max(0, value);
            GameSaveSession.PublishAfterRestore(() => Changed?.Invoke());
        }

        public void ResetPuzzle(string puzzleId)
        {
            string normalized = NormalizeId(puzzleId);
            bool changed = solvedPuzzleIds.RemoveAll(
                    value => string.Equals(
                        value,
                        normalized,
                        StringComparison.OrdinalIgnoreCase)) > 0;
            changed |= mechanismStates.RemoveAll(
                    record => record != null &&
                        string.Equals(
                            record.puzzleId,
                            normalized,
                            StringComparison.OrdinalIgnoreCase)) > 0;
            changed |= attemptCounts.RemoveAll(
                    record => record != null &&
                        string.Equals(
                            record.puzzleId,
                            normalized,
                            StringComparison.OrdinalIgnoreCase)) > 0;
            changed |= sequenceProgress.RemoveAll(
                    record => record != null &&
                        string.Equals(
                            record.puzzleId,
                            normalized,
                            StringComparison.OrdinalIgnoreCase)) > 0;
            if (changed)
            {
                GameSaveSession.PublishAfterRestore(() => Changed?.Invoke());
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
            for (int i = 0; i < solvedPuzzleIds.Count; i++)
            {
                saveData.customData.Add(new SaveKeyValue
                {
                    key = SolvedPrefix + solvedPuzzleIds[i],
                    value = "1"
                });
            }
            for (int i = 0; i < mechanismStates.Count; i++)
            {
                PuzzleMechanismStateRecord record = mechanismStates[i];
                saveData.customData.Add(new SaveKeyValue
                {
                    key = MechanismKey,
                    value = record.puzzleId + "|" +
                        record.mechanismId + "|" + record.value
                });
            }
            AddCounters(
                saveData.customData,
                AttemptsPrefix,
                attemptCounts);
            AddCounters(
                saveData.customData,
                SequencePrefix,
                sequenceProgress);
        }

        public void RestoreSave(GameSaveData saveData)
        {
            solvedPuzzleIds = new List<string>();
            mechanismStates = new List<PuzzleMechanismStateRecord>();
            attemptCounts = new List<PuzzleCounterStateRecord>();
            sequenceProgress = new List<PuzzleCounterStateRecord>();
            if (saveData?.customData != null)
            {
                for (int i = 0; i < saveData.customData.Count; i++)
                {
                    SaveKeyValue entry = saveData.customData[i];
                    if (entry?.key == null)
                    {
                        continue;
                    }
                    if (entry.value == "1" &&
                        entry.key.StartsWith(
                            SolvedPrefix,
                            StringComparison.Ordinal))
                    {
                        solvedPuzzleIds.Add(entry.key.Substring(
                            SolvedPrefix.Length));
                    }
                    else if (entry.key == MechanismKey)
                    {
                        TryRestoreMechanism(entry.value);
                    }
                    else if (entry.key.StartsWith(
                        AttemptsPrefix,
                        StringComparison.Ordinal))
                    {
                        TryRestoreCounter(
                            attemptCounts,
                            entry.key.Substring(AttemptsPrefix.Length),
                            entry.value);
                    }
                    else if (entry.key.StartsWith(
                        SequencePrefix,
                        StringComparison.Ordinal))
                    {
                        TryRestoreCounter(
                            sequenceProgress,
                            entry.key.Substring(SequencePrefix.Length),
                            entry.value);
                    }
                }
            }
            NormalizeState();
            GameSaveSession.PublishAfterRestore(() => Changed?.Invoke());
        }

        private PuzzleMechanismStateRecord FindMechanism(
            string puzzleId,
            string mechanismId)
        {
            string normalizedPuzzle = NormalizeId(puzzleId);
            string normalizedMechanism = NormalizeId(mechanismId);
            for (int i = 0; i < mechanismStates.Count; i++)
            {
                PuzzleMechanismStateRecord record = mechanismStates[i];
                if (record != null &&
                    string.Equals(
                        record.puzzleId,
                        normalizedPuzzle,
                        StringComparison.OrdinalIgnoreCase) &&
                    string.Equals(
                        record.mechanismId,
                        normalizedMechanism,
                        StringComparison.OrdinalIgnoreCase))
                {
                    return record;
                }
            }
            return null;
        }

        private static PuzzleCounterStateRecord FindCounter(
            IReadOnlyList<PuzzleCounterStateRecord> source,
            string puzzleId)
        {
            string normalized = NormalizeId(puzzleId);
            for (int i = 0; i < source.Count; i++)
            {
                PuzzleCounterStateRecord record = source[i];
                if (record != null &&
                    string.Equals(
                        record.puzzleId,
                        normalized,
                        StringComparison.OrdinalIgnoreCase))
                {
                    return record;
                }
            }
            return null;
        }

        private static PuzzleCounterStateRecord GetOrCreateCounter(
            List<PuzzleCounterStateRecord> target,
            string puzzleId)
        {
            string normalized = NormalizeId(puzzleId);
            if (string.IsNullOrEmpty(normalized))
            {
                return null;
            }
            PuzzleCounterStateRecord record = FindCounter(
                target,
                normalized);
            if (record == null)
            {
                record = new PuzzleCounterStateRecord
                {
                    puzzleId = normalized
                };
                target.Add(record);
                target.Sort((left, right) => string.CompareOrdinal(
                    left.puzzleId,
                    right.puzzleId));
            }
            return record;
        }

        private void TryRestoreMechanism(string value)
        {
            string[] parts = value?.Split('|');
            if (parts?.Length != 3 ||
                !int.TryParse(parts[2], out int parsedValue))
            {
                return;
            }
            mechanismStates.Add(new PuzzleMechanismStateRecord
            {
                puzzleId = NormalizeId(parts[0]),
                mechanismId = NormalizeId(parts[1]),
                value = parsedValue
            });
        }

        private static void TryRestoreCounter(
            List<PuzzleCounterStateRecord> target,
            string puzzleId,
            string value)
        {
            if (!int.TryParse(value, out int parsedValue))
            {
                return;
            }
            target.Add(new PuzzleCounterStateRecord
            {
                puzzleId = NormalizeId(puzzleId),
                value = Mathf.Max(0, parsedValue)
            });
        }

        private static void AddCounters(
            List<SaveKeyValue> target,
            string prefix,
            IReadOnlyList<PuzzleCounterStateRecord> counters)
        {
            for (int i = 0; i < counters.Count; i++)
            {
                PuzzleCounterStateRecord record = counters[i];
                target.Add(new SaveKeyValue
                {
                    key = prefix + record.puzzleId,
                    value = record.value.ToString()
                });
            }
        }

        private void NormalizeState()
        {
            solvedPuzzleIds = NormalizeIds(solvedPuzzleIds);
            NormalizeMechanisms();
            attemptCounts = NormalizeCounters(attemptCounts);
            sequenceProgress = NormalizeCounters(sequenceProgress);
        }

        private void NormalizeMechanisms()
        {
            mechanismStates ??= new List<PuzzleMechanismStateRecord>();
            var known = new HashSet<string>(
                StringComparer.OrdinalIgnoreCase);
            for (int i = mechanismStates.Count - 1; i >= 0; i--)
            {
                PuzzleMechanismStateRecord record = mechanismStates[i];
                if (record == null)
                {
                    mechanismStates.RemoveAt(i);
                    continue;
                }
                record.puzzleId = NormalizeId(record.puzzleId);
                record.mechanismId = NormalizeId(record.mechanismId);
                string key = record.puzzleId + "|" +
                    record.mechanismId;
                if (string.IsNullOrEmpty(record.puzzleId) ||
                    string.IsNullOrEmpty(record.mechanismId) ||
                    !known.Add(key))
                {
                    mechanismStates.RemoveAt(i);
                }
            }
            SortMechanisms();
        }

        private void SortMechanisms()
        {
            mechanismStates.Sort((left, right) =>
            {
                int result = string.CompareOrdinal(
                    left.puzzleId,
                    right.puzzleId);
                return result != 0
                    ? result
                    : string.CompareOrdinal(
                        left.mechanismId,
                        right.mechanismId);
            });
        }

        private static List<PuzzleCounterStateRecord>
            NormalizeCounters(
                IReadOnlyList<PuzzleCounterStateRecord> source)
        {
            var result = new List<PuzzleCounterStateRecord>();
            var known = new HashSet<string>(
                StringComparer.OrdinalIgnoreCase);
            if (source != null)
            {
                for (int i = 0; i < source.Count; i++)
                {
                    PuzzleCounterStateRecord record = source[i];
                    string id = NormalizeId(record?.puzzleId);
                    if (record != null &&
                        !string.IsNullOrEmpty(id) &&
                        known.Add(id))
                    {
                        record.puzzleId = id;
                        record.value = Mathf.Max(0, record.value);
                        result.Add(record);
                    }
                }
            }
            result.Sort((left, right) => string.CompareOrdinal(
                left.puzzleId,
                right.puzzleId));
            return result;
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

        private static bool Contains(
            IReadOnlyList<string> source,
            string value)
        {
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
