using System.Collections;
using DiviniumShardana.Audio;
using DiviniumShardana.Combat;
using DiviniumShardana.Dialogue;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Puzzles;
using DiviniumShardana.Quests;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Story;
using UnityEngine;

namespace DiviniumShardana.World
{
    [DisallowMultipleComponent]
    public sealed class ContextualWorldInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private string interactionId;
        [SerializeField] private bool perception;
        [SerializeField] private LocalizedWorldText prompt = new LocalizedWorldText();
        [SerializeField] private LocalizedWorldText repeatText = new LocalizedWorldText();
        [SerializeField] private StoryConditionSet prerequisites = new StoryConditionSet();
        [SerializeField] private string completionFlag;
        [SerializeField] private ExplorationStateSaveComponent state;
        [SerializeField] private GameObject discoveredVisual;
        [SerializeField, Min(0.1f)] private float perceptionRevealSeconds = 4f;
        [SerializeField] private DialogueAsset dialogue;
        [SerializeField] private bool disableAfterPresentation;
        [SerializeField] private string legacyPuzzleCompletionId;
        [SerializeField] private PuzzleStateSaveComponent puzzleState;
        [SerializeField] private bool retainCompletionOnSaveFailure;
        [SerializeField] private WorldMechanismPresentation completionPresentation;
        [SerializeField] private LocalizedWorldText saveFailureText = new LocalizedWorldText();
        [SerializeField] private LocalizedWorldText[] missingRequirementTexts = new LocalizedWorldText[0];
        [SerializeField] private bool requireLineOfSight;
        [SerializeField] private Transform sightPoint;
        private Coroutine completionRoutine;
        private float perceptionRevealRemaining;
        [SerializeField] private bool requiresAbilitySelection;
        public void ConfigureAbilitySelection(bool required) => requiresAbilitySelection = required;

        public string InteractionId => interactionId;
        public bool IsPerception => perception;
        public GameObject PerceptionVisual => perception ? discoveredVisual : null;
        public bool IsPerceptionPreviewVisible => perception && discoveredVisual != null && discoveredVisual.activeSelf;
        public Transform InteractionTransform => transform;
        public string LastCommitError { get; private set; }
        public bool IsCompleted => string.IsNullOrWhiteSpace(legacyPuzzleCompletionId)
            ? ResolveState()?.IsInteractionCompleted(interactionId) == true
            : ResolvePuzzleState()?.IsPuzzleSolved(legacyPuzzleCompletionId) == true;

        public void ConfigureLineOfSight(Transform point)
        {
            requireLineOfSight = true;
            sightPoint = point;
        }

        public void ConfigurePerceptionPreview(GameObject visual, float seconds = 4f)
        {
            if (discoveredVisual != null && discoveredVisual != visual) discoveredVisual.SetActive(false);
            discoveredVisual = visual;
            perceptionRevealSeconds = Mathf.Max(0.1f, seconds);
            perceptionRevealRemaining = 0f;
            RefreshVisual();
        }

        // Opt-in for mechanisms whose completed state must survive a disk write failure in this session.
        public void ConfigureRetainedCompletion(WorldMechanismPresentation presentation,
            LocalizedWorldText failure, LocalizedWorldText[] missingRequirements)
        {
            retainCompletionOnSaveFailure = true;
            completionPresentation = presentation;
            saveFailureText = failure;
            missingRequirementTexts = missingRequirements ?? new LocalizedWorldText[0];
        }

        // Reuse the historical completion key instead of creating a second saved result.
        public void ConfigureLegacyPuzzleCompletion(string id, PuzzleStateSaveComponent owner)
        {
            legacyPuzzleCompletionId = id?.Trim().ToLowerInvariant();
            puzzleState = owner;
            RefreshVisual();
        }

        public void Configure(string id, bool usesPerception, LocalizedWorldText action,
            LocalizedWorldText repeat, StoryConditionSet requirements, ExplorationStateSaveComponent owner,
            string flag = null, GameObject visual = null, DialogueAsset presentation = null, bool once = false)
        {
            if (state != null)
            {
                state.Changed -= RefreshVisual;
                state.Restored -= ClearPerceptionPreview;
            }
            interactionId = id?.Trim().ToLowerInvariant();
            perception = usesPerception;
            prompt = action;
            repeatText = repeat;
            prerequisites = requirements ?? new StoryConditionSet();
            state = owner;
            completionFlag = flag;
            discoveredVisual = visual;
            dialogue = presentation;
            disableAfterPresentation = once;
            if (isActiveAndEnabled && state != null)
            {
                state.Changed += RefreshVisual;
                state.Restored += ClearPerceptionPreview;
            }
            RefreshVisual();
        }

