using System;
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

        public event Action Changed;

        public void CaptureSave(GameSaveData saveData)
        {
            NormalizeFlags();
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
            NormalizeFlags();
            Changed?.Invoke();
        }

        public void UnlockFlag(string flag)
        {
            string normalizedFlag = flag?.Trim().ToLowerInvariant();
            if (string.IsNullOrEmpty(normalizedFlag))
            {
                return;
            }

            if (unlockedFlags == null)
            {
                unlockedFlags = new List<string>();
            }

            if (!HasFlag(normalizedFlag))
            {
                unlockedFlags.Add(normalizedFlag);
                Changed?.Invoke();
            }
        }

        public bool HasFlag(string flag)
        {
            if (string.IsNullOrWhiteSpace(flag) || unlockedFlags == null)
            {
                return false;
            }

            for (int i = 0; i < unlockedFlags.Count; i++)
            {
                if (string.Equals(
                        unlockedFlags[i],
                        flag.Trim(),
                        StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }

        private void NormalizeFlags()
        {
            unlockedFlags ??= new List<string>();
            var unique = new HashSet<string>(
                StringComparer.OrdinalIgnoreCase);
            for (int i = unlockedFlags.Count - 1; i >= 0; i--)
            {
                string flag =
                    unlockedFlags[i]?.Trim().ToLowerInvariant();
                if (string.IsNullOrEmpty(flag) || !unique.Add(flag))
                {
                    unlockedFlags.RemoveAt(i);
                    continue;
                }
                unlockedFlags[i] = flag;
            }
            unlockedFlags.Sort(StringComparer.Ordinal);
        }
    }
}
