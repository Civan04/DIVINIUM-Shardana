using System;
using DiviniumShardana.Audio;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Party;
using DiviniumShardana.SaveSystem;
using DiviniumShardana.Story;
using UnityEngine;

namespace DiviniumShardana.World
{
    public enum WorldRestSiteStatus
    {
        Rested,
        AlreadyRested,
        PartyUnavailable,
        InvalidRequest,
        SaveFailed
    }

    public readonly struct WorldRestSiteResult
    {
        public WorldRestSiteResult(
            WorldRestSiteStatus status,
            PartyRecoveryResult recovery,
            bool saveAttempted,
            bool saveSucceeded)
        {
            Status = status;
            Recovery = recovery;
            SaveAttempted = saveAttempted;
            SaveSucceeded = saveSucceeded;
        }

        public WorldRestSiteStatus Status { get; }
        public PartyRecoveryResult Recovery { get; }
        public bool SaveAttempted { get; }
        public bool SaveSucceeded { get; }
    }

    [DisallowMultipleComponent]
    public sealed class WorldRestSiteInteractable :
        MonoBehaviour,
        IInteractable
    {
        [SerializeField] private string restSiteId;
        [SerializeField] private LocalizedWorldText displayName =
            new LocalizedWorldText();
        [SerializeField] private PartyRosterComponent party;
        [SerializeField] private GameSaveSession saveSession;
        [SerializeField] private bool saveAfterRest;
        [SerializeField] private Transform interactionPoint;
        [SerializeField] private StoryConditionSet prerequisites = new StoryConditionSet();
        [SerializeField] private ExplorationStateSaveComponent exploration;
        [SerializeField] private string completedInteractionId;

        public string RestSiteId => restSiteId;
        public LocalizedWorldText DisplayName => displayName;
        public bool SaveAfterRest => saveAfterRest;
        public StoryConditionSet Prerequisites => prerequisites;
        public string CompletedInteractionId => completedInteractionId;
        public WorldRestSiteResult LastResult { get; private set; }
        public Transform InteractionTransform =>
            interactionPoint != null ? interactionPoint : transform;
        public event Action<WorldRestSiteResult> RestCompleted;

        public void Configure(
            string configuredRestSiteId,
            LocalizedWorldText configuredDisplayName,
            PartyRosterComponent configuredParty,
            GameSaveSession configuredSaveSession = null,
            bool configuredSaveAfterRest = false,
            Transform configuredInteractionPoint = null)
        {
            restSiteId = NormalizeId(configuredRestSiteId);
            displayName = configuredDisplayName ??
                new LocalizedWorldText();
            party = configuredParty;
            saveSession = configuredSaveSession;
            saveAfterRest = configuredSaveAfterRest;
            interactionPoint = configuredInteractionPoint;
        }

        public void ConfigureCompletion(StoryConditionSet conditions,
            ExplorationStateSaveComponent owner, string interactionId)
        {
            prerequisites = conditions ?? new StoryConditionSet();
            exploration = owner;
            completedInteractionId = NormalizeId(interactionId);
        }

        public bool CanInteract(GameObject interactor)
        {
            return enabled &&
                gameObject.activeInHierarchy &&
                !string.IsNullOrWhiteSpace(restSiteId) &&
                ResolveParty() != null &&
                StoryConditionEvaluator.Evaluate(prerequisites, StoryConditionContext.ResolveScene()) &&
                GameSaveSession.IsGameplayReady && !GameplayTimeCoordinator.IsPaused;
        }

        public string GetPrompt()
        {
            return ExplorationLocalization.Get(
                "rest_site.rest",
                "Rest at {0}",
                "Riposa presso {0}",
                ResolveName());
        }

        public string Interact(GameObject interactor)
        {
            if (CanInteract(interactor) && (PartyRecoveryUtility.EvaluateActiveParty(ResolveParty()).NeedsRecovery || !string.IsNullOrWhiteSpace(completedInteractionId)) &&
                RestTransition.TryBegin(this, () => Rest(interactor))) return string.Empty;
            return Rest(interactor);
        }

        private string Rest(GameObject interactor)
        {
            PartyRosterComponent resolvedParty = ResolveParty();
            if (!CanInteract(interactor))
            {
                return Complete(
                    WorldRestSiteStatus.InvalidRequest,
                    default,
                    false,
                    false);
            }

            PartyRecoveryPreview preview =
                PartyRecoveryUtility.EvaluateActiveParty(
                    resolvedParty);
            if (!preview.HasActiveParty)
            {
                return Complete(
                    WorldRestSiteStatus.PartyUnavailable,
                    default,
                    false,
                    false);
            }
            bool recordsRest = !string.IsNullOrWhiteSpace(completedInteractionId);
            if (!preview.NeedsRecovery && !recordsRest)
            {
                return Complete(
                    WorldRestSiteStatus.AlreadyRested,
                    default,
                    false,
                    false);
            }

            PartyRecoveryResult recovery = default;
            bool saveAttempted = saveAfterRest;
            GameSaveSession session = saveAttempted ? ResolveSaveSession() : null;
            bool saveSucceeded = (!saveAttempted || session != null) &&
                (!recordsRest || exploration != null) &&
                GameSaveCommitCoordinator.TryExecute(session, "rest." + restSiteId,
                    new IGameSaveParticipant[] { resolvedParty, exploration }, () =>
                    {
                        recovery = PartyRecoveryUtility.RecoverActiveParty(resolvedParty);
                        if (recordsRest && !exploration.IsInteractionCompleted(completedInteractionId))
                            return exploration.MarkInteractionCompleted(completedInteractionId);
                        return true;
                    }, out _, recordReceipt: false);
            if (!saveSucceeded)
                return Complete(WorldRestSiteStatus.SaveFailed, default, saveAttempted, false);
            return Complete(
                WorldRestSiteStatus.Rested,
                recovery,
                saveAttempted,
                saveSucceeded);
        }

        private string Complete(
            WorldRestSiteStatus status,
            PartyRecoveryResult recovery,
            bool saveAttempted,
            bool saveSucceeded)
        {
            LastResult = new WorldRestSiteResult(
                status,
                recovery,
                saveAttempted,
                saveSucceeded);
            RestCompleted?.Invoke(LastResult);

            bool success = status == WorldRestSiteStatus.Rested ||
                status == WorldRestSiteStatus.AlreadyRested;
            UIAudioService.Play(
                success ? UISound.Submit : UISound.Error);
            switch (status)
            {
                case WorldRestSiteStatus.SaveFailed:
                    return ExplorationLocalization.Get("rest_site.save_failed",
                        "Rest could not be saved. HP and conditions are unchanged; try again.",
                        "Impossibile salvare il riposo. HP e status sono rimasti invariati; riprova.");
                case WorldRestSiteStatus.Rested:
                    return ExplorationLocalization.Get(
                        "rest_site.recovered",
                        "The party rested at {0}. HP and conditions were fully restored.",
                        "Il party ha riposato presso {0}. Gli HP e le condizioni sono stati ripristinati completamente.",
                        ResolveName());
                case WorldRestSiteStatus.AlreadyRested:
                    return ExplorationLocalization.Get(
                        "rest_site.already_full",
                        "The party does not need to recover.",
                        "Il party non ha bisogno di cure.");
                case WorldRestSiteStatus.PartyUnavailable:
                    return ExplorationLocalization.Get(
                        "rest_site.no_party",
                        "There is no active party to recover.",
                        "Non c'\u00e8 un party attivo da curare.");
                default:
                    return ExplorationLocalization.Get(
                        "rest_site.unavailable",
                        "This rest site is unavailable.",
                        "Questo luogo di sosta non \u00e8 disponibile.");
            }
        }

        private string ResolveName()
        {
            string resolved = displayName?.Resolve();
            return string.IsNullOrWhiteSpace(resolved)
                ? restSiteId
                : resolved;
        }

        private PartyRosterComponent ResolveParty()
        {
            if (party == null)
            {
                party = FindFirstObjectByType<
                    PartyRosterComponent>(
                        FindObjectsInactive.Include);
            }
            return party;
        }

        private GameSaveSession ResolveSaveSession()
        {
            if (saveSession == null)
            {
                saveSession = FindFirstObjectByType<GameSaveSession>(
                    FindObjectsInactive.Include);
            }
            return saveSession;
        }

        private static string NormalizeId(string value)
        {
            return value?.Trim().ToLowerInvariant();
        }

        private void OnValidate()
        {
            restSiteId = NormalizeId(restSiteId);
            displayName ??= new LocalizedWorldText();
        }
    }
}
