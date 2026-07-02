using System.Collections.Generic;
using UnityEngine;

namespace DiviniumShardana.SaveSystem
{
    public sealed class GameProgressSaveComponent : MonoBehaviour, IGameSaveParticipant
    {
        [SerializeField] private string locationName = "Prologue";
        [SerializeField, Range(0, 100)] private int progressPercent;
        [SerializeField] private List<string> unlockedFlags = new List<string>();

        public string LocationName
        {
            get => locationName;
            set => locationName = value;
        }

        public int ProgressPercent
        {
            get => progressPercent;
            set => progressPercent = Mathf.Clamp(value, 0, 100);
        }

        public void CaptureSave(GameSaveData saveData)
        {
            saveData.location = locationName;
            saveData.progressPercent = Mathf.Clamp(progressPercent, 0, 100);
            saveData.unlockedFlags = unlockedFlags != null ? new List<string>(unlockedFlags) : new List<string>();
        }

        public void RestoreSave(GameSaveData saveData)
        {
            if (!string.IsNullOrEmpty(saveData.location))
            {
                locationName = saveData.location;
            }

            progressPercent = Mathf.Clamp(saveData.progressPercent, 0, 100);
            unlockedFlags = saveData.unlockedFlags != null ? new List<string>(saveData.unlockedFlags) : new List<string>();
        }

        public void UnlockFlag(string flag)
        {
            if (string.IsNullOrEmpty(flag))
            {
                return;
            }

            if (unlockedFlags == null)
            {
                unlockedFlags = new List<string>();
            }

            if (!unlockedFlags.Contains(flag))
            {
                unlockedFlags.Add(flag);
            }
        }
    }
}
