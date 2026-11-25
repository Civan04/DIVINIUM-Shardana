using System;
using DiviniumShardana.Audio;
using DiviniumShardana.Gameplay;
using DiviniumShardana.GameData;
using UnityEngine;

namespace DiviniumShardana.Story
{
    [DisallowMultipleComponent]
    public sealed class StorySequenceInteractable :
        MonoBehaviour,
        IInteractable
    {
        [SerializeField] private StorySequenceDefinition sequence;
        [SerializeField] private StoryFlowController storyFlow;
        [SerializeField] private StoryActorApproach actorApproach;
        [SerializeField] private LocalizedGameText promptOverride = new LocalizedGameText();
        public void ConfigureApproach(StoryActorApproach approach) => actorApproach = approach;
        public void ConfigurePrompt(LocalizedGameText prompt) => promptOverride = prompt;
        [SerializeField] private Transform interactionPoint;
        [SerializeField] private GameObject availableVisual;
        [SerializeField] private Collider[] interactionColliders =
            Array.Empty<Collider>();
        [SerializeField, Min(0.05f)] private float refreshInterval =
            0.2f;

        private float nextRefreshTime;

        public StorySequenceDefinition Sequence => sequence;
        public Transform InteractionTransform => interactionPoint != null
            ? interactionPoint
            : transform;
        public bool IsConsumed =>
            sequence != null &&
            !sequence.Repeatable &&
            ResolveStoryFlow()?.State?.IsSequenceCompleted(
                sequence.SequenceId) == true;

        private void Awake()
        {
            RefreshState();
        }

        private void Update()
        {
            if (Time.unscaledTime < nextRefreshTime)
            {
                return;
            }
            nextRefreshTime = Time.unscaledTime + refreshInterval;
            RefreshState();
        }

        public void Configure(
            StorySequenceDefinition configuredSequence,
            StoryFlowController configuredStoryFlow,
            Transform configuredInteractionPoint,
            GameObject configuredAvailableVisual,
            Collider[] configuredInteractionColliders,
            float configuredRefreshInterval = 0.2f)
        {
            sequence = configuredSequence;
            storyFlow = configuredStoryFlow;
            interactionPoint = configuredInteractionPoint;
            availableVisual = configuredAvailableVisual;
            interactionColliders = configuredInteractionColliders ??
                Array.Empty<Collider>();
            refreshInterval = Mathf.Max(
                0.05f,
                configuredRefreshInterval);
            RefreshState();
        }

        public bool CanInteract(GameObject interactor)
        {
            return enabled &&
                gameObject.activeInHierarchy &&
                sequence != null &&
                ResolveStoryFlow() != null &&
                !IsConsumed;
        }

        public string GetPrompt()
        {
            if (promptOverride != null && !promptOverride.IsEmpty) return promptOverride.Resolve();
            string resolvedName =
                sequence?.DisplayName?.Resolve();
            if (string.IsNullOrWhiteSpace(resolvedName))
            {
                resolvedName = sequence?.SequenceId ?? string.Empty;
            }
            return StoryLocalization.Get(
                "sequence.begin",
                "Witness {0}",
                "Osserva {0}",
                resolvedName);
        }

        public string Interact(GameObject interactor)
        {
            StoryFlowController flow = ResolveStoryFlow();
            if (sequence == null || flow == null ||
                !(actorApproach != null ? actorApproach.TryBegin(flow, sequence, interactor) : flow.TryBeginSequence(sequence.SequenceId)))
            {
                UIAudioService.Play(UISound.Error);
                return StoryLocalization.Get(
                    "sequence.unavailable",
                    "This story moment is not available yet.",
                    "Questo momento della storia non \u00e8 ancora disponibile.");
            }

            UIAudioService.Play(UISound.Submit);
            return string.Empty;
        }

        public void RefreshState()
        {
            bool available = !IsConsumed;
            if (availableVisual != null)
            {
                availableVisual.SetActive(available);
            }
            SetCollidersEnabled(interactionColliders, available);
        }

        private StoryFlowController ResolveStoryFlow()
        {
            if (storyFlow == null)
            {
                storyFlow = FindFirstObjectByType<StoryFlowController>(
                    FindObjectsInactive.Include);
            }
            return storyFlow;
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
            interactionColliders ??= Array.Empty<Collider>();
            refreshInterval = Mathf.Max(0.05f, refreshInterval);
        }
    }
}
