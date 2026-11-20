using DiviniumShardana.Gameplay;
using DiviniumShardana.Dialogue;
using DiviniumShardana.Settings;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.UI;
using DiviniumShardana.World;
using UnityEngine;

namespace DiviniumShardana.Story
{
    public sealed class CellsOpeningDirector : MonoBehaviour
    {
        public enum TutorialKind { None, Movement, Interaction }
        public const string OpeningFlag = "GF01_CELLS_OPENING";
        public const string MovementLearnedFlag = "GF01_CELLS_MOVEMENT_LEARNED";
        public const string WakeSequenceId = "gf01_cells_wakeup";
        public const string WeightId = "gf01_inscribed_weight";
        public const string DepartureId = "gf01_cells_to_arena";
        public const string PrologueId = "gf01_prologue";
        public const string IntroQuestId = "gf01_examine_cell";
        public const string MovementDismissedFlag = "gf01_cells_move_hint_dismissed";
        public const string InteractionDismissedFlag = "gf01_cells_interact_hint_dismissed";
        public const string MissionAnnouncedFlag = "gf01_cells_mission_announced";
        public const string WeightAnnouncedFlag = "gf01_cells_weight_announced";

        [SerializeField] private StoryFlowController story;
        [SerializeField] private GameProgressSaveComponent progress;
        [SerializeField] private GameSaveSession session;
        [SerializeField] private ExplorationStateSaveComponent exploration;
        [SerializeField] private PlayerMotor player;
        [SerializeField] private PlayerSpritePresenter sprite;
        [SerializeField] private Transform seatedPosition;
        [SerializeField] private Vector3 seatedVisualOffset = new Vector3(-.34f, .1875f, 0f);
        [SerializeField] private StoryActorApproach guardApproach;
        [SerializeField] private CellsOpeningView view;
        [SerializeField] private QuestLogSaveComponent quests;
        [SerializeField, Min(1f)] private float tutorialDuration = 12f;
        [SerializeField, Min(1f)] private float noticeDuration = 5f;
        [SerializeField, Min(.1f)] private float standUpDuration = .65f;
        [SerializeField] private GameObject[] hiddenHud;
        private bool[] hudDefaults;
        private bool hudHidden;
        private bool seated;
        private bool standUpPending;
        private bool standUpStarted;
        private bool standUpFinishedFrame;
        private float standUpElapsed;
        private PauseMenuController pauseMenu;
        private bool measuredMovement;
        private Vector3 previousPosition;
        private float travelled;
        private float retryAt;
        private float nextHudRefresh;
        private Vector2 previousViewport;
        private float movementHintElapsed;
        private float interactionHintElapsed;
        private float noticeRemaining;
        private string noticeCaption;
        private string noticeTitle;
        public string LastTutorialCommitError { get; private set; }
        public CellsOpeningView View => view;
        public bool IsSeated => seated;
        public bool IsStandingUp => standUpPending;
        public float StandUpProgress => Mathf.Clamp01(standUpElapsed / StandDuration);
        private float StandDuration => GameSettingsStore.ReduceMotion ? .15f : standUpDuration;
        public TutorialKind TutorialStep { get; private set; }
        public float TutorialDuration => tutorialDuration;
        public float TutorialElapsed => TutorialStep == TutorialKind.Movement ? movementHintElapsed : interactionHintElapsed;

        public void Configure(StoryFlowController flow, GameProgressSaveComponent flags, GameSaveSession saves,
            ExplorationStateSaveComponent world, PlayerMotor motor, Transform seat, StoryActorApproach approach,
            CellsOpeningView hud, GameObject[] hidden)
        {
            story = flow; progress = flags; session = saves; exploration = world; player = motor;
            sprite = motor.GetComponentInChildren<PlayerSpritePresenter>(); seatedPosition = seat;
            guardApproach = approach; view = hud; hiddenHud = hidden;
            quests = FindFirstObjectByType<QuestLogSaveComponent>();
        }

        private void OnEnable()
        {
            if (quests == null) quests = FindFirstObjectByType<QuestLogSaveComponent>();
            if (story == null) return;
            story.SequenceStarted += OnSequenceStarted;
            story.SequenceCompleted += OnSequenceCompleted;
            story.State.Changed += OnStoryStateChanged;
        }

        private void OnSequenceStarted(StorySequenceDefinition sequence)
        {
            if (sequence.SequenceId == PrologueId || sequence.SequenceId == WakeSequenceId) SeatPlayer();
        }

        private void OnSequenceCompleted(StorySequenceDefinition sequence)
        {
            if (sequence.SequenceId == PrologueId)
            {
                GameplayTimeCoordinator.Pause(this);
                session.SuspendSaving(this);
            }
            if (sequence.SequenceId != WakeSequenceId) return;
            // The commit publishes before DialogueController closes its panel.
            standUpPending = true; standUpStarted = standUpFinishedFrame = false; standUpElapsed = 0f;
            GameplayTimeCoordinator.Pause(this); session.SuspendSaving(this);
        }

