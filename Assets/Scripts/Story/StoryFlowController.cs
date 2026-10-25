using System;
using System.Collections;
using System.Collections.Generic;
using DiviniumShardana.Combat;
using DiviniumShardana.Dialogue;
using DiviniumShardana.Investigation;
using DiviniumShardana.Party;
using DiviniumShardana.Quests;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.World;
using DiviniumShardana.UI;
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
        public string LastCommitError { get; private set; }
        public bool IsTransitionPending { get; private set; }
        private float nextCompletionRetryAt;
        private bool hasStartedPresentation;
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

        private IEnumerator Start()
        {
            if (state == null)
            {
                Debug.LogError(
                    "StoryFlowController requires StoryFlowStateSaveComponent.",
                    this);
                enabled = false;
                yield break;
            }

            while (!GameSaveSession.IsGameplayReady || LoadingScreen.BlocksScenePresentation) yield return null;

            // A scene director may already have started the restored handoff in Update.
            if (state.HasActiveSequence && !hasStartedPresentation)
            {
                ResumeActiveSequence();
            }
        }

        private void OnDestroy()
        {
            DiviniumShardana.Gameplay.GameplayTimeCoordinator.Resume(this);
            saveSession?.ResumeSaving(this);
            if (instance == this)
            {
                instance = null;
            }
        }

        private void Update()
        {
            if (GameSaveSession.IsGameplayReady && LastCommitError != null && HasActiveSequence &&
                !NarrativeSlideshowController.IsPlaying && !DialogueController.IsDialogueActive && !LoadingScreen.IsLoading &&
                Time.unscaledTime >= nextCompletionRetryAt)
            {
                nextCompletionRetryAt = Time.unscaledTime + 1f;
                CompleteActiveSequence(state.ActiveSequenceId);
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

        internal bool BeginSequenceForCommit(string sequenceId)
        {
            StorySequenceDefinition sequence = FindSequence(sequenceId);
            StoryChapterDefinition chapter = FindChapterForSequence(sequenceId);
            if (!CanBeginSequence(sequence) || chapter == null ||
                !state.BeginSequence(chapter.ChapterId, sequence.SequenceId)) return false;
            GameSaveCommitCoordinator.Publish(() => SequenceStarted?.Invoke(sequence));
            GameSaveCommitCoordinator.Publish(() => StartCoroutine(PresentPreparedSequence(sequence, chapter)));
            return true;
        }

        private IEnumerator PresentPreparedSequence(StorySequenceDefinition sequence, StoryChapterDefinition chapter)
        {
            // Let the originating dialogue finish recording its choice/node before taking the UI save blocker.
            yield return null;
            while (NarrativeSlideshowController.IsPlaying || DialogueController.IsDialogueActive || CombatController.IsCombatActive) yield return null;
            if (state.ActiveSequenceId == sequence.SequenceId) PresentOrComplete(sequence, chapter);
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
                LastCommitError = "Saved story sequence is missing from the current catalog: " + expectedSequenceId;
                saveSession?.RejectUnsafeState(LastCommitError);
                return false;
            }

            return CommitSequenceCompletion(sequence);
        }

        // World thresholds commit their start and result together, before any presentation or travel.
        public bool TryBeginImmediateSequence(string sequenceId)
        {
            StorySequenceDefinition sequence = FindSequence(sequenceId);
            StoryChapterDefinition chapter = FindChapterForSequence(sequenceId);
            if (!CanBeginSequence(sequence) || chapter == null || sequence.Slideshow != null ||
                CombatController.IsCombatActive) return false;
            ResolveSceneReferences();
            if (saveSession?.CurrentSave == null || !GameSaveManager.IsValidSlot(saveSession.ActiveSlotIndex))
            {
                LastCommitError = "A world threshold requires a real save slot.";
                return false;
            }
            if (sequence.HasSceneTransition && sequence.DestinationSceneName == gameObject.scene.name &&
                FindFirstObjectByType<SceneArrivalCoordinator>()?.ValidateArrival(sequence.DestinationArrivalId, out _) != true)
            {
                LastCommitError = "The threshold has no unique safe arrival in this scene.";
                return false;
            }
            return CommitSequenceCompletion(sequence, chapter);
        }

        private bool CommitSequenceCompletion(StorySequenceDefinition sequence, StoryChapterDefinition beginChapter = null,
            Func<bool> dialogueCompletion = null, UnityEngine.Object savingOwner = null)
        {
            ResolveSceneReferences();
            if (sequence.FixedExperience > 0 && (state.IsSequenceCompleted(sequence.SequenceId) ||
                saveSession?.HasCommittedEffect("story.complete." + sequence.SequenceId) == true))
            {
                LastCommitError = "The fixed grant was already recorded; do not repeat it from an inconsistent sequence state.";
                return false;
            }
            if (sequence.HasSceneTransition && (saveSession == null || CombatController.IsCombatActive ||
                !StorySceneTransitionService.CanTravel(sequence.DestinationSceneName, sequence.DestinationArrivalId)))
            {
                LastCommitError = "The sequence destination is unavailable in this context.";
                return false;
            }

            QuestRewardCoordinator rewards = FindFirstObjectByType<QuestRewardCoordinator>();
            PartyRosterComponent party = FindFirstObjectByType<PartyRosterComponent>();
            var owners = new IGameSaveParticipant[] { state, progress, quests,
                environment != null ? environment.GetComponent<WorldEnvironmentSaveComponent>() : null,
                FindFirstObjectByType<InventorySaveComponent>(), party,
                FindFirstObjectByType<DialogueSaveComponent>(), FindFirstObjectByType<InvestigationStateSaveComponent>() };
            Func<bool> apply = () =>
            {
                // Conversation and story effects share the destination snapshot and rollback boundary.
                if (dialogueCompletion != null && !dialogueCompletion()) return false;
                if (beginChapter != null)
                {
                    if (!state.BeginSequence(beginChapter.ChapterId, sequence.SequenceId)) return false;
                    GameSaveCommitCoordinator.Publish(() => SequenceStarted?.Invoke(sequence));
                }
                if (sequence.FixedExperience > 0)
                {
                    if (party == null) return false;
                    foreach (string recipient in sequence.ExperienceRecipients)
                        if (party.FindMember(recipient) == null) return false;
                    foreach (string recipient in sequence.ExperienceRecipients)
                        if (!party.AddExperience(recipient, sequence.FixedExperience)) return false;
                }
                if (!ApplyCompletionEffects(sequence) || !state.CompleteSequence(sequence.SequenceId)) return false;
                quests?.ApplyObjectiveEvent(QuestObjectiveKind.CompleteStorySequence, sequence.SequenceId);
                GameSaveCommitCoordinator.Publish(() => SequenceCompleted?.Invoke(sequence));
                return CombatController.IsCombatActive || rewards == null ||
                    rewards.ApplyPendingRewardsForCommit(new List<QuestRewardGrantResult>());
            };
            GameSaveData transition = null;
            bool succeeded;
            string error;
            if (CombatController.IsCombatActive)
                succeeded = GameSaveCommitCoordinator.TryStageDuringCombat(saveSession,
                    FindFirstObjectByType<CombatController>(), owners, apply, out error);
            else
                succeeded = GameSaveCommitCoordinator.TryExecute(saveSession, "story.complete." + sequence.SequenceId,
                    owners, apply, out error, savingOwner: savingOwner, recordReceipt: sequence.FixedExperience > 0, prepareSnapshot: snapshot =>
                    {
                        if (!sequence.HasSceneTransition) return;
                        snapshot.sceneName = sequence.DestinationSceneName.Trim();
                        SceneArrivalCoordinator.SetPendingArrival(snapshot, sequence.DestinationArrivalId);
                        transition = GameSaveManager.Clone(snapshot);
                    });
            LastCommitError = error;
            if (!succeeded)
            {
                Debug.LogWarning("Story completion remains pending: " + error, this);
                return false;
            }
            if (transition != null)
            {
                IsTransitionPending = true;
                saveSession.SuspendSaving(this);
                DiviniumShardana.Gameplay.GameplayTimeCoordinator.Pause(this);
            }
            StartCoroutine(ContinueAfterPresentation(sequence, transition));
            return true;
        }

        private IEnumerator ContinueAfterPresentation(StorySequenceDefinition sequence, GameSaveData transition)
        {
            yield return null;
            while (NarrativeSlideshowController.IsPlaying || DialogueController.IsDialogueActive) yield return null;
            if (transition != null)
            {
                if (!StorySceneTransitionService.TravelWithCommittedSnapshot(transition, sequence.TransitionStyle))
                    Debug.LogWarning("Saved scene transition could not start; reload resumes the pending arrival.", this);
                yield break;
            }
            if (!string.IsNullOrWhiteSpace(sequence.NextSequenceId))
                yield return BeginNextSequenceRoutine(sequence.NextSequenceId);
        }

        private bool CanBeginSequence(
            StorySequenceDefinition sequence)
        {
            if (!GameSaveSession.IsGameplayReady || LoadingScreen.BlocksScenePresentation || !enabled || sequence == null || state == null ||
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
            StoryChapterDefinition chapter, bool resuming = false)
        {
            if (sequence.Dialogue != null)
            {
                bool dialogueStarted = DialogueController.PlayStoryDialogue(sequence.Dialogue,
                    apply => CommitSequenceCompletion(sequence, dialogueCompletion: apply, savingOwner: DialogueController.Instance),
                    () => LastCommitError, resuming);
                hasStartedPresentation |= dialogueStarted;
                if (!dialogueStarted)
                {
                    LastCommitError = "Story dialogue could not start: " + sequence.SequenceId;
                    saveSession?.RejectUnsafeState(LastCommitError);
                }
                return dialogueStarted;
            }
            if (sequence.Slideshow == null)
            {
                return CompleteActiveSequence(sequence.SequenceId);
            }

            string chapterTitle = chapter.DisplayName?.Resolve() ??
                string.Empty;
            bool started = NarrativeSlideshowController.PlayUntilCommitted(
                sequence.Slideshow,
                chapterTitle,
                () => CompleteActiveSequence(sequence.SequenceId));
            hasStartedPresentation |= started;
            if (!started)
            {
                LastCommitError = "Narrative presentation could not start: " + sequence.SequenceId;
                saveSession?.RejectUnsafeState(LastCommitError);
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
                LastCommitError = "Saved story sequence is missing from the current catalog: " + state.ActiveSequenceId;
                if (saveSession != null) saveSession.RejectUnsafeState(LastCommitError);
                else Debug.LogWarning(LastCommitError, this);
                return;
            }
            PresentOrComplete(sequence, chapter, true);
        }

        private bool ApplyCompletionEffects(
            StorySequenceDefinition sequence)
        {
            for (int i = 0; i < sequence.UnlockFlags.Count; i++)
            {
                if (progress == null || string.IsNullOrWhiteSpace(sequence.UnlockFlags[i])) return false;
                progress.UnlockFlag(sequence.UnlockFlags[i]);
            }

            for (int i = 0; i < sequence.QuestEffects.Count; i++)
            {
                StoryQuestStateEffect effect =
                    sequence.QuestEffects[i];
                if (effect == null || quests?.FindDefinition(effect.QuestId) == null ||
                    !quests.SetQuestState(
                        effect.QuestId,
                        effect.State))
                {
                    return false;
                }
                if (effect.TrackWhenActivated && !quests.TrackQuest(effect.QuestId)) return false;
            }

            if (!string.IsNullOrWhiteSpace(
                    sequence.BeginStoryDayId) &&
                environment?.BeginDay(
                    sequence.BeginStoryDayId, sequence.ImmediateTimeChange ? 0f : -1f) != true)
            {
                return false;
            }
            if (sequence.SetTimeOfDayPhase &&
                environment?.SetPhase(
                    sequence.TimeOfDayPhase, sequence.ImmediateTimeChange ? 0f : -1f) != true)
            {
                return false;
            }

            switch (sequence.WeatherEffect)
            {
                case StoryWeatherEffect.SetOverride:
                    if (environment?.SetWeatherOverride(
                            sequence.WeatherId) != true)
                    {
                        return false;
                    }
                    break;
                case StoryWeatherEffect.ClearOverride:
                    if (environment == null) return false;
                    environment.ClearWeatherOverride();
                    break;
            }
            return true;
        }

        private IEnumerator BeginNextSequenceRoutine(
            string nextSequenceId)
        {
            yield return null;
            if (state.ActiveSequenceId == nextSequenceId) yield break;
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
