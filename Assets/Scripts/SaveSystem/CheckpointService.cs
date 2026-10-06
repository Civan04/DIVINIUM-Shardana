using System;
using UnityEngine;

namespace DiviniumShardana.SaveSystem
{
    [DefaultExecutionOrder(-90)]
    [DisallowMultipleComponent]
    [GameSaveRestoreOrder(GameSaveRestorePhase.Data, 50)]
    public sealed class CheckpointService : MonoBehaviour, IGameSaveParticipant
    {
        [SerializeField] private GameSaveSession saveSession;
        [SerializeField] private CheckpointSaveData activeCheckpoint =
            new CheckpointSaveData();

        private GameSaveData runtimeSnapshot;

        public event Action CheckpointChanged;

        public CheckpointSaveData ActiveCheckpoint => activeCheckpoint;
        public bool HasActiveCheckpoint =>
            activeCheckpoint != null && activeCheckpoint.IsValid;
        public bool LastActivationPersisted { get; private set; }

        public void Configure(GameSaveSession configuredSaveSession)
        {
            saveSession = configuredSaveSession;
        }

        private void Awake()
        {
            saveSession ??= FindFirstObjectByType<GameSaveSession>(
                FindObjectsInactive.Include);
            activeCheckpoint ??= new CheckpointSaveData();
        }

        public bool ActivateCheckpoint(CheckpointSaveData checkpoint)
        {
            if (checkpoint == null || !checkpoint.IsValid)
            {
                return false;
            }

            CheckpointSaveData previousCheckpoint = activeCheckpoint;
            activeCheckpoint = CloneCheckpoint(checkpoint);
            activeCheckpoint.activatedAtUtcTicks = DateTime.UtcNow.Ticks;
            LastActivationPersisted = false;

            bool regularSaveSucceeded =
                saveSession != null &&
                saveSession.CurrentSave != null &&
                saveSession.SaveNow();

            // An unsuccessful primary write must not publish a phantom checkpoint.
            if (GameSaveManager.IsValidSlot(GameSaveManager.ActiveSlotIndex) && !regularSaveSucceeded)
            {
                activeCheckpoint = previousCheckpoint;
                return false;
            }

            GameSaveData snapshot = saveSession != null
                ? saveSession.CaptureCurrentStateSnapshot()
                : new GameSaveData
                {
                    slotIndex = -1,
                    sceneName = activeCheckpoint.sceneName
                };
            if (snapshot == null)
            {
                activeCheckpoint = previousCheckpoint;
                return false;
            }
            ApplyCheckpoint(snapshot);
            runtimeSnapshot = GameSaveManager.Clone(snapshot);

            if (regularSaveSucceeded &&
                GameSaveManager.IsValidSlot(snapshot.slotIndex))
            {
                LastActivationPersisted =
                    GameSaveManager.SaveCheckpointSnapshot(snapshot);
            }

            CheckpointChanged?.Invoke();
            return runtimeSnapshot != null;
        }

        public bool TryGetRecoverySnapshot(out GameSaveData snapshot)
        {
            if (runtimeSnapshot != null &&
                runtimeSnapshot.checkpoint != null &&
                runtimeSnapshot.checkpoint.IsValid)
            {
                snapshot = GameSaveManager.Clone(runtimeSnapshot);
                return snapshot != null;
            }

            int slotIndex = saveSession != null
                ? saveSession.ActiveSlotIndex
                : GameSaveManager.ActiveSlotIndex;
            snapshot =
                GameSaveManager.LoadCheckpointSnapshot(slotIndex);
            return snapshot != null;
        }

        public void CaptureSave(GameSaveData saveData)
        {
            if (saveData == null)
            {
                return;
            }

            saveData.checkpoint = CloneCheckpoint(activeCheckpoint);
            if (saveData.player != null)
            {
                saveData.player.checkpointId =
                    HasActiveCheckpoint
                        ? activeCheckpoint.checkpointId
                        : string.Empty;
            }
        }

        public void RestoreSave(GameSaveData saveData)
        {
            activeCheckpoint = CloneCheckpoint(saveData?.checkpoint);
            runtimeSnapshot = null;
            LastActivationPersisted = false;
            GameSaveSession.PublishAfterRestore(() => CheckpointChanged?.Invoke());
        }

        private void ApplyCheckpoint(GameSaveData snapshot)
        {
            if (snapshot == null)
            {
                return;
            }

            snapshot.checkpoint = CloneCheckpoint(activeCheckpoint);
            snapshot.sceneName = activeCheckpoint.sceneName;
            snapshot.player ??= new PlayerSaveData();
            snapshot.player.position = activeCheckpoint.position;
            snapshot.player.rotationY = activeCheckpoint.rotationY;
            snapshot.player.checkpointId =
                activeCheckpoint.checkpointId;
            snapshot.EnsureDefaults();
        }

        private static CheckpointSaveData CloneCheckpoint(
            CheckpointSaveData checkpoint)
        {
            if (checkpoint == null)
            {
                return new CheckpointSaveData();
            }

            var clone = new CheckpointSaveData
            {
                valid = checkpoint.valid,
                checkpointId = checkpoint.checkpointId,
                sceneName = checkpoint.sceneName,
                position = checkpoint.position,
                rotationY = checkpoint.rotationY,
                displayNameTable = checkpoint.displayNameTable,
                displayNameKey = checkpoint.displayNameKey,
                displayNameEnglish = checkpoint.displayNameEnglish,
                displayNameItalian = checkpoint.displayNameItalian,
                activatedAtUtcTicks = checkpoint.activatedAtUtcTicks
            };
            clone.EnsureDefaults();
            return clone;
        }
    }
}
