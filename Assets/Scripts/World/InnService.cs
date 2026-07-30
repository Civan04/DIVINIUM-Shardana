using System;
using DiviniumShardana.Party;
using DiviniumShardana.SaveSystem;
using UnityEngine;

namespace DiviniumShardana.World
{
    public enum InnRestStatus
    {
        Rested,
        AlreadyRested,
        CityNotAllied,
        PartyUnavailable,
        InvalidRequest
    }

    public sealed class InnRestResult
    {
        public InnRestStatus Status { get; internal set; }
        public int RestoredHealth { get; internal set; }
        public int RestoredMembers { get; internal set; }
        public bool Success =>
            Status == InnRestStatus.Rested ||
            Status == InnRestStatus.AlreadyRested;
    }

    [DefaultExecutionOrder(-29)]
    [DisallowMultipleComponent]
    public sealed class InnService : MonoBehaviour
    {
        [SerializeField] private PartyRosterComponent party;
        [SerializeField] private GameProgressSaveComponent progress;

        public PartyRosterComponent Party => party;
        public GameProgressSaveComponent Progress => progress;
        public event Action<CityDefinition, InnRestResult> RestCompleted;

        private void Awake()
        {
            party ??= FindFirstObjectByType<PartyRosterComponent>(
                FindObjectsInactive.Include);
            progress ??= FindFirstObjectByType<GameProgressSaveComponent>(
                FindObjectsInactive.Include);
        }

        public void Configure(
            PartyRosterComponent configuredParty,
            GameProgressSaveComponent configuredProgress)
        {
            party = configuredParty;
            progress = configuredProgress;
        }

        public bool IsFreeRestUnlocked(CityDefinition city)
        {
            return city != null && city.IsAllied(progress);
        }

        public InnRestResult TryRest(CityDefinition city)
        {
            var result = new InnRestResult();
            if (city == null || party == null || progress == null)
            {
                result.Status = InnRestStatus.InvalidRequest;
                return result;
            }
            if (!city.IsAllied(progress))
            {
                result.Status = InnRestStatus.CityNotAllied;
                return result;
            }

            int validMembers = 0;
            for (int i = 0; i < party.ActiveCharacterIds.Count; i++)
            {
                PartyMemberSaveData member =
                    party.FindMember(party.ActiveCharacterIds[i]);
                if (member == null || !member.isAvailable)
                {
                    continue;
                }

                validMembers++;
                int maximumHealth = party.GetMaximumHealth(member);
                int restored =
                    Mathf.Max(0, maximumHealth - member.currentHealth);
                if (restored <= 0)
                {
                    continue;
                }

                party.SetCurrentHealth(
                    member.characterId,
                    maximumHealth);
                result.RestoredHealth += restored;
                result.RestoredMembers++;
            }

            if (validMembers == 0)
            {
                result.Status = InnRestStatus.PartyUnavailable;
                return result;
            }

            result.Status = result.RestoredHealth > 0
                ? InnRestStatus.Rested
                : InnRestStatus.AlreadyRested;
            RestCompleted?.Invoke(city, result);
            return result;
        }
    }
}
