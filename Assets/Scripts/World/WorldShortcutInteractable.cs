using System;
using DiviniumShardana.Audio;
using DiviniumShardana.Gameplay;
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

        public string ShortcutId => shortcutId;
        public LocalizedWorldText DisplayName => displayName;
        public bool IsUnlocked =>
            ResolveState()?.IsShortcutUnlocked(shortcutId) == true;
        public Transform InteractionTransform =>
            interactionPoint != null ? interactionPoint : transform;
        public event Action Unlocked;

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
                !IsUnlocked;
        }

        public string GetPrompt()
        {
            return ExplorationLocalization.Get(
                "shortcut.open",
                "Open {0}",
                "Apri {0}",
                ResolveName());
        }

        public string Interact(GameObject interactor)
        {
            ExplorationStateSaveComponent resolvedState =
                ResolveState();
            if (resolvedState == null ||
                string.IsNullOrWhiteSpace(shortcutId))
            {
                UIAudioService.Play(UISound.Error);
                return ExplorationLocalization.Get(
                    "shortcut.unavailable",
                    "This shortcut cannot be opened.",
                    "Questa scorciatoia non puo essere aperta.");
            }
            if (IsUnlocked)
            {
                return ExplorationLocalization.Get(
                    "shortcut.already_open",
                    "The shortcut is already open.",
                    "La scorciatoia e gia aperta.");
            }

            if (!resolvedState.MarkShortcutUnlocked(shortcutId))
            {
                UIAudioService.Play(UISound.Error);
                return ExplorationLocalization.Get(
                    "shortcut.unavailable",
                    "This shortcut cannot be opened.",
                    "Questa scorciatoia non puo essere aperta.");
            }

            RefreshState();
            Unlocked?.Invoke();
            UIAudioService.Play(UISound.Submit);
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
            bool unlocked = IsUnlocked;
            if (lockedVisual != null)
            {
                lockedVisual.SetActive(!unlocked);
            }
            if (openedVisual != null)
            {
                openedVisual.SetActive(unlocked);
            }
            SetCollidersEnabled(blockingColliders, !unlocked);
            SetCollidersEnabled(interactionColliders, !unlocked);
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
