using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using DiviniumShardana.Inventory;
using UnityEngine;

namespace DiviniumShardana.SaveSystem
{
    [DisallowMultipleComponent]
    [GameSaveRestoreOrder(GameSaveRestorePhase.Data, 10)]
    public sealed class InventorySaveComponent : MonoBehaviour, IGameSaveParticipant
    {
        private const string PendingPrefix = "inventory.pending_reward.";
        [SerializeField] private ItemCatalog catalog;
        [SerializeField] private List<InventoryItemSaveData> items = new List<InventoryItemSaveData>();
        [SerializeField, Min(0)] private int bronze;
        private List<InventoryItemSaveData> pendingRewards = new List<InventoryItemSaveData>();
        private float pendingRetryAt;

        public ItemCatalog Catalog => catalog;
        public IReadOnlyList<InventoryItemSaveData> Items => items;
        public int Bronze => bronze;
        public IReadOnlyList<InventoryItemSaveData> PendingRewards => pendingRewards;
        public string PendingRewardError { get; private set; }
        public event Action Changed;

        public void Configure(ItemCatalog configuredCatalog, int startingBronze = 0)
        {
            catalog = configuredCatalog;
            bronze = Mathf.Max(0, startingBronze);
            NormalizeItems();
        }

        public void CaptureSave(GameSaveData saveData)
        {
            if (saveData == null)
            {
                return;
            }

            NormalizeItems();
            saveData.inventory = CloneItems(items);
            saveData.bronze = Mathf.Max(0, bronze);
            saveData.customData ??= new List<SaveKeyValue>();
            saveData.customData.RemoveAll(entry => entry?.key != null && entry.key.StartsWith(PendingPrefix, StringComparison.Ordinal));
            foreach (InventoryItemSaveData reward in pendingRewards)
                saveData.customData.Add(new SaveKeyValue
                {
                    key = PendingPrefix + reward.itemId,
                    value = reward.quantity.ToString(CultureInfo.InvariantCulture)
                });
        }

        public void RestoreSave(GameSaveData saveData)
        {
            if (saveData == null)
            {
                return;
            }

            var restoredPending = new List<InventoryItemSaveData>();
            foreach (SaveKeyValue entry in saveData.customData ?? new List<SaveKeyValue>())
            {
                if (entry?.key == null || !entry.key.StartsWith(PendingPrefix, StringComparison.Ordinal)) continue;
                string id = entry.key.Substring(PendingPrefix.Length).Trim().ToLowerInvariant();
                if (string.IsNullOrEmpty(id) || !int.TryParse(entry.value, NumberStyles.None, CultureInfo.InvariantCulture, out int quantity) ||
                    quantity <= 0 || restoredPending.Any(item => item.itemId == id))
                    throw new InvalidOperationException("Invalid pending reward data: " + entry.key);
                restoredPending.Add(new InventoryItemSaveData { itemId = id, quantity = quantity });
            }
            items = CloneItems(saveData.inventory);
            bronze = Mathf.Max(0, saveData.bronze);
            pendingRewards = restoredPending;
            NormalizeItems();
            GameSaveSession.PublishAfterRestore(() => Changed?.Invoke());
        }

        public void AddItem(string itemId, int quantity)
        {
            TryAddItem(itemId, quantity, out _, out _);
        }

        public bool TryAddItem(string itemId, int quantity, out int acceptedQuantity, out int overflowQuantity)
        {
            acceptedQuantity = 0;
            overflowQuantity = Mathf.Max(0, quantity);
            if (string.IsNullOrWhiteSpace(itemId) || quantity <= 0)
            {
                return false;
            }

            string normalizedId = itemId.Trim().ToLowerInvariant();
            ItemDefinition definition = catalog != null ? catalog.Find(normalizedId) : null;
            if (catalog != null && definition == null)
            {
                return false;
            }

            InventoryItemSaveData item = FindItem(normalizedId);
            int currentQuantity = item != null ? Mathf.Max(0, item.quantity) : 0;
            int maximumQuantity = definition != null ? definition.MaximumQuantity : int.MaxValue;
            int availableSpace = Mathf.Max(0, maximumQuantity - currentQuantity);
            acceptedQuantity = Mathf.Clamp(quantity, 0, availableSpace);
            overflowQuantity = quantity - acceptedQuantity;
            if (acceptedQuantity <= 0)
            {
                return false;
            }

            if (item == null)
            {
                items.Add(new InventoryItemSaveData
                {
                    itemId = normalizedId,
                    quantity = acceptedQuantity
                });
            }
            else
            {
                item.quantity += acceptedQuantity;
            }

            GameSaveSession.PublishAfterRestore(() => Changed?.Invoke());
            return true;
        }

