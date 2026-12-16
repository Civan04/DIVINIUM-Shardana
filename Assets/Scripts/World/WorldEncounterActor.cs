using System;
using System.Collections;
using DiviniumShardana.Combat;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Dialogue;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Story;
using UnityEngine.SceneManagement;
using UnityEngine;

namespace DiviniumShardana.World
{
    public enum WorldEncounterTriggerMode
    {
        Interaction,
        Contact
    }

    public enum WorldEncounterRespawnMode
    {
        None,
        Timed
    }

    [DisallowMultipleComponent]
    public sealed class WorldEncounterActor :
        MonoBehaviour,
        IInteractable,
        ICombatEncounterCompletionHandler,
        ICombatEncounterCommitParticipant,
        ICombatEncounterPlacementParticipant
    {
        [SerializeField] private string worldEncounterId;
        [SerializeField] private EncounterDefinition encounter;
        [SerializeField] private WorldEncounterTriggerMode triggerMode;
        [SerializeField] private bool persistVictory = true;
        [SerializeField] private WorldEncounterRespawnMode respawnMode;
        [SerializeField, Min(0f)] private float respawnDelay = 20f;
        [SerializeField] private ExplorationStateSaveComponent state;
        [SerializeField] private CombatController combat;
        [SerializeField] private Transform interactionPoint;
        [SerializeField] private Transform visualRoot;
        [SerializeField, Min(0f)] private float idleTurnDegrees = 8f;
        [SerializeField, Min(0f)] private float idleTurnSpeed = 1.4f;
        [SerializeField] private StoryConditionSet activationConditions = new StoryConditionSet();
        [SerializeField] private bool hideWhenActivationConditionsFail;
        [SerializeField] private DialogueAsset approachDialogue;
        [SerializeField] private DialogueAsset victoryDialogue;
        [SerializeField] private DialogueAsset confirmationDialogue;
        [SerializeField] private string acceptedEndNodeId = "accepted";
        [SerializeField] private Transform safeReturnPoint;
        private bool introducing;
        private Coroutine introductionCoroutine;
        private Coroutine victoryCoroutine;

        public IGameSaveParticipant PlacementSaveOwner => safeReturnPoint != null
            ? FindFirstObjectByType<PlayerSaveComponent>() : null;

        public void ConfigureAccess(StoryConditionSet conditions, DialogueAsset introduction = null, Transform returnPoint = null,
            DialogueAsset victoryPresentation = null)
        {
            activationConditions = conditions ?? new StoryConditionSet();
            approachDialogue = introduction;
            safeReturnPoint = returnPoint;
            victoryDialogue = victoryPresentation;
        }

        public void ConfigureConfirmation(DialogueAsset presentation, string acceptedNode = "accepted")
        {
            confirmationDialogue = presentation;
            acceptedEndNodeId = acceptedNode;
        }

        public void ConfigureActivationVisibility(bool hideWhenUnavailable)
        {
            hideWhenActivationConditionsFail = hideWhenUnavailable;
            RefreshAvailability();
        }

        private Collider[] interactionColliders = Array.Empty<Collider>();
        private Quaternion visualBaseRotation;
        private float animationTime;
        private bool engaged;
        private bool defeatedThisSession;
        private bool lastAvailable;
        private Coroutine respawnCoroutine;

        public string WorldEncounterId => worldEncounterId;
        public EncounterDefinition Encounter => encounter;
        public WorldEncounterTriggerMode TriggerMode => triggerMode;
        public bool PersistVictory => persistVictory;
        public WorldEncounterRespawnMode RespawnMode => respawnMode;
        public float RespawnDelay => respawnDelay;
        public bool IsEngaged => engaged;
        public string OutcomeCommitId => persistVictory ? "world_encounter." + worldEncounterId : null;
        public IGameSaveParticipant OutcomeSaveOwner => persistVictory ? ResolveState() : null;

        public bool StageCombatOutcome(EncounterDefinition completedEncounter, CombatOutcomeCommitResult result)
        {
            if (!engaged || completedEncounter != encounter || result == null) return false;
            if (result.Outcome == CombatOutcome.Escaped && safeReturnPoint != null)
            {
                var player = FindFirstObjectByType<PlayerSaveComponent>();
                if (player == null) return false;
                var controller = player.GetComponent<CharacterController>();
                bool wasEnabled = controller != null && controller.enabled;
                if (wasEnabled) controller.enabled = false;
                player.transform.SetPositionAndRotation(safeReturnPoint.position, safeReturnPoint.rotation);
                if (wasEnabled) controller.enabled = true;
                Physics.SyncTransforms();
            }
            if (!persistVictory || result.Outcome != CombatOutcome.Victory && result.Outcome != CombatOutcome.Scripted) return true;
            ExplorationStateSaveComponent state = ResolveState();
            return state != null && (state.IsEncounterDefeated(worldEncounterId) || state.MarkEncounterDefeated(worldEncounterId));
        }
        public bool IsDefeated
        {
            get
            {
                ExplorationStateSaveComponent resolvedState =
                    persistVictory ? ResolveState() : null;
                return resolvedState != null
                    ? resolvedState.IsEncounterDefeated(worldEncounterId)
                    : defeatedThisSession;
            }
        }
        public Transform InteractionTransform =>
            interactionPoint != null ? interactionPoint : transform;
        public bool CanBeginEncounter =>
            GameSaveSession.IsGameplayReady &&
            enabled &&
            gameObject.activeInHierarchy &&
            !engaged &&
            !introducing &&
            StoryConditionEvaluator.Evaluate(activationConditions, StoryConditionContext.ResolveScene()) &&
            !IsDefeated &&
            encounter != null &&
            ResolveCombat() != null &&
            CombatController.CanStartFromInteraction &&
            (confirmationDialogue == null && (approachDialogue == null ||
                FindFirstObjectByType<DialogueSaveComponent>()?.HasCompleted(approachDialogue.ConversationId) == true) ||
                DialogueController.CanStartFromInteraction);
        public event Action AvailabilityChanged;
        public event Action Respawned;

        private void Awake()
        {
            ResolveReferences();
            interactionColliders =
                GetComponentsInChildren<Collider>(true);
            if (visualRoot != null)
            {
                visualBaseRotation = visualRoot.localRotation;
            }
            if (state != null)
            {
                state.Changed -= RefreshAvailability;
                state.Changed += RefreshAvailability;
            }
            RefreshAvailability();
        }

        private void OnDestroy()
        {
            if (state != null)
            {
                state.Changed -= RefreshAvailability;
            }
        }

        private void Update()
        {
            if (visualRoot == null || !visualRoot.gameObject.activeSelf)
            {
                return;
            }
            animationTime += Time.deltaTime;
            visualRoot.localRotation = visualBaseRotation *
                Quaternion.Euler(
                    0f,
                    Mathf.Sin(animationTime * idleTurnSpeed) *
                    idleTurnDegrees,
                    0f);
        }

        public void Configure(
            string configuredWorldEncounterId,
            EncounterDefinition configuredEncounter,
            WorldEncounterTriggerMode configuredTriggerMode,
            bool configuredPersistVictory,
            ExplorationStateSaveComponent configuredState,
            CombatController configuredCombat,
            Transform configuredInteractionPoint = null,
            Transform configuredVisualRoot = null,
            WorldEncounterRespawnMode configuredRespawnMode =
                WorldEncounterRespawnMode.None,
            float configuredRespawnDelay = 20f)
        {
            worldEncounterId = NormalizeId(
                configuredWorldEncounterId);
            encounter = configuredEncounter;
            triggerMode = configuredTriggerMode;
            respawnMode = configuredRespawnMode;
            persistVictory = configuredRespawnMode ==
                WorldEncounterRespawnMode.Timed
                    ? false
                    : configuredPersistVictory;
            respawnDelay = Mathf.Max(0f, configuredRespawnDelay);
            state = configuredState;
            combat = configuredCombat;
            interactionPoint = configuredInteractionPoint;
            visualRoot = configuredVisualRoot;
        }

        public bool CanInteract(GameObject interactor)
        {
            return (triggerMode == WorldEncounterTriggerMode.Interaction || safeReturnPoint != null) && CanBeginEncounter;
        }

        public string GetPrompt()
        {
            if (confirmationDialogue != null && GetComponent<WorldChestPresentation>() != null)
                return ExplorationLocalization.Get("chest.open", "Open the chest", "Apri il baule");
            return ExplorationLocalization.Get(
                "encounter.engage",
                "Engage {0}",
                "Affronta {0}",
                encounter?.DisplayName?.Resolve() ??
                worldEncounterId);
        }

        public string Interact(GameObject interactor)
        {
            return BeginEncounter()
                ? string.Empty
                : ExplorationLocalization.Get(
                    "encounter.unavailable",
                    "The enemy cannot be engaged right now.",
                    "Non puoi affrontare questo nemico ora.");
        }

        public void OnCombatEncounterCompleted(
            EncounterDefinition completedEncounter,
            CombatOutcomeCommitResult result)
        {
            if (!engaged ||
                completedEncounter != encounter ||
                result == null)
            {
                return;
            }

            engaged = false;
            if (result.Outcome == CombatOutcome.Victory ||
                result.Outcome == CombatOutcome.Scripted)
            {
                if (!persistVictory)
                {
                    defeatedThisSession = true;
                }
                if (victoryDialogue != null && result.Outcome == CombatOutcome.Victory)
                    victoryCoroutine = StartCoroutine(PresentVictoryAfterCombat());

                if (respawnMode == WorldEncounterRespawnMode.Timed &&
                    !persistVictory)
                {
                    if (respawnCoroutine != null)
                    {
                        StopCoroutine(respawnCoroutine);
                    }
                    respawnCoroutine = StartCoroutine(
                        RespawnAfterDelay());
                }
            }
            RefreshAvailability();
        }

        private void OnTriggerEnter(Collider other)
        {
            if (triggerMode != WorldEncounterTriggerMode.Contact ||
                other == null ||
                other.GetComponentInParent<PlayerInputReader>() == null)
            {
                return;
            }
            BeginEncounter();
        }

        public bool TryBeginEncounter()
        {
            return TryBeginEncounter(false);
        }

        private bool TryBeginEncounter(bool confirmed)
        {
            if (!CanBeginEncounter)
            {
                return false;
            }

            CombatController resolvedCombat = ResolveCombat();
            if (resolvedCombat == null || !resolvedCombat.HasRequiredParty(encounter))
            {
                FindFirstObjectByType<InteractionPromptView>()?.ShowMessage(encounter.RequiredPartyWarning.Resolve());
                return false;
            }
            if (confirmationDialogue != null && !confirmed)
            {
                if (!DialogueController.TryStartDialogue(confirmationDialogue, gameObject)) return false;
                introducing = true;
                introductionCoroutine = StartCoroutine(FinishConfirmation(FindFirstObjectByType<DialogueController>()));
                return true;
            }
            var dialogueState = FindFirstObjectByType<DialogueSaveComponent>();
            if (approachDialogue != null && dialogueState?.HasCompleted(approachDialogue.ConversationId) != true)
            {
                if (!DialogueController.TryStartDialogue(approachDialogue, gameObject)) return false;
                introducing = true;
                introductionCoroutine = StartCoroutine(FinishIntroduction());
                return true;
            }
            if (safeReturnPoint != null)
            {
                var checkpoint = FindFirstObjectByType<CheckpointService>();
                if (checkpoint == null || !checkpoint.ActivateCheckpoint(new CheckpointSaveData {
                    valid = true, checkpointId = "encounter." + worldEncounterId,
                    sceneName = SceneManager.GetActiveScene().name,
                    position = new SerializableVector3(safeReturnPoint.position), rotationY = safeReturnPoint.eulerAngles.y,
                    displayNameEnglish = encounter.DisplayName.EnglishFallback, displayNameItalian = encounter.DisplayName.ItalianFallback
                }) || (GameSaveManager.IsValidSlot(GameSaveManager.ActiveSlotIndex) && !checkpoint.LastActivationPersisted))
                {
                    FindFirstObjectByType<InteractionPromptView>()?.ShowMessage(ExplorationLocalization.Get("encounter.checkpoint_failed",
                        "The attempt could not be saved. Interact with the patrol to retry.",
                        "Impossibile salvare il tentativo. Interagisci con il presidio per riprovare."));
                    return false;
                }
            }
            if (resolvedCombat == null ||
                !resolvedCombat.StartEncounter(encounter, gameObject))
            {
                return false;
            }

            engaged = true;
            RefreshAvailability();
            return true;
        }

        private IEnumerator FinishIntroduction()
        {
            while (DialogueController.IsDialogueActive) yield return null;
            introducing = false;
            introductionCoroutine = null;
            if (FindFirstObjectByType<DialogueSaveComponent>()?.HasCompleted(approachDialogue.ConversationId) == true)
            {
                while (!CombatController.CanStartFromInteraction || !DialogueController.CanStartFromInteraction) yield return null;
                TryBeginEncounter();
            }
        }

        private IEnumerator FinishConfirmation(DialogueController controller)
        {
            while (controller != null && controller.ActiveDialogue != null) yield return null;
            introducing = false;
            introductionCoroutine = null;
            // A saved choice is not permission to start a new attempt after load or abort.
            if (controller != null && controller.LastCompletedDialogue == confirmationDialogue &&
                controller.LastCompletedEndNodeId == acceptedEndNodeId)
            {
                while (!CombatController.CanStartFromInteraction || !DialogueController.CanStartFromInteraction) yield return null;
                TryBeginEncounter(true);
            }
        }

        private IEnumerator PresentVictoryAfterCombat()
        {
            while (CombatController.IsCombatActive) yield return null;
            victoryCoroutine = null;
            if (FindFirstObjectByType<DialogueSaveComponent>()?.HasCompleted(victoryDialogue.ConversationId) != true)
                DialogueController.TryStartDialogue(victoryDialogue, gameObject);
        }

        private void OnDisable()
        {
            if (introductionCoroutine != null) StopCoroutine(introductionCoroutine);
            if (victoryCoroutine != null) StopCoroutine(victoryCoroutine);
            introductionCoroutine = null;
            victoryCoroutine = null;
            introducing = false;
        }

        private bool BeginEncounter()
        {
            return TryBeginEncounter();
        }

        private void ResolveReferences()
        {
            ResolveState();
            ResolveCombat();
            if (visualRoot == null)
            {
                visualRoot = transform;
            }
        }

        private ExplorationStateSaveComponent ResolveState()
        {
            if (state == null)
            {
                state = FindFirstObjectByType<
                    ExplorationStateSaveComponent>(
                        FindObjectsInactive.Include);
            }
            return state;
        }

        private CombatController ResolveCombat()
        {
            if (combat == null)
            {
                combat = FindFirstObjectByType<CombatController>(
                    FindObjectsInactive.Include);
            }
            return combat;
        }

        private void RefreshAvailability()
        {
            bool available = !IsDefeated && (!hideWhenActivationConditionsFail ||
                StoryConditionEvaluator.Evaluate(activationConditions, StoryConditionContext.ResolveScene()));
            if (visualRoot != null && visualRoot != transform)
            {
                visualRoot.gameObject.SetActive(available);
            }
            for (int i = 0; i < interactionColliders.Length; i++)
            {
                if (interactionColliders[i] != null)
                {
                    interactionColliders[i].enabled =
                        available && !engaged;
                }
            }

            bool currentlyAvailable = available && !engaged;
            if (currentlyAvailable != lastAvailable)
            {
                lastAvailable = currentlyAvailable;
                AvailabilityChanged?.Invoke();
            }
        }

        private IEnumerator RespawnAfterDelay()
        {
            if (respawnDelay > 0f)
            {
                yield return new WaitForSeconds(respawnDelay);
            }
            else
            {
                yield return null;
            }

            respawnCoroutine = null;
            defeatedThisSession = false;
            RefreshAvailability();
            Respawned?.Invoke();
        }

        private static string NormalizeId(string value)
        {
            return value?.Trim().ToLowerInvariant();
        }

        private void OnValidate()
        {
            worldEncounterId = NormalizeId(worldEncounterId);
            respawnDelay = Mathf.Max(0f, respawnDelay);
            if (respawnMode == WorldEncounterRespawnMode.Timed)
            {
                persistVictory = false;
            }
        }
    }
}
