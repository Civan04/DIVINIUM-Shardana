using System;
using System.Collections.Generic;
using DiviniumShardana.Audio;
using DiviniumShardana.GameData;
using DiviniumShardana.Quests;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Story;
using UnityEngine;

namespace DiviniumShardana.Puzzles
{
    public enum PuzzleInteractionStatus
    {
        Unavailable,
        Adjusted,
        SequenceAdvanced,
        Mistake,
        Solved,
        AlreadySolved
    }

    public readonly struct PuzzleInteractionResult
    {
        public PuzzleInteractionResult(
            PuzzleInteractionStatus status,
            string message,
            string mechanismId,
            int value,
            int sequenceProgress)
        {
            Status = status;
            Message = message;
            MechanismId = mechanismId;
            Value = value;
            SequenceProgress = sequenceProgress;
        }

        public PuzzleInteractionStatus Status { get; }
        public string Message { get; }
        public string MechanismId { get; }
        public int Value { get; }
        public int SequenceProgress { get; }
    }

    [DisallowMultipleComponent]
    public sealed class WorldPuzzleController : MonoBehaviour
    {
        [SerializeField] private PuzzleDefinition definition;
        [SerializeField] private PuzzleStateSaveComponent state;
        [SerializeField] private GameProgressSaveComponent progress;
        [SerializeField] private QuestLogSaveComponent quests;
        [SerializeField] private GameSaveSession saveSession;
        [SerializeField] private List<PuzzleMechanismInteractable>
            mechanisms = new List<PuzzleMechanismInteractable>();
        [SerializeField] private GameObject unsolvedVisual;
        [SerializeField] private GameObject solvedVisual;
        [SerializeField] private Collider[] blockingColliders =
            Array.Empty<Collider>();

        private readonly Dictionary<string, int> transientStates =
            new Dictionary<string, int>(
                StringComparer.OrdinalIgnoreCase);
        private int transientSequenceProgress;
        private bool handlingStateChange;

        public PuzzleDefinition Definition => definition;
        public PuzzleStateSaveComponent State => state;
        public bool IsSolved => definition != null &&
            (ResolveState()?.IsPuzzleSolved(definition.PuzzleId) == true ||
             transientStates.ContainsKey("__solved"));
        public PuzzleInteractionResult LastResult { get; private set; }
        public IReadOnlyList<PuzzleMechanismInteractable> Mechanisms =>
            mechanisms;
        public event Action<PuzzleInteractionResult> InteractionApplied;
        public event Action Solved;

        private void Awake()
        {
            ResolveSceneReferences();
            SubscribeToState();
            BindMechanisms();
            RefreshState();
        }

        private void OnDestroy()
        {
            if (state != null)
            {
                state.Changed -= HandleStateChanged;
            }
        }

        public void Configure(
            PuzzleDefinition configuredDefinition,
            PuzzleStateSaveComponent configuredState,
            GameProgressSaveComponent configuredProgress,
            QuestLogSaveComponent configuredQuests,
            GameSaveSession configuredSaveSession,
            IReadOnlyList<PuzzleMechanismInteractable>
                configuredMechanisms,
            GameObject configuredUnsolvedVisual,
            GameObject configuredSolvedVisual,
            Collider[] configuredBlockingColliders)
        {
            if (state != null)
            {
                state.Changed -= HandleStateChanged;
            }
            definition = configuredDefinition;
            state = configuredState;
            progress = configuredProgress;
            quests = configuredQuests;
            saveSession = configuredSaveSession;
            mechanisms = configuredMechanisms != null
                ? new List<PuzzleMechanismInteractable>(
                    configuredMechanisms)
                : new List<PuzzleMechanismInteractable>();
            unsolvedVisual = configuredUnsolvedVisual;
            solvedVisual = configuredSolvedVisual;
            blockingColliders = configuredBlockingColliders ??
                Array.Empty<Collider>();
            transientStates.Clear();
            transientSequenceProgress = 0;
            SubscribeToState();
            BindMechanisms();
            RefreshState();
        }

        public int GetMechanismValue(string mechanismId)
        {
            PuzzleMechanismDefinition mechanism =
                definition?.FindMechanism(mechanismId);
            if (mechanism == null)
            {
                return 0;
            }
            if (definition.PersistPartialProgress && state != null)
            {
                return Mathf.Clamp(
                    state.GetMechanismState(
                        definition.PuzzleId,
                        mechanism.MechanismId,
                        mechanism.InitialValue),
                    mechanism.MinimumValue,
                    mechanism.MaximumValue);
            }
            return transientStates.TryGetValue(
                mechanism.MechanismId,
                out int value)
                    ? value
                    : mechanism.InitialValue;
        }

        public int GetSequenceProgress()
        {
            if (definition == null)
            {
                return 0;
            }
            return definition.PersistPartialProgress && state != null
                ? state.GetSequenceProgress(definition.PuzzleId)
                : transientSequenceProgress;
        }

