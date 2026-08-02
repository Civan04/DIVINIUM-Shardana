using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DiviniumShardana.SaveSystem
{
    [DefaultExecutionOrder(-100)]
    public sealed class GameSaveSession : MonoBehaviour
    {
        private static GameSaveData pendingSceneRestore;

        [SerializeField] private bool loadActiveSlotOnStart = true;
        [SerializeField] private bool createDebugSaveIfMissing;
        [SerializeField, Range(0, GameSaveManager.SaveSlotCount - 1)] private int debugSaveSlotIndex;
        [SerializeField] private bool autoSaveOnPause = true;
        [SerializeField] private bool autoSaveOnQuit = true;
        [SerializeField] private float autoSaveIntervalSeconds = 60f;
        [SerializeField] private string fallbackLocationName = "Prologue";

        private readonly List<IGameSaveParticipant> participants = new List<IGameSaveParticipant>();
        private readonly HashSet<Object> saveBlockers = new HashSet<Object>();
        private GameSaveData currentSave;
        private float autoSaveTimer;

        public GameSaveData CurrentSave => currentSave;
        public int ActiveSlotIndex => currentSave != null ? currentSave.slotIndex : GameSaveManager.ActiveSlotIndex;
        public bool IsSavingSuspended
        {
            get
            {
                PruneSaveBlockers();
                return saveBlockers.Count > 0;
            }
        }

        [RuntimeInitializeOnLoadMethod(
            RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            pendingSceneRestore = null;
        }

        public static bool QueueRestoreForNextScene(GameSaveData saveData)
        {
            pendingSceneRestore = GameSaveManager.Clone(saveData);
            return pendingSceneRestore != null;
        }

        private void Start()
        {
            if (loadActiveSlotOnStart)
            {
                LoadActiveSlot();
            }
        }

        private void Update()
        {
            if (currentSave == null)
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
            currentSave = ConsumePendingSceneRestore();
            int slotIndex = currentSave != null
                ? currentSave.slotIndex
                : GameSaveManager.ActiveSlotIndex;
            if (currentSave != null &&
                GameSaveManager.IsValidSlot(currentSave.slotIndex))
            {
                GameSaveManager.SetActiveSlot(currentSave.slotIndex);
            }

            if (currentSave != null)
            {
                RestoreParticipants();
                return true;
            }

            if (!GameSaveManager.IsValidSlot(slotIndex))
            {
                if (!createDebugSaveIfMissing)
                {
                    return false;
                }

                slotIndex = FindSafeDebugSaveSlot();
                if (!GameSaveManager.IsValidSlot(slotIndex))
                {
                    return false;
                }

                currentSave = GameSaveManager.CreateNewGame(slotIndex, SceneManager.GetActiveScene().name, fallbackLocationName);
            }
            else
            {
                currentSave = GameSaveManager.Load(slotIndex);
                if (currentSave == null && createDebugSaveIfMissing && !GameSaveManager.HasSave(slotIndex))
                {
                    currentSave = GameSaveManager.CreateNewGame(slotIndex, SceneManager.GetActiveScene().name, fallbackLocationName);
                }
            }

            if (currentSave == null)
            {
                return false;
            }

            RestoreParticipants();
            return true;
        }

        private void RestoreParticipants()
        {
            CollectParticipants();
            for (int i = 0; i < participants.Count; i++)
            {
                participants[i].RestoreSave(currentSave);
            }

            autoSaveTimer = 0f;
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

            CaptureCurrentState(currentSave);
            autoSaveTimer = 0f;
            return GameSaveManager.Save(currentSave);
        }

        public GameSaveData CaptureCurrentStateSnapshot()
        {
            GameSaveData snapshot = currentSave != null
                ? GameSaveManager.Clone(currentSave)
                : new GameSaveData
                {
                    slotIndex = -1,
                    sceneName = SceneManager.GetActiveScene().name,
                    location = fallbackLocationName
                };
            CaptureCurrentState(snapshot);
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

        private void CaptureCurrentState(GameSaveData target)
        {
            target.sceneName = SceneManager.GetActiveScene().name;
            if (string.IsNullOrEmpty(target.location))
            {
                target.location = fallbackLocationName;
            }
            CollectParticipants();
            for (int i = 0; i < participants.Count; i++)
            {
                participants[i].CaptureSave(target);
            }
            target.EnsureDefaults();
        }

        private void CollectParticipants()
        {
            participants.Clear();
            MonoBehaviour[] behaviours = FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < behaviours.Length; i++)
            {
                if (behaviours[i] is IGameSaveParticipant participant)
                {
                    participants.Add(participant);
                }
            }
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
