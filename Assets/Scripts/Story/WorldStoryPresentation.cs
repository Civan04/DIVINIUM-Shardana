using DiviniumShardana.Dialogue;
using DiviniumShardana.Gameplay;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.UI;
using UnityEngine;

namespace DiviniumShardana.Story
{
    // Scene staging only: dialogue and story owners persist completion and pending presentation.
    [DisallowMultipleComponent]
    public sealed class WorldStoryPresentation : MonoBehaviour
    {
        [SerializeField] private string entranceFlag;
        [SerializeField] private string handledFlag;
        [SerializeField] private DialogueAsset dialogue;
        [SerializeField] private StorySequenceDefinition finalPresentation;
        [SerializeField] private GameObject companionVisual;
        [SerializeField] private GameObject[] hiddenHud;
        [SerializeField, Min(0f)] private float establishingDelay = 0.8f;
        [SerializeField] private bool useConditions;
        [SerializeField] private StoryConditionSet pendingConditions = new StoryConditionSet();
        [SerializeField] private string preparationSequenceId;
        private float readyAt = -1f;
        private GameProgressSaveComponent progress;
        private DialogueSaveComponent dialogueState;
        private GameSaveSession session;
        private bool holding;
        private bool[] hudDefaults;
        private NarrativeSlideshowController slideshow;

        public DialogueAsset Dialogue => dialogue;
        public GameObject CompanionVisual => companionVisual;
        public StoryConditionSet PendingConditions => pendingConditions;
        public string PreparationSequenceId => preparationSequenceId;

        public void Configure(string requiredFlag, string completedFlag, DialogueAsset conversation,
            StorySequenceDefinition presentation, GameObject companion, GameObject[] hud = null)
        {
            entranceFlag = requiredFlag;
            handledFlag = completedFlag;
            dialogue = conversation;
            finalPresentation = presentation;
            companionVisual = companion;
            hiddenHud = hud;
            useConditions = false;
            preparationSequenceId = null;
        }

        public void ConfigureConditions(StoryConditionSet conditions, DialogueAsset conversation,
            StorySequenceDefinition presentation, GameObject companion, GameObject[] hud = null)
        {
            Configure(null, null, conversation, presentation, companion, hud);
            pendingConditions = conditions ?? new StoryConditionSet();
            useConditions = true;
        }

        public void ConfigurePreparationSequence(string sequenceId) => preparationSequenceId = sequenceId;

        private void Update()
        {
            if (!GameSaveSession.IsGameplayReady || LoadingScreen.IsLoading) return;
            progress ??= FindFirstObjectByType<GameProgressSaveComponent>();
            dialogueState ??= FindFirstObjectByType<DialogueSaveComponent>();
            session ??= FindFirstObjectByType<GameSaveSession>();
            bool pending = IsPending();
            if (!pending) { readyAt = -1f; ReleaseHold(); return; }
            var flow = StoryFlowController.Instance;
            if (dialogue == null || finalPresentation == null || dialogueState == null || flow == null) return;
            if (DialogueController.IsDialogueActive || flow.HasActiveSequence || NarrativeSlideshowController.IsPlaying)
            { ReleaseHold(); return; }
            if (readyAt < 0f)
            {
                if (!PlayerInputReader.CanReadGameplayInput) return;
                readyAt = Time.unscaledTime + establishingDelay;
                holding = true;
                GameplayTimeCoordinator.Pause(this);
                session?.SuspendSaving(this);
            }
            if (Time.unscaledTime < readyAt) return;
            ReleaseHold();
            if (!PlayerInputReader.CanReadGameplayInput) return;
            if (!string.IsNullOrWhiteSpace(preparationSequenceId) && !flow.State.IsSequenceCompleted(preparationSequenceId))
            {
                // Commit the narrative morning before its dialogue; failed writes keep the world staged for retry.
                bool prepared = flow.TryBeginImmediateSequence(preparationSequenceId);
                readyAt = Time.unscaledTime + (prepared ? establishingDelay : 1f);
                holding = true;
                GameplayTimeCoordinator.Pause(this);
                session?.SuspendSaving(this);
                return;
            }
            if (dialogueState.HasCompleted(dialogue.ConversationId))
                flow.TryBeginSequence(finalPresentation.SequenceId);
            else if (DialogueController.CanStartFromInteraction)
                DialogueController.TryStartDialogue(dialogue, gameObject);
        }

        private bool IsPending() => useConditions
            ? !pendingConditions.IsEmpty && StoryConditionEvaluator.Evaluate(pendingConditions, StoryConditionContext.ResolveScene())
            : progress != null && progress.HasFlag(entranceFlag) && !progress.HasFlag(handledFlag);

        private void LateUpdate()
        {
            if (!GameSaveSession.IsGameplayReady || LoadingScreen.IsLoading) return;
            if (NarrativeSlideshowController.IsPlaying && slideshow == null)
                slideshow = FindFirstObjectByType<NarrativeSlideshowController>();
            // Completion can commit before the outgoing fade has released its actors.
            bool staging = NarrativeSlideshowController.IsPlaying
                ? slideshow != null && finalPresentation != null && slideshow.ActiveSlideshow == finalPresentation.Slideshow
                : IsPending();
            if (companionVisual != null) companionVisual.SetActive(staging);
            SetHudHidden(staging);
        }

        private void ReleaseHold()
        {
            if (!holding) return;
            holding = false;
            GameplayTimeCoordinator.Resume(this);
            session?.ResumeSaving(this);
        }

        private void SetHudHidden(bool hidden)
        {
            if (hiddenHud == null) return;
            if (hudDefaults == null)
            {
                hudDefaults = new bool[hiddenHud.Length];
                for (int i = 0; i < hiddenHud.Length; i++) hudDefaults[i] = hiddenHud[i] != null && hiddenHud[i].activeSelf;
            }
            for (int i = 0; i < hiddenHud.Length; i++)
                if (hiddenHud[i] != null) hiddenHud[i].SetActive(!hidden && hudDefaults[i]);
        }

        private void OnDisable()
        {
            ReleaseHold();
            readyAt = -1f;
            SetHudHidden(false);
            if (companionVisual != null) companionVisual.SetActive(false);
        }
    }
}
