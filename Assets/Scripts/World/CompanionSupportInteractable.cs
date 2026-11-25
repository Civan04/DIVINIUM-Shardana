using System.Collections;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Party;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Story;
using UnityEngine;

namespace DiviniumShardana.World
{
    [DefaultExecutionOrder(-25)]
    public sealed class CompanionSupportInteractable : MonoBehaviour, IInteractable, IInteractionPriority
    {
        [SerializeField] private string interactionId = "gf01_veins_entrance_support";
        [SerializeField] private CompanionFollower companion;
        [SerializeField] private ExplorationStateSaveComponent state;
        [SerializeField] private WorldMechanismPresentation presentation;
        [SerializeField] private Transform actorPoint;
        [SerializeField] private LocalizedWorldText prompt = new LocalizedWorldText();
        [SerializeField] private LocalizedWorldText complete = new LocalizedWorldText();
        [SerializeField] private LocalizedWorldText unavailable = new LocalizedWorldText();
        [SerializeField] private LocalizedWorldText saveFailure = new LocalizedWorldText();
        [SerializeField] private bool migrateLegacyEntranceProgress = true;
        [SerializeField] private StoryConditionSet prerequisites = new StoryConditionSet();
        [SerializeField] private bool requireLineOfSight;
        [SerializeField] private Transform sightPoint;
        private Coroutine routine;
        private GameSaveSession blockedSession;
        private bool ownsPause;
        private bool restorePending = true;
        [SerializeField] private bool requiresAbilitySelection;
        public void ConfigureAbilitySelection(bool required) => requiresAbilitySelection = required;
        public string InteractionId => interactionId;
        public WorldMechanismPresentation AbilityPresentation => presentation;
        public Transform InteractionTransform => transform;
        public bool IsCompleted => state != null && state.IsInteractionCompleted(interactionId);
        public bool IsBusy => routine != null;
        public string LastSaveError { get; private set; }
        public int InteractionPriority => !IsCompleted || LastSaveError != null ? 1 : 0;

        public void ConfigureLayoutMigration(bool legacyEntrance) => migrateLegacyEntranceProgress = legacyEntrance;
        public void ConfigureLineOfSight(Transform point) { requireLineOfSight = true; sightPoint = point; }
        public void ConfigureRequirements(string id, StoryConditionSet requirements)
        {
            if (string.IsNullOrWhiteSpace(id)) throw new System.ArgumentException("An independent support ID is required.", nameof(id));
            interactionId = id.Trim().ToLowerInvariant();
            prerequisites = requirements ?? new StoryConditionSet();
        }

        public void Configure(CompanionFollower actor, ExplorationStateSaveComponent owner, WorldMechanismPresentation motion,
            Transform point, LocalizedWorldText action, LocalizedWorldText result, LocalizedWorldText missing, LocalizedWorldText failure)
        {
            if (state != null) state.Changed -= OnStateChanged;
            companion = actor; state = owner; presentation = motion; actorPoint = point;
            prompt = action; complete = result; unavailable = missing; saveFailure = failure;
            if (isActiveAndEnabled && state != null) state.Changed += OnStateChanged;
        }

        private void OnEnable() { if (state != null) state.Changed += OnStateChanged; restorePending = true; }
        private void OnStateChanged() { if (GameSaveSession.IsRestoring) restorePending = true; }
        private void OnDisable()
        {
            if (state != null) state.Changed -= OnStateChanged;
            if (routine != null) StopCoroutine(routine);
            routine = null; Release();
        }

        private void Update()
        {
            if (!restorePending || !GameSaveSession.IsGameplayReady || GameSaveSession.IsRestoring) return;
            restorePending = false;
            if (!migrateLegacyEntranceProgress) return;
            var save = FindFirstObjectByType<GameSaveSession>()?.CurrentSave;
            // Saves already beyond this newly added obstacle must retain their return route.
            if (save == null || save.sceneName != gameObject.scene.name || IsCompleted || companion?.IsAvailable != true) return;
            if (save.player.position.z <= -15.3f && !state.IsInteractionCompleted("pz_c1_ven_01") &&
                !state.IsEncounterDefeated("gf01_veins_patrol")) return;
            bool wasEnabled = presentation.enabled;
            presentation.enabled = false;
            state.MarkInteractionCompleted(interactionId);
            presentation.enabled = wasEnabled;
        }

