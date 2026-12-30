using System;
using System.Collections.Generic;
using UnityEngine;

namespace DiviniumShardana.SaveSystem
{
    public static class GameProgressFlags
    {
        public const string PactActive = "GF01_PACT_ACTIVE";
        // Granted only by the authored identity reveal, not recruitment or ordinary analysis.
        public const string JonahNatureRevealed = "knowledge.nature.jonah";
        public const string JonahJoined = "GF01_JONAH_JOINED";
        public const string VeinsPatrolActive = "GF01_VEINS_PATROL_ACTIVE";
        public const string VeinsCleared = "GF01_VEINS_CLEARED";
        public const string LogoShown = "GF01_LOGO_SHOWN";
        public const string SaDomuFound = "GF01_SA_DOMU_FOUND";
        public const string SalinasRouteOpen =
            "GF01_SALINAS_ROUTE_OPEN";
        public const string SalinasAllied = "GF02_SALINAS_ALLIED";
        public const string DonigalaAllied = "GF03_DONIGALA_ALLIED";
        public const string FastTravelUnlocked =
            "GF03_FAST_TRAVEL_UNLOCKED";
        public const string MaimoniAllied = "GF04_MAIMONI_ALLIED";

        private const string LegacySalinasAllied =
            "city.salinas.allied";
        private const string LegacyDonigalaAllied =
            "city.donigala.allied";
        private const string LegacyMaimoniAllied =
            "city.maimoni.allied";

        public static string Canonicalize(string flag)
        {
            string trimmed = flag?.Trim();
            if (string.IsNullOrEmpty(trimmed))
            {
                return string.Empty;
            }

            switch (trimmed.ToLowerInvariant())
            {
                case LegacySalinasAllied:
                case "gf02_salinas_allied":
                    return SalinasAllied;
                case LegacyDonigalaAllied:
                case "gf03_donigala_allied":
                    return DonigalaAllied;
                case "gf03_fast_travel_unlocked":
                    return FastTravelUnlocked;
                case LegacyMaimoniAllied:
                case "gf04_maimoni_allied":
                    return MaimoniAllied;
                default:
                    return trimmed;
            }
        }

        public static string NormalizeForSave(string flag)
        {
            return Canonicalize(flag).ToLowerInvariant();
        }
    }

    [GameSaveRestoreOrder(GameSaveRestorePhase.Data, 0)]
    public sealed class GameProgressSaveComponent : MonoBehaviour, IGameSaveParticipant
    {
        [SerializeField] private string locationName = "Prologue";
        [SerializeField, Range(0, 100)] private int progressPercent;
        [SerializeField] private List<string> unlockedFlags = new List<string>();
        private QuestLogSaveComponent questLog;

        public string LocationName
        {
            get => locationName;
            set => locationName = value;
        }

        public int ProgressPercent
        {
            get
            {
                if (questLog == null) questLog = GetComponent<QuestLogSaveComponent>();
                if (questLog == null && gameObject.scene.IsValid())
                    foreach (var root in gameObject.scene.GetRootGameObjects())
                    {
                        questLog = root.GetComponentInChildren<QuestLogSaveComponent>(true);
                        if (questLog != null) break;
                    }
                return GameProgressDefinition.Resolve(questLog != null ? questLog.Quests : null, progressPercent);
            }
            set => progressPercent = Mathf.Clamp(value, 0, 100);
        }

        public event Action Changed;

        public void CaptureSave(GameSaveData saveData)
        {
            NormalizeFlags();
            saveData.location = locationName;
            saveData.progressPercent = ProgressPercent;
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
            GameSaveSession.PublishAfterRestore(() => Changed?.Invoke());
        }

        public void UnlockFlag(string flag)
        {
            string normalizedFlag =
                GameProgressFlags.NormalizeForSave(flag);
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
                GameSaveSession.PublishAfterRestore(() => Changed?.Invoke());
            }
        }

        public bool HasFlag(string flag)
        {
            string normalizedFlag =
                GameProgressFlags.NormalizeForSave(flag);
            if (string.IsNullOrEmpty(normalizedFlag) ||
                unlockedFlags == null)
            {
                return false;
            }

            for (int i = 0; i < unlockedFlags.Count; i++)
            {
                if (string.Equals(
                        GameProgressFlags.NormalizeForSave(
                            unlockedFlags[i]),
                        normalizedFlag,
                        StringComparison.Ordinal))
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
                    GameProgressFlags.NormalizeForSave(
                        unlockedFlags[i]);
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
