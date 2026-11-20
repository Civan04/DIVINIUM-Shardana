using System;
using System.Collections.Generic;
using DiviniumShardana.SaveSystem;
using UnityEngine;

namespace DiviniumShardana.World
{
    [DefaultExecutionOrder(-27)]
    [DisallowMultipleComponent]
    [GameSaveRestoreOrder(GameSaveRestorePhase.Data, 80)]
    public sealed class ExplorationStateSaveComponent :
        MonoBehaviour,
        IGameSaveParticipant
    {
        private const string Prefix = "world.exploration.";
        private const string PickupPrefix = Prefix + "pickup.";
        private const string EncounterPrefix = Prefix + "encounter.";
        private const string LegacyOptionalEncounterId = "gf01_veins_maintenance_elite";
        private const string LegacyOptionalEncounterReceipt =
            GameSaveCommitCoordinator.CommitPrefix + "world_encounter." + LegacyOptionalEncounterId;
        private const string PointOfInterestPrefix = Prefix + "poi.";
        private const string ShortcutPrefix = Prefix + "shortcut.";
        private const string InteractionPrefix = Prefix + "interaction.";
        private const string PartyCommentPrefix =
            Prefix + "party_comment.";

        [SerializeField] private List<string> collectedPickupIds =
            new List<string>();
        [SerializeField] private List<string> defeatedEncounterIds =
            new List<string>();
        [SerializeField] private List<string> discoveredPointOfInterestIds =
            new List<string>();
        [SerializeField] private List<string> unlockedShortcutIds =
            new List<string>();
        [SerializeField] private List<string> heardPartyCommentIds =
            new List<string>();
        [SerializeField] private List<string> completedInteractionIds = new List<string>();

        public bool IsInteractionCompleted(string id) => Contains(completedInteractionIds, id);
        public bool MarkInteractionCompleted(string id) => AddUnique(completedInteractionIds, id);

        public IReadOnlyList<string> CollectedPickupIds =>
            collectedPickupIds;
        public IReadOnlyList<string> DefeatedEncounterIds =>
            defeatedEncounterIds;
        public IReadOnlyList<string> DiscoveredPointOfInterestIds =>
            discoveredPointOfInterestIds;
        public IReadOnlyList<string> UnlockedShortcutIds =>
            unlockedShortcutIds;
        public IReadOnlyList<string> HeardPartyCommentIds =>
            heardPartyCommentIds;
        public event Action Changed;
        public event Action Restored;

        private void Awake()
        {
            NormalizeState();
        }

        public bool IsPickupCollected(string pickupId)
        {
            return Contains(collectedPickupIds, pickupId);
        }

        public bool MarkPickupCollected(string pickupId)
        {
            return AddUnique(collectedPickupIds, pickupId);
        }

        public bool IsEncounterDefeated(string encounterId)
        {
            return Contains(defeatedEncounterIds, encounterId);
        }

        public bool MarkEncounterDefeated(string encounterId)
        {
            return AddUnique(defeatedEncounterIds, encounterId);
        }

        public bool IsPointOfInterestDiscovered(
            string pointOfInterestId)
        {
            return Contains(
                discoveredPointOfInterestIds,
                pointOfInterestId);
        }

        public bool MarkPointOfInterestDiscovered(
            string pointOfInterestId)
        {
            return AddUnique(
                discoveredPointOfInterestIds,
                pointOfInterestId);
        }

        public bool IsShortcutUnlocked(string shortcutId)
        {
            return Contains(unlockedShortcutIds, shortcutId);
        }

        public bool MarkShortcutUnlocked(string shortcutId)
        {
            return AddUnique(unlockedShortcutIds, shortcutId);
        }

        public bool HasPartyCommentBeenHeard(string commentId)
        {
            return Contains(heardPartyCommentIds, commentId);
        }

        public bool MarkPartyCommentHeard(string commentId)
        {
            return AddUnique(heardPartyCommentIds, commentId);
        }

        public bool ClearEncounterDefeated(string encounterId)
        {
            string normalizedId = NormalizeId(encounterId);
            int removed = defeatedEncounterIds.RemoveAll(id =>
                string.Equals(
                    id,
                    normalizedId,
                    StringComparison.OrdinalIgnoreCase));
            if (removed > 0)
            {
                GameSaveSession.PublishAfterRestore(() => Changed?.Invoke());
                return true;
            }
            return false;
        }

        public void CaptureSave(GameSaveData saveData)
        {
            if (saveData == null)
            {
                return;
            }

            NormalizeState();
            saveData.customData ??= new List<SaveKeyValue>();
            saveData.customData.RemoveAll(entry =>
                entry?.key != null &&
                entry.key.StartsWith(
                    Prefix,
                    StringComparison.Ordinal));
            AddEntries(
                saveData.customData,
                PickupPrefix,
                collectedPickupIds);
            AddEntries(
                saveData.customData,
                EncounterPrefix,
                defeatedEncounterIds);
            AddEntries(
                saveData.customData,
                PointOfInterestPrefix,
                discoveredPointOfInterestIds);
            AddEntries(
                saveData.customData,
                ShortcutPrefix,
                unlockedShortcutIds);
            AddEntries(
                saveData.customData,
                PartyCommentPrefix,
                heardPartyCommentIds);
            AddEntries(saveData.customData, InteractionPrefix, completedInteractionIds);
        }

        public void RestoreSave(GameSaveData saveData)
        {
            collectedPickupIds = new List<string>();
            defeatedEncounterIds = new List<string>();
            discoveredPointOfInterestIds = new List<string>();
            unlockedShortcutIds = new List<string>();
            heardPartyCommentIds = new List<string>();
            completedInteractionIds = new List<string>();
            if (saveData?.customData != null)
            {
                for (int i = 0; i < saveData.customData.Count; i++)
                {
                    SaveKeyValue entry = saveData.customData[i];
                    if (entry == null ||
                        entry.value != "1" ||
                        string.IsNullOrWhiteSpace(entry.key))
                    {
                        continue;
                    }

                    if (entry.key.StartsWith(InteractionPrefix, StringComparison.Ordinal))
                    {
                        completedInteractionIds.Add(entry.key.Substring(InteractionPrefix.Length));
                    }
                    else if (entry.key.StartsWith(
                            PickupPrefix,
                            StringComparison.Ordinal))
                    {
                        collectedPickupIds.Add(
                            entry.key.Substring(PickupPrefix.Length));
                    }
                    else if (entry.key.StartsWith(
                                 EncounterPrefix,
                                 StringComparison.Ordinal))
                    {
                        defeatedEncounterIds.Add(
                            entry.key.Substring(
                                EncounterPrefix.Length));
                    }
                    else if (entry.key == LegacyOptionalEncounterReceipt)
                    {
                        // Reconcile only the replaced reward slot, not unrelated progression gates.
                        defeatedEncounterIds.Add(LegacyOptionalEncounterId);
                    }
                    else if (entry.key.StartsWith(
                                 PointOfInterestPrefix,
                                 StringComparison.Ordinal))
                    {
                        discoveredPointOfInterestIds.Add(
                            entry.key.Substring(
                                PointOfInterestPrefix.Length));
                    }
                    else if (entry.key.StartsWith(
                                 ShortcutPrefix,
                                 StringComparison.Ordinal))
                    {
                        unlockedShortcutIds.Add(
                            entry.key.Substring(
                                ShortcutPrefix.Length));
                    }
                    else if (entry.key.StartsWith(
                                 PartyCommentPrefix,
                                 StringComparison.Ordinal))
                    {
                        heardPartyCommentIds.Add(
                            entry.key.Substring(
                                PartyCommentPrefix.Length));
                    }
                }
            }

            NormalizeState();
            GameSaveSession.PublishAfterRestore(() =>
            {
                Restored?.Invoke();
                Changed?.Invoke();
            });
        }

        private bool AddUnique(List<string> target, string id)
        {
            string normalizedId = NormalizeId(id);
            if (string.IsNullOrEmpty(normalizedId) ||
                Contains(target, normalizedId))
            {
                return false;
            }

            target.Add(normalizedId);
            target.Sort(StringComparer.Ordinal);
            GameSaveSession.PublishAfterRestore(() => Changed?.Invoke());
            return true;
        }

        private void NormalizeState()
        {
            completedInteractionIds = NormalizeIds(completedInteractionIds);
            collectedPickupIds = NormalizeIds(collectedPickupIds);
            defeatedEncounterIds = NormalizeIds(defeatedEncounterIds);
            discoveredPointOfInterestIds = NormalizeIds(
                discoveredPointOfInterestIds);
            unlockedShortcutIds = NormalizeIds(unlockedShortcutIds);
            heardPartyCommentIds = NormalizeIds(
                heardPartyCommentIds);
        }

        private static List<string> NormalizeIds(
            IReadOnlyList<string> source)
        {
            var normalized = new List<string>();
            var known = new HashSet<string>(
                StringComparer.OrdinalIgnoreCase);
            if (source != null)
            {
                for (int i = 0; i < source.Count; i++)
                {
                    string id = NormalizeId(source[i]);
                    if (!string.IsNullOrEmpty(id) && known.Add(id))
                    {
                        normalized.Add(id);
                    }
                }
            }
            normalized.Sort(StringComparer.Ordinal);
            return normalized;
        }

        private static bool Contains(
            IReadOnlyList<string> source,
            string id)
        {
            string normalizedId = NormalizeId(id);
            if (string.IsNullOrEmpty(normalizedId) || source == null)
            {
                return false;
            }
            for (int i = 0; i < source.Count; i++)
            {
                if (string.Equals(
                        source[i],
                        normalizedId,
                        StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }

        private static void AddEntries(
            List<SaveKeyValue> target,
            string prefix,
            IReadOnlyList<string> ids)
        {
            for (int i = 0; i < ids.Count; i++)
            {
                target.Add(new SaveKeyValue
                {
                    key = prefix + ids[i],
                    value = "1"
                });
            }
        }

        private static string NormalizeId(string id)
        {
            return id?.Trim().ToLowerInvariant();
        }

        private void OnValidate()
        {
            NormalizeState();
        }
    }
}