        private void OnEnable()
        {
            perceptionRevealRemaining = 0f;
            if (ResolveState() != null)
            {
                state.Changed += RefreshVisual;
                state.Restored += ClearPerceptionPreview;
            }
            RefreshVisual();
        }
        private void OnDisable()
        {
            perceptionRevealRemaining = 0f;
            if (perception && discoveredVisual != null) discoveredVisual.SetActive(false);
            if (state != null)
            {
                state.Changed -= RefreshVisual;
                state.Restored -= ClearPerceptionPreview;
            }
            if (completionRoutine != null) StopCoroutine(completionRoutine);
            completionRoutine = null;
        }
        private void Update()
        {
            if(requiresAbilitySelection&&CombatController.IsCombatActive){ClearPerceptionPreview();return;}
            TickPerceptionPreview(Time.unscaledDeltaTime, PlayerInputReader.CanReadGameplayInput);
        }

        private void TickPerceptionPreview(float seconds, bool gameplayAvailable)
        {
            if (perceptionRevealRemaining <= 0f || !gameplayAvailable) return;
            perceptionRevealRemaining = Mathf.Max(0f, perceptionRevealRemaining - Mathf.Max(0f, seconds));
            RefreshVisual();
        }

        private void RefreshVisual()
        {
            if (discoveredVisual == null) return;
            bool visible = IsCompleted;
            if (perception)
            {
                bool allowed = visible && !GameSaveSession.IsRestoring &&
                    StoryConditionEvaluator.Evaluate(prerequisites, StoryConditionContext.ResolveScene());
                if (!allowed) perceptionRevealRemaining = 0f;
                visible = allowed && perceptionRevealRemaining > 0f;
            }
            discoveredVisual.SetActive(visible);
        }

        private void RevealPerception()
        {
            if (!perception || discoveredVisual == null) return;
            perceptionRevealRemaining = perceptionRevealSeconds;
            RefreshVisual();
        }
        private void ClearPerceptionPreview()
        {
            if (!perception) return;
            perceptionRevealRemaining = 0f;
            RefreshVisual();
        }
        private ExplorationStateSaveComponent ResolveState() => state ??=
            FindFirstObjectByType<ExplorationStateSaveComponent>(FindObjectsInactive.Include);
        private PuzzleStateSaveComponent ResolvePuzzleState() => puzzleState ??=
            FindFirstObjectByType<PuzzleStateSaveComponent>(FindObjectsInactive.Include);

        public bool CanInteract(GameObject interactor)
        {
            if (requiresAbilitySelection && !WorldAbilityWheel.IsAbilityInvocation) return false;
            if (!isActiveAndEnabled || completionRoutine != null || completionPresentation?.IsAnimating == true ||
                !GameSaveSession.IsGameplayReady || !DialogueController.CanStartFromInteraction ||
                string.IsNullOrWhiteSpace(interactionId) || ResolveState() == null) return false;
            if (requireLineOfSight && !HasLineOfSight(interactor)) return false;
            if (!string.IsNullOrWhiteSpace(legacyPuzzleCompletionId) && ResolvePuzzleState() == null) return false;
            if (disableAfterPresentation && IsCompleted && (dialogue == null ||
                FindFirstObjectByType<DialogueSaveComponent>()?.HasCompleted(dialogue.ConversationId) == true)) return false;
            var context = StoryConditionContext.ResolveScene();
            if (perception && context.Progress?.HasFlag(GameProgressFlags.PactActive) != true) return false;
            return retainCompletionOnSaveFailure || StoryConditionEvaluator.Evaluate(prerequisites, context);
        }

