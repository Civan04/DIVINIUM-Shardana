using System;
using DiviniumShardana.Audio;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Mapping;
using DiviniumShardana.SaveSystem;
using UnityEngine;

namespace DiviniumShardana.World
{
    [DisallowMultipleComponent]
    public sealed class WorldPointOfInterestInteractable :
        MonoBehaviour,
        IInteractable
    {
        [SerializeField] private string pointOfInterestId;
        [SerializeField] private LocalizedWorldText displayName =
            new LocalizedWorldText();
        [SerializeField] private LocalizedWorldText description =
            new LocalizedWorldText();
        [SerializeField] private LocalizedWorldText repeatDescription = new LocalizedWorldText();
        [SerializeField] private ExplorationStateSaveComponent state;
        [SerializeField] private MapSystemController mapSystem;
        [SerializeField] private GameProgressSaveComponent progress;
        [SerializeField] private string progressFlag;
        [SerializeField, Min(0f)] private float mapRevealRadius = 4.5f;
        [SerializeField] private Transform interactionPoint;

        public string PointOfInterestId => pointOfInterestId;
        public LocalizedWorldText DisplayName => displayName;
        public LocalizedWorldText Description => description;
        public LocalizedWorldText RepeatDescription => repeatDescription;

        public void ConfigureRepeatDescription(LocalizedWorldText text)
        {
            repeatDescription = text ?? new LocalizedWorldText();
        }
        public string ProgressFlag => progressFlag;
        public float MapRevealRadius => mapRevealRadius;
        public bool IsDiscovered =>
            ResolveState()?.IsPointOfInterestDiscovered(
                pointOfInterestId) == true;
        public Transform InteractionTransform =>
            interactionPoint != null ? interactionPoint : transform;
        public event Action Discovered;

        public void Configure(
            string configuredPointOfInterestId,
            LocalizedWorldText configuredDisplayName,
            LocalizedWorldText configuredDescription,
            ExplorationStateSaveComponent configuredState,
            MapSystemController configuredMapSystem,
            GameProgressSaveComponent configuredProgress = null,
            string configuredProgressFlag = null,
            float configuredMapRevealRadius = 4.5f,
            Transform configuredInteractionPoint = null)
        {
            pointOfInterestId = NormalizeId(
                configuredPointOfInterestId);
            displayName = configuredDisplayName ??
                new LocalizedWorldText();
            description = configuredDescription ??
                new LocalizedWorldText();
            state = configuredState;
            mapSystem = configuredMapSystem;
            progress = configuredProgress;
            progressFlag = configuredProgressFlag?.Trim();
            mapRevealRadius = Mathf.Max(
                0f,
                configuredMapRevealRadius);
            interactionPoint = configuredInteractionPoint;
        }

        public bool CanInteract(GameObject interactor)
        {
            return enabled &&
                gameObject.activeInHierarchy &&
                !string.IsNullOrWhiteSpace(pointOfInterestId) &&
                ResolveState() != null;
        }

        public string GetPrompt()
        {
            return ExplorationLocalization.Get(
                "poi.inspect",
                "Inspect {0}",
                "Esamina {0}",
                ResolveName());
        }

        public string Interact(GameObject interactor)
        {
            ExplorationStateSaveComponent resolvedState =
                ResolveState();
            if (resolvedState == null ||
                string.IsNullOrWhiteSpace(pointOfInterestId))
            {
                UIAudioService.Play(UISound.Error);
                return ExplorationLocalization.Get(
                    "poi.unavailable",
                    "This point of interest cannot be examined.",
                    "Questo punto di interesse non puo essere esaminato.");
            }

            bool firstDiscovery =
                resolvedState.MarkPointOfInterestDiscovered(
                    pointOfInterestId);
            PlayerSpritePresenter.PlayInteractionPose(interactor, PlayerSpritePose.Inspect, InteractionTransform.position);
            ResolveMapSystem()?.RevealAt(
                transform.position,
                mapRevealRadius);
            if (!string.IsNullOrWhiteSpace(progressFlag))
            {
                ResolveProgress()?.UnlockFlag(progressFlag);
            }
            if (firstDiscovery)
            {
                Discovered?.Invoke();
            }

            UIAudioService.Play(UISound.Submit);
            string repeated = !firstDiscovery ? repeatDescription?.Resolve() : null;
            return ExplorationLocalization.Get(
                firstDiscovery
                    ? "poi.discovered"
                    : "poi.inspected",
                firstDiscovery
                    ? "Point of interest discovered: {0}. {1}"
                    : "{0}: {1}",
                firstDiscovery
                    ? "Punto di interesse scoperto: {0}. {1}"
                    : "{0}: {1}",
                ResolveName(),
                !string.IsNullOrWhiteSpace(repeated) ? repeated : description?.Resolve() ?? string.Empty);
        }

        private string ResolveName()
        {
            string resolved = displayName?.Resolve();
            return string.IsNullOrWhiteSpace(resolved)
                ? pointOfInterestId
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

        private MapSystemController ResolveMapSystem()
        {
            if (mapSystem == null)
            {
                mapSystem = FindFirstObjectByType<
                    MapSystemController>(
                        FindObjectsInactive.Include);
            }
            return mapSystem;
        }

        private GameProgressSaveComponent ResolveProgress()
        {
            if (progress == null)
            {
                progress = FindFirstObjectByType<
                    GameProgressSaveComponent>(
                        FindObjectsInactive.Include);
            }
            return progress;
        }

        private static string NormalizeId(string value)
        {
            return value?.Trim().ToLowerInvariant();
        }

        private void OnValidate()
        {
            pointOfInterestId = NormalizeId(pointOfInterestId);
            progressFlag = progressFlag?.Trim();
            mapRevealRadius = Mathf.Max(0f, mapRevealRadius);
            displayName ??= new LocalizedWorldText();
            description ??= new LocalizedWorldText();
        }
    }
}