        public string ActivateMechanism(string mechanismId)
        {
            LastResult = ApplyMechanism(mechanismId);
            InteractionApplied?.Invoke(LastResult);
            switch (LastResult.Status)
            {
                case PuzzleInteractionStatus.Mistake:
                case PuzzleInteractionStatus.Unavailable:
                    UIAudioService.Play(UISound.Error);
                    break;
                case PuzzleInteractionStatus.Solved:
                case PuzzleInteractionStatus.Adjusted:
                case PuzzleInteractionStatus.SequenceAdvanced:
                    UIAudioService.Play(UISound.Submit);
                    break;
            }
            return LastResult.Message;
        }

        public void ResetPuzzle()
        {
            if (definition == null)
            {
                return;
            }
            state?.ResetPuzzle(definition.PuzzleId);
            transientStates.Clear();
            transientSequenceProgress = 0;
            RefreshState();
        }

        public void RefreshState()
        {
            if (definition == null)
            {
                return;
            }
            bool solved = IsSolved;
            for (int i = 0; i < mechanisms.Count; i++)
            {
                PuzzleMechanismInteractable mechanism = mechanisms[i];
                if (mechanism == null)
                {
                    continue;
                }
                mechanism.ApplyState(GetMechanismValue(
                    mechanism.MechanismId));
                mechanism.SetInteractionEnabled(!solved);
            }
            if (unsolvedVisual != null)
            {
                unsolvedVisual.SetActive(!solved);
            }
            if (solvedVisual != null)
            {
                solvedVisual.SetActive(solved);
            }
            SetCollidersEnabled(blockingColliders, !solved);
        }

        private PuzzleInteractionResult ApplyMechanism(
            string mechanismId)
        {
            if (definition == null ||
                !definition.IsValid(out _) ||
                string.IsNullOrWhiteSpace(mechanismId))
            {
                return Result(
                    PuzzleInteractionStatus.Unavailable,
                    PuzzleLocalization.Get(
                        "puzzle.unavailable",
                        "This mechanism is unavailable.",
                        "Questo meccanismo non \u00e8 disponibile."),
                    mechanismId);
            }
            if (IsSolved)
            {
                return Result(
                    PuzzleInteractionStatus.AlreadySolved,
                    PuzzleLocalization.Get(
                        "puzzle.already_solved",
                        "The mechanism has already settled.",
                        "Il meccanismo si \u00e8 gi\u00e0 stabilizzato."),
                    mechanismId);
            }

            PuzzleMechanismDefinition mechanism =
                definition.FindMechanism(mechanismId);
            if (mechanism == null)
            {
                return Result(
                    PuzzleInteractionStatus.Unavailable,
                    PuzzleLocalization.Get(
                        "puzzle.unavailable",
                        "This mechanism is unavailable.",
                        "Questo meccanismo non \u00e8 disponibile."),
                    mechanismId);
            }

            return definition.SolutionMode ==
                PuzzleSolutionMode.OrderedSequence
                    ? ApplySequenceInput(mechanism)
                    : ApplyConfigurationInput(mechanism);
        }

        private PuzzleInteractionResult ApplyConfigurationInput(
            PuzzleMechanismDefinition mechanism)
        {
            int current = GetMechanismValue(mechanism.MechanismId);
            int next = current >= mechanism.MaximumValue
                ? mechanism.MinimumValue
                : current + 1;
            SetMechanismValue(mechanism.MechanismId, next);
            if (ConfigurationMatchesSolution())
            {
                return CompletePuzzle(mechanism.MechanismId, next);
            }
            RefreshState();
            return new PuzzleInteractionResult(
                PuzzleInteractionStatus.Adjusted,
                PuzzleLocalization.Get(
                    "puzzle.adjusted",
                    "{0}: position {1}.",
                    "{0}: posizione {1}.",
                    mechanism.DisplayName?.Resolve() ??
                        mechanism.MechanismId,
                    next),
                mechanism.MechanismId,
                next,
                GetSequenceProgress());
        }

        private PuzzleInteractionResult ApplySequenceInput(
            PuzzleMechanismDefinition mechanism)
        {
            int sequenceIndex = Mathf.Clamp(
                GetSequenceProgress(),
                0,
                definition.OrderedSequence.Count);
            string expected = sequenceIndex <
                definition.OrderedSequence.Count
                    ? definition.OrderedSequence[sequenceIndex]
                    : string.Empty;
            if (!string.Equals(
                    expected,
                    mechanism.MechanismId,
                    StringComparison.OrdinalIgnoreCase))
            {
                state?.RecordAttempt(definition.PuzzleId);
                if (definition.ResetSequenceOnMistake)
                {
                    SetSequenceProgress(0);
                }
                return new PuzzleInteractionResult(
                    PuzzleInteractionStatus.Mistake,
                    ResolveFeedback(
                        definition.MistakeFeedback,
                        PuzzleLocalization.Get(
                            "puzzle.sequence_mistake",
                            "The sequence breaks and resets.",
                            "La sequenza si interrompe e si azzera.")),
                    mechanism.MechanismId,
                    GetMechanismValue(mechanism.MechanismId),
                    GetSequenceProgress());
            }

            sequenceIndex++;
            SetSequenceProgress(sequenceIndex);
            if (sequenceIndex >= definition.OrderedSequence.Count)
            {
                return CompletePuzzle(
                    mechanism.MechanismId,
                    GetMechanismValue(mechanism.MechanismId));
            }
            return new PuzzleInteractionResult(
                PuzzleInteractionStatus.SequenceAdvanced,
                PuzzleLocalization.Get(
                    "puzzle.sequence_progress",
                    "Sequence {0} of {1}.",
                    "Sequenza {0} di {1}.",
                    sequenceIndex,
                    definition.OrderedSequence.Count),
                mechanism.MechanismId,
                GetMechanismValue(mechanism.MechanismId),
                sequenceIndex);
        }

