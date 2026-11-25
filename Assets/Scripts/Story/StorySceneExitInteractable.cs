using DiviniumShardana.Audio;
using DiviniumShardana.GameData;
using DiviniumShardana.Gameplay;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.UI;
using UnityEngine;

namespace DiviniumShardana.Story
{
    [DisallowMultipleComponent]
    public sealed class StorySceneExitInteractable :
        MonoBehaviour,
        IInteractable
    {
        [SerializeField] private string exitId;
        [SerializeField] private LocalizedGameText displayName =
            new LocalizedGameText();
        [SerializeField] private LocalizedGameText lockedMessage =
            new LocalizedGameText();
        [SerializeField] private StoryConditionSet requirements =
            new StoryConditionSet();
        [SerializeField] private string destinationSceneName;
        [SerializeField] private string destinationArrivalId;
        [SerializeField] private bool saveBeforeTransition = true;
        [SerializeField] private Transform interactionPoint;
        [SerializeField] private GameSaveSession saveSession;

        public string ExitId => exitId;
        public StoryConditionSet Requirements => requirements;
        public string DestinationSceneName => destinationSceneName;
        public string DestinationArrivalId => destinationArrivalId;
        public bool IsUnlocked => StoryConditionEvaluator.Evaluate(
            requirements,
            StoryConditionContext.ResolveScene());
        public Transform InteractionTransform => interactionPoint != null
            ? interactionPoint
            : transform;

        public void Configure(
            string configuredExitId,
            LocalizedGameText configuredDisplayName,
            LocalizedGameText configuredLockedMessage,
            StoryConditionSet configuredRequirements,
            string configuredDestinationSceneName,
            string configuredDestinationArrivalId,
            bool configuredSaveBeforeTransition,
            Transform configuredInteractionPoint,
            GameSaveSession configuredSaveSession)
        {
            exitId = NormalizeId(configuredExitId);
            displayName = configuredDisplayName ??
                new LocalizedGameText();
            lockedMessage = configuredLockedMessage ??
                new LocalizedGameText();
            requirements = configuredRequirements ??
                new StoryConditionSet();
            destinationSceneName =
                configuredDestinationSceneName?.Trim();
            destinationArrivalId = NormalizeId(
                configuredDestinationArrivalId);
            saveBeforeTransition = configuredSaveBeforeTransition;
            interactionPoint = configuredInteractionPoint;
            saveSession = configuredSaveSession;
        }

        public bool CanInteract(GameObject interactor)
        {
            return enabled &&
                gameObject.activeInHierarchy &&
                !string.IsNullOrWhiteSpace(destinationSceneName) &&
                !string.IsNullOrWhiteSpace(destinationArrivalId) &&
                !LoadingScreen.IsLoading;
        }

        public string GetPrompt()
        {
            string resolvedName = ResolveDisplayName();
            return IsUnlocked
                ? StoryLocalization.Get(
                    "exit.travel",
                    "Travel to {0}",
                    "Vai a {0}",
                    resolvedName)
                : StoryLocalization.Get(
                    "exit.inspect",
                    "Inspect {0}",
                    "Esamina {0}",
                    resolvedName);
        }

        public string Interact(GameObject interactor)
        {
            if (!IsUnlocked)
            {
                UIAudioService.Play(UISound.Error);
                string message = lockedMessage?.Resolve();
                return string.IsNullOrWhiteSpace(message)
                    ? StoryLocalization.Get(
                        "exit.locked",
                        "The way forward is still closed.",
                        "Il passaggio e ancora chiuso.")
                    : message;
            }

            saveSession ??= FindFirstObjectByType<GameSaveSession>(
                FindObjectsInactive.Include);
            if (!StorySceneTransitionService.TryTravel(
                    destinationSceneName,
                    destinationArrivalId,
                    saveSession,
                    saveBeforeTransition))
            {
                UIAudioService.Play(UISound.Error);
                return StoryLocalization.Get(
                    "exit.unavailable",
                    "The destination is currently unavailable.",
                    "La destinazione non \u00e8 disponibile al momento.");
            }

            UIAudioService.Play(UISound.Submit);
            return StoryLocalization.Get(
                "exit.loading",
                "Travelling to {0}...",
                "Viaggio verso {0}...",
                ResolveDisplayName());
        }

        private string ResolveDisplayName()
        {
            string resolved = displayName?.Resolve();
            return string.IsNullOrWhiteSpace(resolved)
                ? exitId
                : resolved;
        }

        private void OnValidate()
        {
            exitId = NormalizeId(exitId);
            displayName ??= new LocalizedGameText();
            lockedMessage ??= new LocalizedGameText();
            requirements ??= new StoryConditionSet();
            destinationSceneName = destinationSceneName?.Trim();
            destinationArrivalId = NormalizeId(
                destinationArrivalId);
        }

        private static string NormalizeId(string value)
        {
            return value?.Trim().ToLowerInvariant();
        }
    }
}
