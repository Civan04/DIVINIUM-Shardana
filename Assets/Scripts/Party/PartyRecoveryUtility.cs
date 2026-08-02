using DiviniumShardana.SaveSystem;
using UnityEngine;

namespace DiviniumShardana.Party
{
    public readonly struct PartyRecoveryPreview
    {
        public PartyRecoveryPreview(
            int activeMembers,
            int membersNeedingRecovery)
        {
            ActiveMembers = activeMembers;
            MembersNeedingRecovery = membersNeedingRecovery;
        }

        public int ActiveMembers { get; }
        public int MembersNeedingRecovery { get; }
        public bool HasActiveParty => ActiveMembers > 0;
        public bool NeedsRecovery => MembersNeedingRecovery > 0;
    }

    public readonly struct PartyRecoveryResult
    {
        public PartyRecoveryResult(
            int activeMembers,
            int restoredMembers,
            int restoredHealth,
            int removedStatuses)
        {
            ActiveMembers = activeMembers;
            RestoredMembers = restoredMembers;
            RestoredHealth = restoredHealth;
            RemovedStatuses = removedStatuses;
        }

        public int ActiveMembers { get; }
        public int RestoredMembers { get; }
        public int RestoredHealth { get; }
        public int RemovedStatuses { get; }
        public bool RecoveredAnything => RestoredMembers > 0;
    }

    public static class PartyRecoveryUtility
    {
        public static PartyRecoveryPreview EvaluateActiveParty(
            PartyRosterComponent party)
        {
            if (party == null)
            {
                return default;
            }

            int activeMembers = 0;
            int membersNeedingRecovery = 0;
            for (int i = 0;
                 i < party.ActiveCharacterIds.Count;
                 i++)
            {
                PartyMemberSaveData member =
                    party.FindMember(party.ActiveCharacterIds[i]);
                if (member == null || !member.isAvailable)
                {
                    continue;
                }

                activeMembers++;
                if (member.currentHealth <
                        party.GetMaximumHealth(member) ||
                    member.statuses?.Count > 0)
                {
                    membersNeedingRecovery++;
                }
            }
            return new PartyRecoveryPreview(
                activeMembers,
                membersNeedingRecovery);
        }

        public static PartyRecoveryResult RecoverActiveParty(
            PartyRosterComponent party)
        {
            if (party == null)
            {
                return default;
            }

            int activeMembers = 0;
            int restoredMembers = 0;
            int restoredHealth = 0;
            int removedStatuses = 0;
            for (int i = 0;
                 i < party.ActiveCharacterIds.Count;
                 i++)
            {
                PartyMemberSaveData member =
                    party.FindMember(party.ActiveCharacterIds[i]);
                if (member == null || !member.isAvailable)
                {
                    continue;
                }

                activeMembers++;
                int maximumHealth = party.GetMaximumHealth(member);
                int healthToRestore = Mathf.Max(
                    0,
                    maximumHealth - member.currentHealth);
                bool healthApplied =
                    healthToRestore > 0 &&
                    party.SetCurrentHealth(
                        member.characterId,
                        maximumHealth);
                int memberRemovedStatuses =
                    party.ClearPersistentStatuses(
                        member.characterId);
                if (!healthApplied && memberRemovedStatuses <= 0)
                {
                    continue;
                }

                restoredMembers++;
                restoredHealth += healthApplied
                    ? healthToRestore
                    : 0;
                removedStatuses += memberRemovedStatuses;
            }

            return new PartyRecoveryResult(
                activeMembers,
                restoredMembers,
                restoredHealth,
                removedStatuses);
        }
    }
}
