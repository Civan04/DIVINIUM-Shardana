using System;
using System.Collections.Generic;
using System.Linq;
using DiviniumShardana.Gameplay;
using DiviniumShardana.Mapping;
using DiviniumShardana.Story;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace DiviniumShardana.SaveSystem
{
    public enum GameSaveInitializationState { Pending, Validating, RestoringData, PlacingPlayer, RefreshingWorld, Publishing, Ready, Failed }

    [DefaultExecutionOrder(-100)]
    public sealed class GameSaveSession : MonoBehaviour
    {
        private static GameSaveData pendingSceneRestore;
        private static readonly HashSet<GameSaveSession> Sessions = new HashSet<GameSaveSession>();
        private static GameSaveSession restoringSession;

        [SerializeField] private bool loadActiveSlotOnStart = true;
        [SerializeField] private bool createDebugSaveIfMissing;
        [SerializeField, Range(0, GameSaveManager.SaveSlotCount - 1)] private int debugSaveSlotIndex;
        [SerializeField] private bool autoSaveOnPause = true;
        [SerializeField] private bool autoSaveOnQuit = true;
        [SerializeField] private float autoSaveIntervalSeconds = 60f;
        [SerializeField] private string fallbackLocationName = "Prologue";

        private readonly List<Action> restoreNotifications = new List<Action>();
        private readonly HashSet<Object> saveBlockers = new HashSet<Object>();
        private GameSaveData currentSave;
        private float autoSaveTimer;

        public GameSaveData CurrentSave => currentSave;
        public GameSaveInitializationState InitializationState { get; private set; }
        public string InitializationError { get; private set; }
        public bool IsReady => InitializationState == GameSaveInitializationState.Ready;
        public static bool IsRestoring => restoringSession != null;
        public static bool IsGameplayReady => !Sessions.Any(session => session != null && !session.IsReady);
        public int ActiveSlotIndex => currentSave != null ? currentSave.slotIndex : GameSaveManager.ActiveSlotIndex;
        public bool IsSavingSuspended
        {
            get
            {
                PruneSaveBlockers();
                return !IsReady || GameSaveCommitCoordinator.IsCommitting || saveBlockers.Count > 0;
            }
        }

        [RuntimeInitializeOnLoadMethod(
            RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            pendingSceneRestore = null;
            Sessions.Clear();
            restoringSession = null;
        }

        private void Awake()
        {
            Sessions.Add(this);
            GameplayTimeCoordinator.Pause(this);
        }

        private void OnDestroy()
        {
            Sessions.Remove(this);
            GameplayTimeCoordinator.Resume(this);
        }

        public static void PublishAfterRestore(Action notification)
        {
            if (restoringSession != null) restoringSession.restoreNotifications.Add(notification);
            else GameSaveCommitCoordinator.Publish(notification);
        }

        public static bool QueueRestoreForNextScene(GameSaveData saveData)
        {
            pendingSceneRestore = GameSaveManager.Clone(saveData);
            return pendingSceneRestore != null;
        }

        public static GameSaveData PeekPendingSceneRestore() => GameSaveManager.Clone(pendingSceneRestore);

        private void Start()
        {
            if (loadActiveSlotOnStart)
            {
                LoadActiveSlot();
            }
            else Initialize(null);
        }

        private void Update()
        {
            if (currentSave == null || !IsReady)
            {
                return;
            }

            float deltaTime = Time.unscaledDeltaTime;
            currentSave.playtimeSeconds += deltaTime;

            if (autoSaveIntervalSeconds > 0f &&
                !IsSavingSuspended)
            {
                autoSaveTimer += deltaTime;
                if (autoSaveTimer >= autoSaveIntervalSeconds)
                {
                    SaveNow();
                }
            }
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused && autoSaveOnPause)
            {
                SaveNow();
            }
        }

        private void OnApplicationQuit()
        {
            if (autoSaveOnQuit)
            {
                SaveNow();
            }
        }

        public bool LoadActiveSlot()
        {
            if (GameSaveCommitCoordinator.IsCommitting) return false;
            if (!TryCollectParticipants(out _, out string validationError))
            {
                FailInitialization(validationError);
                return false;
            }
            GameSaveData incoming = ConsumePendingSceneRestore();
            int slotIndex = incoming != null
                ? incoming.slotIndex
                : GameSaveManager.ActiveSlotIndex;
            if (incoming == null && !GameSaveManager.IsValidSlot(slotIndex))
            {
                if (createDebugSaveIfMissing) slotIndex = FindSafeDebugSaveSlot();
                if (!GameSaveManager.IsValidSlot(slotIndex))
                {
                    Initialize(null);
                    return false;
                }
                incoming = GameSaveManager.CreateNewGame(slotIndex, gameObject.scene.name, fallbackLocationName);
            }
            else if (incoming == null)
            {
                incoming = GameSaveManager.Load(slotIndex);
                if (incoming == null && createDebugSaveIfMissing && !GameSaveManager.HasSave(slotIndex))
                {
                    incoming = GameSaveManager.CreateNewGame(slotIndex, gameObject.scene.name, fallbackLocationName);
                }
            }
            if (incoming == null)
            {
                FailInitialization("The active save could not be loaded.");
                return false;
            }
            return Initialize(incoming);
        }

        private bool Initialize(GameSaveData incoming)
        {
            InitializationState = GameSaveInitializationState.Validating;
            InitializationError = null;
            GameplayTimeCoordinator.Pause(this);
            restoreNotifications.Clear();
            try
            {
                if (!TryCollectParticipants(out GameSaveRestorePlan plan, out string error))
                    throw new InvalidOperationException(error);
                if (restoringSession != null)
                    throw new InvalidOperationException("A restore is already in progress.");
                string pending = SceneArrivalCoordinator.GetPendingArrival(incoming);
                if (string.IsNullOrEmpty(pending)) pending = StorySceneTransitionService.PendingArrivalId;
                SceneArrivalCoordinator arrival = plan.Participants.OfType<SceneArrivalCoordinator>().SingleOrDefault();
                if (!string.IsNullOrEmpty(pending) &&
                    (arrival == null || !arrival.ValidateArrival(pending, out error)))
                    throw new InvalidOperationException(error ?? "The scene has no arrival coordinator.");
                if (incoming != null && incoming.sceneName != gameObject.scene.name)
                    throw new InvalidOperationException("The save belongs to a different scene: " + incoming.sceneName);
                currentSave = incoming != null ? GameSaveManager.Clone(incoming) : null;
                if (incoming != null && currentSave == null)
                    throw new InvalidOperationException("Unsupported save snapshot.");

                restoringSession = this;
                InitializationState = GameSaveInitializationState.RestoringData;
                RestorePhase(plan, GameSaveRestorePhase.Data);
                InitializationState = GameSaveInitializationState.PlacingPlayer;
                RestorePhase(plan, GameSaveRestorePhase.Placement);
                bool applied = false;
                if (arrival != null && !arrival.ApplyPendingArrival(false, out applied))
                    throw new InvalidOperationException("The pending scene arrival could not be applied.");
                InitializationState = GameSaveInitializationState.RefreshingWorld;
                RestorePhase(plan, GameSaveRestorePhase.Presentation);
                foreach (MapDiscoverySaveComponent discovery in plan.Participants.OfType<MapDiscoverySaveComponent>())
                    discovery.GetComponent<MapSystemController>()?.RefreshAfterRestore();
                InitializationState = GameSaveInitializationState.Publishing;
                // Observers receive notifications only after all owners and placement are coherent.
                for (int i = 0; i < restoreNotifications.Count; i++) restoreNotifications[i]?.Invoke();
                if (applied && arrival.SaveAfterArrival && currentSave != null &&
                    GameSaveManager.IsValidSlot(currentSave.slotIndex))
                {
                    PruneSaveBlockers();
                    GameSaveData snapshot = GameSaveManager.Clone(currentSave);
                    CaptureCurrentState(snapshot, plan);
                    if (saveBlockers.Count > 0 || !GameSaveManager.Save(snapshot))
                        throw new InvalidOperationException("The scene arrival could not be persisted.");
                    currentSave = snapshot;
                }
                autoSaveTimer = 0f;
                InitializationState = GameSaveInitializationState.Ready;
                if (currentSave != null && GameSaveManager.IsValidSlot(currentSave.slotIndex))
                    GameSaveManager.SetActiveSlot(currentSave.slotIndex);
                GameplayTimeCoordinator.Resume(this);
                return true;
            }
            catch (Exception exception)
            {
                FailInitialization(exception.Message);
                return false;
            }
            finally
            {
                if (restoringSession == this) restoringSession = null;
                restoreNotifications.Clear();
            }
        }

        private void RestorePhase(GameSaveRestorePlan plan, GameSaveRestorePhase phase)
        {
            if (currentSave == null) return;
            foreach (MonoBehaviour participant in plan.Participants)
                if (GameSaveRestorePlan.GetOrder(participant).Phase == phase)
                    ((IGameSaveParticipant)participant).RestoreSave(currentSave);
        }

        private void FailInitialization(string error)
        {
            InitializationState = GameSaveInitializationState.Failed;
            InitializationError = error;
            GameplayTimeCoordinator.Pause(this);
            Debug.LogError("Game save initialization failed: " + error, this);
        }

        private int FindSafeDebugSaveSlot()
        {
            if (GameSaveManager.IsValidSlot(debugSaveSlotIndex) && !GameSaveManager.HasSave(debugSaveSlotIndex))
            {
                return debugSaveSlotIndex;
            }

            for (int i = 0; i < GameSaveManager.SaveSlotCount; i++)
            {
                if (!GameSaveManager.HasSave(i))
                {
                    return i;
                }
            }

            return -1;
        }

        public bool SaveNow()
        {
            if (currentSave == null || IsSavingSuspended)
            {
                return false;
            }

            if (!TryCollectParticipants(out GameSaveRestorePlan plan, out string error))
            {
                FailInitialization(error);
                return false;
            }
            GameSaveData snapshot = GameSaveManager.Clone(currentSave);
            CaptureCurrentState(snapshot, plan);
            if (!GameSaveManager.Save(snapshot)) return false;
            currentSave = snapshot;
            autoSaveTimer = 0f;
            return true;
        }

        public bool HasCommittedEffect(string commitId) => currentSave?.customData?.Any(entry =>
            entry != null && entry.key == GameSaveCommitCoordinator.CommitPrefix + commitId && entry.value == "1") == true;

        internal bool CanCommit(Object owner)
        {
            PruneSaveBlockers();
            return IsReady && saveBlockers.All(blocker => blocker == owner);
        }

        internal bool IsSaveBlockedOnlyBy(Object owner)
        {
            PruneSaveBlockers();
            return owner != null && IsReady && saveBlockers.Contains(owner) &&
                saveBlockers.All(blocker => blocker == owner);
        }

        internal bool PersistCommit(string commitId, Object owner, bool recordReceipt = true,
            Action<GameSaveData> prepareSnapshot = null)
        {
            if (!CanCommit(owner)) return false;
            if (!TryCollectParticipants(out GameSaveRestorePlan plan, out string error))
            {
                FailInitialization(error);
                return false;
            }
            GameSaveData snapshot = currentSave != null ? GameSaveManager.Clone(currentSave) :
                new GameSaveData { slotIndex = -1, location = fallbackLocationName };
            CaptureCurrentState(snapshot, plan);
            if (recordReceipt) snapshot.customData.Add(new SaveKeyValue
            {
                key = GameSaveCommitCoordinator.CommitPrefix + commitId,
                value = "1"
            });
            prepareSnapshot?.Invoke(snapshot);
            if (currentSave == null) return true;
            if (!GameSaveManager.Save(snapshot)) return false;
            currentSave = snapshot;
            autoSaveTimer = 0f;
            return true;
        }

        internal void RejectUnsafeState(string error) => FailInitialization(error);

        public GameSaveData CaptureCurrentStateSnapshot()
        {
            if (IsSavingSuspended) return null;
            if (!TryCollectParticipants(out GameSaveRestorePlan plan, out string error))
            {
                FailInitialization(error);
                return null;
            }
            GameSaveData snapshot = currentSave != null
                ? GameSaveManager.Clone(currentSave)
                : new GameSaveData
                {
                    slotIndex = -1,
                    sceneName = SceneManager.GetActiveScene().name,
                    location = fallbackLocationName
                };
            CaptureCurrentState(snapshot, plan);
            return snapshot;
        }

        public void SuspendSaving(Object owner)
        {
            if (owner == null)
            {
                return;
            }
            PruneSaveBlockers();
            saveBlockers.Add(owner);
        }

        public void ResumeSaving(Object owner)
        {
            if (owner != null)
            {
                saveBlockers.Remove(owner);
            }
            PruneSaveBlockers();
        }

        private void CaptureCurrentState(GameSaveData target, GameSaveRestorePlan plan)
        {
            target.sceneName = gameObject.scene.name;
            if (string.IsNullOrEmpty(target.location))
            {
                target.location = fallbackLocationName;
            }
            foreach (MonoBehaviour participant in plan.Participants)
                ((IGameSaveParticipant)participant).CaptureSave(target);
            target.EnsureDefaults();
        }

        private bool TryCollectParticipants(out GameSaveRestorePlan plan, out string error)
        {
            MonoBehaviour[] behaviours = FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            return GameSaveRestorePlan.TryBuild(behaviours.Where(item => item.gameObject.scene == gameObject.scene),
                true, out plan, out error);
        }

        private static GameSaveData ConsumePendingSceneRestore()
        {
            GameSaveData pending = pendingSceneRestore;
            pendingSceneRestore = null;
            return pending;
        }

        private void PruneSaveBlockers()
        {
            saveBlockers.RemoveWhere(owner => owner == null);
        }
    }
}