        private void SeatPlayer()
        {
            if (seated || seatedPosition == null || sprite == null) return;
            var controller = player.GetComponent<CharacterController>();
            player.StopMotion();
            bool enabled = controller.enabled;
            controller.enabled = false;
            player.transform.SetPositionAndRotation(seatedPosition.position, seatedPosition.rotation);
            controller.enabled = enabled;
            Physics.SyncTransforms();
            seated = sprite.PlayPose(PlayerSpritePose.Seated, float.MaxValue, seatedPosition.forward, seatedVisualOffset);
        }

        private void OnStoryStateChanged()
        {
            if (!GameSaveSession.IsRestoring) return;
            travelled = 0f; measuredMovement = false;
            nextHudRefresh = 0f;
            movementHintElapsed = interactionHintElapsed = noticeRemaining = 0f;
            TutorialStep = TutorialKind.None;
            view?.Hide();
            if (seated) sprite.ClearPose();
            seated = false;
            standUpPending = standUpStarted = false;
            GameplayTimeCoordinator.Resume(this); session?.ResumeSaving(this);
        }

        private void Update()
        {
            if (story == null || view == null || !GameSaveSession.IsGameplayReady) { view?.Hide(); return; }
            if (standUpPending)
            {
                SetHudHidden(true); view.Hide(); TutorialStep = TutorialKind.None;
                TickStandUp();
                return;
            }
            bool newOpening = progress.HasFlag(OpeningFlag);
            bool wakeComplete = story.State.IsSequenceCompleted(WakeSequenceId);
            if (story.State.ActiveSequenceId == WakeSequenceId && !seated) SeatPlayer();
            if (seated && wakeComplete) { sprite.ClearPose(); seated = false; }
            if (newOpening && !wakeComplete && !story.HasActiveSequence)
            {
                GameplayTimeCoordinator.Pause(this);
                session.SuspendSaving(this);
                if (!NarrativeSlideshowController.IsPlaying && !LoadingScreen.BlocksScenePresentation && Time.unscaledTime >= retryAt)
                {
                    retryAt = Time.unscaledTime + 1f;
                    story.TryBeginSequence(WakeSequenceId);
                }
            }
            else
            {
                GameplayTimeCoordinator.Resume(this);
                session.ResumeSaving(this);
            }
            bool staged = story.HasActiveSequence || NarrativeSlideshowController.IsPlaying || guardApproach.IsApproaching ||
                (newOpening && !wakeComplete);
            SetHudHidden(staged);
            if (staged || LoadingScreen.IsLoading || !PlayerInputReader.CanReadGameplayInput ||
                story.State.IsSequenceCompleted(DepartureId))
            { view.Hide(); measuredMovement = false; nextHudRefresh = 0f; return; }
            if (newOpening && wakeComplete && !EnsureIntroQuest()) { view.Hide(); return; }
            if (!measuredMovement) { previousPosition = player.transform.position; measuredMovement = true; }
            float displacement = Vector3.ProjectOnPlane(player.transform.position - previousPosition, Vector3.up).magnitude;
            previousPosition = player.transform.position;
            if (displacement < 1f) travelled += displacement;
            if (newOpening && travelled >= .8f && !progress.HasFlag(MovementLearnedFlag) && Time.unscaledTime >= retryAt)
            {
                retryAt = Time.unscaledTime + 1f;
                GameSaveCommitCoordinator.TryExecute(session, "tutorial.cells.movement", new IGameSaveParticipant[] { progress },
                    () => { progress.UnlockFlag(MovementLearnedFlag); return true; }, out string error, recordReceipt: false);
                LastTutorialCommitError = error;
            }
            bool collected = exploration.IsPickupCollected(WeightId);
            bool interactionLearned = collected || exploration.DiscoveredPointOfInterestIds.Count > 0;
            TutorialKind previousStep = TutorialStep;
            TutorialStep = !newOpening ? TutorialKind.None
                : !progress.HasFlag(MovementLearnedFlag) && !progress.HasFlag(MovementDismissedFlag) ? TutorialKind.Movement
                : !interactionLearned && !progress.HasFlag(InteractionDismissedFlag) ? TutorialKind.Interaction : TutorialKind.None;
            if (TutorialStep == TutorialKind.Movement)
            {
                movementHintElapsed += Time.unscaledDeltaTime;
                if (movementHintElapsed >= tutorialDuration) CommitFlag(MovementDismissedFlag);
            }
            else if (TutorialStep == TutorialKind.Interaction)
            {
                interactionHintElapsed += Time.unscaledDeltaTime;
                if (interactionHintElapsed >= tutorialDuration) CommitFlag(InteractionDismissedFlag);
            }
            if (noticeRemaining > 0f) noticeRemaining -= Time.unscaledDeltaTime;
            if (newOpening && TutorialStep == TutorialKind.None && noticeRemaining <= 0f)
            {
                if (!progress.HasFlag(MissionAnnouncedFlag))
                    BeginNotice(MissionAnnouncedFlag, "cells.mission.new", "Nuova missione", "cells.mission.title", "Esamina la cella");
                else if (collected && !progress.HasFlag(WeightAnnouncedFlag))
                    BeginNotice(WeightAnnouncedFlag, "cells.mission.updated", "Missione aggiornata", "cells.goal.grate", "Raggiungi la grata e interagisci.");
            }
            view.ShowMissionNotice(noticeRemaining > 0f ? noticeCaption : null, noticeTitle);
            Vector2 viewport = view.canvas.pixelRect.size;
            if (Time.unscaledTime < nextHudRefresh && previousViewport == viewport && previousStep == TutorialStep) return;
            nextHudRefresh = Time.unscaledTime + .1f; previousViewport = viewport;
            string help = TutorialStep == TutorialKind.Movement
                ? StoryLocalization.Get("cells.help.move", "Use {MOVIMENTO} to move.", "Usa {MOVIMENTO} per muoverti.")
                : TutorialStep == TutorialKind.Interaction ? StoryLocalization.Get("cells.help.interact.collect", "Premi {INTERAZIONE} vicino a persone e oggetti per interagire o raccogliere ci\u00f2 che trovi.",
                    "Premi {INTERAZIONE} vicino a persone e oggetti per interagire o raccogliere ci\u00f2 che trovi.") : null;
            view.ShowTutorial(help, TutorialStep == TutorialKind.Movement, player.GetComponent<PlayerInputReader>());
        }