        private PuzzleInteractionResult CompletePuzzle(
            string mechanismId,
            int value)
        {
            ResolveSceneReferences();
            bool newlySolved = state?.MarkPuzzleSolved(
                definition.PuzzleId) ?? false;
            if (!newlySolved && state == null)
            {
                transientStates["__solved"] = 1;
                newlySolved = true;
            }
            for (int i = 0; i < definition.UnlockFlags.Count; i++)
            {
                progress?.UnlockFlag(definition.UnlockFlags[i]);
            }
            quests?.ApplyObjectiveEvent(
                QuestObjectiveKind.SolvePuzzle,
                definition.PuzzleId);
            RefreshState();
            if (definition.AutoSaveOnComplete)
            {
                saveSession?.SaveNow();
            }
            if (!string.IsNullOrWhiteSpace(
                    definition.StartStorySequenceId))
            {
                StoryFlowController.TryStartSequence(
                    definition.StartStorySequenceId);
            }
            if (newlySolved)
            {
                Solved?.Invoke();
            }
            return new PuzzleInteractionResult(
                PuzzleInteractionStatus.Solved,
                ResolveFeedback(
                    definition.SuccessFeedback,
                    PuzzleLocalization.Get(
                        "puzzle.solved",
                        "Puzzle solved.",
                        "Enigma risolto.")),
                mechanismId,
                value,
                GetSequenceProgress());
        }

        private bool ConfigurationMatchesSolution()
        {
            for (int i = 0; i < definition.Mechanisms.Count; i++)
            {
                PuzzleMechanismDefinition mechanism =
                    definition.Mechanisms[i];
                if (GetMechanismValue(mechanism.MechanismId) !=
                    mechanism.SolutionValue)
                {
                    return false;
                }
            }
            return true;
        }

        private void SetMechanismValue(string mechanismId, int value)
        {
            if (definition.PersistPartialProgress && state != null)
            {
                state.SetMechanismState(
                    definition.PuzzleId,
                    mechanismId,
                    value);
            }
            else
            {
                transientStates[mechanismId] = value;
            }
        }

        private void SetSequenceProgress(int value)
        {
            if (definition.PersistPartialProgress && state != null)
            {
                state.SetSequenceProgress(definition.PuzzleId, value);
            }
            else
            {
                transientSequenceProgress = Mathf.Max(0, value);
            }
        }

        private PuzzleInteractionResult Result(
            PuzzleInteractionStatus status,
            string message,
            string mechanismId)
        {
            return new PuzzleInteractionResult(
                status,
                message,
                mechanismId,
                GetMechanismValue(mechanismId),
                GetSequenceProgress());
        }

        private void BindMechanisms()
        {
            mechanisms ??= new List<PuzzleMechanismInteractable>();
            for (int i = 0; i < mechanisms.Count; i++)
            {
                mechanisms[i]?.BindController(this);
            }
        }

        private void SubscribeToState()
        {
            if (state == null)
            {
                return;
            }
            state.Changed -= HandleStateChanged;
            state.Changed += HandleStateChanged;
        }

        private void HandleStateChanged()
        {
            if (handlingStateChange)
            {
                return;
            }
            handlingStateChange = true;
            RefreshState();
            handlingStateChange = false;
        }

        private PuzzleStateSaveComponent ResolveState()
        {
            if (state == null)
            {
                state = FindFirstObjectByType<PuzzleStateSaveComponent>(
                    FindObjectsInactive.Include);
                SubscribeToState();
            }
            return state;
        }

        private void ResolveSceneReferences()
        {
            ResolveState();
            progress ??= FindFirstObjectByType<
                GameProgressSaveComponent>(
                    FindObjectsInactive.Include);
            quests ??= FindFirstObjectByType<QuestLogSaveComponent>(
                FindObjectsInactive.Include);
            saveSession ??= FindFirstObjectByType<GameSaveSession>(
                FindObjectsInactive.Include);
        }

        private static string ResolveFeedback(
            LocalizedGameText feedback,
            string fallback)
        {
            string resolved = feedback?.Resolve();
            return string.IsNullOrWhiteSpace(resolved)
                ? fallback
                : resolved;
        }

        private static void SetCollidersEnabled(
            Collider[] colliders,
            bool value)
        {
            for (int i = 0; i < colliders.Length; i++)
            {
                if (colliders[i] != null)
                {
                    colliders[i].enabled = value;
                }
            }
        }

        private void OnValidate()
        {
            mechanisms ??= new List<PuzzleMechanismInteractable>();
            blockingColliders ??= Array.Empty<Collider>();
        }
    }
}