        public bool CanInteract(GameObject interactor) => isActiveAndEnabled && routine == null && state != null &&
            (!requiresAbilitySelection || WorldAbilityWheel.IsAbilityInvocation) &&
            actorPoint != null && presentation != null && !presentation.IsAnimating && PlayerInputReader.CanReadGameplayInput &&
            StoryConditionEvaluator.Evaluate(prerequisites, StoryConditionContext.ResolveScene()) &&
            (!requireLineOfSight || HasLineOfSight(interactor));
        private bool HasLineOfSight(GameObject interactor)
        {
            if (interactor == null || sightPoint == null) return false;
            Vector3 origin = interactor.transform.position + Vector3.up, delta = sightPoint.position - origin;
            foreach (var hit in Physics.RaycastAll(origin, delta.normalized, delta.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                if (!hit.collider.transform.IsChildOf(interactor.transform) && !hit.collider.transform.IsChildOf(transform) &&
                    (companion == null || !hit.collider.transform.IsChildOf(companion.transform))) return false;
            return true;
        }
        public string GetPrompt() => prompt.Resolve();

        public string Interact(GameObject interactor)
        {
            if (!CanInteract(interactor)) return string.Empty;
            if (IsCompleted)
            {
                var session = FindFirstObjectByType<GameSaveSession>();
                if (LastSaveError != null && (session == null || !session.SaveNow())) return LastSaveError;
                LastSaveError = null; return complete.Resolve();
            }
            if (companion == null || !companion.IsAvailable) return unavailable.Resolve();
            var owner = FindFirstObjectByType<GameSaveSession>();
            if (owner == null || !owner.CanCommit(null) || !companion.TryBeginAction(this)) return string.Empty;
            blockedSession = owner; owner.SuspendSaving(this); GameplayTimeCoordinator.Pause(this); ownsPause = true;
            routine = StartCoroutine(Support(owner));
            return string.Empty;
        }

        private IEnumerator Support(GameSaveSession session)
        {
            // Always yield before completion so the handle cannot outlive an instant/reduced-motion action.
            yield return null;
            float deadline = Time.realtimeSinceStartup + 5f;
            bool reached = false;
            while (companion != null && companion.IsAvailable && Time.realtimeSinceStartup < deadline)
            {
                if (companion.MoveForAction(this, actorPoint.position, Time.unscaledDeltaTime)) { reached = true; break; }
                yield return null;
            }
            if (reached)
            {
                companion.Presenter?.PlayPose(PlayerSpritePose.Inspect, 1.5f, presentation.transform.position - actorPoint.position);
                yield return new WaitForSecondsRealtime(.2f);
                if (companion.IsAvailable && GameSaveCommitCoordinator.TryExecute(null, "environment." + interactionId,
                    new IGameSaveParticipant[] { state }, () => state.MarkInteractionCompleted(interactionId),
                    out _, recordReceipt: false))
                    while (presentation.IsAnimating) yield return null;
            }
            Release();
            routine = null;
            if (IsCompleted)
            {
                LastSaveError = session != null && session.SaveNow() ? null : saveFailure.Resolve();
                FindFirstObjectByType<InteractionPromptView>()?.ShowMessage(LastSaveError ?? complete.Resolve(), 6f);
            }
            else FindFirstObjectByType<InteractionPromptView>()?.ShowMessage(unavailable.Resolve(), 4f);
        }

        private void Release()
        {
            companion?.EndAction(this);
            blockedSession?.ResumeSaving(this); blockedSession = null;
            if (ownsPause) GameplayTimeCoordinator.Resume(this);
            ownsPause = false;
        }
    }
}