        public bool RemoveItem(string itemId, int quantity)
        {
            InventoryItemSaveData item = FindItem(itemId);
            if (item == null || quantity <= 0 || item.quantity < quantity)
            {
                return false;
            }

            item.quantity -= quantity;
            if (item.quantity <= 0)
            {
                items.Remove(item);
            }

            GameSaveSession.PublishAfterRestore(() => Changed?.Invoke());
            return true;
        }

        // A shop exchange is observable only after both the bag and wallet agree.
        internal bool TryExchangeItem(string itemId, int quantityDelta, int bronzeDelta)
        {
            ItemDefinition definition = FindDefinition(itemId);
            if (definition == null || quantityDelta == 0) return false;
            InventoryItemSaveData item = FindItem(definition.ItemId);
            long nextQuantity = (long)(item?.quantity ?? 0) + quantityDelta;
            long nextBronze = (long)bronze + bronzeDelta;
            if (nextQuantity < 0 || nextQuantity > definition.MaximumQuantity || nextBronze < 0 || nextBronze > int.MaxValue)
                return false;
            if (nextQuantity == 0) items.Remove(item);
            else if (item != null) item.quantity = (int)nextQuantity;
            else items.Add(new InventoryItemSaveData { itemId = definition.ItemId, quantity = (int)nextQuantity });
            bronze = (int)nextBronze;
            GameSaveSession.PublishAfterRestore(() => Changed?.Invoke());
            return true;
        }

        public bool HasItem(string itemId, int quantity = 1)
        {
            InventoryItemSaveData item = FindItem(itemId);
            return item != null && quantity > 0 && item.quantity >= quantity;
        }

        public int GetQuantity(string itemId)
        {
            InventoryItemSaveData item = FindItem(itemId);
            return item != null ? Mathf.Max(0, item.quantity) : 0;
        }

        public int GetRemainingCapacity(string itemId)
        {
            if (string.IsNullOrWhiteSpace(itemId))
            {
                return 0;
            }

            ItemDefinition definition =
                catalog != null ? catalog.Find(itemId) : null;
            if (catalog != null && definition == null)
            {
                return 0;
            }

            int maximumQuantity =
                definition != null
                    ? definition.MaximumQuantity
                    : int.MaxValue;
            return Mathf.Max(
                0,
                maximumQuantity - GetQuantity(itemId));
        }

        public ItemDefinition FindDefinition(string itemId)
        {
            return catalog != null ? catalog.Find(itemId) : null;
        }

        public bool CanGrantReward(string itemId, int quantity)
        {
            if (quantity <= 0 || FindDefinition(itemId) == null) return false;
            InventoryItemSaveData pending = pendingRewards.Find(item =>
                string.Equals(item.itemId, itemId?.Trim(), StringComparison.OrdinalIgnoreCase));
            return (long)(pending?.quantity ?? 0) + quantity <= int.MaxValue;
        }

        public bool TryGrantReward(string itemId, int quantity, out int accepted, out int pending)
        {
            accepted = pending = 0;
            if (!CanGrantReward(itemId, quantity)) return false;
            TryAddItem(itemId, quantity, out accepted, out pending);
            if (pending > 0)
            {
                string id = itemId.Trim().ToLowerInvariant();
                InventoryItemSaveData existing = pendingRewards.Find(item => item.itemId == id);
                if (existing == null) pendingRewards.Add(new InventoryItemSaveData { itemId = id, quantity = pending });
                else existing.quantity += pending;
                GameSaveSession.PublishAfterRestore(() => Changed?.Invoke());
            }
            return true;
        }

        private void LateUpdate()
        {
            if (pendingRewards.Count == 0 || Time.unscaledTime < pendingRetryAt ||
                !GameSaveSession.IsGameplayReady || GameSaveCommitCoordinator.IsCommitting) return;
            pendingRetryAt = Time.unscaledTime + 1f;
            DeliverPendingRewards();
        }

