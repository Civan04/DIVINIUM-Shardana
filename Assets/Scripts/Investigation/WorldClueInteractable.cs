using System;
using DiviniumShardana.Audio;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Quests;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Story;
using UnityEngine;

namespace DiviniumShardana.Investigation
{
    [DisallowMultipleComponent]
    public sealed class WorldClueInteractable :
        MonoBehaviour,
        IInteractable
    {
        [SerializeField] private InvestigationCaseDefinition caseDefinition;
        [SerializeField] private string clueId;
        [SerializeField] private InvestigationStateSaveComponent state;
        [SerializeField] private QuestLogSaveComponent quests;
        [SerializeField] private StoryConditionSet availabilityConditions =
            new StoryConditionSet();
        [SerializeField] private Transform interactionPoint;
        [SerializeField] private GameObject clueVisual;
        [SerializeField] private Collider[] interactionColliders =
            Array.Empty<Collider>();
        [SerializeField] private bool hideUntilAvailable = true;
        [SerializeField] private bool hideAfterDiscovery = true;
        [SerializeField, Min(0.05f)] private float refreshInterval = 0.2f;

        private float nextRefreshTime;
        private bool isAvailable;

        public InvestigationCaseDefinition CaseDefinition =>
            caseDefinition;
        public string ClueId => clueId;
        public bool IsAvailable => isAvailable;
        public bool IsDiscovered =>
            caseDefinition != null && state != null &&
            state.IsClueDiscovered(caseDefinition.CaseId, clueId);
        public Transform InteractionTransform => interactionPoint != null
            ? interactionPoint
            : transform;

        private void Awake()
        {
            ResolveReferences();
            SubscribeToState();
            RefreshState(true);
        }

        private void OnDestroy()
        {
            if (state != null)
            {
                state.Changed -= HandleStateChanged;
            }
        }

        private void Update()
        {
            if (Time.unscaledTime < nextRefreshTime)
            {
                return;
            }
            nextRefreshTime = Time.unscaledTime + refreshInterval;
            RefreshState(false);
        }

        public void Configure(
            InvestigationCaseDefinition configuredCase,
            string configuredClueId,
            InvestigationStateSaveComponent configuredState,
            QuestLogSaveComponent configuredQuests,
            StoryConditionSet configuredAvailabilityConditions,
            Transform configuredInteractionPoint,
            GameObject configuredClueVisual,
            Collider[] configuredInteractionColliders,
            bool configuredHideUntilAvailable = true,
            bool configuredHideAfterDiscovery = true)
        {
            if (state != null)
            {
                state.Changed -= HandleStateChanged;
            }
            caseDefinition = configuredCase;
            clueId = NormalizeId(configuredClueId);
            state = configuredState;
            quests = configuredQuests;
            availabilityConditions = configuredAvailabilityConditions ??
                new StoryConditionSet();
            interactionPoint = configuredInteractionPoint;
            clueVisual = configuredClueVisual;
            interactionColliders = configuredInteractionColliders ??
                Array.Empty<Collider>();
            hideUntilAvailable = configuredHideUntilAvailable;
            hideAfterDiscovery = configuredHideAfterDiscovery;
            SubscribeToState();
            RefreshState(true);
        }

        public bool CanInteract(GameObject interactor)
        {
            return enabled &&
                gameObject.activeInHierarchy &&
                isAvailable &&
                !IsDiscovered;
        }

        public string GetPrompt()
        {
            InvestigationClueDefinition clue =
                caseDefinition?.FindClue(clueId);
            string name = clue?.DisplayName?.Resolve();
            return InvestigationLocalization.Get(
                "clue.inspect",
                "Examine {0}",
                "Esamina {0}",
                string.IsNullOrWhiteSpace(name) ? clueId : name);
        }

        public string Interact(GameObject interactor)
        {
            RefreshState(false);
            if (!CanInteract(interactor) ||
                caseDefinition?.FindClue(clueId) == null ||
                state == null)
            {
                UIAudioService.Play(UISound.Error);
                return InvestigationLocalization.Get(
                    "clue.unavailable",
                    "There is nothing more to learn here.",
                    "Qui non c'\u00e8 altro da scoprire.");
            }

            bool discovered = state.DiscoverClue(
                caseDefinition.CaseId,
                clueId);
            if (!discovered)
            {
                return string.Empty;
            }
            quests?.ApplyObjectiveEvent(
                QuestObjectiveKind.DiscoverClue,
                BuildObjectiveTarget(caseDefinition.CaseId, clueId));
            RefreshState(true);
            UIAudioService.Play(UISound.Submit);
            PlayerSpritePresenter.PlayInteractionPose(interactor, PlayerSpritePose.Inspect, InteractionTransform.position);
            return InvestigationLocalization.Get(
                "clue.discovered",
                "Evidence added: {0}",
                "Indizio aggiunto: {0}",
                caseDefinition.FindClue(clueId).DisplayName.Resolve());
        }

        public void RefreshState(bool force)
        {
            ResolveReferences();
            bool available = caseDefinition != null &&
                caseDefinition.FindClue(clueId) != null &&
                StoryConditionEvaluator.Evaluate(
                    availabilityConditions,
                    StoryConditionContext.ResolveScene());
            bool discovered = IsDiscovered;
            bool changed = available != isAvailable;
            isAvailable = available;
            if (!changed && !force)
            {
                return;
            }

            bool showVisual =
                (isAvailable || !hideUntilAvailable) &&
                (!discovered || !hideAfterDiscovery);
            if (clueVisual != null)
            {
                clueVisual.SetActive(showVisual);
            }
            SetCollidersEnabled(
                interactionColliders,
                isAvailable && !discovered);
        }

        public static string BuildObjectiveTarget(
            string caseId,
            string clueId)
        {
            return NormalizeId(caseId) + "." + NormalizeId(clueId);
        }

        private void ResolveReferences()
        {
            if (state == null)
            {
                state = FindFirstObjectByType<
                    InvestigationStateSaveComponent>(
                        FindObjectsInactive.Include);
                SubscribeToState();
            }
            quests ??= FindFirstObjectByType<QuestLogSaveComponent>(
                FindObjectsInactive.Include);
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
            RefreshState(true);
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
            clueId = NormalizeId(clueId);
            availabilityConditions ??= new StoryConditionSet();
            interactionColliders ??= Array.Empty<Collider>();
            refreshInterval = Mathf.Max(0.05f, refreshInterval);
        }

        private static string NormalizeId(string value)
        {
            return value?.Trim().ToLowerInvariant().Replace("|", "");
        }
    }
}