        private bool HasLineOfSight(GameObject interactor)
        {
            if (interactor == null) return false;
            Vector3 origin = interactor.transform.position + Vector3.up;
            Vector3 target = sightPoint != null ? sightPoint.position : transform.position + Vector3.up;
            Vector3 delta = target - origin;
            foreach (var hit in Physics.RaycastAll(origin, delta.normalized, delta.magnitude,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                if (!hit.collider.transform.IsChildOf(interactor.transform) &&
                    !hit.collider.transform.IsChildOf(transform)) return false;
            return true;
        }

        public string GetPrompt() => prompt?.Resolve() ?? string.Empty;
        public string Interact(GameObject interactor)
        {
            LastCommitError = null;
            if (!CanInteract(interactor)) return string.Empty;
            if (retainCompletionOnSaveFailure) return InteractWithRetainedCompletion();
            if (IsCompleted)
            {
                RevealPerception();
                if (dialogue != null && FindFirstObjectByType<DialogueSaveComponent>()?.HasCompleted(dialogue.ConversationId) != true &&
                    DialogueController.TryStartDialogue(dialogue, gameObject)) return string.Empty;
                return repeatText?.Resolve() ?? string.Empty;
            }
            var progress = FindFirstObjectByType<GameProgressSaveComponent>();
            var quests = FindFirstObjectByType<QuestLogSaveComponent>();
            bool legacyCompletion = !string.IsNullOrWhiteSpace(legacyPuzzleCompletionId);
            bool success = GameSaveCommitCoordinator.TryExecute(FindFirstObjectByType<GameSaveSession>(),
                "environment." + interactionId, new IGameSaveParticipant[] { state, progress,
                    legacyCompletion ? ResolvePuzzleState() : null, quests }, () => {
                    if (!string.IsNullOrWhiteSpace(completionFlag))
                    {
                        if (progress == null) return false;
                        progress.UnlockFlag(completionFlag);
                    }
                    if (!legacyCompletion)
                    {
                        if (!state.MarkInteractionCompleted(interactionId)) return false;
                        quests?.ApplyObjectiveEvent(QuestObjectiveKind.Interaction, interactionId);
                        return true;
                    }
                    if (!puzzleState.MarkPuzzleSolved(legacyPuzzleCompletionId)) return false;
                    quests?.ApplyObjectiveEvent(QuestObjectiveKind.SolvePuzzle, legacyPuzzleCompletionId);
                    return true;
                }, out string error, recordReceipt: false);
            LastCommitError = error;
            if (!success)
            {
                UIAudioService.Play(UISound.Error);
                return ExplorationLocalization.Get("environment.retry", "The action could not be saved. Try again.",
                    "Impossibile salvare l'azione. Riprova.");
            }
            UIAudioService.Play(UISound.Submit);
            RevealPerception();
            if (dialogue != null && DialogueController.TryStartDialogue(dialogue, gameObject)) return string.Empty;
            return repeatText?.Resolve() ?? string.Empty;
        }

        private string InteractWithRetainedCompletion()
        {
            var session = FindFirstObjectByType<GameSaveSession>();
            if (session == null || !session.CanCommit(null) || GameplayTimeCoordinator.IsPaused) return string.Empty;
            if (!IsCompleted)
            {
                var context = StoryConditionContext.ResolveScene();
                if (!StoryConditionEvaluator.Evaluate(prerequisites, context))
                {
                    for (int i = 0; i < prerequisites.Conditions.Count; i++)
                        if (!StoryConditionEvaluator.Evaluate(prerequisites.Conditions[i], context))
                        {
                            UIAudioService.Play(UISound.Error);
                            return i < missingRequirementTexts.Length ? missingRequirementTexts[i]?.Resolve() : string.Empty;
                        }
                    return string.Empty;
                }
                var quests = FindFirstObjectByType<QuestLogSaveComponent>();
                // Atomic in-memory completion, then presentation, then disk. Other actions keep rollback-on-write-error.
                if (!GameSaveCommitCoordinator.TryExecute(null, "environment." + interactionId,
                    new IGameSaveParticipant[] { state, quests }, () => {
                        if (!state.MarkInteractionCompleted(interactionId)) return false;
                        quests?.ApplyObjectiveEvent(QuestObjectiveKind.Interaction, interactionId);
                        return true;
                    }, out string error, recordReceipt: false))
                {
                    LastCommitError = error;
                    UIAudioService.Play(UISound.Error);
                    return ExplorationLocalization.Get("environment.retry", "The action could not be saved. Try again.",
                        "Impossibile salvare l'azione. Riprova.");
                }
            }
            UIAudioService.Play(UISound.Submit);
            // The first yield also avoids retaining a completed Coroutine handle for instant/reduced-motion openings.
            completionRoutine = StartCoroutine(FinishRetainedCompletion(session));
            return string.Empty;
        }

        private IEnumerator FinishRetainedCompletion(GameSaveSession session)
        {
            yield return null;
            while (IsCompleted && (completionPresentation?.IsAnimating == true || !PlayerInputReader.CanReadGameplayInput)) yield return null;
            if (!IsCompleted)
            {
                completionRoutine = null;
                yield break;
            }
            bool saved = session != null && session.SaveNow();
            completionRoutine = null;
            if (!saved)
            {
                LastCommitError = saveFailureText?.Resolve();
                UIAudioService.Play(UISound.Error);
                FindFirstObjectByType<InteractionPromptView>()?.ShowMessage(LastCommitError, 8f);
                // Leave control in the room; replay the pending reaction only after a successful save/retry.
                yield break;
            }
            LastCommitError = null;
            if (dialogue != null && FindFirstObjectByType<DialogueSaveComponent>()?.HasCompleted(dialogue.ConversationId) != true &&
                DialogueController.TryStartDialogue(dialogue, gameObject)) yield break;
            FindFirstObjectByType<InteractionPromptView>()?.ShowMessage(repeatText?.Resolve());
        }
    }
}
