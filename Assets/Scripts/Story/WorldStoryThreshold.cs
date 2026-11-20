using DiviniumShardana.GameData;
using DiviniumShardana.Gameplay;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.UI;
using UnityEngine;

namespace DiviniumShardana.Story
{
    [RequireComponent(typeof(BoxCollider))]
    [DisallowMultipleComponent]
    public sealed class WorldStoryThreshold : MonoBehaviour
    {
        [SerializeField] private StorySequenceDefinition sequence;
        [SerializeField] private StoryFlowController storyFlow;
        [SerializeField] private InteractionPromptView prompt;
        [SerializeField] private LocalizedGameText warning = new LocalizedGameText();
        [SerializeField] private LocalizedGameText recordedReward = new LocalizedGameText();
        [SerializeField] private string rewardNoticeHandledFlag;
        [SerializeField] private string rewardNoticeRequiredFlag;
        [SerializeField, Min(0.1f)] private float warningDistance = 4f;
        private PlayerMotor player;
        private bool warned;
        private bool attempted;
        private bool rewardShown;

        public StorySequenceDefinition Sequence => sequence;
        public string LastError { get; private set; }

        public void Configure(StorySequenceDefinition configuredSequence, StoryFlowController flow,
            InteractionPromptView view, LocalizedGameText approachWarning, LocalizedGameText rewardMessage,
            string noticeHandledFlag = "", string noticeRequiredFlag = "")
        {
            sequence = configuredSequence;
            storyFlow = flow;
            prompt = view;
            warning = approachWarning;
            recordedReward = rewardMessage;
            rewardNoticeHandledFlag = noticeHandledFlag;
            rewardNoticeRequiredFlag = noticeRequiredFlag;
        }

        private void Update()
        {
            if (!GameSaveSession.IsGameplayReady || LoadingScreen.IsLoading || sequence == null || storyFlow == null) return;
            player ??= FindFirstObjectByType<PlayerMotor>();
            if (player == null || !PlayerInputReader.CanReadGameplayInput) return;
            if (storyFlow.State.IsSequenceCompleted(sequence.SequenceId))
            {
                // A restored result can be displayed again; the view never awards experience.
                if (!rewardShown && FindFirstObjectByType<GameSaveSession>()?.HasCommittedEffect("story.complete." + sequence.SequenceId) == true &&
                    (string.IsNullOrEmpty(rewardNoticeRequiredFlag) ||
                    FindFirstObjectByType<GameProgressSaveComponent>()?.HasFlag(rewardNoticeRequiredFlag) == true) &&
                    (string.IsNullOrEmpty(rewardNoticeHandledFlag) ||
                    FindFirstObjectByType<GameProgressSaveComponent>()?.HasFlag(rewardNoticeHandledFlag) != true))
                {
                    rewardShown = true;
                    prompt?.ShowMessage(recordedReward?.Resolve(), 6f);
                }
                return;
            }
            float side = Vector3.Dot(transform.position - player.transform.position, transform.forward);
            // Controller contact callbacks can exit briefly while the body still overlaps the trigger.
            // After a failed write, rearm only once the player has fully retreated to the approach side.
            if (attempted && LastError != null && side > 0f &&
                !GetComponent<BoxCollider>().bounds.Intersects(player.GetComponent<CharacterController>().bounds))
                attempted = false;
            if (!warned && side > 0f && side <= warningDistance && storyFlow.CanBeginSequence(sequence.SequenceId))
            {
                warned = true;
                prompt?.ShowMessage(warning?.Resolve(), 6f);
            }
            if (side > warningDistance) warned = false;
        }

        private void OnTriggerStay(Collider other)
        {
            if (attempted || other.GetComponentInParent<PlayerMotor>() == null ||
                !PlayerInputReader.CanReadGameplayInput || storyFlow == null || sequence == null ||
                !storyFlow.CanBeginSequence(sequence.SequenceId)) return;
            attempted = true;
            if (!storyFlow.TryBeginImmediateSequence(sequence.SequenceId))
            {
                LastError = StoryLocalization.Get("threshold.save_failed",
                    "Saving failed. The exit and reward were not recorded. Step back and cross again to retry.",
                    "Salvataggio non riuscito. Uscita e premio non registrati. Torna indietro e attraversa di nuovo per riprovare.");
                prompt?.ShowMessage(LastError, 8f);
            }
            else LastError = null;
        }

        private void OnTriggerExit(Collider other)
        {
            if (LastError == null && other.GetComponentInParent<PlayerMotor>() != null) attempted = false;
        }
    }
}
