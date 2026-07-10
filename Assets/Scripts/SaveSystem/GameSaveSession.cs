using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DiviniumShardana.SaveSystem
{
    [DefaultExecutionOrder(-100)]
    public sealed class GameSaveSession : MonoBehaviour
    {
        [SerializeField] private bool loadActiveSlotOnStart = true;
        [SerializeField] private bool createDebugSaveIfMissing;
        [SerializeField, Range(0, GameSaveManager.SaveSlotCount - 1)] private int debugSaveSlotIndex;
        [SerializeField] private bool autoSaveOnPause = true;
        [SerializeField] private bool autoSaveOnQuit = true;
        [SerializeField] private float autoSaveIntervalSeconds = 60f;
        [SerializeField] private string fallbackLocationName = "Prologue";

        private readonly List<IGameSaveParticipant> participants = new List<IGameSaveParticipant>();
        private GameSaveData currentSave;
        private float autoSaveTimer;

        public GameSaveData CurrentSave => currentSave;
        public int ActiveSlotIndex => currentSave != null ? currentSave.slotIndex : GameSaveManager.ActiveSlotIndex;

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

            if (autoSaveIntervalSeconds > 0f)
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
            int slotIndex = GameSaveManager.ActiveSlotIndex;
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

            CollectParticipants();
            for (int i = 0; i < participants.Count; i++)
            {
                participants[i].RestoreSave(currentSave);
            }

            autoSaveTimer = 0f;
            return true;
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
            if (currentSave == null)
            {
                return false;
            }

            currentSave.sceneName = SceneManager.GetActiveScene().name;
            if (string.IsNullOrEmpty(currentSave.location))
            {
                currentSave.location = fallbackLocationName;
            }

            CollectParticipants();
            for (int i = 0; i < participants.Count; i++)
            {
                participants[i].CaptureSave(currentSave);
            }

            autoSaveTimer = 0f;
            return GameSaveManager.Save(currentSave);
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
    }
}
