using System;
using DiviniumShardana.Audio;
using DiviniumShardana.GameData;
using DiviniumShardana.Gameplay;
using UnityEngine;

namespace DiviniumShardana.Story
{
    [DisallowMultipleComponent]
    public sealed class StoryRouteGateInteractable :
        MonoBehaviour,
        IInteractable
    {
        [SerializeField] private string gateId;
        [SerializeField] private LocalizedGameText displayName =
            new LocalizedGameText();
        [SerializeField] private LocalizedGameText lockedMessage =
            new LocalizedGameText();
        [SerializeField] private StoryConditionSet openConditions =
            new StoryConditionSet();
        [SerializeField] private Transform interactionPoint;
        [SerializeField] private GameObject lockedVisual;
        [SerializeField] private GameObject openedVisual;
        [SerializeField] private Collider[] blockingColliders =
            Array.Empty<Collider>();
        [SerializeField] private Collider[] interactionColliders =
            Array.Empty<Collider>();
        [SerializeField, Min(0.05f)] private float refreshInterval =
            0.2f;
        [SerializeField] private bool allowReturnFromBlockedSide;
        private CharacterController returningPlayer;
        private bool ignoresReturningPlayer;

        private float nextRefreshTime;
        private bool isOpen;

        public string GateId => gateId;
        public StoryConditionSet OpenConditions => openConditions;
        public bool IsOpen => isOpen;
        public Transform InteractionTransform => interactionPoint != null
            ? interactionPoint
            : transform;
        public event Action<bool> OpenStateChanged;

        private void Awake()
        {
            RefreshState(true);
        }

        private void Update()
        {
            RefreshReturnCollision();
            if (Time.unscaledTime < nextRefreshTime)
            {
                return;
            }
            nextRefreshTime = Time.unscaledTime + refreshInterval;
            RefreshState(false);
        }

        private void OnDisable() => SetReturnCollision(false);

        private void RefreshReturnCollision()
        {
            if (!allowReturnFromBlockedSide || isOpen)
            {
                SetReturnCollision(false);
                return;
            }
            if (returningPlayer == null) returningPlayer = FindFirstObjectByType<PlayerMotor>()?.GetComponent<CharacterController>();
            if (returningPlayer == null) return;
            float side = Vector3.Dot(returningPlayer.transform.position - transform.position, transform.forward);
            // Keep the pair ignored until the capsule has cleared the closed gate on its return side.
            SetReturnCollision(side > 0f || (ignoresReturningPlayer && side > -0.8f));
        }

        private void SetReturnCollision(bool ignore)
        {
            if (ignoresReturningPlayer == ignore) return;
            if (returningPlayer != null)
                foreach (var blocker in blockingColliders)
                    if (blocker != null) Physics.IgnoreCollision(blocker, returningPlayer, ignore);
            ignoresReturningPlayer = ignore;
        }

        public void Configure(
            string configuredGateId,
            LocalizedGameText configuredDisplayName,
            LocalizedGameText configuredLockedMessage,
            StoryConditionSet configuredOpenConditions,
            Transform configuredInteractionPoint,
            GameObject configuredLockedVisual,
            GameObject configuredOpenedVisual,
            Collider[] configuredBlockingColliders,
            Collider[] configuredInteractionColliders,
            float configuredRefreshInterval = 0.2f)
        {
            gateId = NormalizeId(configuredGateId);
            displayName = configuredDisplayName ??
                new LocalizedGameText();
            lockedMessage = configuredLockedMessage ??
                new LocalizedGameText();
            openConditions = configuredOpenConditions ??
                new StoryConditionSet();
            interactionPoint = configuredInteractionPoint;
            lockedVisual = configuredLockedVisual;
            openedVisual = configuredOpenedVisual;
            blockingColliders = configuredBlockingColliders ??
                Array.Empty<Collider>();
            interactionColliders = configuredInteractionColliders ??
                Array.Empty<Collider>();
            refreshInterval = Mathf.Max(
                0.05f,
                configuredRefreshInterval);
            RefreshState(true);
        }

        public bool CanInteract(GameObject interactor)
        {
            return enabled && gameObject.activeInHierarchy && !isOpen;
        }

        public string GetPrompt()
        {
            return StoryLocalization.Get(
                "gate.inspect",
                "Inspect {0}",
                "Esamina {0}",
                ResolveDisplayName());
        }

        public string Interact(GameObject interactor)
        {
            RefreshState(false);
            if (isOpen)
            {
                return string.Empty;
            }
            UIAudioService.Play(UISound.Error);
            string message = lockedMessage?.Resolve();
            return string.IsNullOrWhiteSpace(message)
                ? StoryLocalization.Get(
                    "gate.locked",
                    "This route is still closed.",
                    "Questo percorso e ancora chiuso.")
                : message;
        }

        public void RefreshState(bool force)
        {
            bool shouldOpen = StoryConditionEvaluator.Evaluate(
                openConditions,
                StoryConditionContext.ResolveScene());
            bool changed = shouldOpen != isOpen;
            isOpen = shouldOpen;
            if (!changed && !force)
            {
                return;
            }

            if (lockedVisual != null)
            {
                lockedVisual.SetActive(!isOpen);
            }
            if (openedVisual != null)
            {
                openedVisual.SetActive(isOpen);
            }
            SetCollidersEnabled(blockingColliders, !isOpen);
            SetCollidersEnabled(interactionColliders, !isOpen);
            if (changed)
            {
                OpenStateChanged?.Invoke(isOpen);
            }
        }

        private string ResolveDisplayName()
        {
            string resolved = displayName?.Resolve();
            return string.IsNullOrWhiteSpace(resolved)
                ? gateId
                : resolved;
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

        private void OnValidate()
        {
            gateId = NormalizeId(gateId);
            displayName ??= new LocalizedGameText();
            lockedMessage ??= new LocalizedGameText();
            openConditions ??= new StoryConditionSet();
            blockingColliders ??= Array.Empty<Collider>();
            interactionColliders ??= Array.Empty<Collider>();
            refreshInterval = Mathf.Max(0.05f, refreshInterval);
        }

        private static string NormalizeId(string value)
        {
            return value?.Trim().ToLowerInvariant();
        }
    }
}
