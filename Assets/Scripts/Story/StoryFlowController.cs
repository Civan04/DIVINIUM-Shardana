using System;
using System.Collections;
using System.Collections.Generic;
using DiviniumShardana.Quests;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.World;
using UnityEngine;

namespace DiviniumShardana.Story
{
    [DefaultExecutionOrder(-20)]
    [DisallowMultipleComponent]
    public sealed class StoryFlowController : MonoBehaviour
    {
        private static StoryFlowController instance;

        [SerializeField] private List<StoryChapterDefinition> chapters =
            new List<StoryChapterDefinition>();
        [SerializeField] private StoryFlowStateSaveComponent state;
        [SerializeField] private GameProgressSaveComponent progress;
        [SerializeField] private QuestLogSaveComponent quests;
        [SerializeField] private WorldEnvironmentController environment;
        [SerializeField] private GameSaveSession saveSession;

        private readonly Dictionary<string, StorySequenceDefinition>
            sequencesById = new Dictionary<string,
                StorySequenceDefinition>(
                    StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, StoryChapterDefinition>
            chaptersBySequenceId = new Dictionary<string,
                StoryChapterDefinition>(
                    StringComparer.OrdinalIgnoreCase);

        public static StoryFlowController Instance => instance;
        public IReadOnlyList<StoryChapterDefinition> Chapters => chapters;
        public StoryFlowStateSaveComponent State => state;
        public bool HasActiveSequence =>
            state != null && state.HasActiveSequence;

        public event Action<StorySequenceDefinition> SequenceStarted;
        public event Action<StorySequenceDefinition> SequenceCompleted;

        [RuntimeInitializeOnLoadMethod(
            RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetState()
        {
            instance = null;
        }

        public static bool TryStartSequence(string sequenceId)
        {
            if (instance == null)
            {
                instance = FindFirstObjectByType<StoryFlowController>(
                    FindObjectsInactive.Include);
            }
            return instance != null &&
                instance.TryBeginSequence(sequenceId);
        }

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Debug.LogError(
                    "Gameplay contains more than one StoryFlowController.",
                    this);
                enabled = false;
                return;
            }

            instance = this;
            ResolveSceneReferences();
            BuildSequenceIndex();
        }

        private void Start()
        {
            if (state == null)
            {
                Debug.LogError(
                    "StoryFlowController requires StoryFlowStateSaveComponent.",
                    this);
                enabled = false;
                return;
            }

            if (state.HasActiveSequence)
            {
                ResumeActiveSequence();
            }
        }

        private void OnDestroy()
        {
            if (instance == this)
            {
                instance = null;
            }
        }

        public void Configure(
            IReadOnlyList<StoryChapterDefinition> configuredChapters,
            StoryFlowStateSaveComponent configuredState,
            GameProgressSaveComponent configuredProgress,
            QuestLogSaveComponent configuredQuests,
            WorldEnvironmentController configuredEnvironment,
            GameSaveSession configuredSaveSession)
        {
            chapters = configuredChapters != null
                ? new List<StoryChapterDefinition>(
                    configuredChapters)
                : new List<StoryChapterDefinition>();
            state = configuredState;
            progress = configuredProgress;
            quests = configuredQuests;
            environment = configuredEnvironment;
            saveSession = configuredSaveSession;
            BuildSequenceIndex();
        }

        public StorySequenceDefinition FindSequence(string sequenceId)
        {
            if (string.IsNullOrWhiteSpace(sequenceId))
            {
                return null;
            }
            sequencesById.TryGetValue(
                sequenceId.Trim(),
                out StorySequenceDefinition sequence);
            return sequence;
        }

        public StoryChapterDefinition FindChapterForSequence(
            string sequenceId)
        {
            if (string.IsNullOrWhiteSpace(sequenceId))
            {
                return null;
            }
            chaptersBySequenceId.TryGetValue(
                sequenceId.Trim(),
                out StoryChapterDefinition chapter);
            return chapter;
        }

        public bool CanBeginSequence(string sequenceId)
        {
            return CanBeginSequence(FindSequence(sequenceId));
        }

        public bool TryBeginSequence(string sequenceId)
        {
            StorySequenceDefinition sequence =
                FindSequence(sequenceId);
            if (!CanBeginSequence(sequence))
            {
                return false;
            }

            StoryChapterDefinition chapter =
                FindChapterForSequence(sequence.SequenceId);
            if (chapter == null ||
                !state.BeginSequence(
                    chapter.ChapterId,
                    sequence.SequenceId))
            {
                return false;
            }

            SequenceStarted?.Invoke(sequence);
            return PresentOrComplete(sequence, chapter);
        }

        public bool CompleteActiveSequence(string expectedSequenceId)
        {
            if (state == null || !state.HasActiveSequence ||
                !string.Equals(
                    state.ActiveSequenceId,
                    expectedSequenceId,
                    StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            StorySequenceDefinition sequence =
                FindSequence(expectedSequenceId);
            if (sequence == null)
            {
                state.CancelActiveSequence(expectedSequenceId);
                return false;
            }

            ResolveSceneReferences();
            ApplyCompletionEffects(sequence);
            if (!state.CompleteSequence(sequence.SequenceId))
            {
                return false;
            }

            quests?.ApplyObjectiveEvent(
                QuestObjectiveKind.CompleteStorySequence,
                sequence.SequenceId);
            SequenceCompleted?.Invoke(sequence);

            if (sequence.HasSceneTransition)
            {
                return StorySceneTransitionService.TryTravel(
                    sequence.DestinationSceneName,
                    sequence.DestinationArrivalId,
                    saveSession,
                    sequence.SaveBeforeSceneTransition);
            }

            if (sequence.AutoSaveOnComplete)
            {
                saveSession?.SaveNow();
            }

            if (!string.IsNullOrWhiteSpace(sequence.NextSequenceId))
            {
                StartCoroutine(BeginNextSequenceRoutine(
                    sequence.NextSequenceId));
            }
            return true;
        }

        private bool CanBeginSequence(
            StorySequenceDefinition sequence)
        {
            if (!enabled || sequence == null || state == null ||
                state.HasActiveSequence ||
                NarrativeSlideshowController.IsPlaying)
            {
                return false;
            }
            if (!sequence.Repeatable &&
                state.IsSequenceCompleted(sequence.SequenceId))
            {
                return false;
            }
            return StoryConditionEvaluator.Evaluate(
                sequence.Prerequisites,
                StoryConditionContext.ResolveScene());
        }

        private bool PresentOrComplete(
            StorySequenceDefinition sequence,
            StoryChapterDefinition chapter)
        {
            if (sequence.Slideshow == null)
            {
                return CompleteActiveSequence(sequence.SequenceId);
            }

            string chapterTitle = chapter.DisplayName?.Resolve() ??
                string.Empty;
            bool started = NarrativeSlideshowController.Play(
                sequence.Slideshow,
                chapterTitle,
                () => CompleteActiveSequence(sequence.SequenceId));
            if (!started)
            {
                state.CancelActiveSequence(sequence.SequenceId);
            }
            return started;
        }

        private void ResumeActiveSequence()
        {
            StorySequenceDefinition sequence =
                FindSequence(state.ActiveSequenceId);
            StoryChapterDefinition chapter =
                FindChapterForSequence(state.ActiveSequenceId);
            if (sequence == null || chapter == null)
            {
                Debug.LogWarning(
                    "Saved story sequence '" +
                    state.ActiveSequenceId +
                    "' is not present in the current story catalog.",
                    this);
                state.CancelActiveSequence(state.ActiveSequenceId);
                return;
            }
            PresentOrComplete(sequence, chapter);
        }

        private void ApplyCompletionEffects(
            StorySequenceDefinition sequence)
        {
            for (int i = 0; i < sequence.UnlockFlags.Count; i++)
            {
                progress?.UnlockFlag(sequence.UnlockFlags[i]);
            }

            for (int i = 0; i < sequence.QuestEffects.Count; i++)
            {
                StoryQuestStateEffect effect =
                    sequence.QuestEffects[i];
                if (effect != null &&
                    quests?.SetQuestState(
                        effect.QuestId,
                        effect.State) != true)
                {
                    Debug.LogWarning(
                        "Story sequence '" + sequence.SequenceId +
                        "' could not apply quest effect for '" +
                        effect.QuestId + "'.",
                        sequence);
                }
            }

            if (!string.IsNullOrWhiteSpace(
                    sequence.BeginStoryDayId) &&
                environment?.BeginDay(
                    sequence.BeginStoryDayId) != true)
            {
                Debug.LogWarning(
                    "Story sequence '" + sequence.SequenceId +
                    "' could not begin story day '" +
                    sequence.BeginStoryDayId + "'.",
                    sequence);
            }
            if (sequence.SetTimeOfDayPhase &&
                environment?.SetPhase(
                    sequence.TimeOfDayPhase) != true)
            {
                Debug.LogWarning(
                    "Story sequence '" + sequence.SequenceId +
                    "' could not set time phase '" +
                    sequence.TimeOfDayPhase + "'.",
                    sequence);
            }

            switch (sequence.WeatherEffect)
            {
                case StoryWeatherEffect.SetOverride:
                    if (environment?.SetWeatherOverride(
                            sequence.WeatherId) != true)
                    {
                        Debug.LogWarning(
                            "Story sequence '" +
                            sequence.SequenceId +
                            "' could not set weather '" +
                            sequence.WeatherId + "'.",
                            sequence);
                    }
                    break;
                case StoryWeatherEffect.ClearOverride:
                    environment?.ClearWeatherOverride();
                    break;
            }
        }

        private IEnumerator BeginNextSequenceRoutine(
            string nextSequenceId)
        {
            yield return null;
            if (!TryBeginSequence(nextSequenceId))
            {
                Debug.LogWarning(
                    "The next story sequence '" + nextSequenceId +
                    "' is not currently available.",
                    this);
            }
        }

        private void ResolveSceneReferences()
        {
            state ??= FindFirstObjectByType<
                StoryFlowStateSaveComponent>(
                    FindObjectsInactive.Include);
            progress ??= FindFirstObjectByType<
                GameProgressSaveComponent>(
                    FindObjectsInactive.Include);
            quests ??= FindFirstObjectByType<QuestLogSaveComponent>(
                FindObjectsInactive.Include);
            environment ??= FindFirstObjectByType<
                WorldEnvironmentController>(
                    FindObjectsInactive.Include);
            saveSession ??= FindFirstObjectByType<GameSaveSession>(
                FindObjectsInactive.Include);
        }

        private void BuildSequenceIndex()
        {
            sequencesById.Clear();
            chaptersBySequenceId.Clear();
            chapters ??= new List<StoryChapterDefinition>();
            for (int chapterIndex = 0;
                 chapterIndex < chapters.Count;
                 chapterIndex++)
            {
                StoryChapterDefinition chapter =
                    chapters[chapterIndex];
                if (chapter == null)
                {
                    continue;
                }
                if (!chapter.IsValid(out string validationError))
                {
                    Debug.LogError(
                        "Invalid story chapter '" + chapter.name +
                        "': " + validationError,
                        chapter);
                    continue;
                }
                for (int sequenceIndex = 0;
                     sequenceIndex < chapter.Sequences.Count;
                     sequenceIndex++)
                {
                    StorySequenceDefinition sequence =
                        chapter.Sequences[sequenceIndex];
                    if (!sequencesById.TryAdd(
                            sequence.SequenceId,
                            sequence))
                    {
                        Debug.LogError(
                            "Duplicate story sequence ID across chapters: " +
                            sequence.SequenceId,
                            chapter);
                        continue;
                    }
                    chaptersBySequenceId.Add(
                        sequence.SequenceId,
                        chapter);
                }
            }
        }

        private void OnValidate()
        {
            chapters ??= new List<StoryChapterDefinition>();
        }
    }
}