        public bool DeliverPendingRewards()
        {
            if (!pendingRewards.Exists(item => FindDefinition(item.itemId) != null && GetRemainingCapacity(item.itemId) > 0)) return false;
            GameSaveSession session = FindObjectsByType<GameSaveSession>(FindObjectsSortMode.None)
                .FirstOrDefault(owner => owner.gameObject.scene == gameObject.scene);
            QuestLogSaveComponent quests = FindObjectsByType<QuestLogSaveComponent>(FindObjectsSortMode.None)
                .FirstOrDefault(owner => owner.gameObject.scene == gameObject.scene);
            bool delivered = GameSaveCommitCoordinator.TryExecute(session, "pending_rewards." + Guid.NewGuid().ToString("N"),
                new IGameSaveParticipant[] { this, quests }, () =>
                {
                    for (int index = pendingRewards.Count - 1; index >= 0; index--)
                    {
                        InventoryItemSaveData reward = pendingRewards[index];
                        if (FindDefinition(reward.itemId) == null) continue;
                        TryAddItem(reward.itemId, reward.quantity, out int accepted, out int remaining);
                        if (accepted > 0) quests?.ApplyObjectiveEvent(DiviniumShardana.Quests.QuestObjectiveKind.ObtainItem, reward.itemId, accepted);
                        reward.quantity = remaining;
                        if (remaining == 0) pendingRewards.RemoveAt(index);
                    }
                    return true;
                }, out string error);
            PendingRewardError = error;
            return delivered;
        }

        public void AddBronze(int amount)
        {
            if (amount <= 0)
            {
                return;
            }

            bronze = bronze > int.MaxValue - amount ? int.MaxValue : bronze + amount;
            GameSaveSession.PublishAfterRestore(() => Changed?.Invoke());
        }

        public bool TrySpendBronze(int amount)
        {
            if (amount < 0 || bronze < amount)
            {
                return false;
            }

            if (amount == 0)
            {
                return true;
            }

            bronze -= amount;
            GameSaveSession.PublishAfterRestore(() => Changed?.Invoke());
            return true;
        }

        public void SetBronze(int amount)
        {
            int nextValue = Mathf.Max(0, amount);
            if (bronze == nextValue)
            {
                return;
            }
            bronze = nextValue;
            GameSaveSession.PublishAfterRestore(() => Changed?.Invoke());
        }

        private InventoryItemSaveData FindItem(string itemId)
        {
            if (string.IsNullOrWhiteSpace(itemId))
            {
                return null;
            }

            for (int i = 0; i < items.Count; i++)
            {
                if (items[i] != null &&
                    string.Equals(items[i].itemId, itemId, StringComparison.OrdinalIgnoreCase))
                {
                    return items[i];
                }
            }

            return null;
        }

        private void NormalizeItems()
        {
            items ??= new List<InventoryItemSaveData>();
            var merged = new Dictionary<string, InventoryItemSaveData>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < items.Count; i++)
            {
                InventoryItemSaveData item = items[i];
                if (item == null || string.IsNullOrWhiteSpace(item.itemId) || item.quantity <= 0)
                {
                    continue;
                }

                string itemId = item.itemId.Trim().ToLowerInvariant();
                ItemDefinition definition = catalog != null ? catalog.Find(itemId) : null;
                int maximumQuantity = definition != null ? definition.MaximumQuantity : int.MaxValue;
                if (!merged.TryGetValue(itemId, out InventoryItemSaveData existing))
                {
                    existing = new InventoryItemSaveData
                    {
                        itemId = itemId,
                        quantity = 0,
                        equipped = item.equipped,
                        durability = Mathf.Clamp01(item.durability),
                        customData = item.customData != null
                            ? new List<SaveKeyValue>(item.customData)
                            : new List<SaveKeyValue>()
                    };
                    merged.Add(itemId, existing);
                }
                long combined = (long)existing.quantity + item.quantity;
                existing.quantity = (int)Math.Min(maximumQuantity, combined);
            }

            items = new List<InventoryItemSaveData>(merged.Values);
            items.Sort((left, right) => string.Compare(left.itemId, right.itemId, StringComparison.Ordinal));
            bronze = Mathf.Max(0, bronze);
        }

        private static List<InventoryItemSaveData> CloneItems(List<InventoryItemSaveData> source)
        {
            var clone = new List<InventoryItemSaveData>();
            if (source == null)
            {
                return clone;
            }

            for (int i = 0; i < source.Count; i++)
            {
                InventoryItemSaveData item = source[i];
                if (item == null || string.IsNullOrEmpty(item.itemId))
                {
                    continue;
                }

                clone.Add(new InventoryItemSaveData
                {
                    itemId = item.itemId.Trim().ToLowerInvariant(),
                    quantity = Mathf.Max(1, item.quantity),
                    equipped = item.equipped,
                    durability = Mathf.Clamp01(item.durability),
                    customData = item.customData != null ? new List<SaveKeyValue>(item.customData) : new List<SaveKeyValue>()
                });
            }

            return clone;
        }
    }
}
