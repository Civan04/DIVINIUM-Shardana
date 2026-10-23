using DiviniumShardana.Audio;
using DiviniumShardana.Gameplay;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.World;
using DiviniumShardana.Quests;
using UnityEngine;

namespace DiviniumShardana.Story
{
    // Protected story objects belong to exploration, never to the sellable/consumable bag.
    [DisallowMultipleComponent]
    public sealed class StoryObjectInspectionInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private string objectId;
        [SerializeField] private LocalizedWorldText displayName = new LocalizedWorldText();
        [SerializeField] private LocalizedWorldText inspectionText = new LocalizedWorldText();
        [SerializeField] private LocalizedWorldText collectedText = new LocalizedWorldText();
        [SerializeField] private LocalizedWorldText repeatText = new LocalizedWorldText();
        [SerializeField] private StoryConditionSet prerequisites = new StoryConditionSet();
        [SerializeField] private ExplorationStateSaveComponent state;
        [SerializeField] private GameObject objectVisual;

        public string ObjectId => objectId;
        public string LastCommitError { get; private set; }
        public bool IsCollected => ResolveState()?.IsPickupCollected(objectId) == true;
        public Transform InteractionTransform => transform;

        public void Configure(string id, LocalizedWorldText name, LocalizedWorldText inspection,
            LocalizedWorldText collected, LocalizedWorldText repeat,
            ExplorationStateSaveComponent owner, StoryConditionSet requirements = null,
            GameObject visual = null)
        {
            objectId = id?.Trim().ToLowerInvariant();
            displayName = name ?? new LocalizedWorldText();
            inspectionText = inspection ?? new LocalizedWorldText();
            collectedText = collected ?? new LocalizedWorldText();
            repeatText = repeat ?? new LocalizedWorldText();
            if (isActiveAndEnabled && state != null) state.Changed -= RefreshVisual;
            state = owner;
            if (isActiveAndEnabled && state != null) state.Changed += RefreshVisual;
            prerequisites = requirements ?? new StoryConditionSet();
            objectVisual = visual;
            RefreshVisual();
        }

        private void OnEnable()
        {
            if (ResolveState() != null) state.Changed += RefreshVisual;
            RefreshVisual();
        }

        private void OnDisable()
        {
            if (state != null) state.Changed -= RefreshVisual;
        }

        private void RefreshVisual()
        {
            if (objectVisual != null) objectVisual.SetActive(!IsCollected);
        }

        public bool CanInteract(GameObject interactor)
        {
            return enabled && gameObject.activeInHierarchy && GameSaveSession.IsGameplayReady &&
                !string.IsNullOrWhiteSpace(objectId) && ResolveState() != null &&
                StoryConditionEvaluator.Evaluate(prerequisites, StoryConditionContext.ResolveScene());
        }

        public string GetPrompt() => ExplorationLocalization.Get("poi.inspect",
            "Inspect {0}", "Esamina {0}", displayName.Resolve());

        public string Interact(GameObject interactor)
        {
            LastCommitError = null;
            if (!CanInteract(interactor)) return FailedMessage();
            if (IsCollected) return string.Empty;

            var quests = FindFirstObjectByType<QuestLogSaveComponent>();
            bool succeeded = GameSaveCommitCoordinator.TryExecute(
                FindFirstObjectByType<GameSaveSession>(), "story_object." + objectId,
                new IGameSaveParticipant[] { state, quests }, () =>
                {
                    if (!state.MarkPickupCollected(objectId)) return false;
                    quests?.ApplyObjectiveEvent(QuestObjectiveKind.Interaction, objectId);
                    return true;
                },
                out string error, recordReceipt: false);
            LastCommitError = error;
            if (!succeeded) return FailedMessage();

            PlayerSpritePresenter.PlayInteractionPose(interactor, PlayerSpritePose.Inspect, transform.position);
            UIAudioService.Play(UISound.Submit);
            return string.Empty;
        }

        private string FailedMessage()
        {
            UIAudioService.Play(UISound.Error);
            return ExplorationLocalization.Get("story_object.retry",
                "The inspection could not be saved. The object is still here; try again.",
                "Impossibile salvare l'ispezione. L'oggetto e ancora qui: riprova.");
        }

        private ExplorationStateSaveComponent ResolveState()
        {
            state ??= FindFirstObjectByType<ExplorationStateSaveComponent>(FindObjectsInactive.Include);
            return state;
        }

        private void OnValidate()
        {
            objectId = objectId?.Trim().ToLowerInvariant();
            displayName ??= new LocalizedWorldText();
            inspectionText ??= new LocalizedWorldText();
            collectedText ??= new LocalizedWorldText();
            repeatText ??= new LocalizedWorldText();
            prerequisites ??= new StoryConditionSet();
        }
    }
}
