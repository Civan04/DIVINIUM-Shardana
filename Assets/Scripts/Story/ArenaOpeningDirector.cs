using System.Collections;
using DiviniumShardana.Combat;
using DiviniumShardana.Dialogue;
using DiviniumShardana.Gameplay;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Settings;
using DiviniumShardana.UI;
using DiviniumShardana.World;
using UnityEngine;

namespace DiviniumShardana.Story
{
    [DefaultExecutionOrder(-10)]
    public sealed class ArenaOpeningDirector : MonoBehaviour
    {
        public const string IntroductionId = "gf01_arena_introduction";
        public const string FallId = "gf01_arena_pact_and_fall";
        [SerializeField] private StoryFlowController story;
        [SerializeField] private PlayerMotor player;
        [SerializeField] private WorldEncounterActor warrior;
        [SerializeField] private StoryActorApproach approach;
        [SerializeField] private Transform jumpStart;
        [SerializeField] private GameObject ritualStone;
        [SerializeField] private GameObject breach;
        [SerializeField] private ArenaCinematicCamera cinematicCamera;
        [SerializeField, Min(.1f)] private float jumpDuration = .65f;
        private Coroutine jump;
        private bool approachStarted;
        private PauseMenuController pause;
        private GameSaveSession saveSession;
        public bool IsApproaching => approach != null && approach.IsApproaching;
        public bool IsJumping => jump != null;
        public event System.Action BreachOpened;

        public void Configure(StoryFlowController flow, PlayerMotor motor, WorldEncounterActor actor,
            StoryActorApproach movement, Transform edge, GameObject stone, GameObject opening)
        { story = flow; player = motor; warrior = actor; approach = movement; jumpStart = edge; ritualStone = stone; breach = opening; }

        private void OnEnable()
        {
            if (story != null)
            {
                story.SequenceStarted += OnSequenceStarted;
                story.SequenceCompleted += OnSequenceCompleted;
            }
        }

        private void Update()
        {
            if (!GameSaveSession.IsGameplayReady || story == null || LoadingScreen.BlocksScenePresentation) return;
            if (warrior.IsDefeated || CombatController.IsCombatActive)
            { GameplayTimeCoordinator.Resume(this); return; }
            if (IsApproaching) { GameplayTimeCoordinator.Resume(this); return; }
            GameplayTimeCoordinator.Pause(this);
            if (LoadingScreen.IsLoading || CheatConsole.IsOpen || IsPaused()) return;
            if (!story.State.IsSequenceCompleted(IntroductionId))
            {
                if (!story.HasActiveSequence && !DialogueController.IsDialogueActive) story.TryBeginSequence(IntroductionId);
                return;
            }
            if (story.HasActiveSequence || DialogueController.IsDialogueActive || IsApproaching) return;
            if (cinematicCamera != null && cinematicCamera.isActiveAndEnabled && !cinematicCamera.HandoffComplete) return;
            // Transfer the input lock synchronously to the approach and then to combat.
            saveSession?.ResumeSaving(this);
            GameplayTimeCoordinator.Resume(this);
            if (!approachStarted) approachStarted = approach.TryBeginEncounter(warrior, player.gameObject);
            if (!IsApproaching && !CombatController.IsCombatActive) { approachStarted = false; GameplayTimeCoordinator.Pause(this); }
        }

        private void OnSequenceCompleted(StorySequenceDefinition sequence)
        {
            // The intro is already committed; prevent saving only during its camera handoff.
            if (sequence.SequenceId != IntroductionId || cinematicCamera == null || !cinematicCamera.isActiveAndEnabled) return;
            if (saveSession == null) saveSession = FindFirstObjectByType<GameSaveSession>();
            saveSession?.SuspendSaving(this);
        }

        private void OnSequenceStarted(StorySequenceDefinition sequence)
        {
            if (sequence.SequenceId != FallId || jumpStart == null || jump != null) return;
            GameplayTimeCoordinator.Pause(this);
            jump = StartCoroutine(JumpThroughBreach());
        }

        private IEnumerator JumpThroughBreach()
        {
            // The committed warrior blow opens the passage; Kaelo chooses the jump.
            if (ritualStone != null) ritualStone.SetActive(false);
            if (breach != null) breach.SetActive(true);
            BreachOpened?.Invoke();
            player.StopMotion();
            var body = player.GetComponent<CharacterController>();
            bool bodyEnabled = body.enabled;
            body.enabled = false;
            Vector3 safePosition = jumpStart.position; safePosition.y = .01f;
            player.transform.SetPositionAndRotation(safePosition, jumpStart.rotation);
            body.enabled = bodyEnabled;
            Physics.SyncTransforms();
            var presenter = player.GetComponentInChildren<PlayerSpritePresenter>();
            presenter?.FaceTowards(jumpStart.position + jumpStart.forward);
            float duration = GameSettingsStore.ReduceMotion ? 0f : jumpDuration;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                if (!LoadingScreen.IsLoading && !IsPaused() && !CheatConsole.IsOpen) elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                presenter?.SetNarrativeOffset(jumpStart.forward * (t * 1.2f) + Vector3.up *
                    (Mathf.Sin(t * Mathf.PI) * .4f - t * t * 2.5f));
                yield return null;
            }
            presenter?.SetNarrativeOffset(jumpStart.forward * 1.2f + Vector3.down * 2.5f);
            jump = null;
        }

        private bool IsPaused()
        {
            if (pause == null) pause = FindFirstObjectByType<PauseMenuController>();
            return pause != null && pause.IsPaused;
        }

        private void OnDisable()
        {
            if (story != null)
            {
                story.SequenceStarted -= OnSequenceStarted;
                story.SequenceCompleted -= OnSequenceCompleted;
            }
            saveSession?.ResumeSaving(this);
            if (jump != null) { StopCoroutine(jump); jump = null; }
            if (player != null) player.GetComponentInChildren<PlayerSpritePresenter>()?.SetNarrativeOffset(Vector3.zero);
            GameplayTimeCoordinator.Resume(this);
        }
    }
}
