using System;
using DiviniumShardana.Audio;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Dialogue;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Story;
using UnityEngine;

namespace DiviniumShardana.World
{
    [DisallowMultipleComponent]
    public sealed class WorldShortcutInteractable :
        MonoBehaviour,
        IInteractable
    {
        [SerializeField] private string shortcutId;
        [SerializeField] private LocalizedWorldText displayName =
            new LocalizedWorldText();
        [SerializeField] private ExplorationStateSaveComponent state;
        [SerializeField] private Transform interactionPoint;
        [SerializeField] private GameObject lockedVisual;
        [SerializeField] private GameObject openedVisual;
        [SerializeField] private Collider[] blockingColliders =
            Array.Empty<Collider>();
        [SerializeField] private Collider[] interactionColliders =
            Array.Empty<Collider>();
        [SerializeField] private StoryConditionSet prerequisites = new StoryConditionSet();
        [SerializeField] private LocalizedWorldText actionPrompt;
        [SerializeField] private LocalizedWorldText openedText;
        [SerializeField] private LocalizedWorldText repeatText;
        [SerializeField] private DialogueAsset openingDialogue;
        [SerializeField] private bool inspectWhenOpen;
        [SerializeField] private bool requireInnerSide;
        public string LastCommitError { get; private set; }

        public string ShortcutId => shortcutId;
        public LocalizedWorldText DisplayName => displayName;
        public bool IsUnlocked =>
            ResolveState()?.IsShortcutUnlocked(shortcutId) == true;
        public Transform InteractionTransform =>
            interactionPoint != null ? interactionPoint : transform;
        public event Action Unlocked;

        public void ConfigureAccess(StoryConditionSet requirements, LocalizedWorldText prompt,
            LocalizedWorldText opened, LocalizedWorldText repeat, DialogueAsset presentation = null, bool innerSideOnly = false)
        {
            prerequisites = requirements ?? new StoryConditionSet();
            actionPrompt = prompt;
            openedText = opened;
            repeatText = repeat;
            openingDialogue = presentation;
            inspectWhenOpen = true;
            requireInnerSide = innerSideOnly;
        }

        private void Awake()
        {
            ExplorationStateSaveComponent resolvedState =
                ResolveState();
            if (resolvedState != null)
            {
                resolvedState.Changed -= RefreshState;
                resolvedState.Changed += RefreshState;
            }
            RefreshState();
        }

        private void OnDestroy()
        {
            if (state != null)
            {
                state.Changed -= RefreshState;
            }
        }

        public void Configure(
            string configuredShortcutId,
            LocalizedWorldText configuredDisplayName,
            ExplorationStateSaveComponent configuredState,
            Transform configuredInteractionPoint,
            GameObject configuredLockedVisual,
            GameObject configuredOpenedVisual,
            Collider[] configuredBlockingColliders,
            Collider[] configuredInteractionColliders)
        {
            shortcutId = NormalizeId(configuredShortcutId);
            displayName = configuredDisplayName ??
                new LocalizedWorldText();
            state = configuredState;
            interactionPoint = configuredInteractionPoint;
            lockedVisual = configuredLockedVisual;
            openedVisual = configuredOpenedVisual;
            blockingColliders = configuredBlockingColliders ??
                Array.Empty<Collider>();
            interactionColliders = configuredInteractionColliders ??
                Array.Empty<Collider>();
        }

        public bool CanInteract(GameObject interactor)
        {
            return enabled &&
                gameObject.activeInHierarchy &&
                !string.IsNullOrWhiteSpace(shortcutId) &&
                ResolveState() != null &&
                GameSaveSession.IsGameplayReady && DialogueController.CanStartFromInteraction &&
                StoryConditionEvaluator.Evaluate(prerequisites, StoryConditionContext.ResolveScene()) &&
                (!requireInnerSide || IsUnlocked || interactor != null &&
                    Vector3.Dot(interactor.transform.position - InteractionTransform.position, InteractionTransform.forward) >= -0.1f) &&
                (!IsUnlocked || inspectWhenOpen);
        }

        public string GetPrompt()
        {
            if (!string.IsNullOrWhiteSpace(actionPrompt?.EntryKey)) return actionPrompt.Resolve();
            return ExplorationLocalization.Get(
                "shortcut.open",
                "Open {0}",
                "Apri {0}",
                ResolveName());
        }

        public string Interact(GameObject interactor)
        {
            LastCommitError = null;
            if (!CanInteract(interactor)) return string.Empty;
            ExplorationStateSaveComponent resolvedState =
                ResolveState();
            if (resolvedState == null ||
                string.IsNullOrWhiteSpace(shortcutId))
            {
                UIAudioService.Play(UISound.Error);
                return ExplorationLocalization.Get(
                    "shortcut.unavailable",
                    "This shortcut cannot be opened.",
                    "Questa scorciatoia non pu\u00f2 essere aperta.");
            }
            if (IsUnlocked)
            {
                if (openingDialogue != null && FindFirstObjectByType<DialogueSaveComponent>()?.HasCompleted(openingDialogue.ConversationId) != true &&
                    DialogueController.TryStartDialogue(openingDialogue, gameObject)) return string.Empty;
                if (repeatText != null && !string.IsNullOrWhiteSpace(repeatText.EntryKey)) return repeatText.Resolve();
                return ExplorationLocalization.Get(
                    "shortcut.already_open",
                    "The shortcut is already open.",
                    "La scorciatoia \u00e8 gi\u00e0 aperta.");
            }

            if (!GameSaveCommitCoordinator.TryExecute(FindFirstObjectByType<GameSaveSession>(),
                "shortcut." + shortcutId, new IGameSaveParticipant[] { resolvedState },
                () => resolvedState.MarkShortcutUnlocked(shortcutId), out string error, recordReceipt: false))
            {
                LastCommitError = error;
                UIAudioService.Play(UISound.Error);
                return ExplorationLocalization.Get(
                    "shortcut.retry",
                    "The shortcut could not be saved. Try again.",
                    "Impossibile salvare l'apertura della scorciatoia. Riprova.");
            }

            RefreshState();
            Unlocked?.Invoke();
            UIAudioService.Play(UISound.Submit);
            if (openingDialogue != null && DialogueController.TryStartDialogue(openingDialogue, gameObject)) return string.Empty;
            if (!string.IsNullOrWhiteSpace(openedText?.EntryKey)) return openedText.Resolve();
            return ExplorationLocalization.Get(
                "shortcut.opened",
                "Shortcut opened: {0}.",
                "Scorciatoia aperta: {0}.",
                ResolveName());
        }

        private string ResolveName()
        {
            string resolved = displayName?.Resolve();
            return string.IsNullOrWhiteSpace(resolved)
                ? shortcutId
                : resolved;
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

        private void RefreshState()
        {
            bool unlocked = IsUnlocked && StoryConditionEvaluator.Evaluate(prerequisites, StoryConditionContext.ResolveScene());
            if (lockedVisual != null)
            {
                lockedVisual.SetActive(!unlocked);
            }
            if (openedVisual != null)
            {
                openedVisual.SetActive(unlocked);
            }
            SetCollidersEnabled(blockingColliders, !unlocked);
            SetCollidersEnabled(interactionColliders, !unlocked || inspectWhenOpen);
        }

        private static void SetCollidersEnabled(
            Collider[] colliders,
            bool value)
        {
            if (colliders == null)
            {
                return;
            }
            for (int i = 0; i < colliders.Length; i++)
            {
                if (colliders[i] != null)
                {
                    colliders[i].enabled = value;
                }
            }
        }

        private static string NormalizeId(string value)
        {
            return value?.Trim().ToLowerInvariant();
        }

        private void OnValidate()
        {
            shortcutId = NormalizeId(shortcutId);
            displayName ??= new LocalizedWorldText();
            blockingColliders ??= Array.Empty<Collider>();
            interactionColliders ??= Array.Empty<Collider>();
        }
    }
}
