using System;
using DiviniumShardana.Combat;
using DiviniumShardana.Gameplay;
using UnityEngine;

namespace DiviniumShardana.World
{
    public enum WorldEncounterTriggerMode
    {
        Interaction,
        Contact
    }

    [DisallowMultipleComponent]
    public sealed class WorldEncounterActor :
        MonoBehaviour,
        IInteractable,
        ICombatEncounterCompletionHandler
    {
        [SerializeField] private string worldEncounterId;
        [SerializeField] private EncounterDefinition encounter;
        [SerializeField] private WorldEncounterTriggerMode triggerMode;
        [SerializeField] private bool persistVictory = true;
        [SerializeField] private ExplorationStateSaveComponent state;
        [SerializeField] private CombatController combat;
        [SerializeField] private Transform interactionPoint;
        [SerializeField] private Transform visualRoot;
        [SerializeField, Min(0f)] private float idleTurnDegrees = 8f;
        [SerializeField, Min(0f)] private float idleTurnSpeed = 1.4f;

        private Collider[] interactionColliders = Array.Empty<Collider>();
        private Quaternion visualBaseRotation;
        private float animationTime;
        private bool engaged;
        private bool defeatedThisSession;

        public string WorldEncounterId => worldEncounterId;
        public EncounterDefinition Encounter => encounter;
        public WorldEncounterTriggerMode TriggerMode => triggerMode;
        public bool PersistVictory => persistVictory;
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
            Transform configuredVisualRoot = null)
        {
            worldEncounterId = NormalizeId(
                configuredWorldEncounterId);
            encounter = configuredEncounter;
            triggerMode = configuredTriggerMode;
            persistVictory = configuredPersistVictory;
            state = configuredState;
            combat = configuredCombat;
            interactionPoint = configuredInteractionPoint;
            visualRoot = configuredVisualRoot;
        }

        public bool CanInteract(GameObject interactor)
        {
            return triggerMode ==
                    WorldEncounterTriggerMode.Interaction &&
                CanBeginEncounter;
        }

        public string GetPrompt()
        {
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
            if (result.Outcome == CombatOutcome.Victory)
            {
                ExplorationStateSaveComponent resolvedState =
                    persistVictory ? ResolveState() : null;
                if (resolvedState != null)
                {
                    resolvedState.MarkEncounterDefeated(worldEncounterId);
                }
                else
                {
                    defeatedThisSession = true;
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

        private bool BeginEncounter()
        {
            if (!CanBeginEncounter)
            {
                return false;
            }

            CombatController resolvedCombat = ResolveCombat();
            if (resolvedCombat == null ||
                !resolvedCombat.StartEncounter(encounter, gameObject))
            {
                return false;
            }

            engaged = true;
            RefreshAvailability();
            return true;
        }

        private bool CanBeginEncounter =>
            enabled &&
            gameObject.activeInHierarchy &&
            !engaged &&
            !IsDefeated &&
            encounter != null &&
            ResolveCombat() != null &&
            CombatController.CanStartFromInteraction;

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
            bool available = !IsDefeated;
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
        }

        private static string NormalizeId(string value)
        {
            return value?.Trim().ToLowerInvariant();
        }

        private void OnValidate()
        {
            worldEncounterId = NormalizeId(worldEncounterId);
        }
    }
}
