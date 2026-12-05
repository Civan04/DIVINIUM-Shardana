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
        [SerializeField] private CanvasGroup blackout;
        [SerializeField] private GameObject clutter;
        [SerializeField] private AudioSource workAudio;
        [SerializeField] private AudioClip[] workSounds;
        public bool IsPreparedVisually => Completed || staged || dialogue != null &&
            FindFirstObjectByType<DialogueController>()?.ActiveDialogue == dialogue;
        public float BlackoutOpacity => blackout != null ? blackout.alpha : 0;
        public DialogueAsset Dialogue => dialogue;
        public StoryConditionSet Prerequisites => prerequisites;
        public bool IsPreparing => routine != null;
        public Transform InteractionTransform => transform;
        public void ConfigureBlackout(CanvasGroup curtain, GameObject disorder, AudioSource audio, AudioClip[] sounds)
        { blackout = curtain; clutter = disorder; workAudio = audio; workSounds = sounds; }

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
            if (blackout != null)
            {
                yield return Fade(1, .55f);
                for (int i = 0; i < 3; i++)
                {
                    if (workAudio != null && workSounds?.Length > 0)
                        workAudio.PlayOneShot(workSounds[i % workSounds.Length], .24f);
                    yield return new WaitForSecondsRealtime(.65f);
                }
                Apply(1); staged = true; if (clutter != null) clutter.SetActive(false);
                preparationOnlyActor?.SetActive(false);
                Release();
                if (!DialogueController.TryStartDialogue(dialogue, gameObject))
                { staged = false; Apply(0); if (clutter != null) clutter.SetActive(true); }
                else { actors?.SetActive(true); GameplayTimeCoordinator.Pause(this); }
                yield return Fade(0, .8f);
                GameplayTimeCoordinator.Resume(this);
                routine = null;
                yield break;
            }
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
            Apply(IsPreparedVisually ? 1f : 0f);
            if (clutter != null) clutter.SetActive(!IsPreparedVisually);
            actors?.SetActive(speaking);
        }

        private void Apply(float progress)
        {
            foreach (var part in parts)
                if (part?.transform != null)
                    part.transform.localPosition = Vector3.Lerp(part.closedPosition, part.openPosition, Mathf.SmoothStep(0f, 1f, progress));
        }
        private IEnumerator Fade(float target, float seconds)
        {
            blackout.blocksRaycasts = true;
            float start = blackout.alpha;
            for (float time = 0; time < seconds; time += Time.unscaledDeltaTime)
            { blackout.alpha = Mathf.Lerp(start, target, Mathf.SmoothStep(0, 1, time / seconds)); yield return null; }
            blackout.alpha = target; blackout.blocksRaycasts = target > 0;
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
            if (workAudio != null) workAudio.Stop();
            if (blackout != null) { blackout.alpha = 0; blackout.blocksRaycasts = false; }
            if (clutter != null) clutter.SetActive(!Completed);
        }
    }
}
