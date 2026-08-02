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
        InsufficientBronze,
        PartyUnavailable,
        InvalidRequest
    }

    public sealed class InnRestResult
    {
        public InnRestStatus Status { get; internal set; }
        public int RestoredHealth { get; internal set; }
        public int RestoredMembers { get; internal set; }
        public int RemovedStatuses { get; internal set; }
        public int RequiredPrice { get; internal set; }
        public int PricePaid { get; internal set; }
        public bool WasFree { get; internal set; }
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
        [SerializeField] private InventorySaveComponent inventory;

        public PartyRosterComponent Party => party;
        public GameProgressSaveComponent Progress => progress;
        public InventorySaveComponent Inventory => inventory;
        public event Action<CityDefinition, InnRestResult> RestCompleted;

        private void Awake()
        {
            party ??= FindFirstObjectByType<PartyRosterComponent>(
                FindObjectsInactive.Include);
            progress ??= FindFirstObjectByType<GameProgressSaveComponent>(
                FindObjectsInactive.Include);
            inventory ??= FindFirstObjectByType<InventorySaveComponent>(
                FindObjectsInactive.Include);
        }

        public void Configure(
            PartyRosterComponent configuredParty,
            GameProgressSaveComponent configuredProgress,
            InventorySaveComponent configuredInventory)
        {
            party = configuredParty;
            progress = configuredProgress;
            inventory = configuredInventory;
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

            result.WasFree = IsFreeRestUnlocked(city);
            result.RequiredPrice =
                result.WasFree ? 0 : city.InnRestPrice;
            if (!result.WasFree && inventory == null)
            {
                result.Status = InnRestStatus.InvalidRequest;
                return result;
            }

            PartyRecoveryPreview preview =
                PartyRecoveryUtility.EvaluateActiveParty(party);
            if (!preview.HasActiveParty)
            {
                result.Status = InnRestStatus.PartyUnavailable;
                return result;
            }

            if (!preview.NeedsRecovery)
            {
                result.Status = InnRestStatus.AlreadyRested;
                RestCompleted?.Invoke(city, result);
                return result;
            }

            if (!result.WasFree &&
                !inventory.TrySpendBronze(result.RequiredPrice))
            {
                result.Status = InnRestStatus.InsufficientBronze;
                return result;
            }
            result.PricePaid = result.RequiredPrice;

            PartyRecoveryResult recovery =
                PartyRecoveryUtility.RecoverActiveParty(party);
            result.RestoredHealth = recovery.RestoredHealth;
            result.RemovedStatuses = recovery.RemovedStatuses;
            result.RestoredMembers = recovery.RestoredMembers;

            result.Status = InnRestStatus.Rested;
            RestCompleted?.Invoke(city, result);
            return result;
        }
    }
}