        private void TickStandUp()
        {
            if (DialogueController.IsDialogueActive || NarrativeSlideshowController.IsPlaying ||
                LoadingScreen.IsLoading || CheatConsole.IsOpen) return;
            if (pauseMenu == null) pauseMenu = FindFirstObjectByType<PauseMenuController>();
            if (pauseMenu != null && pauseMenu.IsPaused) return;
            if (!standUpStarted)
            {
                standUpStarted = true;
                sprite.PlayPose(PlayerSpritePose.StandUp, float.MaxValue, seatedPosition.forward, seatedVisualOffset);
                sprite.SetPoseProgress(0f);
                return;
            }
            standUpElapsed += Time.unscaledDeltaTime;
            sprite.SetPoseProgress(StandUpProgress);
            if (standUpElapsed < StandDuration) return;
            if (!standUpFinishedFrame) { standUpFinishedFrame = true; return; }
            sprite.ClearPose(); seated = false; standUpPending = standUpStarted = false;
            previousPosition = player.transform.position; travelled = 0f; measuredMovement = true;
            GameplayTimeCoordinator.Resume(this); session.ResumeSaving(this);
        }

        private bool EnsureIntroQuest()
        {
            if (quests == null) return false;
            if (quests.FindQuest(IntroQuestId) != null) return true;
            if (Time.unscaledTime < retryAt) return false;
            retryAt = Time.unscaledTime + 1f;
            bool saved = GameSaveCommitCoordinator.TryExecute(session, "cells.intro.migrate", new IGameSaveParticipant[] { quests }, () =>
            {
                if (!quests.SetQuestState(IntroQuestId, QuestSaveState.Active) || !quests.TrackQuest(IntroQuestId)) return false;
                if (exploration.IsPickupCollected(WeightId))
                    quests.ApplyObjectiveEvent(DiviniumShardana.Quests.QuestObjectiveKind.Interaction, WeightId);
                return true;
            }, out string error, recordReceipt: false);
            LastTutorialCommitError = error;
            return saved;
        }

        private bool CommitFlag(string flag)
        {
            if (Time.unscaledTime < retryAt) return false;
            retryAt = Time.unscaledTime + 1f;
            bool saved = GameSaveCommitCoordinator.TryExecute(session, "cells.hint." + flag, new IGameSaveParticipant[] { progress },
                () => { progress.UnlockFlag(flag); return true; }, out string error, recordReceipt: false);
            LastTutorialCommitError = error;
            return saved;
        }

        private void BeginNotice(string flag, string captionKey, string caption, string titleKey, string title)
        {
            if (!CommitFlag(flag)) return;
            noticeCaption = StoryLocalization.Get(captionKey, caption, caption);
            noticeTitle = StoryLocalization.Get(titleKey, title, title);
            noticeRemaining = noticeDuration;
        }

        private void SetHudHidden(bool hidden)
        {
            if (hiddenHud == null || hudHidden == hidden) return;
            if (hudDefaults == null)
            {
                hudDefaults = new bool[hiddenHud.Length];
                for (int i = 0; i < hiddenHud.Length; i++) hudDefaults[i] = hiddenHud[i] != null && hiddenHud[i].activeSelf;
            }
            hudHidden = hidden;
            for (int i = 0; i < hiddenHud.Length; i++)
                if (hiddenHud[i] != null) hiddenHud[i].SetActive(!hidden && hudDefaults[i]);
        }

        private void OnDisable()
        {
            if (story != null)
            {
                story.SequenceStarted -= OnSequenceStarted; story.SequenceCompleted -= OnSequenceCompleted;
                story.State.Changed -= OnStoryStateChanged;
            }
            if (seated) sprite?.ClearPose();
            seated = false; view?.Hide(); SetHudHidden(false);
            standUpPending = standUpStarted = false;
            GameplayTimeCoordinator.Resume(this); session?.ResumeSaving(this);
        }
    }
}
