using System.Collections;
using DiviniumShardana.Dialogue;
using DiviniumShardana.Gameplay;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Settings;
using DiviniumShardana.Story;
using UnityEngine;

namespace DiviniumShardana.World
{
    // Temporary staging only. Dialogue and story owners persist the completed preparation.
    [DisallowMultipleComponent]
    public sealed class WorldPreparationInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private DialogueAsset dialogue;
        [SerializeField] private StoryConditionSet prerequisites = new StoryConditionSet();
        [SerializeField] private LocalizedWorldText prompt = new LocalizedWorldText();
        [SerializeField] private MovingMechanismPart[] parts = new MovingMechanismPart[0];
        [SerializeField] private GameObject actors;
        [SerializeField] private GameObject preparationOnlyActor;
        [SerializeField] private Renderer playerVisual;
        [SerializeField, Min(0.1f)] private float duration = 3f;
        private GameSaveSession session;
        private Coroutine routine;
        private bool staged;
        private bool hiddenPlayer;
        private bool originalPlayerVisible;
        public DialogueAsset Dialogue => dialogue;
        public StoryConditionSet Prerequisites => prerequisites;
        public bool IsPreparing => routine != null;
        public Transform InteractionTransform => transform;

        public void Configure(DialogueAsset conversation, StoryConditionSet requirements, LocalizedWorldText action,
            MovingMechanismPart[] movingParts, GameObject sceneActors, Renderer visual, GameObject workActor)
        {
            dialogue = conversation; prerequisites = requirements; prompt = action;
            parts = movingParts; actors = sceneActors; playerVisual = visual; preparationOnlyActor = workActor;
        }

        private bool Completed => dialogue != null &&
            FindFirstObjectByType<DialogueSaveComponent>()?.HasCompleted(dialogue.ConversationId) == true;

        public bool CanInteract(GameObject interactor) => isActiveAndEnabled && !IsPreparing && dialogue != null &&
            !Completed && GameSaveSession.IsGameplayReady && PlayerInputReader.CanReadGameplayInput &&
            DialogueController.CanStartFromInteraction && StoryConditionEvaluator.Evaluate(prerequisites, StoryConditionContext.ResolveScene());

        public string GetPrompt() => prompt.Resolve();
        public string Interact(GameObject interactor)
        {
            if (CanInteract(interactor)) routine = StartCoroutine(Prepare());
            return string.Empty;
        }

        private IEnumerator Prepare()
        {
            session = FindFirstObjectByType<GameSaveSession>();
            session?.SuspendSaving(this); GameplayTimeCoordinator.Pause(this);
            if (playerVisual != null)
            {
                originalPlayerVisible = playerVisual.enabled; hiddenPlayer = true; playerVisual.enabled = false;
            }
            actors?.SetActive(true);
            preparationOnlyActor?.SetActive(true);
            // Keep a non-null routine handle even when reduced motion skips the interpolation.
            yield return null;
            float elapsed = 0f;
            while (elapsed < duration && !GameSettingsStore.ReduceMotion)
            {
                elapsed += Time.unscaledDeltaTime; Apply(Mathf.Clamp01(elapsed / duration)); yield return null;
            }
            Apply(1f); staged = true;
            preparationOnlyActor?.SetActive(false);
            Release(); routine = null;
            if (!DialogueController.TryStartDialogue(dialogue, gameObject)) staged = false;
        }

        private void Update()
        {
            if (IsPreparing) return;
            bool speaking = FindFirstObjectByType<DialogueController>()?.ActiveDialogue == dialogue;
            if (!speaking) staged = false;
            Apply(Completed || staged ? 1f : 0f);
            actors?.SetActive(speaking);
        }

        private void Apply(float progress)
        {
            foreach (var part in parts)
                if (part?.transform != null)
                    part.transform.localPosition = Vector3.Lerp(part.closedPosition, part.openPosition, Mathf.SmoothStep(0f, 1f, progress));
        }

        private void Release()
        {
            session?.ResumeSaving(this); GameplayTimeCoordinator.Resume(this);
            if (hiddenPlayer && playerVisual != null) playerVisual.enabled = originalPlayerVisible;
            hiddenPlayer = false;
        }

        private void OnDisable()
        {
            if (routine != null) StopCoroutine(routine);
            routine = null; staged = false; Release(); Apply(Completed ? 1f : 0f); actors?.SetActive(false);
        }
    }
}
